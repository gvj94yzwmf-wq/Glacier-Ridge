using System.Collections.Generic;
using NUnit.Framework;
using AlpineResort.Sim;

namespace AlpineResort.Tests
{
    public sealed class CorridorAndFlowTests
    {
        private static List<double[]> Rows(params double[][] rows)
        {
            return new List<double[]>(rows);
        }

        [Test]
        public void FlatCorridorScoresLowAndHasNoWarning()
        {
            List<double[]> flat = Rows(
                new double[] { 10, 10, 10, 10, 10 },
                new double[] { 12, 12, 12, 12, 12 },
                new double[] { 14, 14, 14, 14, 14 });
            LiftCorridorReport report = LiftCorridorModel.Analyze(flat, 9.0, 18.0);

            Assert.That(report.Risk, Is.EqualTo(0.0).Within(0.0001));
            Assert.That(report.MaxSideSlopeDeg, Is.EqualTo(0.0).Within(0.0001));
            Assert.That(report.HazardStations, Is.EqualTo(0));
            Assert.That(report.RiskLabel, Is.EqualTo("LOW"));
            Assert.That(report.Warning, Is.Empty);
            Assert.That(report.WidthM, Is.EqualTo(36.0).Within(0.001));
            Assert.That(report.Summary, Does.Contain("LOW"));
            Assert.That(report.Summary, Does.Contain("36 m"));
        }

        [Test]
        public void SteepCorridorRaisesRiskAndPropagatesToNeighbours()
        {
            double[] steep = { 0, 9, 18, 27, 36 };
            double[] flat = { 20, 20, 20, 20, 20 };
            LiftCorridorReport single = LiftCorridorModel.Analyze(Rows(steep), 9.0);
            LiftCorridorReport spread = LiftCorridorModel.Analyze(Rows(flat, steep, flat, flat, flat), 9.0);

            Assert.That(single.Risk, Is.GreaterThan(0.68));
            Assert.That(single.MaxSideSlopeDeg, Is.EqualTo(45.0).Within(0.2));
            Assert.That(single.HazardStations, Is.EqualTo(1));
            Assert.That(single.RiskLabel, Is.EqualTo("HIGH"));
            Assert.That(single.Warning, Does.Contain("corridor"));
            Assert.That(spread.HazardStations, Is.EqualTo(3));
            Assert.That(spread.Risk, Is.GreaterThan(0.68));
            Assert.That(spread.Risk, Is.LessThanOrEqualTo(1.0));
            Assert.That(spread.Summary, Does.Contain("hazard stations"));
            Assert.That(spread.StationCount, Is.EqualTo(5));
        }

        [Test]
        public void CorridorHandlesMissingOrShortData()
        {
            LiftCorridorReport empty = LiftCorridorModel.Analyze(null, 9.0);
            Assert.That(empty.Risk, Is.EqualTo(0.0));
            Assert.That(empty.Summary, Is.EqualTo("corridor not surveyed"));

            List<double[]> shortRows = Rows(new double[] { 1, 2 }, new double[] { 1, 2 }, new double[] { 1, 2 });
            LiftCorridorReport report = LiftCorridorModel.Analyze(shortRows, 9.0);
            Assert.That(report.Risk, Is.EqualTo(0.0));
            Assert.That(report.StationCount, Is.EqualTo(3));
        }

