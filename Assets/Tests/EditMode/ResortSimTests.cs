using NUnit.Framework;
using AlpineResort.Sim;

namespace AlpineResort.Tests
{
    public sealed class ResortSimTests
    {
        private static ResortSim NewResort(bool addThirdRun = false)
        {
            var sim = new ResortSim(20261201);
            Assert.That(sim.TryBuildLift(LiftKind.Chair4, 10f, 180f, -318f, -347f,
                1100, 152, true, out _, out string error), Is.True, error);
            Assert.That(sim.TryBuildRun(-318f, -347f, 10f, 180f, 1120, 152, 22,
                true, out _, out error), Is.True, error);
            Assert.That(sim.TryBuildRun(-318f, -347f, -65f, 175f, 1050, 152, 20,
                true, out _, out error), Is.True, error);
            if (addThirdRun)
            {
                Assert.That(sim.TryBuildRun(-318f, -347f, -95f, 160f, 980, 152, 12,
                    false, out _, out error), Is.True, error);
            }
            sim.RefreshServedRuns();
            return sim;
        }

        private static void TickResolvingBoardMeetings(ResortSim sim)
        {
            if (sim.BoardMeetingPending)
                sim.DeclineBoardMeeting();
            sim.Tick();
        }

        [Test]
        public void BoardMeetingAcceptsOneCClassUpgradeAndCloses()
        {
            var sim = NewResort();
            sim.PrepareBoardMeeting();

            Assert.That(sim.BoardMeetingPending, Is.True);
            Assert.That(sim.AcceptBoardUpgrade("new_run"), Is.True);
            Assert.That(sim.Runs.Count, Is.GreaterThan(0));
            Assert.That(sim.BoardMeetingPending, Is.False);
            Assert.That(sim.AcceptBoardUpgrade("new_lift"), Is.False);
        }

        [Test]
        public void BoardSnowCannonUpgradeUnlocksSnowmakingAndInstallsMachine()
        {
            var sim = NewResort();
            Assert.That(sim.Tech.SnowmakingUnlocked, Is.False);
            sim.PrepareBoardMeeting();

            Assert.That(sim.AcceptBoardUpgrade("snow_cannons"), Is.True, sim.Message);
            Assert.That(sim.SnowCannons.Count, Is.EqualTo(1));
            Assert.That(sim.SnowCannons[0].Type, Is.EqualTo(SnowGunType.FanGun));
            Assert.That(sim.Tech.SnowmakingUnlocked, Is.True);
            Assert.That(sim.BoardMeetingPending, Is.False);
        }

        [Test]
        public void BoardSnowCannonUpgradeFallsBackToAnOpenRun()
        {
            var sim = new ResortSim(20261202);
            Assert.That(sim.TryBuildLift(LiftKind.Chair4, 400f, -400f, 400f, -520f,
                1100, 152, true, out _, out string error), Is.True, error);
            Assert.That(sim.TryBuildRun(400f, -520f, 400f, -400f, 1120, 152, 22,
                true, out _, out error), Is.True, error);
            sim.RefreshServedRuns();
            sim.PrepareBoardMeeting();

            Assert.That(sim.AcceptBoardUpgrade("snow_cannons"), Is.True, sim.Message);
            Assert.That(sim.SnowCannons.Count, Is.EqualTo(1));
            Assert.That(sim.SnowCannons[0].X, Is.EqualTo(400f).Within(0.01f));
            Assert.That(sim.SnowCannons[0].Z, Is.EqualTo(-460f).Within(0.01f));
            Assert.That(sim.Tech.SnowmakingUnlocked, Is.True);
            Assert.That(sim.BoardMeetingPending, Is.False);
        }

        [Test]
        public void PaidGroomingUpdatesSurfaceAndGroomDay()
        {
            var sim = NewResort();
            var run = sim.Runs[0];
            run.SnowQuality = 60.0;
            run.SnowDepthCm = 60.0;
            run.LastGroomedDay = -1;

            Assert.That(sim.TryGroomNow(run.Id, out string error), Is.True, error);
            Assert.That(run.LastGroomedDay, Is.EqualTo(sim.Day));
            Assert.That(run.Surface, Is.EqualTo(SnowSurface.Groomed));
        }

