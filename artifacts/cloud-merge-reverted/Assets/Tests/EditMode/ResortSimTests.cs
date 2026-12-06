using System;
using System.IO;
using NUnit.Framework;
using AlpineResort.Sim;

namespace AlpineResort.Tests
{
    public sealed class ResortSimTests
    {
        private static ResortSim NewResort(int seed = 4242)
        {
            ResortSim sim = new ResortSim(seed);
            Run run;
            string error;
            bool runOk = sim.TryBuildRun(0f, 0f, 0f, -620f, 640.0, 390.0, 24.0, true, out run, out error);
            Assert.IsTrue(runOk, error);
            Lift lift;
            bool liftOk = sim.TryBuildLift(LiftKind.Chair4, 0f, -620f, 0f, 0f, 640.0, 390.0, true, out lift, out error);
            Assert.IsTrue(liftOk, error);
            return sim;
        }

        [Test]
        public void DifficultyPresetsChangeOpeningCashDemandAndWeatherSeverity()
        {
            ResortSim relaxed = new ResortSim(4242, DifficultyPreset.Relaxed);
            ResortSim standard = new ResortSim(4242, DifficultyPreset.Standard);
            ResortSim challenging = new ResortSim(4242, DifficultyPreset.Challenging);

            Assert.AreEqual(DifficultyPreset.Relaxed, relaxed.Difficulty);
            Assert.AreEqual(1_700_000.0, relaxed.Cash, 0.001);
            Assert.AreEqual(1_250_000.0, standard.Cash, 0.001);
            Assert.AreEqual(850_000.0, challenging.Cash, 0.001);
            Assert.Greater(ResortSim.DemandMultiplierFor(relaxed.Difficulty), ResortSim.DemandMultiplierFor(standard.Difficulty));
            Assert.Greater(ResortSim.DemandMultiplierFor(standard.Difficulty), ResortSim.DemandMultiplierFor(challenging.Difficulty));
            Assert.Less(relaxed.Weather.SeverityMultiplier, standard.Weather.SeverityMultiplier);
            Assert.Less(standard.Weather.SeverityMultiplier, challenging.Weather.SeverityMultiplier);
        }

        [Test]
        public void DifficultyIsPersistedAndOlderSavesDefaultToStandard()
        {
            ResortSim original = new ResortSim(321, DifficultyPreset.Challenging);
            original.SnowCannonUnits = 14;
            original.HighPressureFanUnits = 3;
            string text = SaveCodec.Save(original);
            ResortSim loaded;
            string error;
            Assert.IsTrue(SaveCodec.TryLoad(text, out loaded, out error), error);
            Assert.AreEqual(DifficultyPreset.Challenging, loaded.Difficulty);
            Assert.AreEqual(14, loaded.SnowCannonUnits);
            Assert.AreEqual(3, loaded.HighPressureFanUnits);
            Assert.AreEqual(1.35, loaded.Weather.SeverityMultiplier, 0.001);

            string versionFourSave = text.Replace("GLACIER-RIDGE\t5", "GLACIER-RIDGE\t4");
            string[] versionFourLines = versionFourSave.Split('\n');
            string[] versionFourFields = versionFourLines[1].Split('\t');
            Array.Resize(ref versionFourFields, versionFourFields.Length - 2);
            versionFourLines[1] = string.Join("\t", versionFourFields);
            versionFourSave = string.Join("\n", versionFourLines);
            Assert.IsTrue(SaveCodec.TryLoad(versionFourSave, out loaded, out error), error);
            Assert.AreEqual(6, loaded.SnowCannonUnits);
            Assert.AreEqual(0, loaded.HighPressureFanUnits, "Version-four saves predate fan-gun variants.");

            string versionThreeSave = text.Replace("GLACIER-RIDGE\t5", "GLACIER-RIDGE\t3");
            string[] versionThreeLines = versionThreeSave.Split('\n');
            string[] versionThreeFields = versionThreeLines[1].Split('\t');
            Array.Resize(ref versionThreeFields, versionThreeFields.Length - 1);
            versionThreeLines[1] = string.Join("\t", versionThreeFields);
            versionThreeSave = string.Join("\n", versionThreeLines);
            Assert.IsTrue(SaveCodec.TryLoad(versionThreeSave, out loaded, out error), error);
            Assert.AreEqual(DifficultyPreset.Challenging, loaded.Difficulty);
            Assert.AreEqual(6, loaded.SnowCannonUnits, "Version-three saves predate owned cannon counts.");

            string oldSave = text.Replace("GLACIER-RIDGE\t5", "GLACIER-RIDGE\t2");
            string[] lines = oldSave.Split('\n');
            string[] fields = lines[1].Split('\t');
            Array.Resize(ref fields, fields.Length - 1);
            lines[1] = string.Join("\t", fields);
            oldSave = string.Join("\n", lines);
            Assert.IsTrue(SaveCodec.TryLoad(oldSave, out loaded, out error), error);
            Assert.AreEqual(DifficultyPreset.Standard, loaded.Difficulty);
            Assert.AreEqual(6, loaded.SnowCannonUnits, "Older saves default to the opening cannon battery.");
        }

