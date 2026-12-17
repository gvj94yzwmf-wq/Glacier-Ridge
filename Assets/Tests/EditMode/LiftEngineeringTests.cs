using System;
using NUnit.Framework;
using AlpineResort.Sim;

namespace AlpineResort.Tests
{
    /// <summary>
    /// Headless coverage for the lift engineering model. These tests deliberately pass a
    /// null RNG to PrepareDay so breakdown rolls cannot make wear or wind assertions flaky.
    /// </summary>
    public sealed class LiftEngineeringTests
    {
        private static readonly LiftComponent[] AllComponents =
        {
            LiftComponent.Drive,
            LiftComponent.Grips,
            LiftComponent.Cable,
            LiftComponent.Brakes,
            LiftComponent.Towers
        };

        private static Lift NewLift(LiftKind kind = LiftKind.Chair4, double lengthM = 1100.0,
            double verticalM = 152.0, int day = 1)
        {
            var lift = new Lift
            {
                Id = 1,
                Name = "Test Lift",
                Kind = kind,
                BaseX = 0f,
                BaseZ = 0f,
                TopX = 0f,
                TopZ = (float)-lengthM,
                LengthM = lengthM,
                VerticalM = verticalM,
                IsOpen = true
            };
            LiftEngineering.Initialize(lift, day);
            return lift;
        }

        private static void Operate(Lift lift, int days, double windKph = 5.0, double openHours = 8.0)
        {
            for (int i = 0; i < days; i++)
                LiftEngineering.PrepareDay(lift, i + 1, windKph, 1.0, 0.0, openHours, true, null);
        }

        private static ResortSim NewSimWithLift(out Lift lift)
        {
            var sim = new ResortSim(20261201);
            Assert.That(sim.TryBuildLift(LiftKind.Chair4, 10f, 180f, -318f, -347f,
                1100, 152, true, out lift, out string error), Is.True, error);
            return sim;
        }

        [Test]
        public void OperatingDaysWearEveryAssemblyAndConsumeTheServiceClock()
        {
            Lift lift = NewLift(LiftKind.Chair4);
            int interval = lift.ServiceIntervalDays;
            Assert.That(interval, Is.GreaterThan(0));

            Operate(lift, interval + 3);

            Assert.That(lift.DriveCondition, Is.LessThan(1.0));
            Assert.That(lift.GripCondition, Is.LessThan(1.0));
            Assert.That(lift.CableCondition, Is.LessThan(1.0));
            Assert.That(lift.BrakeCondition, Is.LessThan(1.0));
            Assert.That(lift.TowerCondition, Is.LessThan(1.0));
            Assert.That(lift.MechanicalCondition, Is.LessThan(1.0));
            Assert.That(lift.DriveCondition, Is.GreaterThanOrEqualTo(0.04));
            Assert.That(lift.GripCondition, Is.GreaterThanOrEqualTo(0.04));
            Assert.That(lift.CableCondition, Is.GreaterThanOrEqualTo(0.04));
            Assert.That(lift.BrakeCondition, Is.GreaterThanOrEqualTo(0.04));
            Assert.That(lift.TowerCondition, Is.GreaterThanOrEqualTo(0.04));

            Assert.That(lift.DaysSinceService, Is.EqualTo(interval + 3));
            Assert.That(lift.ServiceDue, Is.True);
            Assert.That(lift.DaysUntilService, Is.EqualTo(0));
            Assert.That(lift.StatusNote, Does.Contain("service overdue"));
            Assert.That(lift.MaintenanceLog, Does.Contain("Service interval exceeded"));
            Assert.That(lift.MotorLoadPercent, Is.GreaterThan(0.0));
            Assert.That(lift.EnergyKwhYesterday, Is.GreaterThan(0.0));
        }