        [Test]
        public void DailyReportExplainsVisitorGroupsAndNextAction()
        {
            var sim = NewResort();
            sim.Tick();

            Assert.That(sim.Last.Headline, Is.Not.Empty);
            Assert.That(sim.Last.VisitorMix, Does.Contain("First-timers"));
            Assert.That(sim.Last.VisitorMix, Does.Contain("Families"));
            Assert.That(sim.Last.VisitorMix, Does.Contain("Experts"));
            Assert.That(sim.Last.GuestFeedback, Is.Not.Empty);
            Assert.That(sim.Last.NextAction, Is.Not.Empty);
            Assert.That(sim.Last.RunsServed, Is.EqualTo(2));
        }

        [Test]
        public void ScheduledEventHasAdvanceNoticeAndReadableOutcome()
        {
            var sim = NewResort();
            while (sim.DaysUntilUpcomingEvent > 1)
                sim.Tick();

            Assert.That(sim.UpcomingEventName, Is.Not.Empty);
            sim.Tick();

            Assert.That(sim.Last.EventName, Is.Not.Empty);
            Assert.That(sim.Last.EventEffect, Is.Not.Empty);
            Assert.That(sim.Last.EventAdvice, Is.Not.Empty);
        }

        [Test]
        public void BuiltRunIsLiftServedAndCompletesOpeningChallenge()
        {
            var sim = NewResort();
            Assert.That(sim.TryBuildRun(-318f, -347f, -95f, 160f, 980, 152, 12,
                false, out Run run, out string error), Is.True, error);
            sim.RefreshServedRuns();

            Assert.That(run.Served, Is.True);
            Assert.That(sim.SkiableRuns, Is.EqualTo(3));
            Assert.That(sim.CurrentChallengeComplete, Is.True);
            Assert.That(sim.SeasonRunsBuilt, Is.EqualTo(1));
        }

        [Test]
        public void DownhillLiftIsRejectedWithoutChargingOrCreatingEquipment()
        {
            var sim = NewResort();
            double cashBefore = sim.Cash;
            int liftsBefore = sim.Lifts.Count;

            bool built = sim.TryBuildLift(LiftKind.Chair2, 10f, 180f, -318f, -347f,
                1200.0, -152.0, false, out _, out string error);

            Assert.That(built, Is.False);
            Assert.That(error, Does.Contain("above"));
            Assert.That(sim.Cash, Is.EqualTo(cashBefore));
            Assert.That(sim.Lifts.Count, Is.EqualTo(liftsBefore));
        }

        [Test]
        public void FailedLiftVisualTransactionCanRefundFullConstructionCost()
        {
            var sim = NewResort();
            double cashBefore = sim.Cash;
            bool built = sim.TryBuildLift(LiftKind.Chair2, 10f, 180f, -318f, -347f,
                1200.0, 152.0, false, out Lift lift, out string error);
            Assert.That(built, Is.True, error);
            Assert.That(sim.Cash, Is.LessThan(cashBefore));

            Assert.That(sim.RollbackLiftBuild(lift.Id), Is.True);
            Assert.That(sim.Cash, Is.EqualTo(cashBefore).Within(0.01));
            Assert.That(sim.Lifts.Exists(item => item.Id == lift.Id), Is.False);
        }

        [Test]
        public void SnowGunResearchUnlocksOnlyItsPromisedMachineTypes()
        {
            var tech = new TechTree();
            Assert.That(tech.CanBuildSnowGun(SnowGunType.FanGun), Is.False);
            tech.Unlock("snowmaking");
            Assert.That(tech.CanBuildSnowGun(SnowGunType.FanGun), Is.True);
            Assert.That(tech.CanBuildSnowGun(SnowGunType.Lance), Is.False);
            tech.Unlock("snow_lances");
            Assert.That(tech.CanBuildSnowGun(SnowGunType.Lance), Is.True);
            tech.Unlock("high_pressure_fans");
            Assert.That(tech.SnowmakingQualityGain, Is.EqualTo(24.0));
            Assert.That(tech.SnowmakingCostMultiplier, Is.EqualTo(1.25));
        }

        [Test]
        public void CClassStaffOfferImplementsOneResearchImmediatelyForFree()
        {
            var sim = NewResort();
            sim.Tech.Unlock("staff_c");
            double cashBefore = sim.Cash;

            Assert.That(sim.TryUseStaffResearchOffer("snow_lances", out string error), Is.False);
            Assert.That(error, Does.Contain("Snow Cannons"));
            sim.Tech.Unlock("snowmaking");

            Assert.That(sim.TryUseStaffResearchOffer("snow_lances", out error), Is.True, error);
            Assert.That(sim.Tech.Has("snow_lances"), Is.True);
            Assert.That(sim.Cash, Is.EqualTo(cashBefore));
            Assert.That(sim.Tech.IsResearching, Is.False);
            Assert.That(sim.Tech.StaffResearchOfferUsed, Is.True);
            Assert.That(sim.TryUseStaffResearchOffer("groomfleet", out error), Is.False);

            var restored = new ResortSim(74);
            restored.RestoreState(sim.CaptureState());
            Assert.That(restored.Tech.Has("snow_lances"), Is.True);
            Assert.That(restored.Tech.StaffResearchOfferUsed, Is.True);
        }