        [Test]
        public void CleanTrickLandingScoresAndRoughLandingStillScoresLess()
        {
            string cleanName;
            int cleanPoints;
            bool clean = TerrainParkScoring.EvaluateLanding(1.2f, 360f, 5f, 20f, out cleanName, out cleanPoints);
            Assert.IsTrue(clean);
            Assert.AreEqual("1x 360", cleanName);
            Assert.Greater(cleanPoints, 0);

            string roughName;
            int roughPoints;
            bool rough = TerrainParkScoring.EvaluateLanding(1.2f, 360f, 9f, 20f, out roughName, out roughPoints);
            Assert.IsFalse(rough);
            Assert.AreEqual("Sketchy 1x 360", roughName);
            Assert.AreEqual(0, roughPoints, "Only clean landings earn points.");
            Assert.Greater(cleanPoints, roughPoints);
        }

        [Test]
        public void LandingRequiresARecognizedTrickAndAdequateApproach()
        {
            string name;
            int points;
            Assert.IsFalse(TerrainParkScoring.EvaluateLanding(0.5f, 90f, 1f, 20f, out name, out points));
            Assert.AreEqual(0, points);
            Assert.IsFalse(TerrainParkScoring.EvaluateLanding(1f, 360f, 1f, 5f, out name, out points));
            Assert.AreEqual(0, points);
            Assert.IsTrue(TerrainParkScoring.EvaluateLanding(0.8f, 0f, 1f, 20f, out name, out points));
            Assert.AreEqual("Big air", name);
            Assert.Greater(points, 0);
        }

        [Test]
        public void CleanLandingsBuildComboMultiplierAndBailsDoNotScore()
        {
            Assert.AreEqual(300, TerrainParkScoring.ApplyComboMultiplier(300, 1));
            Assert.AreEqual(375, TerrainParkScoring.ApplyComboMultiplier(300, 2));
            Assert.AreEqual(450, TerrainParkScoring.ApplyComboMultiplier(300, 3));
            Assert.AreEqual(0, TerrainParkScoring.ApplyComboMultiplier(0, 4));
        }

        [Test]
        public void FiveDayPassSellsAndOnlyCoversFiveGuests()
        {
            ResortSim sim = NewResort();
            double cashBefore = sim.Cash;
            string error;

            Assert.IsTrue(sim.TrySellSeasonPass(out error), error);
            Assert.AreEqual(ResortSim.SeasonPassPrice, sim.Cash - cashBefore, 0.001);
            Assert.AreEqual(ResortSim.SeasonPassDays, sim.SeasonPassDaysRemaining);
            Assert.IsFalse(sim.TrySellSeasonPass(out error), "A second pass cannot be sold until the first has been used.");

            sim.Tick();
            Assert.AreEqual(ResortSim.SeasonPassDays - 1, sim.SeasonPassDaysRemaining);
            Assert.AreEqual(1, sim.SeasonPassDaysRedeemed);
            Assert.AreEqual(System.Math.Max(0.0, sim.Last.Guests - 1.0) * sim.TicketPrice, sim.Last.TicketRevenue, 0.01);
            for (int i = 0; i < 4; i++)
                sim.Tick();
            Assert.AreEqual(0, sim.SeasonPassDaysRemaining);
            Assert.AreEqual(ResortSim.SeasonPassDays, sim.SeasonPassDaysRedeemed);
            Assert.IsTrue(sim.TrySellSeasonPass(out error), error);
        }

        [Test]
        public void AchievementsUnlockOnceAndPersistWithPassState()
        {
            ResortSim sim = NewResort();
            sim.LifetimeGuests = 1.0;
            Assert.AreEqual("First Tracks", AchievementTracker.Update(sim));
            Assert.IsNull(AchievementTracker.Update(sim));
            sim.SeasonPassDaysRemaining = 3;
            sim.SeasonPassesSold = 2;
            sim.SeasonPassRevenue = 750.0;

            string text = SaveCodec.Save(sim);
            ResortSim loaded;
            string error;
            Assert.IsTrue(SaveCodec.TryLoad(text, out loaded, out error), error);
            Assert.AreEqual(3, loaded.SeasonPassDaysRemaining);
            Assert.AreEqual(2, loaded.SeasonPassesSold);
            Assert.AreEqual(750.0, loaded.SeasonPassRevenue, 0.001);
            Assert.IsTrue(loaded.Achievements.Contains("first-tracks"));
        }