        [Test]
        public void OverdueServiceRaisesRiskAndInspectionWarns()
        {
            Lift current = NewLift();
            Lift overdue = NewLift();
            for (int i = 0; i < AllComponents.Length; i++)
            {
                LiftEngineering.SetComponentCondition(current, AllComponents[i], 0.80);
                LiftEngineering.SetComponentCondition(overdue, AllComponents[i], 0.80);
            }
            overdue.DaysSinceService = overdue.ServiceIntervalDays + 6;

            Assert.That(current.ServiceDue, Is.False);
            Assert.That(overdue.ServiceDue, Is.True);
            Assert.That(overdue.DaysUntilService, Is.EqualTo(0));
            Assert.That(overdue.BreakdownRisk, Is.GreaterThan(current.BreakdownRisk));

            LiftInspectionReport report = LiftEngineering.Inspect(overdue, null, 1.0, 0.0, 8.0, 5.0);
            Assert.That(report.ServiceDue, Is.True);
            Assert.That(report.DaysUntilService, Is.EqualTo(0));
            Assert.That(report.Status, Does.Contain("service overdue"));
            Assert.That(string.Join(" ", report.Warnings), Does.Contain("Service overdue"));
            Assert.That(report.Recommendation, Does.Contain("overhaul"));
        }

        [Test]
        public void WindAboveTheLimitHoldsTheLiftForTheWholeDay()
        {
            Lift lift = NewLift(LiftKind.Gondola);
            double limit = lift.Spec.WindLimitKph;
            const double openHours = 8.0;

            LiftOperationsResult result = LiftEngineering.PrepareDay(lift, 3, limit + 12.0,
                1.0, 0.0, openHours, true, null);

            Assert.That(result.WindHeld, Is.True);
            Assert.That(lift.WindHold, Is.True);
            Assert.That(lift.DowntimeMinutes, Is.EqualTo(openHours * 60.0).Within(0.01));
            Assert.That(lift.UptimeMinutes, Is.EqualTo(0.0).Within(0.01));
            Assert.That(lift.EnergyKwhYesterday, Is.EqualTo(0.0).Within(0.01));
            Assert.That(lift.EnergyCostYesterday, Is.EqualTo(0.0).Within(0.01));
            Assert.That(result.HourlyCapacity, Is.EqualTo(0.0).Within(0.01));
            Assert.That(LiftEngineering.EffectiveHourlyCapacity(lift, 1.0, 0.0), Is.EqualTo(0.0).Within(0.01));
            Assert.That(lift.StatusNote, Does.Contain("Wind hold"));
            Assert.That(lift.DaysSinceService, Is.EqualTo(0));

            LiftInspectionReport report = LiftEngineering.Inspect(lift, null, 1.0, 0.0, openHours, limit + 12.0);
            Assert.That(report.Status, Is.EqualTo("Wind hold"));
            Assert.That(report.EffectiveCapacity, Is.EqualTo(0.0).Within(0.01));
            Assert.That(string.Join(" ", report.Warnings), Does.Contain("Wind hold"));
            Assert.That(report.Recommendation, Does.Contain("wind"));
        }

        [Test]
        public void WornTowersLowerTheEffectiveWindLimit()
        {
            Lift sound = NewLift(LiftKind.Chair4);
            Lift worn = NewLift(LiftKind.Chair4);
            worn.TowerCondition = 0.04;
            worn.Condition = worn.MechanicalCondition;

            double wind = sound.Spec.WindLimitKph * 0.90;
            LiftOperationsResult soundResult = LiftEngineering.PrepareDay(sound, 2, wind,
                1.0, 0.0, 8.0, true, null);
            LiftOperationsResult wornResult = LiftEngineering.PrepareDay(worn, 2, wind,
                1.0, 0.0, 8.0, true, null);

            Assert.That(soundResult.WindHeld, Is.False);
            Assert.That(soundResult.WindDerated, Is.True);
            Assert.That(soundResult.CapacityFactor, Is.LessThan(1.0));
            Assert.That(soundResult.CapacityFactor, Is.GreaterThan(0.0));
            Assert.That(wornResult.WindHeld, Is.True);
            Assert.That(worn.WindHold, Is.True);
        }