        [Test]
        public void LancePlacementCannotBypassItsResearchUnlock()
        {
            var sim = NewResort();
            sim.Tech.Unlock("snowmaking");
            double cashBefore = sim.Cash;

            bool built = sim.TryBuildSnowCannon(10f, 180f, SnowGunType.Lance, false, out _, out string error);

            Assert.That(built, Is.False);
            Assert.That(error, Does.Contain("Snow Lances"));
            Assert.That(sim.Cash, Is.EqualTo(cashBefore));
            Assert.That(sim.SnowCannons, Is.Empty);
        }

        [Test]
        public void PaidFanGunCannotBypassSnowmakingResearch()
        {
            var sim = NewResort();
            double cashBefore = sim.Cash;

            bool built = sim.TryBuildSnowCannon(10f, 180f, SnowGunType.FanGun, false, out _, out string error);

            Assert.That(built, Is.False);
            Assert.That(error, Does.Contain("Snow Cannons"));
            Assert.That(sim.Cash, Is.EqualTo(cashBefore));
            Assert.That(sim.SnowCannons, Is.Empty);
            Assert.That(sim.Tech.SnowmakingUnlocked, Is.False);
        }

        [Test]
        public void LoanPreviewBonusesMatchTreasuryResearch()
        {
            var sim = new ResortSim(74);
            Bank bank = sim.Loans.Banks[0];
            double rateBefore = sim.Loans.RateFor(bank);
            double limitBefore = sim.Loans.MaxBorrowFor(bank);
            sim.Tech.Unlock("treasury");
            Assert.That(sim.Loans.RateFor(bank, sim.Tech.InterestDiscount), Is.EqualTo(rateBefore - 1.25).Within(0.001));
            Assert.That(sim.Loans.MaxBorrowFor(bank, sim.Tech.CreditLimitBonus), Is.GreaterThan(limitBefore));
        }

        [Test]
        public void LoanInterestIsChargedExactlyOnceInDailyCashFlow()
        {
            var sim = NewResort();
            Assert.That(sim.TryBorrow(0, 100000, 180, out string error), Is.True, error);
            double before = sim.Cash;
            sim.Tick();

            Assert.That(sim.Cash, Is.EqualTo(before + sim.Last.Net).Within(0.02));
            Assert.That(sim.Last.InterestCost, Is.GreaterThan(0));
        }

        [Test]
        public void ClosedResortHasNoDailyCashLossOrDebtAccrual()
        {
            var sim = NewResort();
            Assert.That(sim.TryBorrow(0, 100000, 180, out string error), Is.True, error);
            Assert.That(sim.CloseWinterOperations(), Is.True);
            double cashAtClose = sim.Cash;
            double debtAtClose = sim.Loans.TotalDebt;
            double interestPaidAtClose = sim.Loans.Loans[0].InterestPaid;

            for (int i = 0; i < 35; i++)
                TickResolvingBoardMeetings(sim);

            Assert.That(sim.SeasonComplete, Is.True);
            Assert.That(sim.Cash, Is.EqualTo(cashAtClose).Within(0.01));
            Assert.That(sim.Loans.TotalDebt, Is.EqualTo(debtAtClose).Within(0.01));
            Assert.That(sim.Loans.Loans[0].InterestPaid, Is.EqualTo(interestPaidAtClose).Within(0.01));
            Assert.That(sim.Last.Net, Is.EqualTo(0.0).Within(0.01));
            Assert.That(sim.Last.InterestCost, Is.EqualTo(0.0).Within(0.01));
            Assert.That(sim.Last.PrincipalPaid, Is.EqualTo(0.0).Within(0.01));
            Assert.That(sim.DailyFixedCosts, Is.EqualTo(0.0));
            Assert.That(sim.Last.Headline, Does.Contain("cash is protected"));
        }