        [Test]
        public void StartingResortDrawsGuestsAndMakesMoney()
        {
            ResortSim sim = NewResort();
            sim.Tick();

            Assert.Greater(sim.Last.Guests, 60.0, "A groomed lift-served resort should draw a crowd.");
            Assert.Less(sim.Last.Guests, 900.0, "Early game demand should stay in a believable range.");
            Assert.Greater(sim.Last.Revenue, 0.0);
            Assert.Greater(sim.Last.Net, 0.0, "The starting resort should be profitable when run sanely.");
            Assert.Greater(sim.Cash, ResortSim.StartingCash);
        }

        [Test]
        public void ManualWinterClosureStopsOperationsAndPersistsThroughSnow()
        {
            ResortSim sim = NewResort();
            sim.SnowmakingEnabled = true;
            Assert.IsTrue(sim.CloseWinterOperations());

            Assert.IsTrue(sim.SeasonComplete);
            Assert.IsTrue(sim.SeasonClosedByPlayer);
            Assert.IsFalse(sim.Lifts[0].IsOpen);
            Assert.IsFalse(sim.Runs[0].IsOpen);
            Assert.IsTrue(sim.SnowmakingEnabled, "Closure pauses snowmaking without overwriting the player's network setting.");

            sim.SnowpackCm = 220.0;
            sim.Tick();
            Assert.IsTrue(sim.SeasonComplete, "A player-closed winter must not silently reopen after a storm.");

            ResortSim restored = new ResortSim(12);
            restored.RestoreState(sim.CaptureState());
            Assert.IsTrue(restored.SeasonClosedByPlayer);
            Assert.IsTrue(restored.SnowmakingEnabled);
            Assert.IsFalse(restored.Lifts[0].IsOpen);

            restored.CalendarDay = 365;
            restored.Tick();
            Assert.IsTrue(restored.SeasonReviewPending);
            Assert.IsTrue(restored.StartNextSeason());
            Assert.IsTrue(restored.Lifts[0].IsOpen, "Starting a new season should restore the pre-close lift state.");
            Assert.IsTrue(restored.Runs[0].IsOpen, "Starting a new season should restore the pre-close trail state.");
        }

        [Test]
        public void DailyReportExplainsGuestMoodAndEventConsequences()
        {
            ResortSim sim = NewResort(991);
            sim.CalendarDay = 1;
            for (int i = 0; i < 26; i++)
                sim.Tick();

            Assert.Greater(sim.Last.Satisfaction, 0.0);
            Assert.IsNotEmpty(sim.Last.GuestFeedback);
            Assert.IsNotEmpty(sim.Last.NextAction);
            Assert.IsNotEmpty(sim.Last.OperationsChange);
            Assert.IsNotEmpty(sim.Last.EventName, "Day 27 guarantees a scheduled resort event.");
            Assert.IsNotEmpty(sim.Last.EventEffect);
            Assert.IsNotEmpty(sim.Last.EventAdvice);
        }

        [Test]
        public void SeasonRecapIncludesAchievementsAndNextChallenge()
        {
            ResortSim sim = NewResort(321);
            sim.CalendarDay = 365;
            sim.Tick();

            Assert.IsTrue(sim.SeasonReviewPending);
            StringAssert.Contains("Peak daily crowd", sim.LastSeasonReview);
            StringAssert.Contains("NEXT SEASON", sim.LastSeasonReview);
            StringAssert.Contains("POWDER STEWARD", sim.LastSeasonReview);
            StringAssert.DoesNotContain("award  +$50,000", sim.LastSeasonReview,
                "The incomplete opening challenge should not grant its award.");
        }

        [Test]
        public void CompletingTheOpeningChallengeEarnsTheSeasonAward()
        {
            ResortSim sim = NewResort(765);
            for (int i = 0; i < 2; i++)
            {
                Run run;
                string error;
                Assert.IsTrue(sim.TryBuildRun(0f, 0f, (i + 1) * 22f, -620f, 640.0, 390.0, 24.0, true, out run, out error), error);
            }
            sim.RefreshServedRuns();
            Assert.IsTrue(sim.CurrentChallengeComplete);
            sim.CalendarDay = 365;
            sim.Tick();

            StringAssert.Contains("CHALLENGE CLEARED", sim.LastSeasonReview);
            StringAssert.Contains("award", sim.LastSeasonReview);
            StringAssert.Contains("NEXT SEASON  ·  POWDER STEWARD", sim.LastSeasonReview);
        }

