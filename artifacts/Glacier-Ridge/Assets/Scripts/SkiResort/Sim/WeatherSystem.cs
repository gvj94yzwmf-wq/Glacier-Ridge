using System;

namespace AlpineResort.Sim
{
    /// <summary>Markov-ish mountain weather that drives demand, snow quality and the stock market.</summary>
    public sealed class WeatherSystem
    {
        private readonly Rng _rng;
        public WeatherKind Current = WeatherKind.Flurries;
        public double Temperature = -6.0;
        public double FreshSnowCm;
        public string Forecast = "";
        public double SeverityMultiplier { get; private set; } = 1.0;

        public WeatherSystem(int seed, DifficultyPreset difficulty = DifficultyPreset.Standard)
        {
            _rng = new Rng(seed * 7919 + 13);
            SetDifficulty(difficulty);
        }

        public void SetDifficulty(DifficultyPreset difficulty)
        {
            difficulty = DifficultyPresets.Normalize(difficulty);
            SeverityMultiplier = difficulty == DifficultyPreset.Relaxed ? 0.75
                : difficulty == DifficultyPreset.Challenging ? 1.35 : 1.0;
        }

        /// <summary>Exposed so a saved season can restore the exact weather stream.</summary>
        public Rng Stream
        {
            get { return _rng; }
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
            double temperature = baseTemp + offset * SeverityMultiplier + _rng.Gaussian() * 2.3 * SeverityMultiplier;
            if ((next == WeatherKind.Flurries || next == WeatherKind.PowderDump || next == WeatherKind.Storm) && temperature > 1.0)
                next = WeatherKind.Rain;
            if (next == WeatherKind.Rain && temperature < 1.0)
                next = WeatherKind.Flurries;

            Current = next;
            Temperature = temperature;
            FreshSnowCm = Snowfall(next) * SeverityMultiplier;
            Forecast = BuildForecast(day);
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
            // Season peaks in deep winter: day 1 is 1 Dec, day 45 is mid January.
            double phase = (day - 45.0) / 365.0 * Math.PI * 2.0;
            return -8.5 + 6.5 * Math.Cos(phase);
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
