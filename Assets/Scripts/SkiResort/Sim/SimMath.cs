using System;

namespace AlpineResort.Sim
{
    [Serializable]
    public struct RngState
    {
        public int X;
        public int Y;
        public int Z;
        public int W;
    }

    /// <summary>Small deterministic pseudo random generator (xorshift128).</summary>
    public sealed class Rng
    {
        private uint _x, _y, _z, _w;

        public Rng(int seed)
        {
            uint s = (uint)seed;
            if (s == 0u)
                s = 0x9E3779B9u;
            _x = s;
            _y = s * 1812433253u + 1u;
            _z = _y * 1812433253u + 1u;
            _w = _z * 1812433253u + 1u;
        }

        public RngState CaptureState()
        {
            return new RngState { X = unchecked((int)_x), Y = unchecked((int)_y), Z = unchecked((int)_z), W = unchecked((int)_w) };
        }

        public void RestoreState(RngState state)
        {
            _x = unchecked((uint)state.X);
            _y = unchecked((uint)state.Y);
            _z = unchecked((uint)state.Z);
            _w = unchecked((uint)state.W);
        }

        public uint NextUInt()
        {
            uint t = _x ^ (_x << 11);
            _x = _y;
            _y = _z;
            _z = _w;
            _w = _w ^ (_w >> 19) ^ t ^ (t >> 8);
            return _w;
        }

        /// <summary>Uniform value in [0,1).</summary>
        public float NextFloat()
        {
            return (NextUInt() >> 8) * (1.0f / 16777216.0f);
        }

        public float Range(float min, float max)
        {
            return min + (max - min) * NextFloat();
        }

        public int RangeInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                return minInclusive;
            return minInclusive + (int)(NextUInt() % (uint)(maxExclusive - minInclusive));
        }

        public bool Chance(float probability)
        {
            return NextFloat() < probability;
        }

        /// <summary>Four-word internal state, so a saved season continues with the same stream.</summary>
        public uint[] GetState()
        {
            return new[] { _x, _y, _z, _w };
        }

        public void SetState(uint x, uint y, uint z, uint w)
        {
            _x = x;
            _y = y;
            _z = z;
            _w = w;
            if (_x == 0u && _y == 0u && _z == 0u && _w == 0u)
                _x = 0x9E3779B9u;
        }

        /// <summary>Approximately normal distributed value (mean 0, stddev 1).</summary>
        public float Gaussian()
        {
            float u1 = Math.Max(NextFloat(), 1e-6f);
            float u2 = NextFloat();
            double r = Math.Sqrt(-2.0 * Math.Log(u1));
            return (float)(r * Math.Cos(2.0 * Math.PI * u2));
        }
    }

    public static class MathUtil
    {
        public static double Clamp(double value, double min, double max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public static float Clamp(float value, float min, float max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public static int Clamp(int value, int min, int max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }

        public static double Lerp(double a, double b, double t)
        {
            return a + (b - a) * Clamp(t, 0.0, 1.0);
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * Clamp(t, 0f, 1f);
        }

        public static double MoveTowards(double current, double target, double maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta)
                return target;
            return current + Math.Sign(target - current) * maxDelta;
        }

        public static double SmoothStep(double edge0, double edge1, double x)
        {
            double t = Clamp((x - edge0) / (edge1 - edge0), 0.0, 1.0);
            return t * t * (3.0 - 2.0 * t);
        }

        /// <summary>Number of days in a calendar month (1 = January, 12 = December).</summary>
        public static int DaysInMonth(int month)
        {
            switch (month)
            {
                case 2: return 28;
                case 4:
                case 6:
                case 9:
                case 11: return 30;
                default: return 31;
            }
        }

        /// <summary>Wraps a day index (1 based) into a month and day-of-month for a ski season year.</summary>
        public static void SeasonDate(int day, out int month, out int dayOfMonth)
        {
            // The season starts on December 1st and rolls through the winter.
            int remaining = ((Math.Max(day, 1) - 1) % 365) + 1;
            int monthNumber = 12;
            while (remaining > DaysInMonth(monthNumber))
            {
                remaining -= DaysInMonth(monthNumber);
                monthNumber = monthNumber == 12 ? 1 : monthNumber + 1;
            }
            month = monthNumber;
            dayOfMonth = remaining;
        }

        public static string MonthName(int month)
        {
            switch (month)
            {
                case 1: return "Jan";
                case 2: return "Feb";
                case 3: return "Mar";
                case 4: return "Apr";
                case 5: return "May";
                case 6: return "Jun";
                case 7: return "Jul";
                case 8: return "Aug";
                case 9: return "Sep";
                case 10: return "Oct";
                case 11: return "Nov";
                default: return "Dec";
            }
        }
    }
}