        [Test]
        public void TechLiftUpgradesScaleDailyEnergyCost()
        {
            Lift normal = NewLift();
            Lift efficient = NewLift();
            LiftOperationsResult normalResult = LiftEngineering.PrepareDay(normal, 2, 5.0,
                1.0, 0.0, 8.0, true, null);
            LiftOperationsResult efficientResult = LiftEngineering.PrepareDay(efficient, 2, 5.0,
                1.0, 0.0, 8.0, true, null, 1.0, 0.75, 0.88);

            Assert.That(efficientResult.EnergyCost, Is.EqualTo(normalResult.EnergyCost * 0.88).Within(0.01));
            Assert.That(efficient.EnergyCostYesterday, Is.EqualTo(normal.EnergyCostYesterday * 0.88).Within(0.01));
            Assert.That(efficient.EnergyKwhYesterday, Is.EqualTo(normal.EnergyKwhYesterday).Within(0.01));
        }

        [Test]
        public void RecordTrafficCalculatesQueueAndWaitFromRemainingCapacity()
        {
            Lift lift = NewLift();
            LiftEngineering.RecordTraffic(lift, 600, 1000, 1200, 8);

            Assert.That(lift.RidersYesterday, Is.EqualTo(600).Within(0.01));
            Assert.That(lift.RidersLifetime, Is.EqualTo(600).Within(0.01));
            Assert.That(lift.QueueLength, Is.EqualTo(400).Within(0.01));
            Assert.That(lift.PeakQueue, Is.EqualTo(400).Within(0.01));
            Assert.That(lift.WaitMinutes, Is.EqualTo(20.0).Within(0.01));

            Lift noQueue = NewLift();
            LiftEngineering.RecordTraffic(noQueue, 1200, 1000, 1200, 8);
            Assert.That(noQueue.QueueLength, Is.EqualTo(0.0).Within(0.01));
            Assert.That(noQueue.WaitMinutes, Is.EqualTo(0.0).Within(0.01));

            Lift closed = NewLift();
            LiftEngineering.RecordTraffic(closed, 600, 1000, 1200, 0);
            Assert.That(closed.QueueLength, Is.EqualTo(400).Within(0.01));
            Assert.That(closed.WaitMinutes, Is.EqualTo(0.0).Within(0.01));
        }

        [Test]
        public void ReplacingEachComponentChargesItsCostAndRestoresIt()
        {
            var sim = NewSimWithLift(out Lift lift);

            for (int i = 0; i < AllComponents.Length; i++)
            {
                LiftComponent component = AllComponents[i];
                LiftEngineering.SetComponentCondition(lift, component, 0.30);
                double cost = LiftEngineering.ComponentReplacementCost(lift, component);
                double cashBefore = sim.Cash;

                Assert.That(sim.TryReplaceLiftComponent(lift.Id, component, out string error), Is.True, error);
                Assert.That(sim.Cash, Is.EqualTo(cashBefore - cost).Within(0.01));
                Assert.That(LiftEngineering.GetComponentCondition(lift, component), Is.EqualTo(1.0).Within(0.0001));
                Assert.That(lift.MaintenanceLog, Does.Contain(LiftEngineering.ComponentName(component) + " replaced"));
            }

            Assert.That(sim.TryReplaceLiftComponent(lift.Id, LiftComponent.Drive, out string goodShape), Is.False);
            Assert.That(goodShape, Does.Contain("good shape"));
            Assert.That(sim.TryReplaceLiftComponent(9999, LiftComponent.Drive, out string missing), Is.False);
            Assert.That(missing, Does.Contain("not found"));
        }

