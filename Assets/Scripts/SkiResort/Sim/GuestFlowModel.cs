using System.Collections.Generic;

namespace AlpineResort.Sim
{
    /// <summary>
    /// Distributes daily skier visits across the open, lift-served trail network.
    /// Before this model every active trail took an equal share with a single appeal
    /// bonus. Trail weight now follows snow quality, surface, appeal and steepness fit,
    /// so guests gather on the trails that actually ski best and the guest-flow
    /// analysis sees a realistic network pattern.
    /// </summary>
    public static class GuestFlowModel
    {
        public const double MinimumQuality = 25.0;
        public const double MinimumDepthCm = 24.0;

        /// <summary>True when the trail can take skier visits today.</summary>
        public static bool IsRideable(Run run, out double weight)
        {
            weight = 0.0;
            if (run == null || !run.IsOpen || !run.Served)
                return false;
            if (run.SnowQuality <= MinimumQuality || run.SnowDepthCm < MinimumDepthCm)
                return false;
            weight = TrailWeight(run);
            return weight > 0.0;
        }

        /// <summary>Relative drawing power of one rideable trail.</summary>
        public static double TrailWeight(Run run)
        {
            if (run == null)
                return 0.0;
            double quality = 0.55 + 0.45 * MathUtil.Clamp(run.SnowQuality / 100.0, 0.0, 1.0);
            double appealRatio = run.VerticalM > 0.0
                ? MathUtil.Clamp(run.Appeal / (run.VerticalM * 1.2), 0.0, 1.0)
                : 0.65;
            double appeal = 0.85 + 0.35 * appealRatio;
            double surface;
            switch (run.Surface)
            {
                case SnowSurface.Groomed: surface = 1.08; break;
                case SnowSurface.Powder: surface = 1.12; break;
                case SnowSurface.Ice: surface = 0.82; break;
                default: surface = 1.0; break;
            }
            // Fast blue/black cruisers draw more traffic than very flat or very steep lines.
            double pitch = run.Steepest30mPitchPercent > 0.0 ? run.Steepest30mPitchPercent : run.SteepnessDeg * 1.8;
            double pitchFit = 1.0 - 0.14 * MathUtil.Clamp((pitch - 24.0) / 24.0, -1.0, 1.0);
            return quality * appeal * surface * pitchFit;
        }

        /// <summary>Sum of trail weights for every rideable run in the list.</summary>
        public static double TotalWeight(IList<Run> runs)
        {
            if (runs == null)
                return 0.0;
            double total = 0.0;
            for (int i = 0; i < runs.Count; i++)
            {
                double weight;
                if (IsRideable(runs[i], out weight))
                    total += weight;
            }
            return total;
        }

        /// <summary>Allocates visits using a precomputed total weight for the network.</summary>
        public static double AllocateVisits(Run run, double guests, double totalWeight)
        {
            if (run == null || guests <= 0.0 || totalWeight <= 0.0)
                return 0.0;
            double ownWeight;
            if (!IsRideable(run, out ownWeight))
                return 0.0;
            return guests * ownWeight / totalWeight;
        }

        /// <summary>
        /// Share of today's guests routed to one trail. Returns 0 when the trail is not
        /// rideable or no trail in the list is rideable. Shares of all trails sum to 1.
        /// </summary>
        public static double AllocateVisits(Run run, IList<Run> runs, double guests)
        {
            return AllocateVisits(run, guests, TotalWeight(runs));
        }
    }
}
