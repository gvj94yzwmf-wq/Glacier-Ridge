using System.Collections.Generic;
using NUnit.Framework;
using AlpineResort.Sim;

namespace AlpineResort.Tests
{
    public sealed class ResortAnalysisTests
    {
        private static ResortSim NewResort()
        {
            var sim = new ResortSim(20261201);
            Assert.That(sim.TryBuildLift(LiftKind.Chair4, 10f, 180f, -318f, -347f,
                1100, 152, true, out _, out string error), Is.True, error);
            Assert.That(sim.TryBuildRun(-318f, -347f, 10f, 180f, 1120, 152, 22,
                true, out _, out error), Is.True, error);
            Assert.That(sim.TryBuildRun(-318f, -347f, -65f, 175f, 1050, 152, 20,
                true, out _, out error), Is.True, error);
            sim.RefreshServedRuns();
            return sim;
        }

        private static bool Has(List<MountainBottleneck> list, string title)
        {
            return IndexOf(list, title) >= 0;
        }

        private static int IndexOf(List<MountainBottleneck> list, string title)
        {
            for (int i = 0; i < list.Count; i++)
                if (list[i].Title == title)
                    return i;
            return -1;
        }

        [Test]
        public void HealthyResortReportsNoBottlenecks()
        {
            var sim = NewResort();
            Assert.That(ResortAnalysis.FindBottlenecks(sim), Is.Empty);
        }

        [Test]
        public void EmptyMountainReportsMissingLiftsAndTrailsMostUrgentFirst()
        {
            var sim = new ResortSim(20261201);
            List<MountainBottleneck> list = ResortAnalysis.FindBottlenecks(sim);

            Assert.That(Has(list, "No lifts"), Is.True);
            Assert.That(Has(list, "No trails"), Is.True);
            Assert.That(list[0].Title, Is.EqualTo("No lifts"));
            for (int i = 1; i < list.Count; i++)
                Assert.That(list[i - 1].Severity, Is.GreaterThanOrEqualTo(list[i].Severity));
            Assert.That(list[0].Detail, Is.Not.Empty);
            Assert.That(list[0].Action, Is.Not.Empty);
            Assert.That(ResortAnalysis.FindBottlenecks(sim, 1).Count, Is.EqualTo(1));
        }

        [Test]
        public void CapacityBottleneckOutranksCrewAndNamesTheBusiestLift()
        {
            var sim = NewResort();
            Lift lift = sim.Lifts[0];
            lift.WaitMinutes = 14.0;
            lift.QueueLength = 320.0;
            sim.LastDemand = ResortAnalysis.CurrentDailyCapacity(sim) * 1.6;
            sim.Staff = 5;

            List<MountainBottleneck> list = ResortAnalysis.FindBottlenecks(sim);

            Assert.That(list[0].Title, Is.EqualTo("Lift capacity"));
            Assert.That(list[0].Detail, Does.Contain(lift.Name));
            Assert.That(list[0].Detail, Does.Contain("14 min"));
            Assert.That(list[0].Action, Is.Not.Empty);
            Assert.That(Has(list, "Understaffed"), Is.True);
            Assert.That(IndexOf(list, "Lift capacity"), Is.LessThan(IndexOf(list, "Understaffed")));
        }

        [Test]
        public void OverloadedCapacityClampsToCritical()
        {
            var sim = NewResort();
            sim.LastDemand = ResortAnalysis.CurrentDailyCapacity(sim) * 3.0;

            List<MountainBottleneck> list = ResortAnalysis.FindBottlenecks(sim);

            Assert.That(list[0].Title, Is.EqualTo("Lift capacity"));
            Assert.That(list[0].Severity, Is.EqualTo(1.0));
        }

        [Test]
        public void CrewWindHoldAndMaintenanceAreReported()
        {
            var sim = NewResort();
            sim.Staff = 0;
            Assert.That(Has(ResortAnalysis.FindBottlenecks(sim), "No staff"), Is.True);

            sim.Staff = 5;
            Assert.That(Has(ResortAnalysis.FindBottlenecks(sim), "Understaffed"), Is.True);

            Lift lift = sim.Lifts[0];
            lift.WindHold = true;
            lift.DaysSinceService = lift.ServiceIntervalDays + 2;
            List<MountainBottleneck> list = ResortAnalysis.FindBottlenecks(sim);

            Assert.That(Has(list, "Wind holds"), Is.True);
            Assert.That(list[IndexOf(list, "Wind holds")].Detail, Does.Contain(lift.Name));
            Assert.That(Has(list, "Lift maintenance"), Is.True);
            Assert.That(IndexOf(list, "Wind holds"), Is.LessThan(IndexOf(list, "Lift maintenance")));
        }

        [Test]
        public void UnservedTrailAndIsolatedLiftAreReported()
        {
            var sim = NewResort();
            Assert.That(sim.TryBuildRun(300f, 300f, 320f, 420f, 520, 120, 18,
                true, out Run stray, out string error), Is.True, error);
            sim.RefreshServedRuns();
            List<MountainBottleneck> list = ResortAnalysis.FindBottlenecks(sim);
            Assert.That(Has(list, "Trails without a lift"), Is.True);
            Assert.That(list[IndexOf(list, "Trails without a lift")].Detail, Does.Contain(stray.Name));

            var lonely = new ResortSim(20261201);
            Assert.That(lonely.TryBuildRun(-318f, -347f, 10f, 180f, 1120, 152, 22,
                true, out _, out error), Is.True, error);
            Assert.That(lonely.TryBuildLift(LiftKind.Chair4, 500f, 500f, 600f, 620f, 1100, 152,
                true, out _, out error), Is.True, error);
            lonely.RefreshServedRuns();
            Assert.That(Has(ResortAnalysis.FindBottlenecks(lonely), "Lift reaches no trail"), Is.True);
        }

