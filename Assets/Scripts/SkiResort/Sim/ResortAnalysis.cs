using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    /// <summary>One map layer that can be drawn over the mountain.</summary>
    public enum MapOverlay
    {
        None,
        Network,
        Snowmaking,
        GuestFlow,
        SnowSurface,
        BuildRisk
    }

    /// <summary>One ranked operating problem, ready for the resort briefing.</summary>
    public sealed class MountainBottleneck
    {
        public readonly string Title;
        public readonly string Detail;
        public readonly string Action;
        public readonly double Severity;

        public MountainBottleneck(string title, string detail, string action, double severity)
        {
            Title = title;
            Detail = detail;
            Action = action;
            Severity = MathUtil.Clamp(severity, 0.0, 1.0);
        }
    }

    /// <summary>One guest-flow pressure point on the lift and trail network.</summary>
    public sealed class FlowHotspot
    {
        public readonly string Kind;
        public readonly string Name;
        public readonly string Detail;
        public readonly string Action;
        public readonly double Score;

        public FlowHotspot(string kind, string name, string detail, string action, double score)
        {
            Kind = kind;
            Name = name;
            Detail = detail;
            Action = action;
            Score = MathUtil.Clamp(score, 0.0, 1.0);
        }
    }

    /// <summary>
    /// Read-only analysis of the mountain: ranked bottlenecks and the scores the map
    /// overlays draw. Keeps scoring rules out of the HUD and free of Unity types.
    /// </summary>
    public static class ResortAnalysis
    {
        /// <summary>Up to <paramref name="maxCount"/> bottlenecks, most urgent first. Empty when healthy or closed.</summary>
        public static List<MountainBottleneck> FindBottlenecks(ResortSim sim, int maxCount = 4)
        {
            List<MountainBottleneck> found = new List<MountainBottleneck>();
            if (sim == null || maxCount <= 0 || sim.SeasonComplete || sim.Bankruptcy || sim.SeasonReviewPending)
                return found;

            AddTerrainBottlenecks(sim, found);
            AddLiftBottlenecks(sim, found);
            AddFlowBottlenecks(sim, found);
            AddSnowBottlenecks(sim, found);
            AddStaffBottlenecks(sim, found);

            // Stable insertion sort keeps the check order for equal severities.
            for (int i = 1; i < found.Count; i++)
            {
                MountainBottleneck item = found[i];
                int j = i - 1;
                while (j >= 0 && found[j].Severity < item.Severity)
                {
                    found[j + 1] = found[j];
                    j--;
                }
                found[j + 1] = item;
            }
            if (found.Count > maxCount)
                found.RemoveRange(maxCount, found.Count - maxCount);
            return found;
        }

        private static void AddTerrainBottlenecks(ResortSim sim, List<MountainBottleneck> found)
        {
            int openLifts = 0;
            for (int i = 0; i < sim.Lifts.Count; i++)
                if (sim.Lifts[i].IsOpen) openLifts++;

            if (sim.Lifts.Count == 0)
                found.Add(new MountainBottleneck("No lifts",
                    "No lift moves guests uphill, so the resort earns nothing.",
                    "Build a lift from the base to a trail top in the Build tab.", 0.92));
            else if (openLifts == 0)
                found.Add(new MountainBottleneck("Lifts stopped",
                    "All " + sim.Lifts.Count + " lift" + (sim.Lifts.Count == 1 ? " is" : "s are") + " stopped.",
                    "Start a lift in the Resort tab so guests can reach the trails.", 0.85));

            if (sim.Runs.Count == 0)
                found.Add(new MountainBottleneck("No trails",
                    "The mountain has no cut pistes.",
                    "Cut a trail from a lift top in the Build tab.", 0.90));
            else if (sim.SkiableRuns == 0)
                found.Add(new MountainBottleneck("No skiable trail",
                    "No open, lift-served trail has usable snow and surface right now.",
                    "Open a served trail with 24 cm of snow, or move a lift top within 140 m of a trail.", 0.88));

            if (openLifts == 0)
                return;

            List<string> unserved = new List<string>();
            for (int i = 0; i < sim.Runs.Count; i++)
                if (sim.Runs[i].IsOpen && !sim.Runs[i].Served)
                    unserved.Add(sim.Runs[i].Name);
            if (unserved.Count > 0)
                found.Add(new MountainBottleneck("Trails without a lift",
                    unserved.Count + " open trail" + (unserved.Count == 1 ? " has" : "s have") +
                    " no lift top within 140 m: " + JoinNames(unserved) + ".",
                    "Move or add a lift top near the trail summit.",
                    0.40 + 0.06 * Math.Min(4, unserved.Count)));

            List<string> unreached = new List<string>();
            for (int j = 0; j < sim.Lifts.Count; j++)
            {
                Lift lift = sim.Lifts[j];
                if (!lift.IsOpen)
                    continue;
                // Uses the resort spatial hash: only run tops near the lift top are checked.
                if (sim.CountRunTopsNear(lift.TopX, lift.TopZ, 140f, true) == 0)
                    unreached.Add(lift.Name);
            }
            if (unreached.Count > 0)
                found.Add(new MountainBottleneck("Lift reaches no trail",
                    unreached.Count + " running lift" + (unreached.Count == 1 ? " tops out" : "s top out") +
                    " away from every open trail: " + JoinNames(unreached) + ".",
                    "Cut a trail from the top station or move the top terminal.", 0.42));
        }

        private static void AddLiftBottlenecks(ResortSim sim, List<MountainBottleneck> found)
        {
            double capacity = CurrentDailyCapacity(sim);
            double demand = sim.LastDemand;
            if (capacity > 1.0 && demand > 0.0)
            {
                double ratio = demand / capacity;
                if (ratio >= 0.92)
                {
                    Lift busiest = null;
                    for (int i = 0; i < sim.Lifts.Count; i++)
                        if (sim.Lifts[i].IsOpen && (busiest == null || sim.Lifts[i].WaitMinutes > busiest.WaitMinutes))
                            busiest = sim.Lifts[i];
                    string detail = "Forecast " + Math.Round(demand).ToString("N0") + " skiers vs " +
                        Math.Round(capacity).ToString("N0") + " daily seats (" + Math.Round(ratio * 100.0) + "% of capacity).";
                    if (busiest != null && busiest.WaitMinutes > 0.5)
                        detail += " Longest queue: " + busiest.Name + ", " + Math.Round(busiest.WaitMinutes) + " min.";
                    found.Add(new MountainBottleneck("Lift capacity", detail,
                        sim.StaffingRatio < 1.0
                            ? "Hire crew to restore lift speed, then add uphill capacity before more marketing."
                            : "Add uphill capacity or shift demand with pricing before more marketing.",
                        0.58 + (ratio - 0.92) * 1.2));
                }
            }

            List<string> windHeld = new List<string>();
            List<string> serviceDue = new List<string>();
            Lift weakest = null;
            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                if (lift.WindHold)
                    windHeld.Add(lift.Name);
                if (lift.ServiceDue)
                    serviceDue.Add(lift.Name);
                if (weakest == null || lift.MechanicalCondition < weakest.MechanicalCondition)
                    weakest = lift;
            }
            if (windHeld.Count > 0)
                found.Add(new MountainBottleneck("Wind holds",
                    windHeld.Count + " lift" + (windHeld.Count == 1 ? " is" : "s are") + " held by wind: " +
                    JoinNames(windHeld) + ".",
                    "Wait for the wind to ease; sheltered lifts keep running.",
                    0.50 + 0.08 * Math.Min(4, windHeld.Count)));

            int maintenanceCount = serviceDue.Count;
            if (weakest != null && weakest.MechanicalCondition < 0.55 && !weakest.ServiceDue)
                maintenanceCount++;
            if (maintenanceCount > 0)
            {
                string detail = serviceDue.Count > 0
                    ? serviceDue.Count + " lift" + (serviceDue.Count == 1 ? " is" : "s are") + " overdue for service"
                    : "A lift is close to failure";
                if (weakest != null)
                    detail += "; lowest condition " + weakest.Name + " at " +
                        Math.Round(weakest.MechanicalCondition * 100.0) + "%.";
                found.Add(new MountainBottleneck("Lift maintenance", detail,
                    "Book an overhaul before a breakdown stops the line.",
                    0.35 + 0.08 * Math.Min(4, maintenanceCount) +
                    (weakest != null && weakest.MechanicalCondition < 0.40 ? 0.15 : 0.0)));
            }
        }

        private static void AddFlowBottlenecks(ResortSim sim, List<MountainBottleneck> found)
        {
            Run busiest = null;
            double worst = 0.0;
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                if (!run.IsOpen || !run.Served)
                    continue;
                double congestion = RunCongestion(run);
                if (congestion > worst)
                {
                    worst = congestion;
                    busiest = run;
                }
            }
            if (busiest != null && worst >= 0.70)
            {
                found.Add(new MountainBottleneck("Crowded trail",
                    busiest.Name + " carries " + Math.Round(busiest.VisitsYesterday).ToString("N0") +
                    " skier visits (" + Math.Round(RunVisitsPer100m(busiest)).ToString("N0") +
                    " per 100 m of piste): traffic is above a comfortable load.",
                    "Add a parallel trail or more uphill capacity, or move traffic with grooming and snowmaking.",
                    0.46 + (worst - 0.70) * 0.8));
            }

            // A busy trail with only one lift top in reach is one breakdown away from going quiet.
            Lift onlyLift = null;
            Run singleServed = null;
            double singleScore = 0.0;
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                if (!run.IsOpen || !run.Served || run.VisitsYesterday <= 0.0)
                    continue;
                if (sim.CountOpenLiftsNear(run.TopX, run.TopZ, ResortSim.LiftServiceRadiusM) != 1)
                    continue;
                double pressure = RunFlowShare(run, BusiestRunVisits(sim.Runs)) * 0.6 + RunCongestion(run) * 0.4;
                if (pressure > singleScore)
                {
                    singleScore = pressure;
                    singleServed = run;
                    onlyLift = sim.FindOpenLiftTopNear(run.TopX, run.TopZ, ResortSim.LiftServiceRadiusM);
                }
            }
            if (singleServed != null && onlyLift != null && singleScore >= 0.45)
            {
                found.Add(new MountainBottleneck("Single-lift trail",
                    singleServed.Name + " is served only by " + onlyLift.Name + " and carries " +
                    Math.Round(singleServed.VisitsYesterday).ToString("N0") + " visits.",
                    "Add a second lift top within 140 m of " + singleServed.Name + " so one breakdown does not close the trail.",
                    0.42 + singleScore * 0.25));
            }
        }

        /// <summary>Yesterdays skier visits per 100 m of piste.</summary>
        public static double RunVisitsPer100m(Run run)
        {
            if (run == null || run.LengthM <= 0.01)
                return 0.0;
            return run.VisitsYesterday / run.LengthM * 100.0;
        }

        /// <summary>
        /// Traffic density score 0..1 for a trail. Light trails stay low; about 150 visits
        /// per 100 m of piste fills the scale.
        /// </summary>
        public static double RunCongestion(Run run)
        {
            if (run == null || !run.IsOpen || !run.Served)
                return 0.0;
            return MathUtil.Clamp((RunVisitsPer100m(run) - 25.0) / 125.0, 0.0, 1.0);
        }

        /// <summary>
        /// Guest-flow overlay score 0..1: half the share of the busiest trail and half
        /// its traffic density, so a short busy trail reads as hot as a long one.
        /// </summary>
        public static double RunFlowPressure(Run run, double busiestVisits)
        {
            if (run == null || !run.IsOpen)
                return 0.0;
            return MathUtil.Clamp(RunFlowShare(run, busiestVisits) * 0.55 + RunCongestion(run) * 0.45, 0.0, 1.0);
        }

        /// <summary>
        /// Network-level guest-flow hotspots, worst first. Looks beyond single-trail visits:
        /// it pairs queue pressure and traffic with the number of lifts that can reach a trail.
        /// </summary>
        public static List<FlowHotspot> FindFlowHotspots(ResortSim sim, int maxCount = 3)
        {
            List<FlowHotspot> hotspots = new List<FlowHotspot>();
            if (sim == null || maxCount <= 0 || sim.SeasonComplete)
                return hotspots;

            double busiestVisits = BusiestRunVisits(sim.Runs);
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                if (!run.IsOpen || !run.Served)
                    continue;
                double score = RunFlowPressure(run, busiestVisits);
                if (score < 0.35)
                    continue;
                int liftCount = sim.CountOpenLiftsNear(run.TopX, run.TopZ, ResortSim.LiftServiceRadiusM);
                string kind = "trail";
                string detail = Math.Round(run.VisitsYesterday).ToString("N0") + " visits · " +
                    Math.Round(RunVisitsPer100m(run)).ToString("N0") + " per 100 m · " +
                    liftCount + " lift" + (liftCount == 1 ? "" : "s") + " in reach";
                string action = liftCount <= 1
                    ? "Add a second lift top or shift demand to another trail."
                    : "Groom and make snow here first; consider a parallel trail.";
                hotspots.Add(new FlowHotspot(kind, run.Name, detail, action, score));
            }

            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                if (!lift.IsOpen)
                    continue;
                double pressure = LiftQueuePressure(lift);
                double loadShare = sim.Last.Capacity > 1.0 ? MathUtil.Clamp(lift.RidersYesterday / sim.Last.Capacity, 0.0, 1.0) : 0.0;
                double score = MathUtil.Clamp(pressure * 0.7 + loadShare * 0.5, 0.0, 1.0);
                if (score < 0.35)
                    continue;
                int trailCount = sim.CountRunTopsNear(lift.TopX, lift.TopZ, 140f, true);
                string detail = "wait " + Math.Round(lift.WaitMinutes) + " min · queue " +
                    Math.Round(lift.QueueLength).ToString("N0") + " · feeds " + trailCount + " open trail" +
                    (trailCount == 1 ? "" : "s");
                string action = trailCount <= 1
                    ? "Connect more open trails to this lift top or add uphill capacity."
                    : "Add uphill capacity or move demand with pricing.";
                hotspots.Add(new FlowHotspot("lift", lift.Name, detail, action, score));
            }

            hotspots.Sort((a, b) =>
            {
                int byScore = b.Score.CompareTo(a.Score);
                if (byScore != 0) return byScore;
                return string.CompareOrdinal(a.Name, b.Name);
            });
            if (hotspots.Count > maxCount)
                hotspots.RemoveRange(maxCount, hotspots.Count - maxCount);
            return hotspots;
        }

        private static void AddSnowBottlenecks(ResortSim sim, List<MountainBottleneck> found)
        {
            List<string> rough = new List<string>();
            bool thin = false;
            for (int i = 0; i < sim.Runs.Count; i++)
            {
                Run run = sim.Runs[i];
                if (!run.IsOpen || !run.Served)
                    continue;
                if (run.SnowQuality < 58.0 || run.SnowDepthCm < 36.0)
                {
                    rough.Add(run.Name);
                    if (run.SnowDepthCm < 36.0)
                        thin = true;
                }
            }
            if (rough.Count > 0)
                found.Add(new MountainBottleneck("Weak snow surface",
                    rough.Count + " open trail" + (rough.Count == 1 ? " is" : "s are") +
                    " below 58% quality or 36 cm: " + JoinNames(rough) + ".",
                    "Groom them tonight or cover them with snowmaking.",
                    0.36 + 0.10 * Math.Min(4, rough.Count) + (thin ? 0.08 : 0.0)));
        }

        private static void AddStaffBottlenecks(ResortSim sim, List<MountainBottleneck> found)
        {
            if (sim.Staff <= 0)
                found.Add(new MountainBottleneck("No staff",
                    "No crew is on site, so lifts and grooming cannot run.",
                    "Hire staff in the Resort tab.", 0.95));
            else if (sim.StaffingRatio < 1.0)
                found.Add(new MountainBottleneck("Understaffed",
                    "Staff " + sim.Staff + " of " + sim.RequiredStaff + " needed (" +
                    Math.Round(sim.StaffingRatio * 100.0) + "%): lifts run below full speed.",
                    "Hire crew to match the lift and grooming requirement.",
                    0.30 + (1.0 - sim.StaffingRatio) * 0.9));
        }

        /// <summary>Daily seats from the lifts that are running now, including board lift upgrades.</summary>
        public static double CurrentDailyCapacity(ResortSim sim)
        {
            if (sim == null)
                return 0.0;
            double capacity = 0.0;
            for (int i = 0; i < sim.Lifts.Count; i++)
            {
                Lift lift = sim.Lifts[i];
                if (!lift.IsOpen)
                    continue;
                capacity += LiftEngineering.EffectiveHourlyCapacity(lift, sim.StaffingRatio, sim.Tech.LiftThroughputBonus) *
                    sim.OperatingHours * (1.0 + sim.BoardLiftLevel * 0.05);
            }
            return capacity;
        }

        /// <summary>Busiest trail by yesterday's visits; zero when no trail recorded traffic.</summary>
        public static double BusiestRunVisits(IList<Run> runs)
        {
            double busiest = 0.0;
            for (int i = 0; runs != null && i < runs.Count; i++)
                if (runs[i] != null && runs[i].VisitsYesterday > busiest)
                    busiest = runs[i].VisitsYesterday;
            return busiest;
        }

        /// <summary>Share of the busiest trail's traffic, 0..1, for the guest flow overlay.</summary>
        public static double RunFlowShare(Run run, double busiestVisits)
        {
            if (run == null || busiestVisits <= 0.01 || run.VisitsYesterday <= 0.0)
                return 0.0;
            return MathUtil.Clamp(run.VisitsYesterday / busiestVisits, 0.0, 1.0);
        }

        /// <summary>Queue pressure on a lift, 0..1; a 20 minute wait fills the scale.</summary>
        public static double LiftQueuePressure(Lift lift)
        {
            if (lift == null || lift.WaitMinutes <= 0.0)
                return 0.0;
            return MathUtil.Clamp(lift.WaitMinutes / 20.0, 0.0, 1.0);
        }

        /// <summary>Steepest pitch in percent. Older trails without a survey use tan(slope).</summary>
        public static double RunSteepestPitch(Run run)
        {
            if (run == null)
                return 0.0;
            if (run.Steepest30mPitchPercent > 0.0)
                return run.Steepest30mPitchPercent;
            return Math.Tan(MathUtil.Clamp(run.SteepnessDeg, 0.0, 60.0) * Math.PI / 180.0) * 100.0;
        }

        /// <summary>Build risk 0..1: steep pitches, sudden pitch changes and thin cover are harder to keep safe.</summary>
        public static double RunBuildRisk(Run run)
        {
            if (run == null)
                return 0.0;
            double steepest = RunSteepestPitch(run);
            double steep = MathUtil.Clamp((steepest - 15.0) / 40.0, 0.0, 1.0);
            double average = run.AveragePitchPercent > 0.0 ? run.AveragePitchPercent : Math.Min(steepest, 25.0);
            double pitchVolatility = MathUtil.Clamp((steepest - average) / 30.0, 0.0, 1.0);
            double cover = MathUtil.Clamp((40.0 - run.SnowDepthCm) / 40.0, 0.0, 1.0);
            return MathUtil.Clamp(steep * 0.58 + pitchVolatility * 0.18 + cover * 0.24, 0.0, 1.0);
        }

        /// <summary>Lift risk 0..1: wear, overdue service, wind holds and the surveyed corridor risk.</summary>
        public static double LiftRiskScore(Lift lift)
        {
            if (lift == null)
                return 0.0;
            double mechanical = MathUtil.Clamp(lift.BreakdownRisk / 0.5, 0.0, 1.0);
            double corridor = MathUtil.Clamp(lift.CorridorRisk, 0.0, 1.0);
            return MathUtil.Clamp(mechanical * 0.78 + corridor * 0.22, 0.0, 1.0);
        }

        /// <summary>Human-readable breakdown of a lift's build-risk score.</summary>
        public static string LiftRiskBreakdown(Lift lift)
        {
            if (lift == null)
                return "";
            string text = "mechanical " + Math.Round(MathUtil.Clamp(lift.BreakdownRisk / 0.5, 0.0, 1.0) * 100.0) + "%";
            if (lift.CorridorRisk > 0.0)
            {
                text += " · corridor " + Math.Round(lift.CorridorRisk * 100.0) + "%";
                if (lift.CorridorWidthM > 0.0 || lift.CorridorMaxSideSlopeDeg > 0.0)
                {
                    text += " (";
                    if (lift.CorridorWidthM > 0.0)
                        text += Math.Round(lift.CorridorWidthM) + " m swath";
                    if (lift.CorridorMaxSideSlopeDeg > 0.0)
                        text += (lift.CorridorWidthM > 0.0 ? ", " : "") + Math.Round(lift.CorridorMaxSideSlopeDeg) + "° side slope";
                    text += ")";
                }
            }
            return text;
        }

        private static string JoinNames(List<string> names)
        {
            if (names == null || names.Count == 0)
                return "";
            if (names.Count == 1)
                return names[0];
            if (names.Count == 2)
                return names[0] + " and " + names[1];
            return names[0] + ", " + names[1] + " +" + (names.Count - 2) + " more";
        }
    }
}