        [Test]
        public void LiftRiskBlendsMechanicalAndCorridorRisk()
        {
            Lift lift = new Lift();
            Assert.That(ResortAnalysis.LiftRiskScore(lift), Is.EqualTo(0.0).Within(0.0001));
            lift.CorridorRisk = 1.0;
            lift.CorridorMaxSideSlopeDeg = 36.0;
            Assert.That(ResortAnalysis.LiftRiskScore(lift), Is.EqualTo(0.22).Within(0.0001));
            Assert.That(ResortAnalysis.LiftRiskBreakdown(lift), Does.Contain("corridor"));

            lift.DriveCondition = 0.0;
            lift.GripCondition = 0.0;
            lift.CableCondition = 0.0;
            lift.BrakeCondition = 0.0;
            lift.Condition = 0.0;
            lift.ServiceIntervalDays = 10;
            lift.DaysSinceService = 100;
            Assert.That(lift.BreakdownRisk, Is.GreaterThan(0.5));
            Assert.That(ResortAnalysis.LiftRiskScore(lift), Is.EqualTo(1.0).Within(0.0001));
            lift.CorridorRisk = 0.0;
            Assert.That(ResortAnalysis.LiftRiskScore(lift), Is.EqualTo(0.78).Within(0.0001));

            Lift upkeep = new Lift { Kind = LiftKind.Chair4, LengthM = 800.0 };
            double baseUpkeep = LiftSpec.Get(LiftKind.Chair4).Upkeep(800.0);
            Assert.That(upkeep.DailyUpkeep, Is.EqualTo(baseUpkeep).Within(0.01));
            upkeep.CorridorRisk = 1.0;
            upkeep.CorridorWidthM = 36.0;
            upkeep.CorridorMaxSideSlopeDeg = 36.0;
            Assert.That(upkeep.DailyUpkeep, Is.EqualTo(baseUpkeep * 1.25).Within(0.01));
            Assert.That(ResortAnalysis.LiftRiskBreakdown(upkeep), Does.Contain("36 m swath"));
        }

        [Test]
        public void RunBuildRiskRisesWithPitchVolatility()
        {
            Run smooth = new Run
            {
                IsOpen = true,
                SnowDepthCm = 20.0,
                Steepest30mPitchPercent = 55.0,
                AveragePitchPercent = 50.0
            };
            Run cliffy = new Run
            {
                IsOpen = true,
                SnowDepthCm = 20.0,
                Steepest30mPitchPercent = 55.0,
                AveragePitchPercent = 10.0
            };
            Assert.That(ResortAnalysis.RunBuildRisk(smooth), Is.GreaterThan(0.7));
            Assert.That(ResortAnalysis.RunBuildRisk(cliffy), Is.GreaterThan(ResortAnalysis.RunBuildRisk(smooth)));
            Assert.That(ResortAnalysis.RunBuildRisk(cliffy), Is.LessThanOrEqualTo(1.0));
        }

        [Test]
        public void GuestFlowTrailWeightsFavorBetterSnowAndAppeal()
        {
            Run best = new Run
            {
                IsOpen = true, Served = true, SnowDepthCm = 80.0, SnowQuality = 88.0,
                VerticalM = 400.0, Surface = SnowSurface.Groomed, SteepnessDeg = 20.0,
                Steepest30mPitchPercent = 24.0
            };
            Run poor = new Run
            {
                IsOpen = true, Served = true, SnowDepthCm = 80.0, SnowQuality = 40.0,
                VerticalM = 400.0, Surface = SnowSurface.Ice, SteepnessDeg = 28.0,
                Steepest30mPitchPercent = 48.0
            };
            Assert.That(best.Appeal, Is.GreaterThan(0.0));
            Assert.That(poor.Appeal, Is.GreaterThan(0.0));
            Assert.That(GuestFlowModel.TrailWeight(best), Is.GreaterThan(GuestFlowModel.TrailWeight(poor)));

            var runs = new List<Run> { best, poor };
            double totalWeight = GuestFlowModel.TotalWeight(runs);
            Assert.That(totalWeight, Is.GreaterThan(GuestFlowModel.TrailWeight(best)));
            Assert.That(GuestFlowModel.AllocateVisits(best, 1000.0, totalWeight),
                Is.EqualTo(GuestFlowModel.AllocateVisits(best, runs, 1000.0)).Within(0.0001));
            double bestShare = GuestFlowModel.AllocateVisits(best, runs, 1000.0);
            double poorShare = GuestFlowModel.AllocateVisits(poor, runs, 1000.0);
            Assert.That(bestShare + poorShare, Is.EqualTo(1000.0).Within(0.01));
            Assert.That(bestShare, Is.GreaterThan(poorShare));

            best.IsOpen = false;
            Assert.That(GuestFlowModel.AllocateVisits(best, runs, 1000.0), Is.EqualTo(0.0));
            Assert.That(GuestFlowModel.AllocateVisits(poor, runs, 1000.0), Is.EqualTo(1000.0).Within(0.01));

            poor.SnowDepthCm = 10.0;
            Assert.That(GuestFlowModel.IsRideable(poor, out double weight), Is.False);
            Assert.That(weight, Is.EqualTo(0.0));
        }

