using System.Collections.Generic;
using NUnit.Framework;
using AlpineResort.Sim;

namespace AlpineResort.Tests
{
    public sealed class SimInfrastructureTests
    {
        [Test]
        public void ClockSpendsFixedStepsAndKeepsRemainder()
        {
            var clock = new SimClock(16f, 0.05f);
            int days = clock.Advance(0.2f, 1f, false, 2);
            Assert.That(days, Is.EqualTo(0));
            Assert.That(clock.DayProgress, Is.EqualTo(0.0125f).Within(0.0001f));
            Assert.That(clock.Accumulator, Is.EqualTo(0f).Within(0.0001f));

            clock.Advance(0.03f, 1f, false, 2);
            Assert.That(clock.Accumulator, Is.EqualTo(0.03f).Within(0.0001f));
            Assert.That(clock.DayProgress, Is.EqualTo(0.0125f).Within(0.0001f));

            clock.Advance(0.03f, 1f, false, 2);
            Assert.That(clock.DayProgress, Is.EqualTo(0.0125f + 0.05f / 16f).Within(0.0001f));
            Assert.That(clock.Accumulator, Is.EqualTo(0.01f).Within(0.0001f));
        }

        [Test]
        public void ClockIsFrameRateIndependent()
        {
            var sixty = new SimClock(16f, 0.05f);
            var ten = new SimClock(16f, 0.05f);
            for (int i = 0; i < 60; i++)
                sixty.Advance(1f / 60f, 2f, false, 2);
            for (int i = 0; i < 10; i++)
                ten.Advance(0.1f, 2f, false, 2);
            Assert.That(sixty.DayProgress, Is.EqualTo(ten.DayProgress).Within(0.002f));
            Assert.That(sixty.DayProgress, Is.EqualTo(0.125f).Within(0.002f));
        }