        [Test]
        public void RunWithoutAUphillLiftIsNotServedAndEarnsNothing()
        {
            ResortSim sim = new ResortSim(99);
            Run run;
            string error;
            // A run far away from the lift network: nobody can reach the top.
            Assert.IsTrue(sim.TryBuildRun(900f, 900f, 900f, 300f, 640.0, 390.0, 24.0, true, out run, out error), error);
            Lift lift;
            Assert.IsTrue(sim.TryBuildLift(LiftKind.Chair4, 0f, -620f, 0f, 0f, 640.0, 390.0, true, out lift, out error), error);

            sim.Tick();

            Assert.IsFalse(run.Served);
            Assert.AreEqual(0.0, sim.Last.Guests, 0.001);
            Assert.AreEqual(0.0, sim.Last.TicketRevenue, 0.001);
            Assert.Less(sim.Last.Net, 0.0, "Running lifts for nobody must lose money.");
        }

        [Test]
        public void GroomingRaisesSnowQualityComparedToNoGrooming()
        {
            ResortSim groomed = NewResort(777);
            ResortSim ignored = NewResort(777);
            // The resort now owns snow cannons, so idle them to isolate grooming as the only variable.
            groomed.SnowmakingEnabled = false;
            ignored.SnowmakingEnabled = false;
            groomed.Runs[0].SnowQuality = 55.0;
            ignored.Runs[0].SnowQuality = 55.0;
            ignored.Runs[0].AutoGroom = false;

            groomed.Tick();
            ignored.Tick();

            Assert.Greater(groomed.Runs[0].SnowQuality, ignored.Runs[0].SnowQuality + 10.0);
            Assert.Greater(groomed.Last.GroomingCost, 0.0);
            Assert.AreEqual(0.0, ignored.Last.GroomingCost, 0.001);
        }

        [Test]
        public void GentleRunsAreEasierThanSteepRuns()
        {
            Run green = new Run { SteepnessDeg = 9.0 };
            Run black = new Run { SteepnessDeg = 32.0 };
            Assert.Less(green.Difficulty, black.Difficulty);
            Assert.AreEqual("Green", green.DifficultyLabel);
            Assert.AreEqual("Black", black.DifficultyLabel);
        }

        [Test]
        public void BorrowingAddsCashAndDebtThenChargesDailyInterest()
        {
            ResortSim sim = NewResort();
            double cashBefore = sim.Cash;
            string error;
            Assert.IsTrue(sim.TryBorrow(0, 150000.0, 365, out error), error);

            Assert.AreEqual(cashBefore + 150000.0, sim.Cash, 0.01);
            Assert.AreEqual(1, sim.Loans.Loans.Count);
            Loan loan = sim.Loans.Loans[0];
            Assert.AreEqual(150000.0, loan.Balance, 0.01);
            Assert.Greater(loan.AnnualRate, 0.0);

            double expectedInterest = loan.DailyInterest;
            double cashAfterBorrow = sim.Cash;
            sim.Tick();

            Assert.AreEqual(expectedInterest, sim.Last.InterestCost, 0.01);
            // Cash moved by the interest plus or minus the day's operating result.
            Assert.AreEqual(cashAfterBorrow - expectedInterest + sim.Last.Net, sim.Cash, 0.05);
        }

        [Test]
        public void RepayingPrincipalReducesDebtAndCash()
        {
            ResortSim sim = NewResort();
            string error;
            Assert.IsTrue(sim.TryBorrow(2, 100000.0, 300, out error), error);
            Loan loan = sim.Loans.Loans[0];
            double cashBefore = sim.Cash;

            Assert.IsTrue(sim.TryRepay(loan.Id, 40000.0, out error), error);

            Assert.AreEqual(60000.0, loan.Balance, 0.01);
            Assert.AreEqual(cashBefore - 40000.0, sim.Cash, 0.01);
            Assert.AreEqual(40000.0, loan.PrincipalPaid, 0.01);
        }

        [Test]
        public void CheaperCreditGoesToBorrowersWithBetterCreditScores()
        {
            ResortSim sim = NewResort();
            Bank bank = sim.Loans.Banks[1];
            sim.Loans.CreditScore = 820.0;
            double goodRate = sim.Loans.RateFor(bank);
            sim.Loans.CreditScore = 540.0;
            double badRate = sim.Loans.RateFor(bank);
            Assert.Less(goodRate, badRate);
        }

        [Test]
        public void LendingLimitShrinksAsDebtGrows()
        {
            ResortSim sim = NewResort();
            Bank bank = sim.Loans.Banks[0];
            double before = sim.Loans.MaxBorrowFor(bank);
            string error;
            Assert.IsTrue(sim.TryBorrow(0, 100000.0, 365, out error), error);
            Assert.Less(sim.Loans.MaxBorrowFor(bank), before);
        }

