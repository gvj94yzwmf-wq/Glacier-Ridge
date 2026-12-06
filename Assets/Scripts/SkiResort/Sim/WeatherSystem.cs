using System;

namespace AlpineResort.Sim
{
    /// <summary>Markov-ish mountain weather that drives demand, snow quality and the stock market.</summary>
    public sealed class WeatherSystem
    {
        private readonly Rng _rng;
        public WeatherKind Current = WeatherKind.Flurries;
        public double Temperature = -6.0;
        public double RelativeHumidity = 82.0;
        public double WindSpeedKph = 12.0;
        public double WetBulbTemperature = -7.0;
        public double FreshSnowCm;
        public string Forecast = "";

        public WeatherSystem(int seed)
        {
            _rng = new Rng(seed * 7919 + 13);
        }

        public RngState CaptureRngState()
        {
            return _rng.CaptureState();
        }

        public void Restore(WeatherKind current, double temperature, double relativeHumidity, double windSpeedKph,
            double freshSnowCm, string forecast, RngState rngState)
        {
            Current = current;
            Temperature = temperature;
            RelativeHumidity = relativeHumidity > 0.0 ? relativeHumidity : 78.0;
            WindSpeedKph = windSpeedKph >= 0.0 ? windSpeedKph : 12.0;
            WetBulbTemperature = WetBulb(Temperature, RelativeHumidity);
            FreshSnowCm = freshSnowCm;
            Forecast = forecast ?? string.Empty;
            _rng.RestoreState(rngState);
        }

        public void Advance(int day)
        {
            WeatherKind next = PickNext(Current);
            double baseTemp = BaseTemperature(day);
            double offset = 0.0;
            switch (next)
            {
                case WeatherKind.WarmSpell: offset = 4.5; break;
                case WeatherKind.Rain: offset = 3.0; break;
                case WeatherKind.Storm: offset = -1.0; break;
                case WeatherKind.PowderDump: offset = -2.5; break;
                case WeatherKind.Clear: offset = 1.0; break;
            }
            double targetTemperature = baseTemp + offset + _rng.Gaussian() * 1.8;
            // Weather fronts evolve over several days instead of teleporting the mountain
            // from deep freeze to a warm spell in a single tick.
            double temperature = Temperature + Math.Max(-3.8, Math.Min(3.8, (targetTemperature - Temperature) * 0.52));
            if ((next == WeatherKind.Flurries || next == WeatherKind.PowderDump || next == WeatherKind.Storm) && temperature > 1.0)
                next = WeatherKind.Rain;
            if (next == WeatherKind.Rain && temperature < 1.0)
                next = WeatherKind.Flurries;

            Current = next;
            Temperature = temperature;
            RelativeHumidity = RelativeHumidityFor(next);
            WindSpeedKph = WindFor(next);
            WetBulbTemperature = WetBulb(Temperature, RelativeHumidity);
            FreshSnowCm = Snowfall(next);
            Forecast = BuildForecast(day);
        }

        public void StartNewWinter(int calendarDay)
        {
            Temperature = BaseTemperature(calendarDay) - 1.0;
            Current = WeatherKind.Overcast;
            Advance(calendarDay);
        }

        private double RelativeHumidityFor(WeatherKind kind)
        {
            double mean;
            switch (kind)
            {
                case WeatherKind.Rain: mean = 96.0; break;
                case WeatherKind.Storm: mean = 91.0; break;
                case WeatherKind.PowderDump: mean = 87.0; break;
                case WeatherKind.Flurries: mean = 82.0; break;
                case WeatherKind.Overcast: mean = 75.0; break;
                case WeatherKind.WarmSpell: mean = 68.0; break;
                default: mean = 52.0; break;
            }
            return Math.Max(30.0, Math.Min(100.0, mean + _rng.Gaussian() * 7.0));
        }

        private double WindFor(WeatherKind kind)
        {
            double mean;
            switch (kind)
            {
                case WeatherKind.Storm: mean = 38.0; break;
                case WeatherKind.PowderDump: mean = 22.0; break;
                case WeatherKind.Rain: mean = 18.0; break;
                case WeatherKind.Flurries: mean = 14.0; break;
                case WeatherKind.Overcast: mean = 11.0; break;
                default: mean = 7.0; break;
            }
            return Math.Max(0.0, Math.Min(70.0, mean + _rng.Gaussian() * 8.0));
        }

        private static double WetBulb(double temperature, double humidity)
        {
            // Stull's approximation from dry-bulb temperature and relative humidity.
            double rh = Math.Max(5.0, Math.Min(100.0, humidity));
            double wet = temperature * Math.Atan(0.151977 * Math.Sqrt(rh + 8.313659))
                + Math.Atan(temperature + rh) - Math.Atan(rh - 1.676331)
                + 0.00391838 * Math.Pow(rh, 1.5) * Math.Atan(0.023101 * rh) - 4.686035;
            return Math.Max(-40.0, Math.Min(temperature, wet));
        }

