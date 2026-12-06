using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    /// <summary>
    /// Pure-logic resort tycoon simulation. The Unity layer only supplies terrain geometry
    /// and renders whatever this object says is true.
    /// </summary>
    public sealed class ResortSim
    {
        public const int SeasonDays = 150;
        public const double StartingCash = 1_250_000.0;
        public const double StaffDailyWage = 235.0;

        public static double StartingCashFor(DifficultyPreset difficulty)
        {
            switch (DifficultyPresets.Normalize(difficulty))
            {
                case DifficultyPreset.Relaxed: return 1_700_000.0;
                case DifficultyPreset.Challenging: return 850_000.0;
                default: return StartingCash;
            }
        }

        public static double DemandMultiplierFor(DifficultyPreset difficulty)
        {
            switch (DifficultyPresets.Normalize(difficulty))
            {
                case DifficultyPreset.Relaxed: return 1.18;
                case DifficultyPreset.Challenging: return 0.82;
                default: return 1.0;
            }
        }

        private static readonly string[] RunNames =
        {
            "Whitehorn", "North Face", "Corkscrew", "Pine Glade", "Long Shot",
            "Hangman", "Silver King", "High Noon", "Eagle Ridge", "Slalom Alley",
            "Powder Bowl", "Ridge Runner", "Sun Bowl", "Gun Barrel", "Lower Meadow"
        };

        // ---- State -----------------------------------------------------------
        public double Cash;
        public double PeakCash;
        public int Day = 1;
        public bool Bankruptcy;
        public bool SeasonComplete;
        public double Reputation = 58.0;
        public double TicketPrice = 85.0;
        public double MarketingSpend = 0.0;
        // 15 covers the opening chair plus two winch cats and still runs the lifts at full speed.
        public int Staff = 15;
        public int GroomerUnits = 2;
        public bool SnowmakingEnabled = true;
        public int SnowCannonUnits = 6;
        public double BaseDepthCm = 95.0;
        public double SeasonSnowCm;
        public double LifetimeGuests;
        public double LifetimeRevenue;
        public double BestDayGuests;
        public double BestDayNet;
        public int BestDay;
        public string LastEvent = "";

        /// <summary>Cats the resort owns plus any the Grooming Fleet tech has added.</summary>
        public int EffectiveGroomers
        {
            get { return GroomerUnits + Tech.ExtraGroomers; }
        }

        public readonly List<Run> Runs = new List<Run>();
        public readonly List<Lift> Lifts = new List<Lift>();
        public readonly List<Facility> Facilities = new List<Facility>();
        public readonly LoanBook Loans = new LoanBook();
        public readonly StockMarket Market = new StockMarket();
        public readonly TechTree Tech = new TechTree();
        public readonly SeasonGoals Goals = new SeasonGoals();
        public readonly WeatherSystem Weather;
        public readonly Rng Rng;
        public readonly List<DayReport> History = new List<DayReport>();

        public DayReport Last = new DayReport();
        public string Message = "";
        public double SeasonGuests;
        public double SeasonRevenue;
        public int SeasonPassesSold;
        public double SeasonPassRevenue;
        public int SeasonPassDaysRedeemed;
        public int SeasonPassDaysRemaining;
        public readonly HashSet<string> Achievements = new HashSet<string>();
        public double PeakGuests;
        public double LastDemand;
        public double LastCapacity;
        public DifficultyPreset Difficulty { get; private set; }

        // internal so the save codec can restore the next ids exactly
        internal int _nextRunId = 1;
        internal int _nextLiftId = 1;
        internal int _nextFacilityId = 1;
        internal int _runNameIndex;

        public ResortSim(int seed = 20261201, DifficultyPreset difficulty = DifficultyPreset.Standard)
        {
            Difficulty = DifficultyPresets.Normalize(difficulty);
            Rng = new Rng(seed);
            Weather = new WeatherSystem(seed, Difficulty);
            // The resort opens with its snowmaking plant already installed, so day one holds cover through a warm spell.
            Tech.Unlock("snowmaking");
            Cash = StartingCashFor(Difficulty);
            PeakCash = Cash;
            Weather.Advance(Day);
        }

        public void SetDifficulty(DifficultyPreset difficulty)
        {
            Difficulty = DifficultyPresets.Normalize(difficulty);
            Weather.SetDifficulty(Difficulty);
        }

        public WeatherKind CurrentWeather
        {
            get { return Weather.Current; }
        }

        public double Temperature
        {
            get { return Weather.Temperature; }
        }

        public int Month
        {
            get
            {
                int month, dayOfMonth;
                MathUtil.SeasonDate(Day, out month, out dayOfMonth);
                return month;
            }
        }

        public string DateText
        {
            get
            {
                int month, dayOfMonth;
                MathUtil.SeasonDate(Day, out month, out dayOfMonth);
                return MathUtil.MonthName(month) + " " + dayOfMonth;
            }
        }

        public double NetWorth
        {
            get { return Cash + Market.PositionValue + AssetValue - Loans.TotalDebt; }
        }

        public double AssetValue
        {
            get
            {
                double total = 0.0;
                for (int i = 0; i < Lifts.Count; i++)
                    total += Lifts[i].Spec.BuildCost(Lifts[i].LengthM) * (0.35 + 0.5 * Lifts[i].Condition);
                for (int i = 0; i < Runs.Count; i++)
                    total += Runs[i].BuildValue * 0.2;
                for (int i = 0; i < Facilities.Count; i++)
                    total += Facilities[i].Spec.Cost * 0.6;
                return total;
            }
        }

        public bool NightSkiing
        {
            get { return Tech.NightSkiing; }
        }

        public int FacilityStaff
        {
            get
            {
                int total = 0;
                for (int i = 0; i < Facilities.Count; i++)
                    total += Facilities[i].StaffRequired;
                return total;
            }
        }

        public double FacilityRevenuePerGuest
        {
            get
            {
                double total = 0.0;
                for (int i = 0; i < Facilities.Count; i++)
                    total += Facilities[i].RevenuePerGuest;
                return total;
            }
        }

        public double FacilityUpkeep
        {
            get
            {
                double total = 0.0;
                for (int i = 0; i < Facilities.Count; i++)
                    total += Facilities[i].DailyUpkeep;
                return total;
            }
        }

        public double FacilityAppealBonus
        {
            get
            {
                double total = 0.0;
                for (int i = 0; i < Facilities.Count; i++)
                    total += Facilities[i].Spec.AppealBonus;
                return total;
            }
        }

        public int RequiredStaff
        {
            get
            {
                int required = 4; // base area, ticket office, maintenance
                for (int i = 0; i < Lifts.Count; i++)
                    required += Lifts[i].Spec.StaffRequired;
                required += EffectiveGroomers * 2;
                required += FacilityStaff;
                return required;
            }
        }

        public double StaffingRatio
        {
            get
            {
                if (Staff <= 0)
                    return 0.0;
                return MathUtil.Clamp((double)Staff / Math.Max(1, RequiredStaff), 0.25, 1.25);
            }
        }

        // ---- Building --------------------------------------------------------

        public bool TryBuildRun(float topX, float topZ, float bottomX, float bottomZ,
            double lengthM, double verticalM, double steepDeg, bool free, out Run run, out string error)
        {
            run = null;
            error = null;
            if (lengthM < 90.0)
            {
                error = "That line is too short - a run needs at least 90 m.";
                return false;
            }
            if (verticalM < 18.0)
            {
                error = "That line drops less than 18 vertical metres. Point it downhill.";
                return false;
            }
            if (steepDeg > 46.0)
            {
                error = "That pitch is a cliff (" + steepDeg.ToString("0") + " deg). Find a gentler line.";
                return false;
            }
            double cost = lengthM * 24.0 + verticalM * 42.0 + 8000.0;
            if (!free)
            {
                if (Cash < cost)
                {
                    error = "Need " + LoanBook.FormatMoney(cost) + " to cut this run.";
                    return false;
                }
                Cash -= cost;
            }
            run = new Run
            {
                Id = _nextRunId++,
                Name = RunNames[_runNameIndex++ % RunNames.Length],
                TopX = topX,
                TopZ = topZ,
                BottomX = bottomX,
                BottomZ = bottomZ,
                LengthM = lengthM,
                VerticalM = verticalM,
                SteepnessDeg = steepDeg,
                SnowQuality = free ? 92.0 : 88.0
            };
            Runs.Add(run);
            if (!free)
                Message = "Opened " + run.Name + " for " + LoanBook.FormatMoney(cost) + ".";
            return true;
        }

        public bool TryBuildLift(LiftKind kind, float baseX, float baseZ, float topX, float topZ,
            double lengthM, double verticalM, bool free, out Lift lift, out string error)
        {
            lift = null;
            error = null;
            if (!Tech.CanBuildLift(kind))
            {
                error = LiftSpec.Get(kind).Name + " needs more research.";
                return false;
            }
            if (lengthM < 120.0)
            {
                error = "A lift line needs at least 120 m.";
                return false;
            }
            if (verticalM < 25.0)
            {
                error = "The top station must be at least 25 m above the base.";
                return false;
            }
            LiftSpec spec = LiftSpec.Get(kind);
            double cost = spec.BuildCost(lengthM);
            if (!free)
            {
                if (Cash < cost)
                {
                    error = "Need " + LoanBook.FormatMoney(cost) + " for that " + spec.Name + ".";
                    return false;
                }
                Cash -= cost;
            }
            int newId = _nextLiftId++;
            lift = new Lift
            {
                Id = newId,
                Name = spec.Name + " " + newId,
                Kind = kind,
                BaseX = baseX,
                BaseZ = baseZ,
                TopX = topX,
                TopZ = topZ,
                LengthM = lengthM,
                VerticalM = verticalM
            };
            Lifts.Add(lift);
            if (!free)
                Message = "Built " + lift.Name + " for " + LoanBook.FormatMoney(cost) + ".";
            return true;
        }

        public bool TryRemoveLift(int liftId, out string error)
        {
            error = null;
            for (int i = 0; i < Lifts.Count; i++)
            {
                if (Lifts[i].Id != liftId)
                    continue;
                if (!Lifts[i].IsOpen)
                {
                    error = "Close the lift before scrapping it.";
                    return false;
                }
                Cash += Lifts[i].ScrapValue;
                Message = "Scrapped " + Lifts[i].Name + " for " + LoanBook.FormatMoney(Lifts[i].ScrapValue) + ".";
                Lifts.RemoveAt(i);
                return true;
            }
            error = "Lift not found.";
            return false;
        }

        public bool TryRemoveRun(int runId, out string error)
        {
            error = null;
            for (int i = 0; i < Runs.Count; i++)
            {
                if (Runs[i].Id != runId)
                    continue;
                Cash += Runs[i].BuildValue * 0.15;
                Message = "Closed " + Runs[i].Name + ".";
                Runs.RemoveAt(i);
                return true;
            }
            error = "Run not found.";
            return false;
        }

        public bool TryRepairLift(int liftId, out string error)
        {
            error = null;
            for (int i = 0; i < Lifts.Count; i++)
            {
                Lift lift = Lifts[i];
                if (lift.Id != liftId)
                    continue;
                double cost = lift.RepairCost;
                if (cost < 1.0)
                {
                    error = "That lift is in good shape.";
                    return false;
                }
                if (Cash < cost)
                {
                    error = "Repairs cost " + LoanBook.FormatMoney(cost) + ".";
                    return false;
                }
                Cash -= cost;
                lift.Condition = 1.0;
                Message = "Serviced " + lift.Name + " for " + LoanBook.FormatMoney(cost) + ".";
                return true;
            }
            error = "Lift not found.";
            return false;
        }

        public bool TryGroomNow(int runId, out string error)
        {
            error = null;
            for (int i = 0; i < Runs.Count; i++)
            {
                Run run = Runs[i];
                if (run.Id != runId)
                    continue;
                double cost = 320.0 + run.LengthM * 1.7;
                if (Cash < cost)
                {
                    error = "A night pass on " + run.Name + " costs " + LoanBook.FormatMoney(cost) + ".";
                    return false;
                }
                Cash -= cost;
                run.SnowQuality = Math.Min(100.0, run.SnowQuality + 26.0);
                run.SnowQuality = Math.Max(run.SnowQuality, 78.0);
                Message = "Groomed " + run.Name + " tonight.";
                return true;
            }
            error = "Run not found.";
            return false;
        }

        // ---- Staff, pricing, research ----------------------------------------

        public bool TryHire(int count, out string error)
        {
            error = null;
            if (count <= 0)
            {
                error = "Hire at least one person.";
                return false;
            }
            double cost = count * StaffDailyWage * 7.0;
            if (Cash < cost)
            {
                error = "Hiring " + count + " costs " + LoanBook.FormatMoney(cost) + " upfront.";
                return false;
            }
            Cash -= cost;
            Staff += count;
            Message = "Hired " + count + " staff (" + Staff + " total).";
            return true;
        }

        public bool TryFire(int count, out string error)
        {
            error = null;
            count = Math.Min(count, Staff);
            if (count <= 0)
            {
                error = "Nobody to let go.";
                return false;
            }
            double severance = count * StaffDailyWage * 4.0;
            Cash -= severance;
            Staff -= count;
            Message = "Let go of " + count + " staff. Severance " + LoanBook.FormatMoney(severance) + ".";
            return true;
        }

        public const int SeasonPassDays = 5;
        public const double SeasonPassPrice = 375.0;

        public bool TrySellSeasonPass(out string error)
        {
            error = null;
            if (SeasonPassDaysRemaining > 0)
            {
                error = "There are already " + SeasonPassDaysRemaining + " pass days remaining.";
                return false;
            }
            if (Cash < 0.0)
            {
                error = "The resort must be solvent to sell a season pass.";
                return false;
            }
            Cash += SeasonPassPrice;
            SeasonPassRevenue += SeasonPassPrice;
            SeasonRevenue += SeasonPassPrice;
            LifetimeRevenue += SeasonPassPrice;
            SeasonPassesSold++;
            SeasonPassDaysRemaining = SeasonPassDays;
            Message = "Sold a five-day pass for " + LoanBook.FormatMoney(SeasonPassPrice) + ".";
            AchievementTracker.Update(this);
            return true;
        }

        public const int SnowCannonsPerBuild = 4;
        public const double SnowCannonUnitCost = 18500.0;

        public bool TryBuildSnowCannons(out string error)
        {
            error = null;
            if (!Tech.SnowmakingUnlocked)
            {
                error = "Snow Cannons must be unlocked first.";
                return false;
            }
            double cost = SnowCannonsPerBuild * SnowCannonUnitCost;
            if (Cash < cost)
            {
                error = "Four snow cannons cost " + LoanBook.FormatMoney(cost) + ".";
                return false;
            }
            Cash -= cost;
            SnowCannonUnits += SnowCannonsPerBuild;
            Message = "Built four snow cannons. " + SnowCannonUnits + " units now cover the mountain.";
            return true;
        }

        public bool TryBuyGroomer(out string error)
        {
            error = null;
            double cost = 185000.0;
            if (Cash < cost)
            {
                error = "A winch cat costs " + LoanBook.FormatMoney(cost) + ".";
                return false;
            }
            Cash -= cost;
            GroomerUnits++;
            Message = "Bought a new winch cat. Nightly capacity up to " + (GroomerUnits * 2) + " runs.";
            return true;
        }

        /// <summary>Tech is bought outright with cash and is available the moment you pay.</summary>
        public bool TryUnlockTech(string nodeId, out string error)
        {
            error = null;
            TechNode node = Tech.Find(nodeId);
            if (!Tech.CanPurchase(node, out error))
                return false;
            if (Cash < node.Cost)
            {
                error = node.Name + " costs " + LoanBook.FormatMoney(node.Cost) + ".";
                return false;
            }
            Cash -= node.Cost;
            Tech.Purchase(node, out error);
            Message = node.Name + " unlocked for " + LoanBook.FormatMoney(node.Cost) + ".";
            return true;
        }

        /// <summary>Kept so older callers keep compiling; this now buys the unlock instantly.</summary>
        public bool TryStartResearch(string nodeId, out string error)
        {
            return TryUnlockTech(nodeId, out error);
        }

        public bool TryBuildFacility(FacilityKind kind, out string error)
        {
            error = null;
            if (!Tech.CanBuildFacility(kind))
            {
                error = FacilitySpec.Get(kind).Name + " needs the " + Tech.FacilityRequirementName(kind) + " unlock first.";
                return false;
            }
            for (int i = 0; i < Facilities.Count; i++)
            {
                if (Facilities[i].Kind == kind)
                {
                    error = "You already run a " + FacilitySpec.Get(kind).Name + ".";
                    return false;
                }
            }
            if (Facilities.Count >= 6)
            {
                error = "The base area is full.";
                return false;
            }
            FacilitySpec spec = FacilitySpec.Get(kind);
            if (Cash < spec.Cost)
            {
                error = spec.Name + " costs " + LoanBook.FormatMoney(spec.Cost) + ".";
                return false;
            }
            Cash -= spec.Cost;
            Facilities.Add(new Facility
            {
                Id = _nextFacilityId++,
                Kind = kind,
                Slot = NextFacilitySlot(),
                BuiltDay = Day
            });
            Message = "Opened " + spec.Name + " for " + LoanBook.FormatMoney(spec.Cost) + ".";
            return true;
        }

        /// <summary>Level 2 adds 60% revenue for 25% more upkeep and two extra staff.</summary>
        public bool TryUpgradeFacility(int facilityId, out string error)
        {
            error = null;
            Facility facility = FindFacility(facilityId);
            if (facility == null)
            {
                error = "Facility not found.";
                return false;
            }
            if (facility.Level >= 2)
            {
                error = facility.Spec.Name + " is already upgraded.";
                return false;
            }
            double cost = facility.UpgradeCost;
            if (Cash < cost)
            {
                error = "Upgrading " + facility.Spec.Name + " costs " + LoanBook.FormatMoney(cost) + ".";
                return false;
            }
            Cash -= cost;
            facility.Level = 2;
            Message = facility.Spec.Name + " upgraded to level 2 for " + LoanBook.FormatMoney(cost) + ".";
            return true;
        }

        public bool TryRemoveFacility(int facilityId, out string error)
        {
            error = null;
            for (int i = 0; i < Facilities.Count; i++)
            {
                if (Facilities[i].Id != facilityId)
                    continue;
                double refund = Facilities[i].Spec.Cost * 0.4;
                Cash += refund;
                Message = "Demolished " + Facilities[i].Spec.Name + " for " + LoanBook.FormatMoney(refund) + ".";
                Facilities.RemoveAt(i);
                return true;
            }
            error = "Facility not found.";
            return false;
        }

        private int NextFacilitySlot()
        {
            bool[] used = new bool[6];
            for (int i = 0; i < Facilities.Count; i++)
            {
                int slot = Facilities[i].Slot;
                if (slot >= 0 && slot < used.Length)
                    used[slot] = true;
            }
            for (int i = 0; i < used.Length; i++)
                if (!used[i])
                    return i;
            return 0;
        }

        // ---- Finance ---------------------------------------------------------

        public bool TryBorrow(int bankIndex, double amount, int termDays, out string error)
        {
            error = null;
            if (bankIndex < 0 || bankIndex >= Loans.Banks.Count)
            {
                error = "Pick a bank.";
                return false;
            }
            Bank bank = Loans.Banks[bankIndex];
            Loan loan;
            if (!Loans.TryBorrow(bank, amount, termDays, out loan, out error))
                return false;
            Cash += amount;
            Message = "Borrowed " + LoanBook.FormatMoney(amount) + " from " + bank.Name + " at " + loan.AnnualRate.ToString("0.00") + "%.";
            return true;
        }

        public bool TryRepay(int loanId, double amount, out string error)
        {
            error = null;
            if (amount <= 0.0)
            {
                error = "Enter an amount to repay.";
                return false;
            }
            if (amount > Cash)
            {
                error = "You only have " + LoanBook.FormatMoney(Cash) + " in cash.";
                return false;
            }
            double paid = Loans.PayLoan(loanId, amount);
            if (paid <= 0.0)
            {
                error = "Loan not found.";
                return false;
            }
            Cash -= paid;
            Loans.AdjustCredit(2.0);
            Message = "Repaid " + LoanBook.FormatMoney(paid) + " of principal.";
            return true;
        }

        public bool TryBuyStock(string symbol, int shares, out string error)
        {
            error = null;
            double cost;
            if (!Market.Buy(symbol, shares, Cash, out cost, out error))
                return false;
            Cash -= cost;
            Message = "Bought " + shares + " " + symbol + " for " + LoanBook.FormatMoney(cost) + ".";
            return true;
        }

        public bool TrySellStock(string symbol, int shares, out string error)
        {
            error = null;
            double proceeds;
            if (!Market.Sell(symbol, shares, out proceeds, out error))
                return false;
            Cash += proceeds;
            Message = "Sold " + shares + " " + symbol + " for " + LoanBook.FormatMoney(proceeds) + ".";
            return true;
        }

        // ---- Daily tick ------------------------------------------------------

        public void Tick()
        {
            if (Bankruptcy || SeasonComplete)
                return;

            Day++;
            if (Day > SeasonDays)
            {
                SeasonComplete = true;
                Message = "Season complete! Final net worth " + LoanBook.FormatMoney(NetWorth) + ".";
                return;
            }

            Weather.Advance(Day);
            Message = "";

            // Snowpack: fresh snow builds the base, warm days melt it back down.
            SeasonSnowCm += Weather.FreshSnowCm;
            double melt = Weather.Temperature > 1.0 ? 1.8 : Weather.Temperature > -2.0 ? 0.65 : 0.12;
            BaseDepthCm = MathUtil.Clamp(BaseDepthCm + Weather.FreshSnowCm * 0.55 - melt, 15.0, 340.0);

            double eventCash;
            string eventText = RollEvent(out eventCash);
            LastEvent = eventText;

            for (int i = 0; i < Lifts.Count; i++)
            {
                Lift lift = Lifts[i];
                lift.Condition = MathUtil.Clamp(lift.Condition - 0.0035, 0.05, 1.0);
            }

            UpdateServedRuns();

            double groomingCost;
            int groomedCount;
            GroomRuns(out groomingCost, out groomedCount);

            double snowCost = Snowmaking();

            double qualitySum = 0.0;
            int servedCount = 0;
            for (int i = 0; i < Runs.Count; i++)
            {
                if (Runs[i].Served && Runs[i].IsOpen && Runs[i].SnowQuality > 25.0)
                {
                    qualitySum += Runs[i].SnowQuality;
                    servedCount++;
                }
            }
            double averageQuality = servedCount > 0 ? qualitySum / servedCount : 0.0;

            double appeal = 0.0;
            int difficultyBands = 0;
            bool[] bandUsed = new bool[4];
            for (int i = 0; i < Runs.Count; i++)
            {
                Run run = Runs[i];
                appeal += run.Appeal;
                if (run.Appeal > 0.0)
                {
                    int band = MathUtil.Clamp((int)(run.Difficulty * 3.99), 0, 3);
                    if (!bandUsed[band])
                    {
                        bandUsed[band] = true;
                        difficultyBands++;
                    }
                }
            }
            appeal *= Tech.AppealMultiplier;
            appeal *= 1.0 + FacilityAppealBonus;
            if (difficultyBands > 1)
                appeal *= 1.0 + 0.09 * (difficultyBands - 1);

            double priceFactor = Math.Pow(85.0 / Math.Max(25.0, TicketPrice), Tech.Elasticity);
            double reputationFactor = 0.45 + Reputation / 100.0;
            double weatherFactor = WeatherSystem.DemandFactor(Weather.Current);
            double marketingFactor = 1.0 + (MarketingSpend / 3000.0) * 0.42 * Tech.MarketingEfficiency;
            marketingFactor = Math.Min(marketingFactor, 2.3);

            double demand = 0.215 * appeal * priceFactor * reputationFactor * weatherFactor * marketingFactor *
                DemandMultiplierFor(Difficulty);

            double hours = Tech.NightSkiing ? 9.0 : 7.0;
            double capacity = 0.0;
            double staffing = StaffingRatio;
            for (int i = 0; i < Lifts.Count; i++)
            {
                Lift lift = Lifts[i];
                if (!lift.IsOpen)
                    continue;
                capacity += lift.RidersPerHour * hours * 0.62 * (1.0 + Tech.LiftThroughputBonus) * StaffingRatio;
            }

            double guests = Math.Min(demand, capacity);
            int passGuests = SeasonPassDaysRemaining > 0 && guests >= 1.0 ? 1 : 0;
            if (passGuests > 0)
            {
                SeasonPassDaysRemaining--;
                SeasonPassDaysRedeemed++;
            }
            double dayTicketGuests = guests - passGuests;
            LastDemand = demand;
            LastCapacity = capacity;
            double queueRatio = capacity > 1.0 ? demand / capacity : 0.0;

            double ticketRevenue = dayTicketGuests * TicketPrice;
            double ancillaryPerGuest = Tech.AncillaryPerGuest * (0.72 + 0.0055 * averageQuality) * weatherFactor;
            if (Weather.Current == WeatherKind.Storm)
                ancillaryPerGuest *= 1.15; // people stay inside and buy cocoa
            double ancillary = guests * ancillaryPerGuest + eventCash;

            // Facilities earn per head: a full restaurant beats a powder day for the kitchen.
            double facilityWeather = Weather.Current == WeatherKind.Storm ? 1.2 : Weather.Current == WeatherKind.Clear ? 1.05 : 1.0;
            double facilityRevenue = guests * FacilityRevenuePerGuest * facilityWeather;
            double facilityCost = FacilityUpkeep;

            double staffCost = Staff * StaffDailyWage;
            double liftCost = 0.0;
            for (int i = 0; i < Lifts.Count; i++)
                liftCost += Lifts[i].DailyUpkeep;
            double marketingCost = MarketingSpend;

            double interest = Loans.AccrueInterest();
            Cash -= interest;

            double principalPaid = 0.0;
            if (Day % 30 == 0 && Loans.Loans.Count > 0)
            {
                double due = Loans.ScheduledPayments(Day);
                double cashAvailable = Math.Max(0.0, Cash);
                double paid = Loans.Pay(Math.Min(cashAvailable, due));
                Cash -= paid;
                principalPaid += paid;
                double shortfall = due - paid;
                if (shortfall > 1.0)
                {
                    Loans.TakeEmergency(shortfall);
                    Cash += shortfall;
                    Message = "Missed a loan payment - emergency credit covered " + LoanBook.FormatMoney(shortfall) + ".";
                }
                Loans.AdvanceMonth();
            }

            double net = ticketRevenue + ancillary + facilityRevenue - staffCost - liftCost - groomingCost - snowCost - facilityCost - marketingCost - interest;
            Cash += net;

            // Distribute today's skier visits across the served runs.
            int activeRuns = 0;
            for (int i = 0; i < Runs.Count; i++)
                if (Runs[i].Served && Runs[i].IsOpen && Runs[i].SnowQuality > 25.0)
                    activeRuns++;
            for (int i = 0; i < Runs.Count; i++)
            {
                Run run = Runs[i];
                if (run.Served && run.IsOpen && run.SnowQuality > 25.0 && activeRuns > 0)
                {
                    run.VisitsYesterday = guests / activeRuns * (0.6 + 0.8 * (run.Appeal > 0 ? 1.0 : 0.0));
                    run.LifetimeVisits += run.VisitsYesterday;
                }
                else
                {
                    run.VisitsYesterday = 0.0;
                }
            }

            double satisfaction = 42.0
                + 0.42 * (averageQuality - 50.0)
                + 32.0 * (1.0 - MathUtil.Clamp(queueRatio, 0.0, 1.0))
                - 20.0 * Math.Max(0.0, (TicketPrice - 85.0) / 85.0)
                + (Tech.Has("brand") ? 3.0 : 0.0)
                + (Tech.Has("park") ? 3.0 : 0.0);
            satisfaction = MathUtil.Clamp(satisfaction, 0.0, 100.0);
            double repBlend = 0.12 * Tech.ReputationGainMultiplier;
            Reputation = MathUtil.Clamp(Reputation + (satisfaction - Reputation) * repBlend, 5.0, 99.0);

            double dailyFlow = net - principalPaid;
            Loans.AdjustCredit(dailyFlow > 0.0 ? 1.1 : -0.9);
            if (StaffingRatio < 0.75)
                Loans.AdjustCredit(-0.5);

            Market.Tick(Weather.Current, Rng, Day);

            TrackSeason(guests, ticketRevenue + ancillary + facilityRevenue);

            DayReport report = new DayReport
            {
                Day = Day,
                Weather = Weather.Current,
                Temperature = Weather.Temperature,
                Guests = guests,
                Capacity = capacity,
                TicketRevenue = ticketRevenue,
                AncillaryRevenue = ancillary,
                FacilityRevenue = facilityRevenue,
                FacilityCost = facilityCost,
                StaffCost = staffCost,
                LiftCost = liftCost,
                GroomingCost = groomingCost,
                SnowCost = snowCost,
                MarketingCost = marketingCost,
                InterestCost = interest,
                PrincipalPaid = principalPaid,
                Net = net,
                Cash = Cash,
                Reputation = Reputation,
                AverageQuality = averageQuality,
                RunsServed = servedCount,
                RunsGroomed = groomedCount
            };
            report.Headline = BuildHeadline(report);
            report.Event = eventText;
            Last = report;
            History.Add(report);
            if (History.Count > 200)
                History.RemoveAt(0);

            LifetimeGuests += guests;
            LifetimeRevenue += ticketRevenue + ancillary + facilityRevenue;
            if (guests > BestDayGuests)
            {
                BestDayGuests = guests;
                BestDay = Day;
            }
            if (net > BestDayNet)
                BestDayNet = net;
            string goalDone = Goals.Update(this);
            if (goalDone != null)
                Message = "Season goal complete: " + goalDone + ".";
            string achievement = AchievementTracker.Update(this);
            if (achievement != null)
                Message = string.IsNullOrEmpty(Message)
                    ? "Achievement unlocked: " + achievement + "."
                    : Message + " Achievement unlocked: " + achievement + ".";
            if (!string.IsNullOrEmpty(eventText))
                Message = eventText;

            if (Cash > PeakCash)
                PeakCash = Cash;
            if (guests > PeakGuests)
                PeakGuests = guests;

            if (Cash < -300000.0)
            {
                Bankruptcy = true;
                Message = "The bank has pulled the plug. You are bankrupt.";
            }
        }

        /// <summary>One random thing happens on roughly one day in six, and it always tells you about it.</summary>
        private string RollEvent(out double cash)
        {
            cash = 0.0;
            if (Day <= 3 || !Rng.Chance(0.16f))
                return "";

            int roll = Rng.RangeInt(0, 6);
            switch (roll)
            {
                case 0:
                    if (Facilities.Count == 0 && Runs.Count == 0)
                        return "";
                    cash = 14000.0 + Last.Guests * 22.0;
                    Reputation = MathUtil.Clamp(Reputation + 0.8, 5.0, 99.0);
                    return "A school group booked the whole base area — " + LoanBook.FormatMoney(cash) + " in extra food and rentals.";
                case 1:
                    if (Runs.Count == 0)
                        return "";
                    Reputation = MathUtil.Clamp(Reputation + 2.0, 5.0, 99.0);
                    cash = 6000.0;
                    return "A travel photographer featured the resort. Reputation and a little merchandise money.";
                case 2:
                {
                    Lift lift = PickRandomOpenLift();
                    if (lift == null)
                        return "";
                    lift.Condition = Math.Min(lift.Condition, 0.35);
                    return lift.Name + " threw a chair and is running at 35% condition until you repair it.";
                }
                case 3:
                    if (Weather.Current != WeatherKind.Storm && Weather.Current != WeatherKind.PowderDump)
                        return "";
                    if (Tech.AvalancheControl)
                        return "Avalanche control kept the upper mountain open through the storm.";
                {
                    Lift lift = PickRandomOpenLift();
                    if (lift == null)
                        return "";
                    lift.IsOpen = false;
                    return "Storm damage: " + lift.Name + " is closed until you reopen it.";
                }
                case 4:
                    if (Runs.Count == 0 || Weather.Temperature < -1.0)
                        return "";
                    for (int i = 0; i < Runs.Count; i++)
                        Runs[i].SnowQuality = MathUtil.Clamp(Runs[i].SnowQuality - 6.0, 8.0, 100.0);
                    return "A warm, wet night took 6 points of snow quality off every run.";
                default:
                    if (Staff <= 5)
                        return "";
                    Staff--;
                    return "A rival resort poached one of your lifties. Hire a replacement in the Resort tab.";
            }
        }

        private Lift PickRandomOpenLift()
        {
            int open = 0;
            for (int i = 0; i < Lifts.Count; i++)
                if (Lifts[i].IsOpen)
                    open++;
            if (open == 0)
                return null;
            int pick = Rng.RangeInt(0, open);
            for (int i = 0; i < Lifts.Count; i++)
            {
                if (!Lifts[i].IsOpen)
                    continue;
                if (pick == 0)
                    return Lifts[i];
                pick--;
            }
            return null;
        }

        private void TrackSeason(double guests, double revenue)
        {
            SeasonGuests += guests;
            SeasonRevenue += revenue;
        }

        private string BuildHeadline(DayReport report)
        {
            if (Weather.Current == WeatherKind.PowderDump)
                return "Powder day: " + report.Guests.ToString("N0") + " skiers showed up.";
            if (Weather.Current == WeatherKind.Storm)
                return "Storm day, crowds stayed home.";
            if (report.RunsServed == 0)
                return "No lift-accessible terrain open. Fix your lift network!";
            if (report.Guests > report.Capacity * 0.92 && report.Capacity > 10.0)
                return "Lift queues are long - add uphill capacity.";
            if (report.Net > 20000.0)
                return "Strong day on the mountain.";
            if (report.Net < 0.0)
                return "Loss today. Check payroll and grooming spend.";
            return "A steady day at the resort.";
        }

        /// <summary>Recomputes which runs a lift can reach, without advancing the day.</summary>
        public void RefreshServedRuns()
        {
            UpdateServedRuns();
        }

        private void UpdateServedRuns()
        {
            for (int i = 0; i < Runs.Count; i++)
            {
                Run run = Runs[i];
                bool served = false;
                for (int j = 0; j < Lifts.Count; j++)
                {
                    Lift lift = Lifts[j];
                    if (!lift.IsOpen)
                        continue;
                    double dx = lift.TopX - run.TopX;
                    double dz = lift.TopZ - run.TopZ;
                    if (dx * dx + dz * dz < 140.0 * 140.0)
                    {
                        served = true;
                        break;
                    }
                }
                run.Served = served;
            }
        }

        private void GroomRuns(out double totalCost, out int groomedCount)
        {
            totalCost = 0.0;
            groomedCount = 0;

            // Snow quality decays from yesterday's traffic and today's weather.
            double fresh = 0.0;
            switch (Weather.Current)
            {
                case WeatherKind.PowderDump: fresh = 10.0; break;
                case WeatherKind.Flurries: fresh = 4.0; break;
                case WeatherKind.Storm: fresh = 5.5; break;
                case WeatherKind.Overcast: fresh = 1.0; break;
                case WeatherKind.WarmSpell: fresh = -5.0; break;
                default: fresh = -11.0; break;
            }
            for (int i = 0; i < Runs.Count; i++)
            {
                Run run = Runs[i];
                double traffic = run.VisitsYesterday / Math.Max(160.0, run.LengthM) * 12.0;
                double sun = 1.3;
                run.SnowQuality = MathUtil.Clamp(run.SnowQuality - traffic - sun + fresh, 8.0, 100.0);
            }

            int slots = EffectiveGroomers * 2;
            List<Run> candidates = new List<Run>();
            for (int i = 0; i < Runs.Count; i++)
                if (Runs[i].AutoGroom && Runs[i].SnowQuality < 93.0)
                    candidates.Add(Runs[i]);
            candidates.Sort((a, b) => a.SnowQuality.CompareTo(b.SnowQuality));

            for (int i = 0; i < candidates.Count && slots > 0; i++)
            {
                Run run = candidates[i];
                double cost = 320.0 + run.LengthM * 1.7;
                if (Cash - totalCost < cost * 2.0)
                    continue;
                totalCost += cost;
                groomedCount++;
                slots--;
                run.SnowQuality = MathUtil.Clamp(run.SnowQuality + 22.0, 0.0, 100.0);
                run.SnowQuality = Math.Min(run.SnowQuality, 97.0);
            }
            // The cost is charged once, together with the rest of the day's operating costs.
        }

        private double Snowmaking()
        {
            if (!Tech.SnowmakingUnlocked || !SnowmakingEnabled || SnowCannonUnits <= 0)
                return 0.0;
            if (Weather.Temperature > -1.0)
                return 0.0;
            double spent = 0.0;
            int slots = Math.Min(SnowCannonUnits, EffectiveGroomers * 2);
            for (int i = 0; i < Runs.Count && slots > 0; i++)
            {
                Run run = Runs[i];
                if (run.SnowQuality > 66.0)
                    continue;
                double cost = 200.0 + run.LengthM * 2.4;
                if (Cash - spent < 40000.0)
                    break;
                spent += cost;
                slots--;
                run.SnowQuality = MathUtil.Clamp(run.SnowQuality + 15.0, 0.0, 100.0);
            }
            return spent;
        }

        // ---- Read-only helpers for the UI ------------------------------------

        public double AverageSnowQuality
        {
            get
            {
                if (Runs.Count == 0)
                    return 0.0;
                double sum = 0.0;
                for (int i = 0; i < Runs.Count; i++)
                    sum += Runs[i].SnowQuality;
                return sum / Runs.Count;
            }
        }

        public int SkiableRuns
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Runs.Count; i++)
                    if (Runs[i].IsOpen && Runs[i].Served && Runs[i].SnowQuality > 25.0)
                        count++;
                return count;
            }
        }

        /// <summary>What demand would be if the ticket price changed, holding today's terrain and weather.</summary>
        public double DemandAt(double ticketPrice)
        {
            if (LastDemand <= 0.0)
                return 0.0;
            double currentFactor = Math.Pow(85.0 / Math.Max(25.0, TicketPrice), Tech.Elasticity);
            double proposedFactor = Math.Pow(85.0 / Math.Max(25.0, ticketPrice), Tech.Elasticity);
            return LastDemand * proposedFactor / Math.Max(1e-6, currentFactor);
        }

        public double TotalVertical
        {
            get
            {
                double best = 0.0;
                for (int i = 0; i < Lifts.Count; i++)
                    if (Lifts[i].IsOpen && Lifts[i].VerticalM > best)
                        best = Lifts[i].VerticalM;
                return best;
            }
        }

        public double DailyFixedCosts
        {
            get
            {
                double staff = Staff * StaffDailyWage;
                double lifts = 0.0;
                for (int i = 0; i < Lifts.Count; i++)
                    lifts += Lifts[i].DailyUpkeep;
                double interest = 0.0;
                for (int i = 0; i < Loans.Loans.Count; i++)
                    interest += Loans.Loans[i].DailyInterest;
                return staff + lifts + interest + MarketingSpend + FacilityUpkeep;
            }
        }

        public int MaxGroomSlots
        {
            get { return EffectiveGroomers * 2; }
        }

        public Facility FindFacility(int id)
        {
            for (int i = 0; i < Facilities.Count; i++)
                if (Facilities[i].Id == id)
                    return Facilities[i];
            return null;
        }

        public Run FindRun(int id)
        {
            for (int i = 0; i < Runs.Count; i++)
                if (Runs[i].Id == id)
                    return Runs[i];
            return null;
        }

        public Lift FindLift(int id)
        {
            for (int i = 0; i < Lifts.Count; i++)
                if (Lifts[i].Id == id)
                    return Lifts[i];
            return null;
        }
    }
}