        [Test]
        public void StocksTrackSharesAndPreserveCash()
        {
            ResortSim sim = NewResort();
            Stock stock = sim.Market.Find("GLCR");
            Assert.IsNotNull(stock);
            double price = stock.Price;
            double cashBefore = sim.Cash;

            string error;
            Assert.IsTrue(sim.TryBuyStock("GLCR", 10, out error), error);
            Assert.AreEqual(10, sim.Market.SharesOf("GLCR"));
            Assert.AreEqual(cashBefore - price * 10.0, sim.Cash, 0.01);
            Assert.AreEqual(price * 10.0, sim.Market.PositionCost, 0.01);

            // Selling everything returns shares at the current market price.
            double nowPrice = stock.Price;
            double cashAfterBuy = sim.Cash;
            Assert.IsTrue(sim.TrySellStock("GLCR", 10, out error), error);
            Assert.AreEqual(0, sim.Market.SharesOf("GLCR"));
            Assert.AreEqual(cashAfterBuy + nowPrice * 10.0, sim.Cash, 0.01);
            Assert.AreEqual(0.0, sim.Market.PositionValue, 0.01);
        }

        [Test]
        public void StocksMoveAndCorrelateWithWeather()
        {
            Rng rng = new Rng(5);
            StockMarket market = new StockMarket();
            double start = market.AverageIndex;
            for (int i = 0; i < 40; i++)
                market.Tick(WeatherKind.PowderDump, rng, i + 1);
            Assert.AreNotEqual(start, market.AverageIndex, "Prices must actually move.");
            for (int i = 0; i < market.Stocks.Count; i++)
                Assert.Greater(market.Stocks[i].Price, 1.0);
        }

        [Test]
        public void SnowCannonsCanBeBuiltAndRequireCash()
        {
            ResortSim sim = new ResortSim(4242);
            double cash = sim.Cash;
            string error;

            Assert.IsTrue(sim.TryBuildSnowCannons(out error), error);
            Assert.AreEqual(cash - ResortSim.SnowCannonsPerBuild * ResortSim.SnowCannonUnitCost, sim.Cash, 0.01);
            Assert.AreEqual(10, sim.SnowCannonUnits);

            sim.Cash = 100.0;
            int units = sim.SnowCannonUnits;
            Assert.IsFalse(sim.TryBuildSnowCannons(out error));
            Assert.AreEqual(units, sim.SnowCannonUnits);
        }

        [Test]
        public void SnowmakerResearchAddsDistinctBuildableVariantsAndEffects()
        {
            ResortSim sim = new ResortSim(4242);
            string error;
            Assert.IsTrue(sim.Tech.Has("snowmaking"));
            Assert.IsTrue(sim.Tech.PrereqsMet(sim.Tech.Find("snow_lances")));
            Assert.IsTrue(sim.Tech.PrereqsMet(sim.Tech.Find("high_pressure_fans")));
            Assert.IsFalse(sim.Tech.PrereqsMet(sim.Tech.Find("precision_snowmaking")));

            Assert.IsTrue(sim.TryUnlockTech("snow_lances", out error), error);
            Assert.AreEqual(3, sim.Tech.SnowmakingSlotsPerGroomer);
            Assert.IsTrue(sim.TryUnlockTech("high_pressure_fans", out error), error);
            Assert.AreEqual(24.0, sim.Tech.SnowmakingQualityGain, 0.001);
            Assert.AreEqual(1.25, sim.Tech.SnowmakingCostMultiplier, 0.001);

            Assert.IsTrue(sim.TryBuildSnowLances(out error), error);
            Assert.AreEqual(12, sim.SnowCannonUnits);
            Assert.IsTrue(sim.TryBuildHighPressureFans(out error), error);
            Assert.AreEqual(15, sim.SnowCannonUnits);
            Assert.AreEqual(3, sim.HighPressureFanUnits);

            ResortSim loaded;
            Assert.IsTrue(SaveCodec.TryLoad(SaveCodec.Save(sim), out loaded, out error), error);
            Assert.AreEqual(sim.SnowCannonUnits, loaded.SnowCannonUnits);
            Assert.AreEqual(sim.HighPressureFanUnits, loaded.HighPressureFanUnits);
            Assert.IsTrue(loaded.Tech.SnowLancesUnlocked);
            Assert.IsTrue(loaded.Tech.HighPressureFansUnlocked);
        }