        [Test]
        public void FullSeasonCanBeReviewedSavedAndAdvanced()
        {
            var sim = NewResort(addThirdRun: true);
            bool sawEvent = false;
            for (int i = 0; i < 370 && !sim.SeasonReviewPending && !sim.Bankruptcy; i++)
            {
                TickResolvingBoardMeetings(sim);
                sawEvent |= !string.IsNullOrEmpty(sim.Last.EventName);
            }

            Assert.That(sim.SeasonReviewPending, Is.True);
            Assert.That(sim.Bankruptcy, Is.False);
            Assert.That(sim.BoardMeetingPending, Is.False);
            Assert.That(sawEvent, Is.True);
            Assert.That(sim.LastSeasonReview, Does.Contain("CHALLENGE CLEARED"));
            Assert.That(sim.LastSeasonReview, Does.Contain("NEXT SEASON"));

            var restored = new ResortSim(4);
            restored.RestoreState(sim.CaptureState());
            Assert.That(restored.LastSeasonReview, Is.EqualTo(sim.LastSeasonReview));
            Assert.That(restored.StartNextSeason(), Is.True);
            Assert.That(restored.SeasonReviewPending, Is.False);
            Assert.That(restored.BoardMeetingPending, Is.True);
            Assert.That(restored.CurrentChallengeName, Is.EqualTo("POWDER STEWARD"));
        }

        [Test]
        public void BoardMeetingPausesCalendarUntilResolved()
        {
            var sim = NewResort();
            sim.PrepareBoardMeeting();
            Assert.That(sim.BoardMeetingPending, Is.True);

            int day = sim.Day;
            int calendarDay = sim.CalendarDay;
            double cash = sim.Cash;
            sim.Tick();
            sim.Tick();

            Assert.That(sim.Day, Is.EqualTo(day));
            Assert.That(sim.CalendarDay, Is.EqualTo(calendarDay));
            Assert.That(sim.Cash, Is.EqualTo(cash));

            sim.DeclineBoardMeeting();
            sim.Tick();
            Assert.That(sim.Day, Is.EqualTo(day + 1));
            Assert.That(sim.CalendarDay, Is.EqualTo(calendarDay + 1));
        }

        [Test]
        public void SeasonReviewAndBoardMeetingNeverOverlap()
        {
            var sim = NewResort(addThirdRun: true);
            for (int i = 0; i < 370 && !sim.SeasonReviewPending && !sim.Bankruptcy; i++)
                TickResolvingBoardMeetings(sim);

            Assert.That(sim.SeasonReviewPending, Is.True);
            Assert.That(sim.BoardMeetingPending, Is.False);
            sim.PrepareBoardMeeting();
            Assert.That(sim.BoardMeetingPending, Is.False);
            int day = sim.Day;
            sim.Tick();
            Assert.That(sim.Day, Is.EqualTo(day));

            Assert.That(sim.StartNextSeason(), Is.True);
            Assert.That(sim.SeasonReviewPending, Is.False);
            Assert.That(sim.BoardMeetingPending, Is.True);
            day = sim.Day;
            sim.Tick();
            Assert.That(sim.Day, Is.EqualTo(day));

            sim.DeclineBoardMeeting();
            sim.Tick();
            Assert.That(sim.Day, Is.EqualTo(day + 1));
        }

        [Test]
        public void OlderSaveWithBothModalsPendingResolvesReviewThenBoardMeeting()
        {
            var sim = NewResort();
            sim.PrepareBoardMeeting();
            var state = sim.CaptureState();
            state.SeasonReviewPending = true;
            state.LastSeasonReview = "SEASON 1 COMPLETE";
            state.BoardMeetingPending = true;
            state.BoardMeetingMonth = 12;
            var restored = new ResortSim(99);
            restored.RestoreState(state);

            Assert.That(restored.SeasonReviewPending, Is.True);
            Assert.That(restored.BoardMeetingPending, Is.True);
            int day = restored.Day;
            restored.Tick();
            Assert.That(restored.Day, Is.EqualTo(day));

            Assert.That(restored.StartNextSeason(), Is.True);
            Assert.That(restored.SeasonReviewPending, Is.False);
            Assert.That(restored.BoardMeetingPending, Is.True);
            restored.Tick();
            Assert.That(restored.Day, Is.EqualTo(day));

            restored.DeclineBoardMeeting();
            restored.Tick();
            Assert.That(restored.Day, Is.EqualTo(day + 1));
        }

        [Test]
        public void OlderSaveWithMissingCollectionsRestoresSafely()
        {
            var sim = new ResortSim(5);
            sim.RestoreState(new ResortSimState { Day = 12, Cash = 250000 });
            Assert.That(sim.Day, Is.EqualTo(12));
            Assert.DoesNotThrow(() => sim.Tick());
        }
    }
}