        private WeatherKind PickNext(WeatherKind current)
        {
            float roll = _rng.NextFloat();
            switch (current)
            {
                case WeatherKind.Clear:
                    if (roll < 0.32f) return WeatherKind.Flurries;
                    if (roll < 0.5f) return WeatherKind.Overcast;
                    if (roll < 0.62f) return WeatherKind.PowderDump;
                    if (roll < 0.78f) return WeatherKind.WarmSpell;
                    return WeatherKind.Clear;
                case WeatherKind.Flurries:
                    if (roll < 0.3f) return WeatherKind.Overcast;
                    if (roll < 0.52f) return WeatherKind.PowderDump;
                    if (roll < 0.74f) return WeatherKind.Clear;
                    if (roll < 0.86f) return WeatherKind.Storm;
                    return WeatherKind.Flurries;
                case WeatherKind.PowderDump:
                    if (roll < 0.45f) return WeatherKind.Flurries;
                    if (roll < 0.62f) return WeatherKind.Overcast;
                    if (roll < 0.78f) return WeatherKind.Clear;
                    if (roll < 0.9f) return WeatherKind.Storm;
                    return WeatherKind.PowderDump;
                case WeatherKind.Overcast:
                    if (roll < 0.3f) return WeatherKind.Flurries;
                    if (roll < 0.5f) return WeatherKind.Clear;
                    if (roll < 0.68f) return WeatherKind.WarmSpell;
                    if (roll < 0.8f) return WeatherKind.Storm;
                    return WeatherKind.Overcast;
                case WeatherKind.WarmSpell:
                    if (roll < 0.4f) return WeatherKind.Overcast;
                    if (roll < 0.65f) return WeatherKind.Rain;
                    if (roll < 0.85f) return WeatherKind.Clear;
                    return WeatherKind.WarmSpell;
                case WeatherKind.Storm:
                    if (roll < 0.45f) return WeatherKind.PowderDump;
                    if (roll < 0.7f) return WeatherKind.Flurries;
                    if (roll < 0.85f) return WeatherKind.Overcast;
                    return WeatherKind.Storm;
                default:
                    if (roll < 0.4f) return WeatherKind.Flurries;
                    if (roll < 0.6f) return WeatherKind.Overcast;
                    if (roll < 0.8f) return WeatherKind.WarmSpell;
                    return WeatherKind.Rain;
            }
        }

        private static double BaseTemperature(int day)
        {
            // Dec 1 is day 1. Southern Vermont peaks around 22°C in July and bottoms
            // near -7°C in January; weather fronts then vary around that seasonal curve.
            int annualDay = ((Math.Max(1, day) - 1) % 365) + 1;
            double phase = (annualDay - 232.0) / 365.0 * Math.PI * 2.0;
            return 7.5 + 15.0 * Math.Cos(phase);
        }

        private double Snowfall(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.PowderDump: return _rng.Range(24f, 52f);
                case WeatherKind.Flurries: return _rng.Range(3f, 11f);
                case WeatherKind.Storm: return _rng.Range(18f, 40f);
                case WeatherKind.Overcast: return _rng.Chance(0.35f) ? _rng.Range(1f, 4f) : 0.0;
                default: return 0.0;
            }
        }

        private string BuildForecast(int day)
        {
            switch (Current)
            {
                case WeatherKind.PowderDump:
                    return "Deep powder day. Crowds are coming, expect the road to be busy.";
                case WeatherKind.Flurries:
                    return "Light snow all day. Nice surface, easy travel.";
                case WeatherKind.Clear:
                    return "Bluebird. Great photos, the snow will pack down in the sun.";
                case WeatherKind.Overcast:
                    return "Flat light. Quiet midweek feel on the hill.";
                case WeatherKind.WarmSpell:
                    return "Warm and soft. Lower runs will get slushy.";
                case WeatherKind.Storm:
                    return "High winds and whiteout on the upper mountain. Lifts may close.";
                default:
                    return "Rain to mid-mountain. Snowpack takes a beating today.";
            }
        }

        public static string Describe(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Clear: return "Clear";
                case WeatherKind.Flurries: return "Flurries";
                case WeatherKind.PowderDump: return "Powder dump";
                case WeatherKind.Overcast: return "Overcast";
                case WeatherKind.WarmSpell: return "Warm spell";
                case WeatherKind.Storm: return "Storm";
                default: return "Rain";
            }
        }

        public static double DemandFactor(WeatherKind kind)
        {
            switch (kind)
            {
                case WeatherKind.Clear: return 1.0;
                case WeatherKind.Flurries: return 1.06;
                case WeatherKind.PowderDump: return 1.42;
                case WeatherKind.Overcast: return 0.95;
                case WeatherKind.WarmSpell: return 0.72;
                case WeatherKind.Storm: return 0.34;
                default: return 0.22;
            }
        }
    }
}