        [Test]
        public void WeakSnowRanksAboveMaintenance()
        {
            var sim = NewResort();
            Run run = sim.Runs[0];
            run.SnowDepthCm = 30.0;
            run.SnowQuality = 40.0;
            Lift lift = sim.Lifts[0];
            lift.DaysSinceService = lift.ServiceIntervalDays + 1;

            List<MountainBottleneck> list = ResortAnalysis.FindBottlenecks(sim);

            Assert.That(Has(list, "Weak snow surface"), Is.True);
            Assert.That(list[IndexOf(list, "Weak snow surface")].Detail, Does.Contain(run.Name));
            Assert.That(Has(list, "Lift maintenance"), Is.True);
            Assert.That(IndexOf(list, "Weak snow surface"), Is.LessThan(IndexOf(list, "Lift maintenance")));
        }

        [Test]
        public void ClosedOrBankruptResortHasNoActionableBottlenecks()
        {
            var sim = NewResort();
            sim.SeasonComplete = true;
            Assert.That(ResortAnalysis.FindBottlenecks(sim), Is.Empty);
            sim.SeasonComplete = false;
            sim.Bankruptcy = true;
            Assert.That(ResortAnalysis.FindBottlenecks(sim), Is.Empty);
        }

        [Test]
        public void OverlayScoresStayWithinUnitRange()
        {
            var sim = NewResort();
            Run busy = sim.Runs[0];
            Run quiet = sim.Runs[1];
            busy.VisitsYesterday = 400.0;
            quiet.VisitsYesterday = 100.0;
            double busiest = ResortAnalysis.BusiestRunVisits(sim.Runs);
            Assert.That(busiest, Is.EqualTo(400.0));
            Assert.That(ResortAnalysis.RunFlowShare(busy, busiest), Is.EqualTo(1.0));
            Assert.That(ResortAnalysis.RunFlowShare(quiet, busiest), Is.EqualTo(0.25).Within(0.0001));
            Assert.That(ResortAnalysis.RunFlowShare(quiet, 0.0), Is.EqualTo(0.0));

            Lift lift = sim.Lifts[0];
            lift.WaitMinutes = 10.0;
            Assert.That(ResortAnalysis.LiftQueuePressure(lift), Is.EqualTo(0.5).Within(0.0001));
            lift.WaitMinutes = 90.0;
            Assert.That(ResortAnalysis.LiftQueuePressure(lift), Is.EqualTo(1.0));

            Run gentle = sim.Runs[0];
            gentle.Steepest30mPitchPercent = 10.0;
            gentle.SnowDepthCm = 90.0;
            Run steep = sim.Runs[1];
            steep.Steepest30mPitchPercent = 55.0;
            steep.SnowDepthCm = 20.0;
            Assert.That(ResortAnalysis.RunBuildRisk(gentle), Is.LessThan(0.2));
            Assert.That(ResortAnalysis.RunBuildRisk(steep), Is.GreaterThan(0.7));
            Assert.That(ResortAnalysis.RunBuildRisk(steep), Is.LessThanOrEqualTo(1.0));
            Assert.That(ResortAnalysis.RunSteepestPitch(steep), Is.EqualTo(55.0));
            Assert.That(ResortAnalysis.RunSteepestPitch(gentle), Is.EqualTo(10.0));

            Run surveyless = new Run { SteepnessDeg = 20.0 };
            Assert.That(ResortAnalysis.RunSteepestPitch(surveyless), Is.EqualTo(36.4).Within(0.05));
        }

        [Test]
        public void CurrentCapacityFollowsOpenLifts()
        {
            var sim = NewResort();
            double withLift = ResortAnalysis.CurrentDailyCapacity(sim);
            Assert.That(withLift, Is.GreaterThan(0.0));

            sim.Lifts[0].IsOpen = false;
            Assert.That(ResortAnalysis.CurrentDailyCapacity(sim), Is.EqualTo(0.0));

            var empty = new ResortSim(20261201);
            Assert.That(ResortAnalysis.CurrentDailyCapacity(empty), Is.EqualTo(0.0));
        }

        [Test]
        public void LiftRiskScoreRisesWithWearAndOverdueService()
        {
            var sim = NewResort();
            Lift lift = sim.Lifts[0];
            double healthy = ResortAnalysis.LiftRiskScore(lift);
            lift.DriveCondition = 0.55;
            lift.GripCondition = 0.55;
            lift.CableCondition = 0.55;
            lift.BrakeCondition = 0.55;
            lift.DaysSinceService = lift.ServiceIntervalDays + 10;
            double worn = ResortAnalysis.LiftRiskScore(lift);

            Assert.That(healthy, Is.EqualTo(0.0));
            Assert.That(worn, Is.GreaterThan(healthy));
            Assert.That(worn, Is.LessThanOrEqualTo(1.0));
        }
    }
}