        [Test]
        public void ClockCompletesDaysRespectsCapPauseAndReset()
        {
            var clock = new SimClock(1f, 0.05f);
            int days = clock.Advance(3f, 1f, false, 2);
            Assert.That(days, Is.EqualTo(2));
            Assert.That(clock.DayProgress, Is.LessThanOrEqualTo(1f));

            float progress = clock.DayProgress;
            Assert.That(clock.Advance(5f, 0f, false, 2), Is.EqualTo(0));
            Assert.That(clock.Advance(5f, 1f, true, 2), Is.EqualTo(0));
            Assert.That(clock.DayProgress, Is.EqualTo(progress).Within(0.0001f));

            clock.Reset();
            Assert.That(clock.DayProgress, Is.EqualTo(0f));
            Assert.That(clock.Accumulator, Is.EqualTo(0f));
            clock.Reset(0.4f);
            Assert.That(clock.DayProgress, Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void SpatialHashGridFindsOnlyNearbyCellsAndHandlesNegatives()
        {
            var grid = new SpatialHashGrid<string>(10f);
            grid.Insert(5f, 5f, "a");
            grid.Insert(15f, 5f, "b");
            grid.Insert(-25f, -25f, "negative");
            grid.Insert(500f, 500f, "far");
            Assert.That(grid.Count, Is.EqualTo(4));

            List<IList<string>> results = new List<IList<string>>();
            grid.QueryCells(5f, 5f, 2f, results);
            Assert.That(results.Count, Is.EqualTo(1));
            Assert.That(results[0].Contains("a"), Is.True);

            grid.QueryCells(5f, 5f, 12f, results);
            bool foundB = false;
            for (int i = 0; i < results.Count; i++)
                if (results[i].Contains("b")) foundB = true;
            Assert.That(foundB, Is.True);

            grid.QueryCells(-24f, -26f, 3f, results);
            bool foundNegative = false;
            for (int i = 0; i < results.Count; i++)
                if (results[i].Contains("negative")) foundNegative = true;
            Assert.That(foundNegative, Is.True);

            Assert.That(grid.Cell(500f, 500f).Contains("far"), Is.True);
            grid.Clear();
            Assert.That(grid.Count, Is.EqualTo(0));
        }

        [Test]
        public void SpatialIndexServesRunsAndFindsCoveredTrail()
        {
            var sim = new ResortSim(20261201);
            Assert.That(sim.TryBuildLift(LiftKind.Chair4, 10f, 180f, -318f, -347f,
                1100, 152, true, out _, out string error), Is.True, error);
            Assert.That(sim.TryBuildRun(-318f, -347f, 10f, 180f, 1120, 152, 22,
                true, out Run near, out error), Is.True, error);
            Assert.That(sim.TryBuildRun(500f, 400f, 650f, 520f, 420, 120, 20,
                true, out Run far, out error), Is.True, error);
            sim.RefreshServedRuns();

            Assert.That(near.Served, Is.True);
            Assert.That(far.Served, Is.False);
            Assert.That(sim.CountRunTopsNear(-318f, -347f, 140f, true), Is.EqualTo(1));
            Assert.That(sim.CountOpenLiftsNear(-318f, -347f, 140f), Is.EqualTo(1));
            Assert.That(sim.HasOpenRunTopNear(-318f, -347f, 140f), Is.True);
            Assert.That(sim.HasOpenRunTopNear(500f, 400f, 140f), Is.True);
            Assert.That(sim.CountOpenLiftsNear(500f, 400f, 140f), Is.EqualTo(0));

            // Snow-gun coverage uses the segment spatial index and ignores closed trails.
            sim.Tech.Unlock("snowmaking");
            SnowCannon gun;
            Assert.That(sim.TryBuildSnowCannon(-50f, 20f, SnowGunType.FanGun, true, out gun, out error), Is.True, error);
            Assert.That(sim.GetSnowGunCoveredRun(gun), Is.EqualTo(near));
            near.IsOpen = false;
            sim.RefreshServedRuns();
            Assert.That(sim.GetSnowGunCoveredRun(gun), Is.Null);
            Assert.That(sim.CountRunTopsNear(-318f, -347f, 140f, true), Is.EqualTo(0));
        }

        [Test]
        public void CommandsDispatchAndKeepExactCounts()
        {
            var sim = new ResortSim(20261201);
            Assert.That(sim.Commands.Execute(null).Success, Is.False);
            Assert.That(sim.Commands.RejectedCount, Is.EqualTo(1));
            Assert.That(sim.Commands.ExecutedCount, Is.EqualTo(0));

            Assert.That(sim.Commands.Execute(ResortCommand.ToggleSnowmaking()).Success, Is.False);
            Assert.That(sim.Commands.RejectedCount, Is.EqualTo(2));

            ResortCommandResult price = sim.Commands.Execute(ResortCommand.SetTicketPrice(500.0));
            Assert.That(price.Success, Is.True);
            Assert.That(sim.TicketPrice, Is.EqualTo(180.0).Within(0.001));
            Assert.That(sim.Commands.ExecutedCount, Is.EqualTo(1));

            Assert.That(sim.TryBuildRun(-318f, -347f, 10f, 180f, 1120, 152, 22,
                true, out Run run, out string error), Is.True, error);
            bool autoBefore = run.AutoGroom;
            ResortCommandResult auto = sim.Commands.Execute(ResortCommand.ToggleAutoGroom(run.Id));
            Assert.That(auto.Success, Is.True);
            Assert.That(run.AutoGroom, Is.EqualTo(!autoBefore));
            Assert.That(sim.Commands.History[sim.Commands.History.Count - 1].Kind, Is.EqualTo(ResortCommandKind.ToggleAutoGroom));
            Assert.That(sim.Commands.History.Count, Is.LessThanOrEqualTo(ResortCommandDispatcher.HistoryLimit));
        }

        [Test]
        public void ShellCommandFailsBeforeResearchAndSucceedsAfter()
        {
            var sim = new ResortSim(20261201);
            Assert.That(sim.TryBuildFacility(FacilityKind.RentalShop, out Facility facility, out string error), Is.False);
            Assert.That(facility, Is.Null);
            Assert.That(error, Does.Contain("Research"));

            sim.Tech.Unlock("rental");
            double cashBefore = sim.Cash;
            ResortCommandResult result = sim.Commands.Execute(ResortCommand.BuildFacility(FacilityKind.RentalShop));
            Assert.That(result.Success, Is.True, result.Error);
            Assert.That(result.Payload, Is.TypeOf<Facility>());
            Assert.That(sim.Cash, Is.EqualTo(cashBefore - 90000.0).Within(0.01));
            Assert.That(sim.HasFacility(FacilityKind.RentalShop), Is.True);

            ResortCommandResult duplicate = sim.Commands.Execute(ResortCommand.BuildFacility(FacilityKind.RentalShop));
            Assert.That(duplicate.Success, Is.False);
            Assert.That(duplicate.Error, Does.Contain("already"));
        }
    }
}