        [Test]
        public void UnlocksAreBoughtOutrightAndNeedPrerequisitesAndCash()
        {
            ResortSim sim = NewResort();
            string error;

            Assert.IsFalse(sim.TryUnlockTech("gondola", out error), "Gondola must require the chain before it.");
            Assert.IsFalse(sim.Tech.Has("gondola"));

            // The resort is handed its snowmaking plant on day one, so the snow-cannon node is already owned.
            Assert.IsTrue(sim.Tech.Has("snowmaking"), "A new resort starts with snowmaking installed.");
            Assert.IsTrue(sim.Tech.SnowmakingUnlocked);
            Assert.IsFalse(sim.TryUnlockTech("snowmaking", out error), "Owned tech must not be buyable again.");

            double cashBefore = sim.Cash;
            double price = sim.Tech.Find("groomfleet").Cost;
            Assert.IsTrue(sim.TryUnlockTech("groomfleet", out error), error);
            Assert.IsTrue(sim.Tech.Has("groomfleet"), "An unlock is owned the moment it is paid for.");
            Assert.AreEqual(cashBefore - price, sim.Cash, 0.01);
            Assert.AreEqual(sim.GroomerUnits + 1, sim.EffectiveGroomers, "Grooming Fleet adds a winch cat to the fleet.");

            // The next node in the chain is now available.
            Assert.IsTrue(sim.TryUnlockTech("avalanche", out error), error);

            ResortSim broke = NewResort();
            broke.Cash = 100.0;
            Assert.IsFalse(broke.TryUnlockTech("groomfleet", out error), "A cash-poor resort cannot buy an unlock.");
            Assert.IsFalse(broke.Tech.Has("groomfleet"));
        }

        [Test]
        public void FacilitiesNeedTheirUnlockAndEarnFromGuests()
        {
            ResortSim sim = NewResort();
            sim.Cash = 2_000_000.0;
            string error;

            Assert.IsFalse(sim.TryBuildFacility(FacilityKind.Restaurant, out error), "The restaurant needs the lodge unlock.");
            Assert.IsTrue(sim.TryUnlockTech("skischool", out error), error);
            Assert.IsTrue(sim.TryUnlockTech("rental", out error), error);
            Assert.IsTrue(sim.TryUnlockTech("lodge", out error), error);

            double cashBefore = sim.Cash;
            Assert.IsTrue(sim.TryBuildFacility(FacilityKind.Restaurant, out error), error);
            Assert.AreEqual(1, sim.Facilities.Count);
            Assert.AreEqual(cashBefore - FacilitySpec.Get(FacilityKind.Restaurant).Cost, sim.Cash, 0.01);
            Assert.Greater(sim.FacilityRevenuePerGuest, 0.0);

            sim.Tick();

            Assert.Greater(sim.Last.FacilityRevenue, 0.0, "A restaurant earns from every guest on the hill.");
            Assert.Greater(sim.Last.FacilityCost, 0.0);
            Assert.Greater(sim.Last.Net, 0.0);
            Assert.IsFalse(sim.TryBuildFacility(FacilityKind.Restaurant, out error), "One of each building.");
        }

        [Test]
        public void LodgeRentalAndRestaurantAreBuildableAndEachAddsGuestRevenue()
        {
            ResortSim sim = NewResort();
            sim.Cash = 2_000_000.0;
            string error;
            Assert.IsTrue(sim.TryUnlockTech("skischool", out error), error);
            Assert.IsTrue(sim.TryUnlockTech("rental", out error), error);
            Assert.IsTrue(sim.TryUnlockTech("lodge", out error), error);

            FacilityKind[] kinds = { FacilityKind.Lodge, FacilityKind.Rental, FacilityKind.Restaurant };
            double expectedRevenuePerGuest = 0.0;
            for (int i = 0; i < kinds.Length; i++)
            {
                FacilitySpec spec = FacilitySpec.Get(kinds[i]);
                double cashBefore = sim.Cash;
                Assert.IsTrue(sim.TryBuildFacility(kinds[i], out error), error);
                Assert.AreEqual(cashBefore - spec.Cost, sim.Cash, 0.01, spec.Name + " construction cost");
                expectedRevenuePerGuest += spec.RevenuePerGuest;
            }

            Assert.AreEqual(kinds.Length, sim.Facilities.Count);
            Assert.AreEqual(expectedRevenuePerGuest, sim.FacilityRevenuePerGuest, 0.001);
            Assert.Greater(sim.FacilityUpkeep, 0.0);

            sim.Tick();

            Assert.Greater(sim.Last.Guests, 0.0, "The test resort must have guests for ancillary revenue.");
            Assert.Greater(sim.Last.FacilityRevenue, 0.0, "Each built business should earn from guest visits.");
            Assert.AreEqual(sim.Last.Guests * expectedRevenuePerGuest, sim.Last.FacilityRevenue, 0.01);
            Assert.AreEqual(sim.FacilityUpkeep, sim.Last.FacilityCost, 0.01);
        }