        [Test]
        public void LegacyLiftSaveMigratesComponentsTowersAndServiceInterval()
        {
            var legacy = new Lift
            {
                Id = 42,
                Name = null,
                Kind = LiftKind.Chair4,
                LengthM = 1000.0,
                VerticalM = 140.0,
                Condition = 0.55,
                IsOpen = true,
                // Older saves did not serialize these fields at all.
                DriveCondition = 0.0,
                GripCondition = 0.0,
                CableCondition = 0.0,
                BrakeCondition = 0.0,
                TowerCondition = 0.0,
                ServiceIntervalDays = 0,
                MotorLoadPercent = 0.0,
                Towers = null,
                StatusNote = null,
                MaintenanceLog = null
            };

            var sim = new ResortSim(7);
            sim.RestoreState(new ResortSimState
            {
                Day = 12,
                Cash = 250000,
                Lifts = new[] { legacy },
                Runs = new Run[0]
            });

            Lift restored = sim.FindLift(42);
            Assert.That(restored, Is.Not.Null);
            Assert.That(restored.Name, Is.Not.Null.And.Not.Empty);
            Assert.That(restored.Condition, Is.EqualTo(0.55).Within(0.0001));
            Assert.That(restored.MechanicalCondition, Is.EqualTo(0.55).Within(0.0001));
            for (int i = 0; i < AllComponents.Length; i++)
                Assert.That(LiftEngineering.GetComponentCondition(restored, AllComponents[i]),
                    Is.EqualTo(0.55).Within(0.0001));

            Assert.That(restored.ServiceIntervalDays,
                Is.EqualTo((int)Math.Round(restored.Spec.ServiceIntervalDays)));
            Assert.That(restored.Towers, Is.Not.Null.And.Not.Empty);
            Assert.That(restored.TowerCount, Is.GreaterThan(0));
            Assert.That(restored.MaxSpanM, Is.LessThanOrEqualTo(restored.Spec.MaxSpanM + 0.5));
            Assert.That(restored.StatusNote, Is.Not.Null.And.Not.Empty);
            Assert.That(restored.MaintenanceLog, Is.Not.Null.And.Not.Empty);
            Assert.That(restored.MotorLoadPercent, Is.EqualTo(58.0).Within(0.01));

            LiftInspectionReport report = sim.InspectLift(42);
            Assert.That(report.Components.Count, Is.EqualTo(AllComponents.Length));
            Assert.That(report.Condition, Is.EqualTo(0.55).Within(0.0001));
            Assert.DoesNotThrow(() => sim.Tick());
        }

        [Test]
        public void DetailedLiftStateSurvivesSaveRestore()
        {
            var sim = NewSimWithLift(out Lift lift);
            Operate(lift, 9);
            LiftEngineering.RecordTraffic(lift, 500, 800, 1000, 8);

            var restored = new ResortSim(9);
            restored.RestoreState(sim.CaptureState());
            Lift copy = restored.FindLift(lift.Id);

            Assert.That(copy, Is.Not.Null);
            Assert.That(copy.DriveCondition, Is.EqualTo(lift.DriveCondition).Within(0.0001));
            Assert.That(copy.GripCondition, Is.EqualTo(lift.GripCondition).Within(0.0001));
            Assert.That(copy.CableCondition, Is.EqualTo(lift.CableCondition).Within(0.0001));
            Assert.That(copy.BrakeCondition, Is.EqualTo(lift.BrakeCondition).Within(0.0001));
            Assert.That(copy.TowerCondition, Is.EqualTo(lift.TowerCondition).Within(0.0001));
            Assert.That(copy.DaysSinceService, Is.EqualTo(lift.DaysSinceService));
            Assert.That(copy.TowerCount, Is.EqualTo(lift.TowerCount));
            Assert.That(copy.QueueLength, Is.EqualTo(lift.QueueLength).Within(0.01));
            Assert.That(copy.WaitMinutes, Is.EqualTo(lift.WaitMinutes).Within(0.01));
            Assert.That(copy.MaintenanceLog, Is.EqualTo(lift.MaintenanceLog));
        }
    }
}