        [Test]
        public void DailyTickRoutesVisitsThroughTheFlowModel()
        {
            var sim = new ResortSim(20261201);
            Assert.That(sim.TryBuildLift(LiftKind.Chair4, 10f, 180f, -318f, -347f,
                1100, 152, true, out _, out string error), Is.True, error);
            Assert.That(sim.TryBuildRun(-318f, -347f, 10f, 180f, 1120, 152, 22,
                true, out Run run, out error), Is.True, error);
            sim.RefreshServedRuns();
            run.SnowDepthCm = 80.0;
            run.SnowQuality = 80.0;
            run.IsOpen = true;
            sim.Tick();

            Assert.That(sim.Last.FacilityRevenue, Is.EqualTo(0.0));
            Assert.That(sim.Last.FacilityCost, Is.EqualTo(0.0));
            Assert.That(run.VisitsYesterday, Is.GreaterThan(0.0));
        }

        [Test]
        public void FlowHotspotsHighlightBusyTrailAndSingleLiftReliance()
        {
            var sim = new ResortSim(20261201);
            Assert.That(sim.TryBuildLift(LiftKind.Chair4, 10f, 180f, -318f, -347f,
                1100, 152, true, out _, out string error), Is.True, error);
            Assert.That(sim.TryBuildRun(-318f, -347f, 10f, 180f, 1120, 152, 22,
                true, out Run busy, out error), Is.True, error);
            sim.RefreshServedRuns();
            busy.SnowDepthCm = 80.0;
            busy.SnowQuality = 90.0;
            busy.IsOpen = true;
            busy.VisitsYesterday = 2500.0;
            sim.Lifts[0].WaitMinutes = 15.0;
            sim.Lifts[0].QueueLength = 300.0;

            Assert.That(ResortAnalysis.RunVisitsPer100m(busy), Is.GreaterThan(150.0));
            Assert.That(ResortAnalysis.RunCongestion(busy), Is.EqualTo(1.0));
            Assert.That(ResortAnalysis.RunFlowPressure(busy, 2500.0), Is.EqualTo(1.0));

            List<FlowHotspot> hotspots = ResortAnalysis.FindFlowHotspots(sim, 3);
            Assert.That(hotspots.Count, Is.GreaterThan(0));
            Assert.That(hotspots[0].Score, Is.GreaterThanOrEqualTo(0.35));
            for (int i = 1; i < hotspots.Count; i++)
                Assert.That(hotspots[i - 1].Score, Is.GreaterThanOrEqualTo(hotspots[i].Score));
            bool hasTrail = false;
            for (int i = 0; i < hotspots.Count; i++)
                if (hotspots[i].Kind == "trail" && hotspots[i].Name == busy.Name) hasTrail = true;
            Assert.That(hasTrail, Is.True);

            List<MountainBottleneck> bottlenecks = ResortAnalysis.FindBottlenecks(sim, 6);
            bool crowded = false;
            bool singleLift = false;
            for (int i = 0; i < bottlenecks.Count; i++)
            {
                if (bottlenecks[i].Title == "Crowded trail") crowded = true;
                if (bottlenecks[i].Title == "Single-lift trail") singleLift = true;
            }
            Assert.That(crowded, Is.True);
            Assert.That(singleLift, Is.True);
            Assert.That(ResortAnalysis.FindFlowHotspots(null, 3), Is.Empty);
            Assert.That(ResortAnalysis.FindFlowHotspots(sim, 0), Is.Empty);
        }
    }
}