        [Test]
        public void NightSkiingUnlockExtendsTheLiftDay()
        {
            ResortSim day = NewResort();
            ResortSim lit = NewResort();
            lit.Tech.Unlock("night");

            day.Tick();
            lit.Tick();

            Assert.IsTrue(lit.NightSkiing);
            Assert.IsFalse(day.NightSkiing);
            Assert.Greater(lit.Last.Capacity, day.Last.Capacity * 1.1, "Night skiing adds two hours of uphill capacity.");
        }

        [Test]
        public void BuildingCostsMoneyAndRejectsImpossibleGeometry()
        {
            ResortSim sim = NewResort();
            Run run;
            Lift lift;
            string error;
            double cash = sim.Cash;

            Assert.IsFalse(sim.TryBuildRun(0f, 0f, 0f, -10f, 12.0, 5.0, 20.0, false, out run, out error));
            Assert.IsTrue(sim.TryBuildRun(50f, 0f, 50f, -700f, 710.0, 430.0, 25.0, false, out run, out error), error);
            Assert.Less(sim.Cash, cash);
            Assert.AreEqual(2, sim.Runs.Count);

            Assert.IsFalse(sim.TryBuildLift(LiftKind.Gondola, 0f, 0f, 0f, -600f, 600.0, 300.0, false, out lift, out error),
                "Gondola is locked until research is done.");
            Assert.IsTrue(sim.TryBuildLift(LiftKind.Drag, 0f, -620f, 0f, 0f, 640.0, 390.0, false, out lift, out error), error);
            Assert.AreEqual(2, sim.Lifts.Count);
        }

        [Test]
        public void SameSeedProducesSameSeason()
        {
            ResortSim a = NewResort(31337);
            ResortSim b = NewResort(31337);
            for (int i = 0; i < 40; i++)
            {
                a.Tick();
                b.Tick();
            }
            Assert.AreEqual(a.Cash, b.Cash, 0.001);
            Assert.AreEqual(a.Last.Guests, b.Last.Guests, 0.001);
            Assert.AreEqual(a.Weather.Current, b.Weather.Current);
            Assert.AreEqual(a.Reputation, b.Reputation, 0.001);
        }

        [Test]
        public void UnderstaffingHurtsLiftCapacity()
        {
            ResortSim sim = NewResort();
            sim.Staff = sim.RequiredStaff;
            sim.Tick();
            double fullCapacity = sim.Last.Capacity;

            ResortSim thin = NewResort();
            thin.Staff = 2;
            thin.Tick();

            Assert.Less(thin.Last.Capacity, fullCapacity);
            Assert.Less(thin.StaffingRatio, 1.0);
        }

        [Test]
        public void SeasonEndsOnlyWhenSnowpackFallsBelowThreshold()
        {
            ResortSim sim = NewResort();
            sim.Cash = 100000000.0;
            for (int i = 0; i < 200; i++)
            {
                // A healthy snowpack keeps the winter open beyond the old fixed day cap.
                sim.SnowpackCm = 100.0;
                sim.Tick();
                Assert.IsFalse(sim.SeasonComplete);
            }
            Assert.Greater(sim.Day, 150);

            // Even the largest possible fresh-snow event cannot lift a zero pack over 25 cm.
            sim.SnowpackCm = 0.0;
            sim.Tick();
            Assert.IsTrue(sim.SeasonComplete);
            Assert.Greater(sim.SeasonGuests, 0.0);
        }

        [Test]
        public void SaveRoundTripContinuesTheSameSeason()
        {
            ResortSim original = NewResort(808);
            original.TicketPrice = 95.0;
            original.MarketingSpend = 500.0;
            for (int i = 0; i < 12; i++)
                original.Tick();

            string text = SaveCodec.Save(original);
            ResortSim loaded;
            string error;
            Assert.IsTrue(SaveCodec.TryLoad(text, out loaded, out error), error);

            Assert.AreEqual(original.Day, loaded.Day);
            Assert.AreEqual(original.Cash, loaded.Cash, 0.01);
            Assert.AreEqual(original.Runs.Count, loaded.Runs.Count);
            Assert.AreEqual(original.Lifts.Count, loaded.Lifts.Count);
            Assert.AreEqual(original.SeasonGuests, loaded.SeasonGuests, 0.01);
            Assert.AreEqual(original.TicketPrice, loaded.TicketPrice, 0.001);

            // The real proof: both seasons must continue identically from the saved state.
            for (int i = 0; i < 15; i++)
            {
                original.Tick();
                loaded.Tick();
            }
            Assert.AreEqual(original.Cash, loaded.Cash, 0.001);
            Assert.AreEqual(original.Last.Guests, loaded.Last.Guests, 0.001);
            Assert.AreEqual(original.Reputation, loaded.Reputation, 0.001);
            Assert.AreEqual(original.Weather.Current, loaded.Weather.Current);
        }

