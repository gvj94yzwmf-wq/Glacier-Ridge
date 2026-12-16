using System;

namespace AlpineResort.Sim
{
    /// <summary>How the snow on a piste is actually riding today.</summary>
    public enum SnowSurface
    {
        Powder,
        Groomed,
        Packed,
        Ice
    }

    /// <summary>
    /// Classifies a run's surface from the data the simulation already tracks. The
    /// renderer, skier tracks and HUD all read this one result so a blue icy piste
    /// cannot be labelled powder in one place and ice in another.
    /// </summary>
    public static class SnowSurfaceModel
    {
        public static SnowSurface Classify(Run run, WeatherKind weather, double temperature, int day)
        {
            if (run == null)
                return SnowSurface.Packed;

            bool cold = temperature <= 1.0;
            bool freshSnow = weather == WeatherKind.PowderDump
                || weather == WeatherKind.Flurries
                || weather == WeatherKind.Storm;

            // Wet, thin or heavily scraped cover turns to ice first.
            if (run.SnowDepthCm < 36.0 || run.SnowQuality < 43.0
                || (temperature > 2.5 && run.SnowQuality < 63.0))
                return SnowSurface.Ice;

            // Snow that fell after the last cat pass rides as powder, even on a
            // trail that was groomed the night before.
            if (freshSnow && cold && run.SnowQuality >= 78.0 && run.SnowDepthCm >= 70.0)
                return SnowSurface.Powder;

            // The cat leaves corduroy that survives until traffic or melt wears it out.
            // Check the groom first: a freshly groomed deep base still rides as corduroy,
            // not as the untracked-powder fallback below.
            if (run.LastGroomedDay >= day - 1 && run.SnowQuality >= 58.0)
                return SnowSurface.Groomed;

            if (run.SnowQuality >= 93.0 && run.SnowDepthCm >= 110.0 && run.VisitsYesterday < 170.0)
                return SnowSurface.Powder;

            if (run.SnowQuality < 58.0)
                return SnowSurface.Ice;

            return SnowSurface.Packed;
        }

        public static string Label(SnowSurface surface)
        {
            switch (surface)
            {
                case SnowSurface.Powder: return "Powder";
                case SnowSurface.Groomed: return "Groomed";
                case SnowSurface.Ice: return "Ice";
                default: return "Packed";
            }
        }

        public static string Description(SnowSurface surface)
        {
            switch (surface)
            {
                case SnowSurface.Powder:
                    return "Soft, deep and forgiving. Skis leave long dark trenches.";
                case SnowSurface.Groomed:
                    return "Fresh corduroy. Fast edge grip and crisp twin ski lines.";
                case SnowSurface.Ice:
                    return "Hard, bright and slick. Tracks barely mark the surface.";
                default:
                    return "Chalky packed snow with thin, broken ski lines.";
            }
        }
    }
}
