using System.Collections.Generic;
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
        public void EventRotationIncludesTenDistinctEventsAndWraps()
        {
            string[] names = new string[ResortSim.EventRotationCount];
            for (int i = 0; i < names.Length; i++)
                names[i] = ResortSim.EventNameForIndex(i);

            Assert.That(ResortSim.EventRotationCount, Is.EqualTo(10));
            CollectionAssert.AllItemsAreUnique(names);
            Assert.That(ResortSim.EventNameForIndex(7), Is.EqualTo("Ice carnival"));
            Assert.That(ResortSim.EventNameForIndex(8), Is.EqualTo("Freestyle jam"));
            Assert.That(ResortSim.EventNameForIndex(9), Is.EqualTo("Wellness weekend"));
            Assert.That(ResortSim.EventNameForIndex(10), Is.EqualTo(ResortSim.EventNameForIndex(0)));
            Assert.That(ResortSim.EventNameForIndex(-1), Is.EqualTo(ResortSim.EventNameForIndex(9)));

            string name;
            double demand, capacity, cost, revenue;
            ResortSim.DescribeEvent(7, 80.0, out name, out demand, out capacity, out cost, out revenue);
            Assert.That(name, Is.EqualTo("Ice carnival · family evening"));
            Assert.That(demand, Is.EqualTo(1.16).Within(0.0001));
            Assert.That(capacity, Is.EqualTo(1.0).Within(0.0001));
            Assert.That(revenue, Is.EqualTo(5200.0).Within(0.01));
            Assert.That(cost, Is.EqualTo(0.0).Within(0.01));

            ResortSim.DescribeEvent(8, 80.0, out name, out demand, out capacity, out cost, out revenue);
            Assert.That(name, Does.StartWith("Freestyle jam"));
            Assert.That(demand, Is.EqualTo(1.20).Within(0.0001));
            Assert.That(cost, Is.EqualTo(3200.0).Within(0.01));
            Assert.That(revenue, Is.EqualTo(0.0).Within(0.01));

            ResortSim.DescribeEvent(9, 80.0, out name, out demand, out capacity, out cost, out revenue);
            Assert.That(name, Does.StartWith("Wellness weekend"));
            Assert.That(demand, Is.EqualTo(1.12).Within(0.0001));
            Assert.That(revenue, Is.EqualTo(4200.0).Within(0.01));
            Assert.That(cost, Is.EqualTo(0.0).Within(0.01));

            ResortSim.DescribeEvent(1, 40.0, out name, out demand, out capacity, out cost, out revenue);
            Assert.That(demand, Is.EqualTo(1.08).Within(0.0001));
            ResortSim.DescribeEvent(1, 80.0, out name, out demand, out capacity, out cost, out revenue);
            Assert.That(demand, Is.EqualTo(1.30).Within(0.0001));
        }

        [Test]
        public void ResearchTreeHasCompleteValidNodesInEveryBranch()
        {
            var tech = new TechTree();
            Assert.That(tech.Nodes.Count, Is.EqualTo(51));
            var ids = new HashSet<string>();
            var names = new HashSet<string>();
            var branchCounts = new Dictionary<string, int>();
            for (int i = 0; i < tech.Nodes.Count; i++)
            {
                TechNode node = tech.Nodes[i];
                Assert.That(node.Id, Is.Not.Empty);
                Assert.That(node.Name, Is.Not.Empty);
                Assert.That(node.Blurb, Is.Not.Empty);
                Assert.That(node.Cost, Is.GreaterThan(0.0));
                Assert.That(node.Days, Is.GreaterThan(0));
                Assert.That(node.Row, Is.GreaterThanOrEqualTo(0));
                Assert.That(node.Column, Is.GreaterThanOrEqualTo(-1));
                Assert.That(node.Column, Is.LessThanOrEqualTo(1));
                Assert.That(ids.Add(node.Id), Is.True, "Duplicate id " + node.Id);
                Assert.That(names.Add(node.Name), Is.True, "Duplicate name " + node.Name);
                int count;
                branchCounts.TryGetValue(node.Branch, out count);
                branchCounts[node.Branch] = count + 1;
                for (int r = 0; r < node.Requires.Length; r++)
                {
                    TechNode parent = tech.Find(node.Requires[r]);
                    Assert.That(parent, Is.Not.Null, node.Id + " requires missing " + node.Requires[r]);
                    Assert.That(parent.Branch, Is.EqualTo(node.Branch), node.Id + " crosses branches");
                    Assert.That(parent.Row, Is.LessThan(node.Row), node.Id + " prerequisite row");
                }
            }
            Assert.That(branchCounts["Mountain"], Is.EqualTo(13));
            Assert.That(branchCounts["Guest"], Is.EqualTo(14));
            Assert.That(branchCounts["Business"], Is.EqualTo(15));
            Assert.That(branchCounts["Staff"], Is.EqualTo(9));
            Assert.That(ids.Count, Is.EqualTo(tech.Nodes.Count));
        }

        [Test]
        public void NewResearchEffectsMapToTheirPromisedBonuses()
        {
            var tech = new TechTree();
            tech.Unlock("marketing");
            Assert.That(tech.MarketingEfficiency, Is.EqualTo(1.45).Within(0.001));
            tech.Unlock("marketing_analytics");
            Assert.That(tech.MarketingEfficiency, Is.EqualTo(1.45 * 1.15).Within(0.001));
            tech.Unlock("viral_campaigns");
            Assert.That(tech.MarketingEfficiency, Is.EqualTo(1.45 * 1.15 * 1.10).Within(0.001));
            Assert.That(tech.MarketingCap, Is.EqualTo(2.6).Within(0.001));
            tech.Unlock("corporate_partners");
            Assert.That(tech.EventRevenueMultiplier, Is.EqualTo(1.25).Within(0.001));
            Assert.That(tech.EventCostMultiplier, Is.EqualTo(0.85).Within(0.001));
            tech.Unlock("global_events");
            Assert.That(tech.EventRevenueMultiplier, Is.EqualTo(1.875).Within(0.001));
            tech.Unlock("reserve_fund");
            Assert.That(tech.CashYieldRate, Is.EqualTo(0.04).Within(0.0001));
            tech.Unlock("asset_finance");
            Assert.That(tech.UpkeepMultiplier, Is.EqualTo(0.9).Within(0.0001));
            var data = new TechTree();
            data.Unlock("data_platform");
            Assert.That(data.MarketingEfficiency, Is.EqualTo(1.10).Within(0.001));
            Assert.That(data.SatisfactionBonus, Is.EqualTo(2.0).Within(0.0001));
            var app = new TechTree();
            app.Unlock("resort_app");
            Assert.That(app.AncillaryPerGuest, Is.EqualTo(21.0).Within(0.01));
            Assert.That(app.AppealMultiplier, Is.EqualTo(1.04).Within(0.0001));
            var membership = new TechTree();
            membership.Unlock("membership_passes");
            Assert.That(membership.AncillaryPerGuest, Is.EqualTo(22.0).Within(0.01));
            Assert.That(membership.AppealMultiplier, Is.EqualTo(1.03).Within(0.0001));
            var globalEvents = new TechTree();
            globalEvents.Unlock("global_events");
            Assert.That(globalEvents.EventRevenueMultiplier, Is.EqualTo(1.5).Within(0.001));
            Assert.That(globalEvents.AppealMultiplier, Is.EqualTo(1.05).Within(0.0001));

            var mountain = new TechTree();
            mountain.Unlock("snowmaking");
            mountain.Unlock("high_pressure_fans");
            mountain.Unlock("snow_quality");
            mountain.Unlock("snow_automation");
            Assert.That(mountain.SnowmakingQualityGain, Is.EqualTo(32.0).Within(0.01));
            Assert.That(mountain.SnowmakingCostMultiplier, Is.EqualTo(1.0).Within(0.001));
            Assert.That(mountain.SnowmakingMaxTemperature, Is.EqualTo(-1.0).Within(0.001));
            mountain.Unlock("snow_pumps");
            Assert.That(mountain.SnowmakingWaterRefillMultiplier, Is.EqualTo(1.4).Within(0.001));
            mountain.Unlock("snow_fences");
            Assert.That(mountain.SnowMeltMultiplier, Is.EqualTo(0.8).Within(0.001));
            mountain.Unlock("maintenance_crew");
            mountain.Unlock("safety_audit");
            mountain.Unlock("lift_automation");
            Assert.That(mountain.BreakdownRiskMultiplier, Is.EqualTo(0.8 * 0.65).Within(0.001));
            Assert.That(mountain.EmergencyCostMultiplier, Is.EqualTo(0.75).Within(0.001));
            Assert.That(mountain.LiftEnergyCostMultiplier, Is.EqualTo(0.88).Within(0.001));

            var guest = new TechTree();
            guest.Unlock("learn_to_ski");
            guest.Unlock("kids_zone");
            guest.Unlock("family_pass");
            Assert.That(guest.BeginnerServiceBonus, Is.EqualTo(0.06).Within(0.0001));
            Assert.That(guest.FamilyServiceBonus, Is.EqualTo(0.11).Within(0.0001));
            guest.Unlock("ice_show");
            guest.Unlock("first_tracks");
            guest.Unlock("village_shuttle");
            Assert.That(guest.AppealMultiplier, Is.EqualTo(1.13).Within(0.0001));
            Assert.That(guest.AncillaryPerGuest, Is.EqualTo(31.0).Within(0.01));
            guest.Unlock("loyalty_club");
            Assert.That(guest.ReputationGainMultiplier, Is.EqualTo(1.08).Within(0.0001));

            var staff = new TechTree();
            staff.Unlock("staff_training");
            staff.Unlock("staff_retention");
            Assert.That(staff.StaffEfficiencyBonus, Is.EqualTo(0.14).Within(0.0001));
            staff.Unlock("staff_housing");
            staff.Unlock("staff_benefits");
            Assert.That(staff.StaffWageMultiplier, Is.EqualTo(0.90 * 0.94).Within(0.0001));
            staff.Unlock("ops_manager");
            Assert.That(staff.RequiredStaffDiscount, Is.EqualTo(2));
            staff.Unlock("service_training");
            staff.Unlock("safety_audit");
            Assert.That(staff.SatisfactionBonus, Is.EqualTo(3.0).Within(0.0001));

            var satisfaction = new TechTree();
            satisfaction.Unlock("first_tracks");
            satisfaction.Unlock("data_platform");
            satisfaction.Unlock("service_training");
            satisfaction.Unlock("safety_audit");
            satisfaction.Unlock("staff_benefits");
            Assert.That(satisfaction.SatisfactionBonus, Is.EqualTo(7.0).Within(0.0001));
            var auditOnly = new TechTree();
            auditOnly.Unlock("safety_audit");
            Assert.That(auditOnly.SatisfactionBonus, Is.EqualTo(0.0).Within(0.0001));

            var operations = NewResort();
            int requiredBefore = operations.RequiredStaff;
            operations.Tech.Unlock("ops_manager");
            Assert.That(operations.RequiredStaff, Is.EqualTo(requiredBefore - 2));
            double fleetPower = operations.LiftFleetOverview.EnergyCostPerDay;
            operations.Tech.Unlock("lift_automation");
            Assert.That(operations.LiftFleetOverview.EnergyCostPerDay, Is.EqualTo(fleetPower * 0.88).Within(0.01));
        }

        [Test]
        public void NewResearchEffectsChangeDailyOperations()
        {
            ResortSim baseline = NewResort();
            baseline.Tech.Unlock("rental");
            Assert.That(baseline.TryBuildFacility(FacilityKind.RentalShop, out _, out string error), Is.True, error);
            ResortSim upgraded = NewResort();
            upgraded.Tech.Unlock("rental");
            Assert.That(upgraded.TryBuildFacility(FacilityKind.RentalShop, out _, out error), Is.True, error);
            upgraded.Tech.Unlock("asset_finance");
            upgraded.Tech.Unlock("staff_housing");
            upgraded.Tech.Unlock("service_training");
            upgraded.Tech.Unlock("snow_pumps");
            Assert.That(upgraded.DailyFixedCosts, Is.LessThan(baseline.DailyFixedCosts));

            baseline.SnowmakingWaterM3 = 0.0;
            upgraded.SnowmakingWaterM3 = 0.0;
            baseline.Tick();
            upgraded.Tick();
            Assert.That(baseline.SnowmakingWaterM3, Is.EqualTo(95.0).Within(0.01));
            Assert.That(upgraded.SnowmakingWaterM3, Is.EqualTo(95.0 * 1.4).Within(0.01));
            Assert.That(upgraded.Last.FacilityCost, Is.LessThan(baseline.Last.FacilityCost));
            Assert.That(upgraded.Last.StaffCost, Is.LessThan(baseline.Last.StaffCost));
        }

        [Test]
        public void PartnerResearchScalesEventIncomeAndCost()
        {
            var baseEvent = NewResort();
            baseEvent.CalendarDay = 215;
            baseEvent.Tick();
            Assert.That(baseEvent.Last.EventRevenue, Is.EqualTo(5200.0).Within(0.01));
            var partnerEvent = NewResort();
            partnerEvent.Tech.Unlock("corporate_partners");
            partnerEvent.CalendarDay = 215;
            partnerEvent.Tick();
            Assert.That(partnerEvent.Last.EventRevenue, Is.EqualTo(5200.0 * 1.25).Within(0.01));

            var baseRace = NewResort();
            baseRace.CalendarDay = 80;
            baseRace.Tick();
            Assert.That(baseRace.Last.EventCost, Is.EqualTo(4200.0).Within(0.01));
            var partnerRace = NewResort();
            partnerRace.Tech.Unlock("corporate_partners");
            partnerRace.CalendarDay = 80;
            partnerRace.Tick();
            Assert.That(partnerRace.Last.EventCost, Is.EqualTo(4200.0 * 0.85).Within(0.01));
        }

        [Test]
        public void NewScheduledEventsApplyEffectsAndAdvice()
        {
            var sim = NewResort();
            sim.CalendarDay = 215;
            sim.Tick();
            Assert.That(sim.Last.EventName, Does.StartWith("Ice carnival"));
            Assert.That(sim.Last.EventEffect, Does.Contain("sponsor income"));
            Assert.That(sim.Last.EventAdvice, Does.Contain("Sponsor income"));
            Assert.That(sim.Last.EventDemandChange, Is.EqualTo(16.0).Within(0.1));
            Assert.That(sim.Last.EventRevenue, Is.EqualTo(5200.0).Within(0.01));

            sim = NewResort();
            sim.CalendarDay = 242;
            sim.Tick();
            Assert.That(sim.Last.EventName, Does.StartWith("Freestyle jam"));
            Assert.That(sim.Last.EventEffect, Does.Contain("event cost"));
            Assert.That(sim.Last.EventAdvice, Is.Not.Empty);
            Assert.That(sim.Last.EventCost, Is.EqualTo(3200.0).Within(0.01));
            Assert.That(sim.Last.EventDemandChange, Is.EqualTo(20.0).Within(0.1));

            sim = NewResort();
            sim.CalendarDay = 269;
            sim.Tick();
            Assert.That(sim.Last.EventName, Does.StartWith("Wellness weekend"));
            Assert.That(sim.Last.EventEffect, Does.Contain("sponsor income"));
            Assert.That(sim.Last.EventAdvice, Does.Contain("sponsor income"));
            Assert.That(sim.Last.EventRevenue, Is.EqualTo(4200.0).Within(0.01));
            Assert.That(sim.Last.EventDemandChange, Is.EqualTo(12.0).Within(0.1));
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