        [Test]
        public void SaveFileStorePersistsWholeSeasonAndResumesItFromDisk()
        {
            string directory = Path.Combine(Path.GetTempPath(), "glacier-ridge-tests", Guid.NewGuid().ToString("N"));
            string path = Path.Combine(directory, "season.save");
            try
            {
                ResortSim original = NewResort(606);
                original.SetDifficulty(DifficultyPreset.Relaxed);
                original.Cash = 987654.32;
                original.TicketPrice = 112.0;
                original.MarketingSpend = 410.0;
                original.SeasonPassesSold = 2;
                original.SeasonPassDaysRemaining = 3;
                original.Achievements.Add("first-tracks");
                original.Runs[0].BestTimeSeconds = 63.5;
                original.Lifts[0].Condition = 0.73;
                original.Tech.Unlock("night");
                original.Tick();

                string error;
                Assert.IsTrue(SaveFileStore.Save(path, original, out error), error);
                Assert.IsTrue(File.Exists(path));

                ResortSim loaded = SaveFileStore.Load(path, out error);
                Assert.IsNotNull(loaded, error);
                Assert.AreEqual(original.Day, loaded.Day);
                Assert.AreEqual(original.Cash, loaded.Cash, 0.001);
                Assert.AreEqual(original.Difficulty, loaded.Difficulty);
                Assert.AreEqual(original.SeasonPassDaysRemaining, loaded.SeasonPassDaysRemaining);
                Assert.AreEqual(original.SeasonPassesSold, loaded.SeasonPassesSold);
                Assert.IsTrue(loaded.Achievements.Contains("first-tracks"));
                Assert.AreEqual(original.Runs[0].BestTimeSeconds, loaded.Runs[0].BestTimeSeconds, 0.001);
                Assert.AreEqual(original.Lifts[0].Condition, loaded.Lifts[0].Condition, 0.001);
                Assert.IsTrue(loaded.Tech.Has("night"));

                original.Tick();
                loaded.Tick();
                Assert.AreEqual(original.Cash, loaded.Cash, 0.001, "The loaded season continues from its saved random/weather state.");
                Assert.AreEqual(original.Last.Guests, loaded.Last.Guests, 0.001);
                Assert.AreEqual(original.Weather.Current, loaded.Weather.Current);

                Assert.IsNull(SaveFileStore.Load(path + ".missing", out error));
                Assert.IsNotNull(error);
            }
            finally
            {
                SaveFileStore.Delete(path);
                if (Directory.Exists(directory))
                    Directory.Delete(directory, true);
            }
        }

        [Test]
        public void SaveCodecRejectsGarbage()
        {
            ResortSim loaded;
            string error;
            Assert.IsFalse(SaveCodec.TryLoad("not a save file", out loaded, out error));
            Assert.IsNotNull(error);
            Assert.IsFalse(SaveCodec.TryLoad("", out loaded, out error));
        }

        [Test]
        public void FacilityUpgradeRaisesRevenueAndNeedsCash()
        {
            ResortSim sim = NewResort();
            sim.Cash = 3_000_000.0;
            string error;
            Assert.IsTrue(sim.TryUnlockTech("skischool", out error), error);
            Assert.IsTrue(sim.TryUnlockTech("rental", out error), error);
            Assert.IsTrue(sim.TryUnlockTech("lodge", out error), error);
            Assert.IsTrue(sim.TryBuildFacility(FacilityKind.Restaurant, out error), error);

            Facility restaurant = sim.Facilities[0];
            double before = restaurant.RevenuePerGuest;
            double cashBefore = sim.Cash;
            Assert.IsTrue(sim.TryUpgradeFacility(restaurant.Id, out error), error);
            Assert.AreEqual(2, restaurant.Level);
            Assert.Greater(restaurant.RevenuePerGuest, before);
            Assert.Less(sim.Cash, cashBefore);
            Assert.IsFalse(sim.TryUpgradeFacility(restaurant.Id, out error), "Level 2 is the top.");
        }

        [Test]
        public void SeasonGoalsTrackProgressAndCompleteOnce()
        {
            ResortSim sim = NewResort();
            SeasonGoal village = sim.Goals.Find("village");
            Assert.IsNotNull(village);
            Assert.IsFalse(village.Completed);

            for (int i = 0; i < 4; i++)
                sim.Facilities.Add(new Facility { Id = i + 1, Kind = FacilityKind.Restaurant, Slot = i });

            string finished = sim.Goals.Update(sim);
            Assert.IsTrue(village.Completed);
            Assert.IsNotNull(finished);
            Assert.AreEqual(1.0, village.Progress, 0.001);
            Assert.AreEqual(1, sim.Goals.CompletedCount);
        }
    }
}
