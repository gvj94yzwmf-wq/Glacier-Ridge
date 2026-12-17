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
        public const double SeasonCloseSnowpackCm = 25.0;
        public const double StartingCash = 1_250_000.0;
        public const float LiftServiceRadiusM = 140f;
        public const double StaffDailyWage = 235.0;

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
        public int CalendarDay = 1;
        public int SeasonsCompleted;
        public bool Bankruptcy;
        public bool SeasonComplete;
        public bool SeasonClosedByPlayer;
        public bool SeasonReviewPending;
        public bool SeasonChallengeServedRun;
        public string LastSeasonReview = "";
        public double SeasonStartCash;
        public double SeasonStartReputation;
        public double SeasonInvestment;
        public double BestEventNet, WorstEventNet;
        public int SeasonRunsBuilt, SeasonLiftsBuilt, SeasonCannonsBuilt;
        public string SeasonBestEvent = "", SeasonWorstEvent = "";
        public double Reputation = 58.0;
        public double TicketPrice = 85.0;
        public double MarketingSpend = 0.0;
        public int Staff = 14;
        public int GroomerUnits = 1;
        public bool SnowmakingEnabled = true;
        public double SnowpackCm = 120.0;
        public double SnowmakingWaterM3 = 2600.0;
        public double SnowmakingWaterCapacityM3 = 3600.0;
        public const double SnowmakingWaterRefillPerDayM3 = 95.0;
        public double DailyWaterRefillM3
        {
            get { return SnowmakingWaterRefillPerDayM3 * Tech.SnowmakingWaterRefillMultiplier; }
        }
        public double SnowmakingWaterUsedTodayM3;
        public double SnowmakingProducedTodayCm;
        public int SnowmakingMachinesOperatingToday;
        public bool BoardMeetingPending;
        public int BoardMeetingMonth;
        public int BoardGroomingLevel;
        public int BoardSnowmakingLevel;
        public int BoardLiftLevel;
        public int BoardStaffLevel;

        public readonly List<Run> Runs = new List<Run>();
        public readonly List<Lift> Lifts = new List<Lift>();
        public readonly List<SnowCannon> SnowCannons = new List<SnowCannon>();
        public readonly List<Facility> Facilities = new List<Facility>();
        public readonly LoanBook Loans = new LoanBook();
        public readonly StockMarket Market = new StockMarket();
        public readonly TechTree Tech = new TechTree();
        public readonly WeatherSystem Weather;
        public readonly Rng Rng;
        public readonly List<DayReport> History = new List<DayReport>();

        public DayReport Last = new DayReport();
        public string Message = "";
        public double SeasonGuests;
        public double SeasonRevenue;
        public double PeakGuests;
        public double LastDemand;
        public double LastCapacity;
        public double BestDayNet;
        public string UpcomingEventName
        {
            get
            {
                int daysUntil = 27 - (SeasonDay % 27);
                if (daysUntil == 0) daysUntil = 27;
                int eventIndex = (SeasonDay + daysUntil) / 27;
                return daysUntil <= 4 && !SeasonComplete ? EventNameForIndex(eventIndex - 1) : string.Empty;
            }
        }
        public int DaysUntilUpcomingEvent
        {
            get
            {
                int daysUntil = 27 - (SeasonDay % 27);
                return daysUntil == 0 ? 27 : daysUntil;
            }
        }

        /// <summary>Days until the next monthly board meeting opens on the next day tick.</summary>
        public int DaysUntilBoardMeeting
        {
            get
            {
                int month, dayOfMonth;
                MathUtil.SeasonDate(CalendarDay, out month, out dayOfMonth);
                return MathUtil.DaysInMonth(month) - dayOfMonth + 1;
            }
        }

        private int _nextRunId = 1;
        private int _nextLiftId = 1;
        private int _nextSnowCannonId = 1;
        private int _nextFacilityId = 1;
        private int _runNameIndex;
        private readonly Dictionary<int, bool> _preCloseLiftStates = new Dictionary<int, bool>();
        private readonly Dictionary<int, bool> _preCloseRunStates = new Dictionary<int, bool>();
        private readonly ResortSpatialIndex _spatial = new ResortSpatialIndex();
        private bool _spatialDirty = true;
        private readonly List<Run> _runQueryScratch = new List<Run>(16);
        private readonly List<Lift> _liftQueryScratch = new List<Lift>(16);

        /// <summary>Single command entry point for player actions.</summary>
        public readonly ResortCommandDispatcher Commands;

        public ResortSim(int seed = 20261201)
        {
            Rng = new Rng(seed);
            Weather = new WeatherSystem(seed);
            Cash = StartingCash;
            PeakCash = Cash;
            SeasonStartCash = Cash;
            SeasonStartReputation = Reputation;
            Weather.Advance(Day);
            Commands = new ResortCommandDispatcher(this);
        }

        public ResortSimState CaptureState()
        {
            return new ResortSimState
            {
                Cash = Cash, PeakCash = PeakCash, Day = Day, SeasonsCompleted = SeasonsCompleted, Bankruptcy = Bankruptcy,
                SeasonComplete = SeasonComplete, SeasonClosedByPlayer = SeasonClosedByPlayer,
                SeasonReviewPending = SeasonReviewPending, LastSeasonReview = LastSeasonReview,
                SeasonChallengeServedRun = SeasonChallengeServedRun,
                SeasonStartCash = SeasonStartCash, SeasonStartReputation = SeasonStartReputation,
                BestDayNet = BestDayNet, PeakSnowpackThisSeason = PeakSnowpackThisSeason, Reputation = Reputation, TicketPrice = TicketPrice,
                SeasonInvestment = SeasonInvestment, BestEventNet = BestEventNet, WorstEventNet = WorstEventNet,
                SeasonRunsBuilt = SeasonRunsBuilt, SeasonLiftsBuilt = SeasonLiftsBuilt, SeasonCannonsBuilt = SeasonCannonsBuilt,
                SeasonBestEvent = SeasonBestEvent, SeasonWorstEvent = SeasonWorstEvent,
                MarketingSpend = MarketingSpend, Staff = Staff, GroomerUnits = GroomerUnits,
                SnowmakingEnabled = SnowmakingEnabled, SnowpackCm = SnowpackCm, CalendarDay = CalendarDay,
                BoardMeetingPending = BoardMeetingPending, BoardMeetingMonth = BoardMeetingMonth,
                BoardGroomingLevel = BoardGroomingLevel, BoardSnowmakingLevel = BoardSnowmakingLevel,
                BoardLiftLevel = BoardLiftLevel, BoardStaffLevel = BoardStaffLevel,
                SnowmakingWaterM3 = SnowmakingWaterM3, SnowmakingWaterCapacityM3 = SnowmakingWaterCapacityM3,
                Runs = Runs.ToArray(), Lifts = Lifts.ToArray(), Facilities = Facilities.ToArray(),
                PreCloseLiftIds = CaptureLiftIds(),
                PreCloseLiftOpen = CaptureLiftStates(),
                PreCloseRunIds = CaptureRunIds(),
                PreCloseRunOpen = CaptureRunStates(),
                SnowCannons = SnowCannons.ToArray(), Loans = Loans.Loans.ToArray(), CreditScore = Loans.CreditScore,
                LoanMessage = Loans.Message, Stocks = Market.Stocks.ToArray(), Holdings = Market.Holdings.ToArray(),
                MarketNews = Market.LastNews, UnlockedTech = Tech.CaptureUnlocked(),
                ResearchingId = Tech.ResearchingId, ResearchDays = Tech.DaysRemaining, TechMessage = Tech.Message,
                StaffResearchOfferUsed = Tech.StaffResearchOfferUsed,
                Weather = CurrentWeather, Temperature = Temperature, RelativeHumidity = Weather.RelativeHumidity,
                WindSpeedKph = Weather.WindSpeedKph, FreshSnowCm = Weather.FreshSnowCm,
                Forecast = Weather.Forecast, WeatherRandom = Weather.CaptureRngState(), Random = Rng.CaptureState(),
                History = History.ToArray(), Last = Last, Message = Message, SeasonGuests = SeasonGuests,
                SeasonRevenue = SeasonRevenue, PeakGuests = PeakGuests, LastDemand = LastDemand,
                LastCapacity = LastCapacity
            };
        }

        public void RestoreState(ResortSimState state)
        {
            if (state == null)
                return;
            Cash = state.Cash; PeakCash = state.PeakCash; Day = Math.Max(1, state.Day); SeasonsCompleted = state.SeasonsCompleted;
            Bankruptcy = state.Bankruptcy; SeasonComplete = state.SeasonComplete; SeasonClosedByPlayer = state.SeasonClosedByPlayer;
            SeasonReviewPending = state.SeasonReviewPending;
            SeasonChallengeServedRun = state.SeasonChallengeServedRun;
            LastSeasonReview = state.LastSeasonReview ?? string.Empty; Reputation = state.Reputation;
            CalendarDay = state.CalendarDay > 0 ? state.CalendarDay : Math.Max(1, state.Day + state.SeasonsCompleted * 365);
            SnowpackCm = state.SnowpackCm > 0.0 ? state.SnowpackCm : 110.0;
            SnowmakingWaterCapacityM3 = state.SnowmakingWaterCapacityM3 > 0.0 ? state.SnowmakingWaterCapacityM3 : 3600.0;
            SnowmakingWaterM3 = state.SnowmakingWaterCapacityM3 > 0.0
                ? MathUtil.Clamp(state.SnowmakingWaterM3, 0.0, SnowmakingWaterCapacityM3) : 2600.0;
            TicketPrice = state.TicketPrice; MarketingSpend = state.MarketingSpend; Staff = state.Staff;
            GroomerUnits = state.GroomerUnits; SnowmakingEnabled = state.SnowmakingEnabled;
            BoardMeetingPending = state.BoardMeetingPending;
            BoardMeetingMonth = state.BoardMeetingMonth;
            BoardGroomingLevel = state.BoardGroomingLevel;
            BoardSnowmakingLevel = state.BoardSnowmakingLevel;
            BoardLiftLevel = state.BoardLiftLevel;
            BoardStaffLevel = state.BoardStaffLevel;
            Runs.Clear(); if (state.Runs != null) Runs.AddRange(state.Runs);
            for (int i = 0; i < Runs.Count; i++)
                if (Runs[i].SnowDepthCm <= 0.0) Runs[i].SnowDepthCm = 85.0;
            Lifts.Clear(); if (state.Lifts != null) Lifts.AddRange(state.Lifts);
            for (int i = 0; i < Lifts.Count; i++)
                LiftEngineering.Migrate(Lifts[i]);
            Facilities.Clear(); if (state.Facilities != null) Facilities.AddRange(state.Facilities);
            for (int i = 0; i < Facilities.Count; i++)
                if (Facilities[i] != null && Facilities[i].LifetimeRevenue < 0.0) Facilities[i].LifetimeRevenue = 0.0;
            RestoreOperationalStates(_preCloseLiftStates, state.PreCloseLiftIds, state.PreCloseLiftOpen);
            RestoreOperationalStates(_preCloseRunStates, state.PreCloseRunIds, state.PreCloseRunOpen);
            SnowCannons.Clear(); if (state.SnowCannons != null) SnowCannons.AddRange(state.SnowCannons);
            for (int i = 0; i < SnowCannons.Count; i++)
            {
                SnowCannon cannon = SnowCannons[i];
                // Older saves only stored the shared cannon fields; keep their historic reach and stock.
                if (cannon.CoverageRangeM <= 0.0) cannon.CoverageRangeM = 105.0;
                if (cannon.SnowStockCm < 0.0) cannon.SnowStockCm = 0.0;
            }
            _nextRunId = 1; for (int i = 0; i < Runs.Count; i++) _nextRunId = Math.Max(_nextRunId, Runs[i].Id + 1);
            _nextLiftId = 1; for (int i = 0; i < Lifts.Count; i++) _nextLiftId = Math.Max(_nextLiftId, Lifts[i].Id + 1);
            _nextSnowCannonId = 1; for (int i = 0; i < SnowCannons.Count; i++) _nextSnowCannonId = Math.Max(_nextSnowCannonId, SnowCannons[i].Id + 1);
            _nextFacilityId = 1; for (int i = 0; i < Facilities.Count; i++) if (Facilities[i] != null) _nextFacilityId = Math.Max(_nextFacilityId, Facilities[i].Id + 1);
            _runNameIndex = Runs.Count;
            _spatialDirty = true;
            Loans.RestoreState(state.Loans, state.CreditScore, state.LoanMessage);
            Market.Stocks.Clear(); if (state.Stocks != null) Market.Stocks.AddRange(state.Stocks);
            Market.Holdings.Clear(); if (state.Holdings != null) Market.Holdings.AddRange(state.Holdings);
            Market.LastNews = state.MarketNews ?? string.Empty;
            Tech.RestoreState(state.UnlockedTech, state.ResearchingId, state.ResearchDays, state.TechMessage, state.StaffResearchOfferUsed);
            Weather.Restore(state.Weather, state.Temperature, state.RelativeHumidity, state.WindSpeedKph,
                state.FreshSnowCm, state.Forecast, state.WeatherRandom);
            Rng.RestoreState(state.Random);
            History.Clear(); if (state.History != null) History.AddRange(state.History);
            Last = state.Last ?? new DayReport(); Message = state.Message ?? string.Empty;
            SeasonGuests = state.SeasonGuests; SeasonRevenue = state.SeasonRevenue;
            PeakGuests = state.PeakGuests; LastDemand = state.LastDemand; LastCapacity = state.LastCapacity;
            SeasonStartCash = state.SeasonStartCash > 0.0 ? state.SeasonStartCash : Cash;
            SeasonStartReputation = state.SeasonStartReputation > 0.0 ? state.SeasonStartReputation : Reputation;
            BestDayNet = state.BestDayNet;
            SeasonInvestment = state.SeasonInvestment;
            SeasonRunsBuilt = state.SeasonRunsBuilt;
            SeasonLiftsBuilt = state.SeasonLiftsBuilt;
            SeasonCannonsBuilt = state.SeasonCannonsBuilt;
            BestEventNet = state.BestEventNet;
            WorstEventNet = state.WorstEventNet;
            SeasonBestEvent = state.SeasonBestEvent ?? string.Empty;
            SeasonWorstEvent = state.SeasonWorstEvent ?? string.Empty;
            PeakSnowpackThisSeason = state.PeakSnowpackThisSeason > 0.0 ? state.PeakSnowpackThisSeason : SnowpackCm;
        }

        private int[] CaptureLiftIds()
        {
            List<int> ids = new List<int>();
            for (int i = 0; i < Lifts.Count; i++) if (_preCloseLiftStates.ContainsKey(Lifts[i].Id)) ids.Add(Lifts[i].Id);
            return ids.ToArray();
        }

        private bool[] CaptureLiftStates()
        {
            List<bool> states = new List<bool>();
            for (int i = 0; i < Lifts.Count; i++)
                if (_preCloseLiftStates.TryGetValue(Lifts[i].Id, out bool wasOpen)) states.Add(wasOpen);
            return states.ToArray();
        }

        private int[] CaptureRunIds()
        {
            List<int> ids = new List<int>();
            for (int i = 0; i < Runs.Count; i++) if (_preCloseRunStates.ContainsKey(Runs[i].Id)) ids.Add(Runs[i].Id);
            return ids.ToArray();
        }

        private bool[] CaptureRunStates()
        {
            List<bool> states = new List<bool>();
            for (int i = 0; i < Runs.Count; i++)
                if (_preCloseRunStates.TryGetValue(Runs[i].Id, out bool wasOpen)) states.Add(wasOpen);
            return states.ToArray();
        }

        private static void RestoreOperationalStates(Dictionary<int, bool> target, int[] ids, bool[] states)
        {
            target.Clear();
            if (ids == null || states == null) return;
            int count = Math.Min(ids.Length, states.Length);
            for (int i = 0; i < count; i++) target[ids[i]] = states[i];
        }

        public WeatherKind CurrentWeather
        {
            get { return Weather.Current; }
        }

        public double Temperature
        {
            get { return Weather.Temperature; }
        }

        public double FreshSnowCm
        {
            get { return Weather.FreshSnowCm; }
        }

        public int Month
        {
            get
            {
                int month, dayOfMonth;
                MathUtil.SeasonDate(CalendarDay, out month, out dayOfMonth);
                return month;
            }
        }

        public int SeasonDay
        {
            get { return ((Math.Max(1, CalendarDay) - 1) % 365) + 1; }
        }

        public int DayOfYear
        {
            get
            {
                int month, dayOfMonth;
                MathUtil.SeasonDate(CalendarDay, out month, out dayOfMonth);
                int ordinal = dayOfMonth;
                for (int i = 1; i < month; i++) ordinal += MathUtil.DaysInMonth(i);
                return ordinal;
            }
        }

        public int WeekOfYear
        {
            get { return (DayOfYear - 1) / 7 + 1; }
        }

        public int CalendarYear
        {
            get { return (Math.Max(1, CalendarDay) - 1) / 365 + 1; }
        }

        public string SeasonName
        {
            get
            {
                if (Month == 12 || Month <= 2) return "WINTER";
                if (Month <= 5) return "SPRING";
                if (Month <= 8) return "SUMMER";
                return "AUTUMN";
            }
        }

        public double SeasonalSnowCoverage
        {
            get
            {
                int day = SeasonDay;
                double seasonal;
                if (day < 15) seasonal = MathUtil.Lerp(0.15, 0.9, (day - 1) / 14.0);
                else if (day < 91) seasonal = 1.0;
                else if (day < 151) seasonal = MathUtil.Lerp(1.0, 0.0, (day - 91) / 60.0);
                else if (day < 335) seasonal = 0.0;
                else seasonal = MathUtil.Lerp(0.0, 0.75, (day - 335) / 30.0);
                double pack = MathUtil.Clamp(SnowpackCm / 90.0, 0.0, 1.0);
                return MathUtil.Clamp(seasonal * pack, 0.0, 1.0);
            }
        }

        public int CurrentChallengeId { get { return SeasonsCompleted % 4; } }

        public string CurrentChallengeName
        {
            get
            {
                switch (CurrentChallengeId)
                {
                    case 0: return "OPENING WINTER";
                    case 1: return "POWDER STEWARD";
                    case 2: return "GUEST FAVORITE";
                    default: return "BALANCED BOOKS";
                }
            }
        }

        public string CurrentChallengeGoal
        {
            get
            {
                switch (CurrentChallengeId)
                {
                    case 0: return "Build a third trail and make sure a lift serves it.";
                    case 1: return "Finish with average trail quality at 74 or better.";
                    case 2: return "Reach 68 reputation and welcome 10,000 guests.";
                    default: return "End the season with more cash than you started with.";
                }
            }
        }

        public string CurrentChallengeAdvice
        {
            get
            {
                switch (CurrentChallengeId)
                {
                    case 0:
                        if (Runs.Count < 3) return "Next: build one more trail; then check that an open lift reaches its top.";
                        if (!SeasonChallengeServedRun) return "Next: open a lift that reaches the third trail's top while the run has snow.";
                        return "Third trail built and lift-served. The opening challenge is secured; keep the mountain ready for guests.";
                    case 1:
                        return AverageSnowQuality < 74.0
                            ? "Next: groom the lowest quality open runs; snowfall and snowmaking help protect their surface."
                            : "Quality target reached. Keep grooming through the last calendar day to retain it.";
                    case 2:
                        if (Reputation < 68.0) return "Next: raise satisfaction with quality, varied terrain, fair pricing, and short queues.";
                        if (SeasonGuests < 10000.0) return "Next: reputation is ready; grow attendance with open trails, lift seats, and focused marketing.";
                        return "Both targets reached. Maintain the guest experience to lock in the year-end award.";
                    default:
                        return Cash < SeasonStartCash
                            ? "Next: close the cash gap with profitable days; defer upkeep-heavy investments until demand supports them."
                            : "Cash target reached. Avoid an oversized investment before the year closes.";
                }
            }
        }

        public bool CurrentChallengeComplete
        {
            get
            {
                switch (CurrentChallengeId)
                {
                    case 0: return Runs.Count >= 3 && SeasonChallengeServedRun;
                    case 1: return AverageSnowQuality >= 74.0;
                    case 2: return Reputation >= 68.0 && SeasonGuests >= 10000.0;
                    default: return Cash >= SeasonStartCash;
                }
            }
        }

        public double ChallengeProgress
        {
            get
            {
                switch (CurrentChallengeId)
                {
                    case 0: return MathUtil.Clamp((Runs.Count >= 3 ? 0.5 : Runs.Count / 6.0) + (SeasonChallengeServedRun ? 0.5 : 0.0), 0.0, 1.0);
                    case 1: return MathUtil.Clamp(AverageSnowQuality / 74.0, 0.0, 1.0);
                    case 2: return Math.Min(MathUtil.Clamp(Reputation / 68.0, 0.0, 1.0), MathUtil.Clamp(SeasonGuests / 10000.0, 0.0, 1.0));
                    default: return Cash >= SeasonStartCash ? 1.0 : MathUtil.Clamp(1.0 + (Cash - SeasonStartCash) / 250000.0, 0.0, 0.99);
                }
            }
        }

        public string DateText
        {
            get
            {
                int month, dayOfMonth;
                MathUtil.SeasonDate(CalendarDay, out month, out dayOfMonth);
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
                    if (Facilities[i] != null)
                        total += FacilitySpec.Get(Facilities[i].Kind).BuildCost * 0.5;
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
                for (int i = 0; i < Facilities.Count; i++)
                    if (Facilities[i] != null)
                        required += FacilitySpec.Get(Facilities[i].Kind).StaffRequired;
                required += (GroomerUnits + Tech.ExtraGroomers) * 2;
                return Math.Max(1, required - Tech.RequiredStaffDiscount);
            }
        }

        public double StaffingRatio
        {
            get
            {
                if (Staff <= 0)
                    return 0.0;
                double ratio = MathUtil.Clamp((double)Staff / Math.Max(1, RequiredStaff), 0.25, 1.25);
                return MathUtil.Clamp(ratio * (1.0 + BoardStaffLevel * 0.04 + Tech.StaffEfficiencyBonus), 0.25, 1.25);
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
                SnowQuality = free ? 92.0 : 88.0,
                SnowDepthCm = 90.0
            };
            Runs.Add(run);
            _spatialDirty = true;
            if (!free) SeasonRunsBuilt++;
            if (!free)
            {
                SeasonInvestment += cost;
                Message = "Opened " + run.Name + " for " + LoanBook.FormatMoney(cost) +
                    ". Connect a lift within 140 m of the trail top to serve guests.";
            }
            return true;
        }

        /// <summary>
        /// Creates a lift that already existed on the mountain before the season began.
        /// Unlike TryBuildLift this skips research and cash checks, so a full real-world
        /// lift network can be seeded without granting the player those unlocks.
        /// </summary>
        public Lift SeedLift(LiftKind kind, string name, float baseX, float baseZ, float topX, float topZ,
            double lengthM, double verticalM)
        {
            Lift lift = new Lift
            {
                Id = _nextLiftId++,
                Name = name,
                Kind = kind,
                BaseX = baseX,
                BaseZ = baseZ,
                TopX = topX,
                TopZ = topZ,
                LengthM = lengthM,
                VerticalM = verticalM,
                IsOpen = true
            };
            LiftEngineering.Initialize(lift, Day);
            Lifts.Add(lift);
            _spatialDirty = true;
            return lift;
        }

        /// <summary>Creates a named piste already cut into the mountain before day one.</summary>
        public Run SeedRun(string name, float topX, float topZ, float bottomX, float bottomZ,
            double lengthM, double verticalM, double steepDeg, double averagePitchPercent,
            double steepest30mPitchPercent)
        {
            Run run = new Run
            {
                Id = _nextRunId++,
                Name = name,
                TopX = topX,
                TopZ = topZ,
                BottomX = bottomX,
                BottomZ = bottomZ,
                LengthM = lengthM,
                VerticalM = verticalM,
                SteepnessDeg = steepDeg,
                AveragePitchPercent = averagePitchPercent,
                Steepest30mPitchPercent = steepest30mPitchPercent,
                SnowQuality = 94.0,
                SnowDepthCm = 115.0,
                Surface = SnowSurface.Powder,
                LastGroomedDay = -1
            };
            Runs.Add(run);
            _spatialDirty = true;
            return run;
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
            LiftEngineering.Initialize(lift, Day);
            Lifts.Add(lift);
            _spatialDirty = true;
            if (!free) SeasonLiftsBuilt++;
            if (!free) SeasonInvestment += cost;
            double addedDailyCapacity = LiftEngineering.ProjectedDailySeats(kind, StaffingRatio, Tech.LiftThroughputBonus, OperatingHours);
            Message = "Built " + lift.Name + " for " + LoanBook.FormatMoney(cost) + " · " + lift.TowerCount + " towers · " +
                lift.CarriersOnLine + " carriers · " + lift.RideTimeMinutes.ToString("0.0") + " min ride" +
                ". Adds about " + Math.Round(addedDailyCapacity).ToString("N0") + " daily lift seats; upkeep " +
                LoanBook.FormatMoney(lift.DailyUpkeep * Tech.UpkeepMultiplier) + "/day plus power.";
            return true;
        }

        public bool RollbackLiftBuild(int liftId)
        {
            for (int i = 0; i < Lifts.Count; i++)
            {
                Lift lift = Lifts[i];
                if (lift.Id != liftId)
                    continue;
                double cost = lift.Spec.BuildCost(lift.LengthM);
                Cash += cost;
                if (SeasonLiftsBuilt > 0)
                {
                    SeasonLiftsBuilt--;
                    SeasonInvestment = Math.Max(0.0, SeasonInvestment - cost);
                }
                Lifts.RemoveAt(i);
                _spatialDirty = true;
                UpdateServedRuns();
                Message = lift.Name + " was removed after a construction error. " + LoanBook.FormatMoney(cost) + " was refunded.";
                return true;
            }
            return false;
        }

        public bool TryBuildSnowCannon(float x, float z, bool free, out SnowCannon cannon, out string error)
        {
            return TryBuildSnowCannon(x, z, SnowGunType.Lance, free, out cannon, out error);
        }

        public bool TryBuildSnowCannon(float x, float z, SnowGunType type, bool free, out SnowCannon cannon, out string error)
        {
            cannon = null;
            if (!CanPlaceSnowCannon(x, z, type, free, out error))
                return false;
            cannon = AddSnowCannon(x, z, type, free);
            return true;
        }

        private SnowCannon AddSnowCannon(float x, float z, SnowGunType type, bool free)
        {
            SnowGunSpec spec = SnowGunSpec.Get(type);
            if (!free)
                Cash -= spec.BuildCost;
            // Show a small fresh fan immediately; the next overnight grooming pass
            // moves it to the connected run and flattens it into the piste.
            SnowCannon cannon = new SnowCannon
            {
                Id = _nextSnowCannonId++, X = x, Z = z, Type = type,
                CoverageRangeM = spec.CoverageRangeM, SnowStockCm = spec.MaxSnowStockCm * 0.12
            };
            SnowCannons.Add(cannon);
            if (!free)
            {
                SeasonCannonsBuilt++;
                SeasonInvestment += spec.BuildCost;
            }
            Message = "Installed " + spec.Name.ToLowerInvariant() + " " + cannon.Id + ".";
            return cannon;
        }

        public bool CanPlaceSnowCannon(float x, float z, bool free, out string error)
        {
            return CanPlaceSnowCannon(x, z, SnowGunType.Lance, free, out error);
        }

        public bool CanPlaceSnowCannon(float x, float z, SnowGunType type, bool free, out string error)
        {
            SnowGunSpec spec = SnowGunSpec.Get(type);
            error = null;
            if (!Tech.CanBuildSnowGun(type))
            {
                error = type == SnowGunType.Lance && Tech.SnowmakingUnlocked
                    ? "Research Snow Lances first in the Research tab."
                    : "Research Snow Cannons first in the Research tab.";
                return false;
            }
            if (!CanPlaceSnowCannonAt(x, z, spec, out error))
                return false;
            if (!free && Cash < spec.BuildCost)
            {
                error = "Need " + LoanBook.FormatMoney(spec.BuildCost) + " for a " + spec.Name.ToLowerInvariant() + ".";
                return false;
            }
            return true;
        }

        private bool CanPlaceSnowCannonAt(float x, float z, SnowGunSpec spec, out string error)
        {
            error = null;
            if (FindNearestRun(new SnowCannon { X = x, Z = z, CoverageRangeM = spec.CoverageRangeM }, null) == null)
            {
                error = "Place the " + spec.Name.ToLowerInvariant() + " within " + Math.Round(spec.CoverageRangeM) + " m of an open trail.";
                return false;
            }
            return true;
        }

        /// <summary>The board funds this machine directly; AcceptBoardUpgrade unlocks Snowmaking after it is placed.</summary>
        private bool TryInstallBoardSnowCannon(float x, float z, SnowGunType type, out SnowCannon cannon, out string error)
        {
            cannon = null;
            if (!CanPlaceSnowCannonAt(x, z, SnowGunSpec.Get(type), out error))
                return false;
            cannon = AddSnowCannon(x, z, type, true);
            return true;
        }

        public bool TryRemoveLift(int liftId, out string error)
        {
            error = null;
            for (int i = 0; i < Lifts.Count; i++)
            {
                if (Lifts[i].Id != liftId)
                    continue;
                Cash += Lifts[i].ScrapValue;
                Message = "Scrapped " + Lifts[i].Name + " for " + LoanBook.FormatMoney(Lifts[i].ScrapValue) + ".";
                Lifts.RemoveAt(i);
                _spatialDirty = true;
                UpdateServedRuns();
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
                _spatialDirty = true;
                UpdateServedRuns();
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
                double cost = LiftEngineering.OverhaulCost(lift);
                if (lift.MechanicalCondition > 0.985 && !lift.ServiceDue)
                {
                    error = "That lift is in good shape.";
                    return false;
                }
                if (Cash < cost)
                {
                    error = "A full overhaul costs " + LoanBook.FormatMoney(cost) + ".";
                    return false;
                }
                Cash -= cost;
                SeasonInvestment += cost;
                LiftEngineering.Overhaul(lift, Day, "Serviced all assemblies for " + LoanBook.FormatMoney(cost) + ".");
                Message = "Overhauled " + lift.Name + " for " + LoanBook.FormatMoney(cost) +
                    ". Every assembly reset; next service in " + lift.ServiceIntervalDays + " days.";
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
                run.LastGroomedDay = Day;
                run.Surface = SnowSurfaceModel.Classify(run, Weather.Current, Weather.Temperature, Day);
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

        public void PrepareBoardMeeting()
        {
            // Never open the board meeting behind the season review; StartNextSeason opens it.
            if (BoardMeetingPending || SeasonReviewPending)
                return;
            BoardMeetingMonth = Month;
            BoardMeetingPending = Staff > 0;
            if (BoardMeetingPending)
                Message = "Board room meeting opened. " + Staff + " C-class staff members are presenting three proposals.";
        }

        public void DeclineBoardMeeting()
        {
            if (!BoardMeetingPending)
                return;
            BoardMeetingPending = false;
            BoardMeetingMonth = 0;
            Message = "Board proposals declined until next month.";
        }

        public bool AcceptBoardUpgrade(string projectId)
        {
            if (!BoardMeetingPending)
                return false;

            string error;
            bool accepted;
            switch (projectId)
            {
                case "new_lift":
                    accepted = TryBuildLift(LiftKind.Chair4, 10f, 180f, -318f, -347f,
                        980.0, 152.0, true, out Lift lift, out error);
                    if (accepted)
                        Message = "Board approved: C-class staff funded the construction of " + lift.Name + ".";
                    break;
                case "new_run":
                    accepted = TryBuildRun(-318f, -347f, -95f, 160f,
                        980.0, 152.0, 22.0, true, out Run run, out error);
                    if (accepted)
                        Message = "Board approved: C-class staff opened " + run.Name + ", a new groomed piste.";
                    break;
                case "snow_cannons":
                    {
                        accepted = TryInstallBoardSnowCannon(-25f, 55f, SnowGunType.FanGun,
                            out SnowCannon cannon, out error);
                        // Some layouts have no open run near the fixed board spot; use the middle
                        // of an open run instead so every mountain can host the funded machine.
                        for (int i = 0; i < Runs.Count && !accepted; i++)
                        {
                            Run openRun = Runs[i];
                            if (!openRun.IsOpen)
                                continue;
                            float cannonX = (float)((openRun.TopX + openRun.BottomX) * 0.5);
                            float cannonZ = (float)((openRun.TopZ + openRun.BottomZ) * 0.5);
                            accepted = TryInstallBoardSnowCannon(cannonX, cannonZ, SnowGunType.FanGun,
                                out cannon, out error);
                        }
                        if (accepted)
                        {
                            bool snowmakingWasOpen = Tech.SnowmakingUnlocked;
                            if (!snowmakingWasOpen)
                                Tech.Unlock("snowmaking");
                            Message = snowmakingWasOpen
                                ? "Board approved: C-class staff installed a new snowmaking machine."
                                : "Board approved: C-class staff opened snowmaking and installed a new fan gun.";
                        }
                        break;
                    }
                default:
                    return false;
            }

            if (!accepted)
            {
                Message = error;
                return false;
            }

            BoardMeetingPending = false;
            BoardMeetingMonth = 0;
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

        // ---- Guest-service facilities ---------------------------------------

        public bool HasFacility(FacilityKind kind)
        {
            for (int i = 0; i < Facilities.Count; i++)
                if (Facilities[i] != null && Facilities[i].Kind == kind)
                    return true;
            return false;
        }

        public Facility FindFacility(FacilityKind kind)
        {
            for (int i = 0; i < Facilities.Count; i++)
                if (Facilities[i] != null && Facilities[i].Kind == kind)
                    return Facilities[i];
            return null;
        }

        /// <summary>Opens one guest-service building once its research is owned.</summary>
        public bool TryBuildFacility(FacilityKind kind, out Facility facility, out string error)
        {
            facility = null;
            error = null;
            FacilitySpec spec = FacilitySpec.Get(kind);
            if (Bankruptcy)
            {
                error = "The resort is bankrupt and cannot open new buildings.";
                return false;
            }
            if (HasFacility(kind))
            {
                error = spec.Name + " is already open.";
                return false;
            }
            if (!Tech.Has(spec.TechId))
            {
                TechNode node = Tech.Find(spec.TechId);
                error = "Research " + (node != null ? node.Name : spec.TechId) + " before opening the " + spec.Name + ".";
                return false;
            }
            if (Cash < spec.BuildCost)
            {
                error = "Need " + LoanBook.FormatMoney(spec.BuildCost) + " to open the " + spec.Name + ".";
                return false;
            }
            Cash -= spec.BuildCost;
            SeasonInvestment += spec.BuildCost;
            facility = new Facility
            {
                Id = _nextFacilityId++,
                Kind = kind,
                BuiltDay = Day
            };
            Facilities.Add(facility);
            Message = "Opened " + spec.Name + " for " + LoanBook.FormatMoney(spec.BuildCost) +
                ". Adds up to " + LoanBook.FormatMoney(spec.RevenuePerGuest) + " per guest, needs " +
                spec.StaffRequired + " staff, and costs " + LoanBook.FormatMoney(spec.DailyUpkeep * Tech.UpkeepMultiplier) + "/day.";
            return true;
        }

        public bool TryStartResearch(string nodeId, out string error)
        {
            error = null;
            TechNode node = Tech.Find(nodeId);
            if (!Tech.CanStart(node, out error))
                return false;
            if (Cash < node.Cost)
            {
                error = node.Name + " costs " + LoanBook.FormatMoney(node.Cost) + " to develop.";
                return false;
            }
            Cash -= node.Cost;
            Tech.Begin(node, out error);
            Message = "Research started: " + node.Name + " (" + node.Days + " days).";
            return true;
        }

        /// <summary>The C-class staff perk: one researchable node shipped immediately for no cash or time.</summary>
        public bool TryUseStaffResearchOffer(string nodeId, out string error)
        {
            TechNode node = Tech.Find(nodeId);
            if (!Tech.ImplementWithStaffOffer(node, out error))
                return false;
            Message = "C-class staff implemented " + node.Name + ". No cash or research days spent.";
            return true;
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
            if (!Loans.TryBorrow(bank, amount, termDays, Tech.InterestDiscount, Tech.CreditLimitBonus, out loan, out error))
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

        /// <summary>True while the calendar must not advance: bankruptcy, season review or an open board meeting.</summary>
        public bool CalendarPaused
        {
            get { return Bankruptcy || SeasonReviewPending || BoardMeetingPending; }
        }

        public void Tick()
        {
            if (CalendarPaused)
                return;

            // Off-season days still advance weather and the calendar, but the resort
            // is closed: operating bills and debt service wait until it reopens.
            bool offSeasonDay = SeasonComplete;
            int previousSeasonDay = SeasonDay;
            int previousMonth = Month;
            double previousSnowpack = SnowpackCm;
            double previousReputation = Reputation;
            double previousChallengeProgress = ChallengeProgress;
            Day++;
            CalendarDay++;
            Weather.Advance(CalendarDay);
            SnowmakingWaterM3 = Math.Min(SnowmakingWaterCapacityM3, SnowmakingWaterM3 + DailyWaterRefillM3);
            SnowmakingWaterUsedTodayM3 = 0.0;
            SnowmakingProducedTodayCm = 0.0;
            SnowmakingMachinesOperatingToday = 0;
            Message = "";

            string eventName;
            double eventDemandFactor, eventCapacityFactor, eventCost, eventRevenue;
            if (offSeasonDay)
            {
                eventName = null;
                eventDemandFactor = 1.0;
                eventCapacityFactor = 1.0;
                eventCost = 0.0;
                eventRevenue = 0.0;
            }
            else
            {
                RollResortEvent(out eventName, out eventDemandFactor, out eventCapacityFactor, out eventCost, out eventRevenue);
                eventCost *= Tech.EventCostMultiplier;
                eventRevenue *= Tech.EventRevenueMultiplier;
            }
            ApplyNaturalSnowfallAndMelt();
            PeakSnowpackThisSeason = Math.Max(PeakSnowpackThisSeason, SnowpackCm);

            // Overnight pass first: wind holds, breakdowns, component wear, energy and the
            // service clock. The resulting hourly capacities drive today's guest ceiling.
            double hours = OperatingHours;
            double liftEmergencyCost = 0.0;
            LiftOperationsResult[] liftOps = new LiftOperationsResult[Lifts.Count];
            double[] liftHourlyCapacity = new double[Lifts.Count];
            for (int i = 0; i < Lifts.Count; i++)
            {
                liftOps[i] = LiftEngineering.PrepareDay(Lifts[i], Day, Weather.WindSpeedKph, StaffingRatio,
                    Tech.LiftThroughputBonus, hours, !offSeasonDay, Rng,
                    Tech.BreakdownRiskMultiplier, Tech.EmergencyCostMultiplier, Tech.LiftEnergyCostMultiplier);
                liftHourlyCapacity[i] = liftOps[i].HourlyCapacity * (1.0 + BoardLiftLevel * 0.05);
                liftEmergencyCost += liftOps[i].EmergencyCost;
            }

            UpdateServedRuns();

            double groomingCost;
            int groomedCount;
            GroomRuns(out groomingCost, out groomedCount);

            // Groomers flatten the previous day's deposits at the overnight boundary.
            SpreadSnowmakingPiles();
            double snowCost = Snowmaking();
            PeakSnowpackThisSeason = Math.Max(PeakSnowpackThisSeason, SnowpackCm);

            double qualitySum = 0.0;
            int servedCount = 0;
            for (int i = 0; i < Runs.Count; i++)
            {
                if (Runs[i].Served && Runs[i].IsOpen && Runs[i].SnowQuality > 25.0 && Runs[i].SnowDepthCm >= 24.0)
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
            if (difficultyBands > 1)
                appeal *= 1.0 + 0.09 * (difficultyBands - 1);

            double priceFactor = Math.Pow(85.0 / Math.Max(25.0, TicketPrice), Tech.Elasticity);
            double reputationFactor = 0.45 + Reputation / 100.0;
            double weatherFactor = WeatherSystem.DemandFactor(Weather.Current);
            double marketingFactor = 1.0 + (MarketingSpend / 3000.0) * 0.42 * Tech.MarketingEfficiency;
            marketingFactor = Math.Min(marketingFactor, Tech.MarketingCap);

            // Visitor groups respond to the served trail mix, price and existing amenities.
            int greenRuns = 0, blueRuns = 0, expertRuns = 0;
            for (int i = 0; i < Runs.Count; i++)
            {
                Run run = Runs[i];
                if (!run.IsOpen || !run.Served || run.SnowDepthCm < 24.0 || run.SnowQuality < 18.0) continue;
                if (run.Difficulty < 0.25) greenRuns++;
                else if (run.Difficulty < 0.55) blueRuns++;
                else expertRuns++;
            }
            double priceValue = MathUtil.Clamp(1.0 - Math.Max(0.0, TicketPrice - 70.0) / 150.0, 0.28, 1.0);
            double beginnerService = MathUtil.Clamp((greenRuns + blueRuns * 0.45) / 2.0, 0.0, 1.0) * 0.62 + priceValue * 0.16 + (Tech.Has("brand") ? 0.08 : 0.0) + (Tech.Has("skischool") ? 0.14 : 0.0) + Tech.BeginnerServiceBonus;
            double familyService = MathUtil.Clamp((greenRuns + blueRuns * 0.35) / 2.0, 0.0, 1.0) * 0.56 + priceValue * 0.16 + (Tech.Has("brand") ? 0.10 : 0.0) + (Tech.Has("park") ? 0.06 : 0.0) + (Tech.Has("rental") ? 0.12 : 0.0) + Tech.FamilyServiceBonus;
            double expertService = MathUtil.Clamp((expertRuns + blueRuns * 0.55) / 2.0, 0.0, 1.0) * 0.78 + MathUtil.Clamp((averageQuality - 45.0) / 55.0, 0.0, 1.0) * 0.22;
            double visitorAppeal = 0.42 * (0.58 + 0.72 * beginnerService) + 0.33 * (0.58 + 0.72 * familyService) + 0.25 * (0.58 + 0.72 * expertService);

            double demand = SeasonComplete ? 0.0
                : 0.215 * appeal * priceFactor * reputationFactor * weatherFactor * marketingFactor * eventDemandFactor * visitorAppeal;

            double capacity = 0.0;
            for (int i = 0; i < Lifts.Count; i++)
                capacity += liftHourlyCapacity[i] * hours;

            capacity *= eventCapacityFactor;
            double guests = Math.Min(demand, capacity);
            LastDemand = demand;
            LastCapacity = capacity;
            double queueRatio = capacity > 1.0 ? demand / capacity : 0.0;

            // Split the day's skiers across the lifts that made the seats available, then
            // record each lift's queue, wait, ridership and trips for the inspector.
            double liftRiders = 0.0, liftQueuePeak = 0.0, liftWaitWeighted = 0.0, liftDowntime = 0.0, liftTrips = 0.0;
            int liftBreakdowns = 0, liftsWindHeld = 0;
            for (int i = 0; i < Lifts.Count; i++)
            {
                Lift lift = Lifts[i];
                double share = capacity > 0.001 ? liftHourlyCapacity[i] * hours * eventCapacityFactor / capacity : 0.0;
                double assignedDemand = demand * share;
                double assignedRiders = guests * share;
                LiftEngineering.RecordTraffic(lift, assignedRiders, assignedDemand,
                    liftHourlyCapacity[i] * eventCapacityFactor, hours);
                liftRiders += assignedRiders;
                liftQueuePeak += lift.PeakQueue;
                liftWaitWeighted += lift.WaitMinutes * Math.Max(1.0, assignedRiders);
                liftDowntime += lift.DowntimeMinutes;
                liftTrips += assignedRiders / Math.Max(1, lift.Spec.SeatsPerCarrier);
                if (liftOps[i] != null && liftOps[i].Breakdown)
                    liftBreakdowns++;
                if (lift.WindHold)
                    liftsWindHeld++;
            }
            double liftWaitAverage = liftRiders > 0.01 ? liftWaitWeighted / liftRiders : 0.0;

            double ticketRevenue = guests * TicketPrice;
            double ancillaryPerGuest = Tech.AncillaryPerGuest * (0.72 + 0.0055 * averageQuality) * weatherFactor;
            if (Weather.Current == WeatherKind.Storm)
                ancillaryPerGuest *= 1.15; // people stay inside and buy cocoa
            double visitorSpendFactor = 0.42 * (0.96 + beginnerService * 0.08) + 0.33 * (1.02 + familyService * 0.12) + 0.25 * (0.98 + expertService * 0.16);
            double ancillary = guests * ancillaryPerGuest * visitorSpendFactor + eventRevenue;

            // Guest-service buildings earn per visitor when staffed and stay closed for bills
            // in the off-season, like the lifts and the grooming fleet.
            double facilityRevenue = 0.0;
            double facilityCost = 0.0;
            double facilityStaffFactor = 0.72 + 0.28 * MathUtil.Clamp(StaffingRatio, 0.0, 1.0);
            for (int i = 0; i < Facilities.Count; i++)
            {
                Facility facility = Facilities[i];
                if (facility == null)
                    continue;
                FacilitySpec facilitySpec = FacilitySpec.Get(facility.Kind);
                double earned = offSeasonDay ? 0.0 : guests * facilitySpec.RevenuePerGuest * facilityStaffFactor;
                double upkeep = offSeasonDay ? 0.0 : facilitySpec.DailyUpkeep * Tech.UpkeepMultiplier;
                facility.RevenueYesterday = earned;
                facility.UpkeepYesterday = upkeep;
                facility.LifetimeRevenue += earned;
                facilityRevenue += earned;
                facilityCost += upkeep;
            }

            double staffCost = offSeasonDay ? 0.0 : Staff * StaffDailyWage * Tech.StaffWageMultiplier;
            double liftCost = 0.0;
            double sumLiftEnergyCost = 0.0;
            if (!offSeasonDay)
            {
                for (int i = 0; i < Lifts.Count; i++)
                {
                    liftCost += Lifts[i].DailyUpkeep * Tech.UpkeepMultiplier + Lifts[i].EnergyCostYesterday;
                    sumLiftEnergyCost += Lifts[i].EnergyCostYesterday;
                }
                liftCost += liftEmergencyCost;
            }
            double marketingCost = offSeasonDay ? 0.0 : MarketingSpend;

            double interest = offSeasonDay ? 0.0 : Loans.AccrueInterest();

            double principalPaid = 0.0;
            if (!offSeasonDay && Day % 30 == 0 && Loans.Loans.Count > 0)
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

            double reserveYield = Math.Max(0.0, Cash) * Tech.CashYieldRate / 365.0;
            double net = ticketRevenue + ancillary + facilityRevenue + reserveYield - staffCost - liftCost - facilityCost - groomingCost - snowCost - eventCost - marketingCost - interest;
            Cash += net;

            // Distribute today's skier visits through the guest-flow network model:
            // visits follow snow quality, surface, appeal and pitch fit across the
            // open, lift-served trail network instead of an equal split.
            double totalFlowWeight = GuestFlowModel.TotalWeight(Runs);
            for (int i = 0; i < Runs.Count; i++)
            {
                Run run = Runs[i];
                double visits = GuestFlowModel.AllocateVisits(run, guests, totalFlowWeight);
                run.VisitsYesterday = visits;
                if (visits > 0.0)
                    run.LifetimeVisits += visits;
            }

            double visitorService = 0.42 * beginnerService + 0.33 * familyService + 0.25 * expertService;
            double satisfactionTarget = 42.0
                + 0.42 * (averageQuality - 50.0)
                + 32.0 * (1.0 - MathUtil.Clamp(queueRatio, 0.0, 1.0))
                - 20.0 * Math.Max(0.0, (TicketPrice - 85.0) / 85.0)
                + (Tech.Has("brand") ? 3.0 : 0.0)
                + (Tech.Has("park") ? 3.0 : 0.0)
                + Tech.SatisfactionBonus
                + Math.Min(10.0, SkiableRuns * 2.5)
                + Math.Min(8.0, Facilities.Count * 1.5)
                + (visitorService - 0.55) * 13.0
                - (StaffingRatio < 0.85 ? 8.0 : 0.0)
                - (AverageLiftCondition < 0.55 ? 7.0 : 0.0)
                - Math.Min(6.0, Math.Max(0.0, liftWaitAverage - 12.0) * 0.22)
                - Math.Min(5.0, liftDowntime / 60.0 * 0.8);
            double satisfaction = SeasonComplete ? Reputation : MathUtil.Clamp(satisfactionTarget, 0.0, 100.0);
            double repBlend = 0.12 * Tech.ReputationGainMultiplier;
            Reputation = MathUtil.Clamp(Reputation + (satisfaction - Reputation) * repBlend, 5.0, 99.0);

            if (!offSeasonDay)
            {
                double dailyFlow = net - principalPaid;
                Loans.AdjustCredit(dailyFlow > 0.0 ? 1.1 : -0.9);
                if (StaffingRatio < 0.75)
                    Loans.AdjustCredit(-0.5);
            }

            Market.Tick(Weather.Current, Rng, Day);
            string completed = Tech.TickDay();
            if (completed != null)
            {
                TechNode node = Tech.Find(completed);
                Message = "Research complete: " + (node != null ? node.Name : completed) + " is online.";
            }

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
                EventCost = eventCost,
                EventRevenue = eventRevenue,
                EventName = eventName,
                MarketingCost = marketingCost,
                InterestCost = interest,
                PrincipalPaid = principalPaid,
                Net = net,
                Cash = Cash,
                Reputation = Reputation,
                Satisfaction = satisfaction,
                ReputationChange = Reputation - previousReputation,
                SnowpackChange = SnowpackCm - previousSnowpack,
                QueueRatio = queueRatio,
                EventDemandChange = (eventDemandFactor - 1.0) * 100.0,
                EventCapacityChange = (eventCapacityFactor - 1.0) * 100.0,
                BeginnerService = beginnerService,
                FamilyService = familyService,
                ExpertService = expertService,
                BeginnerGuests = guests * (0.42 * (0.58 + 0.72 * beginnerService)) / Math.Max(0.001, visitorAppeal),
                FamilyGuests = guests * (0.33 * (0.58 + 0.72 * familyService)) / Math.Max(0.001, visitorAppeal),
                ExpertGuests = guests * (0.25 * (0.58 + 0.72 * expertService)) / Math.Max(0.001, visitorAppeal),
                ChallengeProgress = ChallengeProgress,
                ChallengeProgressChange = ChallengeProgress - previousChallengeProgress,
                AverageQuality = averageQuality,
                RunsServed = servedCount,
                RunsGroomed = groomedCount,
                LiftRiders = liftRiders,
                LiftQueuePeak = liftQueuePeak,
                LiftWaitMinutes = liftWaitAverage,
                LiftEnergyCost = sumLiftEnergyCost,
                LiftEmergencyCost = liftEmergencyCost,
                LiftDowntimeMinutes = liftDowntime,
                LiftBreakdowns = liftBreakdowns,
                LiftsWindHeld = liftsWindHeld,
                LiftTrips = (int)Math.Round(liftTrips),
                SnowmakingWaterUsedM3 = SnowmakingWaterUsedTodayM3,
                SnowmakingProducedCm = SnowmakingProducedTodayCm,
                SnowmakingMachinesOperating = SnowmakingMachinesOperatingToday
            };
            BuildDailyFeedback(report, satisfaction, demand / Math.Max(0.001, eventDemandFactor),
                capacity / Math.Max(0.001, eventCapacityFactor));
            double casualCruisers = guests * (0.22 * (0.55 + 0.7 * familyService + 0.35 * expertService)) / Math.Max(0.001, visitorAppeal);
            double powderHounds = guests * (0.12 * (0.45 + 0.9 * (FreshSnowCm > 8.0 ? 1.0 : 0.25) + 0.35 * expertService)) / Math.Max(0.001, visitorAppeal);
            report.VisitorMix = "First-timers " + report.BeginnerGuests.ToString("N0") + " · Families " + report.FamilyGuests.ToString("N0") +
                " · Cruisers " + casualCruisers.ToString("N0") + " · Experts " + report.ExpertGuests.ToString("N0") +
                " · Powder hounds " + powderHounds.ToString("N0");
            report.Headline = BuildHeadline(report);
            if (!string.IsNullOrEmpty(eventName))
                report.Headline = eventName + " · " + report.Headline;
            UpdateRunSurfaces();
            Last = report;
            History.Add(report);
            if (History.Count > 200)
                History.RemoveAt(0);

            if (Cash > PeakCash)
                PeakCash = Cash;
            if (guests > PeakGuests)
                PeakGuests = guests;
            if (net > BestDayNet)
                BestDayNet = net;
            if (!string.IsNullOrEmpty(eventName))
            {
                if (SeasonBestEvent.Length == 0 || net > BestEventNet) { BestEventNet = net; SeasonBestEvent = eventName; }
                if (SeasonWorstEvent.Length == 0 || net < WorstEventNet) { WorstEventNet = net; SeasonWorstEvent = eventName; }
            }

            if (Cash < -300000.0)
            {
                Bankruptcy = true;
                Message = "The bank has pulled the plug. You are bankrupt.";
            }

            if (!SeasonComplete && SnowpackCm <= SeasonCloseSnowpackCm)
            {
                SeasonComplete = true;
                Message = "Winter operations closed: mountain snowpack fell below " + SeasonCloseSnowpackCm.ToString("0") + " cm.";
            }
            else if (SeasonComplete && !SeasonClosedByPlayer && SnowpackCm >= 60.0 && (Month == 12 || Month <= 2))
            {
                SeasonComplete = false;
                Message = "Winter operations reopened with " + Math.Round(SnowpackCm) + " cm of mountain snow.";
            }

            if (previousSeasonDay == 365 && SeasonDay == 1)
                CloseSeasonForReview();
            if (Month != previousMonth)
                PrepareBoardMeeting();
        }

        /// <summary>Immediately ends winter operations while the calendar continues through the off-season.</summary>
        public bool CloseWinterOperations()
        {
            if (SeasonComplete || SeasonReviewPending || Bankruptcy)
                return false;

            SeasonComplete = true;
            SeasonClosedByPlayer = true;
            _preCloseLiftStates.Clear();
            _preCloseRunStates.Clear();
            for (int i = 0; i < Lifts.Count; i++)
            {
                _preCloseLiftStates[Lifts[i].Id] = Lifts[i].IsOpen;
                Lifts[i].IsOpen = false;
            }
            for (int i = 0; i < Runs.Count; i++)
            {
                _preCloseRunStates[Runs[i].Id] = Runs[i].IsOpen;
                Runs[i].IsOpen = false;
            }
            _spatialDirty = true;
            for (int i = 0; i < SnowCannons.Count; i++)
                SnowCannons[i].IsOperating = false;
            Message = "Winter operations closed by resort management. The calendar will continue through the off-season.";
            return true;
        }

        private void BuildDailyFeedback(DayReport report, double satisfaction, double baselineDemand, double baselineCapacity)
        {
            if (!string.IsNullOrEmpty(report.EventName))
            {
                List<string> effects = new List<string>();
                if (Math.Abs(report.EventDemandChange) >= 0.1)
                    effects.Add("potential skier demand " + (report.EventDemandChange > 0 ? "+" : "") + report.EventDemandChange.ToString("0") + "%");
                if (Math.Abs(report.EventCapacityChange) >= 0.1)
                    effects.Add("lift capacity " + (report.EventCapacityChange > 0 ? "+" : "") + report.EventCapacityChange.ToString("0") + "%");
                double eventCash = report.EventRevenue - report.EventCost;
                if (Math.Abs(eventCash) > 0.1)
                    effects.Add((eventCash > 0 ? "sponsor income " : "event cost ") + LoanBook.FormatMoney(Math.Abs(eventCash)));
                report.EventEffect = effects.Count == 0 ? "No direct operating modifier today." : string.Join(" · ", effects.ToArray()) + ".";
                report.EventAdvice = EventAdvice(report.EventName, report.QueueRatio, SnowpackCm);
            }

            if (SeasonComplete)
            {
                report.GuestFeedback = "Winter operations are closed. Guest counts and satisfaction are held steady during the off-season.";
                report.NextAction = "Use the off-season to rebalance staffing and cash, maintain the mountain, and plan the next challenge.";
            }
            else if (report.RunsServed == 0)
            {
                report.GuestFeedback = "No terrain reached the guest service network; ticket demand could not become skier visits.";
                report.NextAction = "Open a lift that reaches an open, snow-covered trail.";
            }
            else if (report.BeginnerService < 0.34)
            {
                report.GuestFeedback = "Beginner service is weak: the resort has too little easy lift-served terrain or beginner support.";
                report.NextAction = "Add a gentle served run or invest in Ski School; fair pricing also helps first-time visitors.";
            }
            else if (report.FamilyService < 0.34)
            {
                report.GuestFeedback = "Family service is weak: easy terrain, rental access, or value is limiting family visits.";
                report.NextAction = "Keep green and blue terrain lift-served, review ticket value, or invest in Rentals.";
            }
            else if (report.ExpertService < 0.34)
            {
                report.GuestFeedback = "Expert service is weak: challenging lift-served terrain or surface quality is limited.";
                report.NextAction = "Add a steeper served run and protect snow quality with grooming.";
            }
            else if (report.QueueRatio > 1.0)
            {
                report.GuestFeedback = "Potential demand exceeded lift seats, so some guests could not ski and queues reduced satisfaction.";
                report.NextAction = "Repair lifts, add staffing, or build capacity before spending on more marketing.";
            }
            else if (satisfaction < 55.0 && report.AverageQuality < 58.0)
            {
                report.GuestFeedback = "Guests rated the day poorly because trail quality was low.";
                report.NextAction = "Prioritize grooming and snowmaking on the runs carrying the most traffic.";
            }
            else if (StaffingRatio < 0.85)
            {
                report.GuestFeedback = "Understaffing reduced lift throughput and guest satisfaction.";
                report.NextAction = "Hire toward the required staff count to restore lift speed.";
            }
            else if (TicketPrice > 115.0)
            {
                report.GuestFeedback = "Premium pricing is limiting guest value perception and demand.";
                report.NextAction = "Test a lower ticket price if queues are short or attendance is falling.";
            }
            else if (report.RunsServed < 3)
            {
                report.GuestFeedback = "Guests had limited trail choice, which caps resort appeal.";
                report.NextAction = "Add a lift-served run at a different difficulty to broaden the resort.";
            }
            else
            {
                report.GuestFeedback = "Snow quality, variety, price, staffing, and queue time combined into today's guest score.";
                report.NextAction = report.QueueRatio < 0.55
                    ? "There is spare lift capacity; consider marketing or a busier trail mix before building another lift."
                    : "Keep grooming and lift reliability high to turn today's satisfaction into stronger reputation.";
            }

            report.OperationsChange = "Snowpack " + (report.SnowpackChange >= 0 ? "+" : "") + report.SnowpackChange.ToString("0.0") +
                " cm · " + report.RunsGroomed + " runs groomed · " + LoanBook.FormatMoney(report.Net) + " net.";
            if (report.LiftsWindHeld > 0)
                report.OperationsChange += " " + report.LiftsWindHeld + " lift(s) on wind hold.";
            else if (report.LiftBreakdowns > 0)
                report.OperationsChange += " " + report.LiftBreakdowns + " unscheduled lift repair(s) today.";
            else if (report.LiftDowntimeMinutes > 5.0)
                report.OperationsChange += " Lift downtime " + Math.Round(report.LiftDowntimeMinutes) + " min.";
            if (baselineDemand > 0.0 && baselineCapacity > 0.0 && report.QueueRatio > 1.0)
                report.OperationsChange += " Demand outpaced seats by " + (baselineDemand - baselineCapacity).ToString("N0") + " before today's event adjustment.";
        }

        private static string EventAdvice(string eventName, double queueRatio, double snowpack)
        {
            for (int i = 0; i < ResortEvents.Length; i++)
            {
                if (!eventName.StartsWith(ResortEvents[i].Name, StringComparison.Ordinal))
                    continue;
                switch (i)
                {
                    case 0:
                        return queueRatio > 0.9 ? "Family demand is high; staff and lift capacity protect satisfaction." : "Family demand is high; keep beginner trails open and visible.";
                    case 1:
                        return snowpack < 55.0 ? "The thin base limited the festival boost; invest in snow coverage before the next powder event." : "Deep snow amplified turnout; groom the busiest runs after the powder rush.";
                    case 2:
                        return "The race brought a demand spike and a fixed event cost; queue control determines whether it pays back.";
                    case 3:
                        return "Wind cut lift capacity today; pause marketing and keep guests informed until service recovers.";
                    case 4:
                        return "Sponsor income is booked today; use the cash to shore up the resort's weakest operating bottleneck.";
                    case 5:
                        return "The breakdown reduced uphill capacity and charged an emergency repair bill; service lift maintenance before the next crowd spike.";
                    case 6:
                        return "Attendance is lighter today; avoid extra capacity spending and use the breathing room for maintenance.";
                    case 7:
                        return "Sponsor income and family traffic arrive together; keep the base area staffed and queues short.";
                    case 8:
                        return "Event demand is up and the event carries a fixed cost; keep lift capacity ready and queues short.";
                    default:
                        return "Weekend demand is steady and brings sponsor income; keep guest services staffed to capture extra spending.";
                }
            }
            return "Attendance is lighter today; avoid extra capacity spending and use the breathing room for maintenance.";
        }

        private void CloseSeasonForReview()
        {
            bool earned = CurrentChallengeComplete;
            double cashBeforeReward = Cash;
            double reward = earned ? 50000.0 : 0.0;
            Cash += reward;
            string completedChallenge = CurrentChallengeName;
            string completedGoal = CurrentChallengeGoal;
            double reputationDelta = Reputation - SeasonStartReputation;
            LastSeasonReview = "SEASON " + (SeasonsCompleted + 1) + " COMPLETE  ·  " + (earned ? "CHALLENGE CLEARED" : "CHALLENGE INCOMPLETE") + "\n" +
                (earned ? completedChallenge + " award  +" + LoanBook.FormatMoney(reward) + "\n" : completedChallenge + " missed: " + completedGoal + "\n") +
                "Guests welcomed  " + SeasonGuests.ToString("N0") + "     Revenue  " + LoanBook.FormatMoney(SeasonRevenue) + "\n" +
                "Cash change  " + LoanBook.FormatMoney(cashBeforeReward - SeasonStartCash) + "     Best day  " + LoanBook.FormatMoney(BestDayNet) + "\n" +
                "Construction  " + SeasonRunsBuilt + " trails · " + SeasonLiftsBuilt + " lifts · " + SeasonCannonsBuilt + " snow lances · " + LoanBook.FormatMoney(SeasonInvestment) + " invested\n" +
                "Best event day  " + (SeasonBestEvent.Length == 0 ? "none" : SeasonBestEvent + " (" + LoanBook.FormatMoney(BestEventNet) + " net)") + "\n" +
                "Hardest event day  " + (SeasonWorstEvent.Length == 0 ? "none" : SeasonWorstEvent + " (" + LoanBook.FormatMoney(WorstEventNet) + " net)") + "\n" +
                "Peak daily crowd  " + PeakGuests.ToString("N0") + "     Peak snow  " + Math.Round(PeakSnowpackThisSeason) + " cm\n" +
                "Guest reputation  " + Math.Round(SeasonStartReputation) + " → " + Math.Round(Reputation) + " (" + (reputationDelta >= 0 ? "+" : "") + reputationDelta.ToString("0.0") + ")";
            SeasonsCompleted++;
            LastSeasonReview += "\n\nNEXT SEASON  ·  " + CurrentChallengeName + "\n" + CurrentChallengeGoal;
            SeasonReviewPending = true;
            SeasonClosedByPlayer = false;
            Message = earned ? "Season complete. Challenge award: " + LoanBook.FormatMoney(reward) + "." : "Season complete. Review the challenge and prepare for next winter.";
        }

        public bool StartNextSeason()
        {
            if (!SeasonReviewPending || Bankruptcy)
                return false;
            bool manuallyClosed = SeasonClosedByPlayer;
            for (int i = 0; i < Lifts.Count; i++)
            {
                if (_preCloseLiftStates.TryGetValue(Lifts[i].Id, out bool wasOpen))
                    Lifts[i].IsOpen = wasOpen;
                else if (manuallyClosed)
                    Lifts[i].IsOpen = true;
            }
            for (int i = 0; i < Runs.Count; i++)
            {
                if (_preCloseRunStates.TryGetValue(Runs[i].Id, out bool wasOpen))
                    Runs[i].IsOpen = wasOpen && Runs[i].SnowDepthCm >= 24.0;
                else if (manuallyClosed)
                    Runs[i].IsOpen = !Runs[i].AutoClosedForSnow && Runs[i].SnowDepthCm >= 24.0;
            }
            _preCloseLiftStates.Clear();
            _preCloseRunStates.Clear();
            SeasonReviewPending = false;
            SeasonChallengeServedRun = false;
            SeasonClosedByPlayer = false;
            SeasonComplete = SnowpackCm <= SeasonCloseSnowpackCm;
            // Calendar and accumulated snow continue naturally; never reset the mountain to fake a new winter.
            for (int i = 0; i < SnowCannons.Count; i++)
            {
                SnowCannons[i].SnowStockCm = 0.0;
                SnowCannons[i].IsOperating = false;
            }
            SeasonGuests = 0.0;
            SeasonRevenue = 0.0;
            SeasonStartCash = Cash;
            SeasonStartReputation = Reputation;
            PeakSnowpackThisSeason = SnowpackCm;
            PeakGuests = 0.0;
            BestDayNet = 0.0;
            SeasonInvestment = 0.0;
            SeasonRunsBuilt = 0;
            SeasonLiftsBuilt = 0;
            SeasonCannonsBuilt = 0;
            BestEventNet = 0.0;
            WorstEventNet = 0.0;
            SeasonBestEvent = string.Empty;
            SeasonWorstEvent = string.Empty;
            LastDemand = 0.0;
            LastCapacity = 0.0;
            for (int i = 0; i < Runs.Count; i++)
                Runs[i].VisitsYesterday = 0.0;
            _spatialDirty = true;
            UpdateServedRuns();
            Weather.StartNewWinter(CalendarDay);
            // The season rolls over on December 1st, so the monthly board meeting waits
            // until the season review closes. Open it now so neither modal hides the other.
            PrepareBoardMeeting();
            Message = "Season " + (SeasonsCompleted + 1) + " has opened. New challenge: " + CurrentChallengeName + ".";
            return true;
        }

        private void TrackSeason(double guests, double revenue)
        {
            SeasonGuests += guests;
            SeasonRevenue += revenue;
        }

        private string BuildHeadline(DayReport report)
        {
            if (SeasonComplete)
                return "Off-season: resort bills and loan payments are paused; cash is protected while the calendar advances.";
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
            // Rebuild the spatial index from the current run and lift lists, then answer each
            // 140 m lift-top query from nearby grid cells instead of scanning every lift.
            _spatial.Rebuild(Runs, Lifts);
            _spatialDirty = false;
            for (int i = 0; i < Runs.Count; i++)
            {
                Run run = Runs[i];
                run.Served = run != null && _spatial.HasOpenLiftTopNear(run.TopX, run.TopZ, LiftServiceRadiusM);
            }
            // The opening-season objective is a milestone: record successful lift service
            // when the player creates it, even if later weather closes the trail.
            if (CurrentChallengeId == 0 && Runs.Count >= 3 && SkiableRuns >= 3)
                SeasonChallengeServedRun = true;
        }

        private void EnsureSpatialIndex()
        {
            if (_spatialDirty || !_spatial.IsBuilt)
            {
                _spatial.Rebuild(Runs, Lifts);
                _spatialDirty = false;
            }
        }

        /// <summary>True when an open lift top sits within radius of the point.</summary>
        public bool HasOpenLiftTopNear(float x, float z, float radius)
        {
            EnsureSpatialIndex();
            return _spatial.HasOpenLiftTopNear(x, z, radius);
        }

        /// <summary>Count of open lifts whose top sits within radius of the point.</summary>
        public int CountOpenLiftsNear(float x, float z, float radius)
        {
            EnsureSpatialIndex();
            _liftQueryScratch.Clear();
            _spatial.QueryOpenLiftsNear(x, z, radius, _liftQueryScratch);
            return _liftQueryScratch.Count;
        }

        /// <summary>Count of run tops within radius of the point, optionally open runs only.</summary>
        public int CountRunTopsNear(float x, float z, float radius, bool openOnly)
        {
            EnsureSpatialIndex();
            _runQueryScratch.Clear();
            _spatial.QueryRunsNearTop(x, z, radius, _runQueryScratch);
            int count = 0;
            for (int i = 0; i < _runQueryScratch.Count; i++)
                if (_runQueryScratch[i] != null && (!openOnly || _runQueryScratch[i].IsOpen))
                    count++;
            return count;
        }

        /// <summary>First open lift whose top sits within radius of the point, or null.</summary>
        public Lift FindOpenLiftTopNear(float x, float z, float radius)
        {
            EnsureSpatialIndex();
            _liftQueryScratch.Clear();
            _spatial.QueryOpenLiftsNear(x, z, radius, _liftQueryScratch);
            return _liftQueryScratch.Count > 0 ? _liftQueryScratch[0] : null;
        }

        /// <summary>Fills results with runs whose top is within radius; optionally open runs only.</summary>
        public int QueryRunsNearTop(float x, float z, float radius, List<Run> results, bool openOnly)
        {
            if (results == null)
                return 0;
            results.Clear();
            EnsureSpatialIndex();
            _runQueryScratch.Clear();
            _spatial.QueryRunsNearTop(x, z, radius, _runQueryScratch);
            for (int i = 0; i < _runQueryScratch.Count; i++)
            {
                Run run = _runQueryScratch[i];
                if (run != null && (!openOnly || run.IsOpen))
                    results.Add(run);
            }
            return results.Count;
        }

        /// <summary>True when an open trail top is within radius of the point.</summary>
        public bool HasOpenRunTopNear(float x, float z, float radius)
        {
            EnsureSpatialIndex();
            _runQueryScratch.Clear();
            _spatial.QueryRunsNearTop(x, z, radius, _runQueryScratch);
            for (int i = 0; i < _runQueryScratch.Count; i++)
                if (_runQueryScratch[i] != null && _runQueryScratch[i].IsOpen)
                    return true;
            return false;
        }

        private void GroomRuns(out double totalCost, out int groomedCount)
        {
            totalCost = 0.0;
            groomedCount = 0;
            if (SeasonComplete)
                return;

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

            int slots = (GroomerUnits + Tech.ExtraGroomers) * 2;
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
                run.SnowQuality = MathUtil.Clamp(run.SnowQuality + 22.0 + BoardGroomingLevel * 3.0, 0.0, 100.0);
                run.SnowQuality = Math.Min(run.SnowQuality, 97.0);
                run.LastGroomedDay = Day;
            }
            // The cost is charged once, together with the rest of the day's operating costs.
        }

        private void UpdateRunSurfaces()
        {
            for (int i = 0; i < Runs.Count; i++)
            {
                Run run = Runs[i];
                run.Surface = SnowSurfaceModel.Classify(run, Weather.Current, Weather.Temperature, Day);
            }
        }

        private double Snowmaking()
        {
            for (int i = 0; i < SnowCannons.Count; i++)
            {
                SnowCannons[i].IsOperating = false;
                SnowCannons[i].ProductionLastDayCm = 0.0;
            }
            if (SeasonComplete || !Tech.SnowmakingUnlocked || !SnowmakingEnabled)
                return 0.0;
            // Both machine families need a cold wet bulb; high winds stop production to limit drift.
            if (Weather.WetBulbTemperature > Tech.SnowmakingMaxTemperature)
                return 0.0;
            double spent = 0.0;
            double temperatureEfficiency = MathUtil.Clamp((-Weather.WetBulbTemperature - 1.0) / 8.0, 0.15, 1.0);
            for (int i = 0; i < SnowCannons.Count; i++)
            {
                SnowCannon cannon = SnowCannons[i];
                SnowGunSpec spec = SnowGunSpec.Get(cannon.Type);
                if (cannon.SnowStockCm >= spec.MaxSnowStockCm || cannon.CoverageRangeM <= 0.0 || FindNearestRun(cannon, null) == null)
                    continue;
                if (Weather.WindSpeedKph > spec.WindLimitKph)
                    continue;
                double windEfficiency = MathUtil.Clamp(1.0 - Weather.WindSpeedKph / (spec.WindLimitKph * 1.75), 0.22, 1.0);
                double elevationEfficiency = MathUtil.Clamp(0.96 + cannon.ElevationM / 2400.0 * 0.12, 0.9, 1.14);
                double pressureUpgrade = cannon.Type == SnowGunType.FanGun && Tech.HighPressureFansUnlocked ? 1.25 : 1.0;
                double production = spec.ProductionPerDayCm * temperatureEfficiency * windEfficiency * elevationEfficiency * pressureUpgrade * (1.0 + BoardSnowmakingLevel * 0.10);
                production = Math.Min(production, spec.MaxSnowStockCm - cannon.SnowStockCm);
                double waterNeeded = production * spec.WaterPerSnowCm;
                if (waterNeeded > SnowmakingWaterM3 && spec.WaterPerSnowCm > 0.0)
                {
                    production = SnowmakingWaterM3 / spec.WaterPerSnowCm;
                    waterNeeded = SnowmakingWaterM3;
                }
                if (production <= 0.05)
                    continue;
                double cost = (420.0 + production * spec.PowerCostPerSnowCm + waterNeeded * 8.0) *
                    (cannon.Type == SnowGunType.FanGun ? Tech.SnowmakingCostMultiplier : 1.0);
                if (Cash - spent < cost)
                    continue;
                spent += cost;
                SnowmakingWaterM3 = Math.Max(0.0, SnowmakingWaterM3 - waterNeeded);
                SnowmakingWaterUsedTodayM3 += waterNeeded;
                SnowmakingProducedTodayCm += production;
                cannon.WaterUsedM3 += waterNeeded;
                cannon.SnowStockCm += production;
                cannon.ProductionLastDayCm = production;
                cannon.IsOperating = true;
                SnowmakingMachinesOperatingToday++;
                SnowpackCm = Math.Max(0.0, SnowpackCm + production * 0.025);
                if (SnowmakingWaterM3 <= 0.001)
                    break;
            }
            return spent;
        }

        private sealed class ResortEventDefinition
        {
            public readonly string Name;
            public readonly string Headline;
            public readonly double DemandFactor;
            public readonly double ThinSnowDemandFactor;
            public readonly double CapacityFactor;
            public readonly double Cost;
            public readonly double Revenue;

            public ResortEventDefinition(string name, string headline, double demandFactor, double thinSnowDemandFactor,
                double capacityFactor, double cost, double revenue)
            {
                Name = name;
                Headline = headline;
                DemandFactor = demandFactor;
                ThinSnowDemandFactor = thinSnowDemandFactor;
                CapacityFactor = capacityFactor;
                Cost = cost;
                Revenue = revenue;
            }
        }

        private static readonly ResortEventDefinition[] ResortEvents =
        {
            new ResortEventDefinition("School holiday", "School holiday · family traffic up", 1.22, 0.0, 1.0, 0.0, 0.0),
            new ResortEventDefinition("Powder festival", "Powder festival · strong turnout", 1.30, 1.08, 1.0, 0.0, 0.0),
            new ResortEventDefinition("Local race", "Local race · lift queues build", 1.18, 0.0, 1.0, 4200.0, 0.0),
            new ResortEventDefinition("High wind", "High wind · lift service slowed", 1.0, 0.0, 0.78, 0.0, 0.0),
            new ResortEventDefinition("Gear demo", "Gear demo · sponsor contribution", 1.08, 0.0, 1.0, 0.0, 8500.0),
            new ResortEventDefinition("Equipment breakdown", "Equipment breakdown · emergency repair", 1.0, 0.0, 0.72, 6800.0, 0.0),
            new ResortEventDefinition("Quiet weekday", "Quiet weekday · lighter crowds", 0.82, 0.0, 1.0, 0.0, 0.0),
            new ResortEventDefinition("Ice carnival", "Ice carnival · family evening", 1.16, 0.0, 1.0, 0.0, 5200.0),
            new ResortEventDefinition("Freestyle jam", "Freestyle jam · park crowd", 1.20, 0.0, 1.0, 3200.0, 0.0),
            new ResortEventDefinition("Wellness weekend", "Wellness weekend · steady bookings", 1.12, 0.0, 1.0, 0.0, 4200.0)
        };

        public static int EventRotationCount
        {
            get { return ResortEvents.Length; }
        }

        /// <summary>Returns one event's headline and operating modifiers for a rotation slot.</summary>
        public static void DescribeEvent(int index, double snowpackCm, out string name, out double demandFactor,
            out double capacityFactor, out double cost, out double revenue)
        {
            int slot = ((index % ResortEvents.Length) + ResortEvents.Length) % ResortEvents.Length;
            ResortEventDefinition definition = ResortEvents[slot];
            name = definition.Headline;
            demandFactor = snowpackCm < 55.0 && definition.ThinSnowDemandFactor > 0.0
                ? definition.ThinSnowDemandFactor : definition.DemandFactor;
            capacityFactor = definition.CapacityFactor;
            cost = definition.Cost;
            revenue = definition.Revenue;
        }

        public static string EventNameForIndex(int index)
        {
            int slot = ((index % ResortEvents.Length) + ResortEvents.Length) % ResortEvents.Length;
            return ResortEvents[slot].Name;
        }

        private void RollResortEvent(out string name, out double demandFactor, out double capacityFactor,
            out double cost, out double revenue)
        {
            name = string.Empty;
            demandFactor = 1.0;
            capacityFactor = 1.0;
            cost = 0.0;
            revenue = 0.0;
            if (SeasonComplete)
                return;
            bool scheduledEvent = SeasonDay % 27 == 0;
            if (!scheduledEvent && Rng.NextFloat() > 0.035f)
                return;

            int roll = scheduledEvent ? (SeasonDay / 27) - 1 : (int)(Rng.NextFloat() * EventRotationCount);
            DescribeEvent(roll, SnowpackCm, out name, out demandFactor, out capacityFactor, out cost, out revenue);
        }

        private void ApplyNaturalSnowfallAndMelt()
        {
            double snowfall = Weather.Temperature <= 0.0 ? Weather.FreshSnowCm * 0.42 : 0.0;
            double melt = Math.Max(0.0, Weather.Temperature) * 0.72;
            if (Weather.Current == WeatherKind.Rain)
                melt += 4.5;
            else if (Weather.Current == WeatherKind.WarmSpell)
                melt += 1.5;
            melt *= Tech.SnowMeltMultiplier;
            SnowpackCm = Math.Max(0.0, SnowpackCm + snowfall - melt);

            for (int i = 0; i < Runs.Count; i++)
            {
                Run run = Runs[i];
                double runMelt = melt + Math.Max(0.0, run.VisitsYesterday / Math.Max(160.0, run.LengthM) * 0.55);
                if (Tech.AvalancheControl && Weather.Current == WeatherKind.Storm && run.Served)
                    runMelt *= 0.55;
                run.SnowDepthCm = Math.Max(0.0, run.SnowDepthCm + snowfall * 0.82 - runMelt);
                if (SeasonComplete)
                    continue;
                if (run.SnowDepthCm < 24.0 && run.IsOpen)
                {
                    run.IsOpen = false;
                    run.AutoClosedForSnow = true;
                    run.SnowQuality = Math.Min(run.SnowQuality, 18.0);
                }
                else if (run.AutoClosedForSnow && run.SnowDepthCm >= 36.0)
                {
                    run.IsOpen = true;
                    run.AutoClosedForSnow = false;
                }
            }
        }

        private void SpreadSnowmakingPiles()
        {
            int passesRemaining = (GroomerUnits + Tech.ExtraGroomers) * Tech.SnowmakingSlotsPerGroomer;
            if (passesRemaining <= 0 || SnowCannons.Count == 0 || Runs.Count == 0)
                return;

            for (int c = 0; c < SnowCannons.Count && passesRemaining > 0; c++)
            {
                SnowCannon cannon = SnowCannons[c];
                while (cannon.SnowStockCm >= 12.0 && passesRemaining > 0)
                {
                    Run target = FindNearestRun(cannon, null);
                    if (target == null)
                        break;
                    double moved = Math.Min(28.0, cannon.SnowStockCm);
                    cannon.SnowStockCm -= moved;
                    target.SnowDepthCm += moved * 0.24;
                    target.SnowQuality = Math.Min(96.0, target.SnowQuality + Tech.SnowmakingQualityGain);
                    passesRemaining--;
                }
            }
        }

        private Run FindNearestRun(SnowCannon cannon, Run excluded)
        {
            if (cannon == null)
                return null;
            EnsureSpatialIndex();
            double range = cannon.CoverageRangeM > 0.0 ? cannon.CoverageRangeM : 105.0;
            return _spatial.FindNearestOpenRun(cannon.X, cannon.Z, range, excluded);
        }

        public Run GetSnowGunCoveredRun(SnowCannon cannon)
        {
            return cannon == null ? null : FindNearestRun(cannon, null);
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

        public double PeakSnowpackThisSeason = 120.0;

        public double AverageLiftCondition
        {
            get
            {
                if (Lifts.Count == 0) return 0.0;
                double total = 0.0;
                for (int i = 0; i < Lifts.Count; i++) total += Lifts[i].Condition;
                return total / Lifts.Count;
            }
        }

        public double AverageSnowDepthCm
        {
            get
            {
                if (Runs.Count == 0)
                    return SnowpackCm;
                double sum = 0.0;
                for (int i = 0; i < Runs.Count; i++)
                    sum += Runs[i].SnowDepthCm;
                return sum / Runs.Count;
            }
        }

        public int SkiableRuns
        {
            get
            {
                int count = 0;
                for (int i = 0; i < Runs.Count; i++)
                    if (Runs[i].IsOpen && Runs[i].Served && Runs[i].SnowQuality > 25.0 && Runs[i].SnowDepthCm >= 24.0)
                        count++;
                return count;
            }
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
                if (SeasonComplete)
                    return 0.0;
                double staff = Staff * StaffDailyWage * Tech.StaffWageMultiplier;
                double lifts = 0.0;
                for (int i = 0; i < Lifts.Count; i++)
                    lifts += Lifts[i].DailyUpkeep * Tech.UpkeepMultiplier + Lifts[i].EnergyCostPerDay * Tech.LiftEnergyCostMultiplier;
                double facilities = 0.0;
                for (int i = 0; i < Facilities.Count; i++)
                    if (Facilities[i] != null)
                        facilities += FacilitySpec.Get(Facilities[i].Kind).DailyUpkeep * Tech.UpkeepMultiplier;
                double interest = 0.0;
                for (int i = 0; i < Loans.Loans.Count; i++)
                    interest += Loans.Loans[i].DailyInterest;
                return staff + lifts + facilities + interest + MarketingSpend;
            }
        }

        public int MaxGroomSlots
        {
            get { return GroomerUnits * 2; }
        }

        public Run FindRun(int id)
        {
            for (int i = 0; i < Runs.Count; i++)
                if (Runs[i].Id == id)
                    return Runs[i];
            return null;
        }

        /// <summary>Open hours used for capacity, seats and lift economics.</summary>
        public double OperatingHours
        {
            get { return Tech.NightSkiing ? 9.0 : 7.0; }
        }

        public LiftInspectionReport InspectLift(int liftId)
        {
            Lift lift = FindLift(liftId);
            if (lift == null)
                return new LiftInspectionReport { Headline = "No lift selected", Status = "Choose a lift from the fleet list." };
            EnsureSpatialIndex();
            return LiftEngineering.Inspect(lift, Runs, StaffingRatio, Tech.LiftThroughputBonus,
                OperatingHours, Weather.WindSpeedKph, _spatial);
        }

        public LiftFleetReport LiftFleetOverview
        {
            get
            {
                return LiftEngineering.BuildFleetReport(Lifts, StaffingRatio, Tech.LiftThroughputBonus,
                    OperatingHours, Weather.WindSpeedKph, Tech.LiftEnergyCostMultiplier);
            }
        }

        /// <summary>Replaces one worn assembly without paying for a full overhaul.</summary>
        public bool TryReplaceLiftComponent(int liftId, LiftComponent component, out string error)
        {
            error = null;
            Lift lift = FindLift(liftId);
            if (lift == null)
            {
                error = "Lift not found.";
                return false;
            }
            double condition = LiftEngineering.GetComponentCondition(lift, component);
            if (condition > 0.97)
            {
                error = LiftEngineering.ComponentName(component) + " is already in good shape.";
                return false;
            }
            double cost = LiftEngineering.ComponentReplacementCost(lift, component);
            if (Cash < cost)
            {
                error = "A new " + LiftEngineering.ComponentName(component).ToLowerInvariant() +
                    " costs " + LoanBook.FormatMoney(cost) + ".";
                return false;
            }
            Cash -= cost;
            SeasonInvestment += cost;
            LiftEngineering.SetComponentCondition(lift, component, 1.0);
            LiftEngineering.NoteService(lift, Day, LiftEngineering.ComponentName(component) +
                " replaced for " + LoanBook.FormatMoney(cost) + ".");
            lift.StatusNote = LiftEngineering.ComponentName(component) + " replaced";
            Message = "Replaced the " + LiftEngineering.ComponentName(component).ToLowerInvariant() + " on " +
                lift.Name + " for " + LoanBook.FormatMoney(cost) + ".";
            return true;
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
