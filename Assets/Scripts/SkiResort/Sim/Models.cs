using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    [Serializable]
    public sealed class ResortSimState
    {
        public double Cash, PeakCash, Reputation, TicketPrice, MarketingSpend, SeasonGuests, SeasonRevenue, SeasonStartCash, SeasonStartReputation, PeakSnowpackThisSeason;
        public double SeasonInvestment, BestEventNet, WorstEventNet;
        public int SeasonRunsBuilt, SeasonLiftsBuilt, SeasonCannonsBuilt;
        public double PeakGuests, BestDayNet, LastDemand, LastCapacity, CreditScore, Temperature, FreshSnowCm, SnowpackCm;
        public double SnowmakingWaterM3, SnowmakingWaterCapacityM3;
        public double RelativeHumidity, WindSpeedKph;
        public int Day, CalendarDay, SeasonsCompleted, Staff, GroomerUnits, ResearchDays;
        public bool Bankruptcy, SeasonComplete, SeasonReviewPending, SnowmakingEnabled, SeasonClosedByPlayer;
        public bool SeasonChallengeServedRun;
        public Run[] Runs;
        public Lift[] Lifts;
        public int[] PreCloseLiftIds, PreCloseRunIds;
        public bool[] PreCloseLiftOpen, PreCloseRunOpen;
        public SnowCannon[] SnowCannons;
        public Loan[] Loans;
        public Stock[] Stocks;
        public Holding[] Holdings;
        public DayReport[] History;
        public DayReport Last;
        public string LoanMessage, MarketNews, ResearchingId, TechMessage, Forecast, Message, LastSeasonReview;
        public string SeasonBestEvent, SeasonWorstEvent;
        public string[] UnlockedTech;
        public WeatherKind Weather;
        public RngState WeatherRandom, Random;
    }

    public enum LiftKind
    {
        Drag,
        Chair2,
        Chair4,
        HighSpeedQuad,
        Gondola
    }

    public sealed class LiftSpec
    {
        public LiftKind Kind;
        public string Name;
        public double BuildBase;
        public double BuildPerMeter;
        public double RidersPerHour;
        public double UpkeepBase;
        public double UpkeepPerMeter;
        public int StaffRequired;

        public double BuildCost(double lengthM)
        {
            return BuildBase + BuildPerMeter * lengthM;
        }

        public double Upkeep(double lengthM)
        {
            return UpkeepBase + UpkeepPerMeter * lengthM;
        }

        public static LiftSpec Get(LiftKind kind)
        {
            switch (kind)
            {
                case LiftKind.Drag:
                    return new LiftSpec { Kind = kind, Name = "T-Bar", BuildBase = 42000, BuildPerMeter = 125, RidersPerHour = 900, UpkeepBase = 360, UpkeepPerMeter = 1.1, StaffRequired = 2 };
                case LiftKind.Chair2:
                    return new LiftSpec { Kind = kind, Name = "Double Chair", BuildBase = 96000, BuildPerMeter = 245, RidersPerHour = 1250, UpkeepBase = 600, UpkeepPerMeter = 1.6, StaffRequired = 3 };
                case LiftKind.Chair4:
                    return new LiftSpec { Kind = kind, Name = "Quad Chair", BuildBase = 205000, BuildPerMeter = 430, RidersPerHour = 2100, UpkeepBase = 880, UpkeepPerMeter = 2.2, StaffRequired = 4 };
                case LiftKind.HighSpeedQuad:
                    return new LiftSpec { Kind = kind, Name = "Express Quad", BuildBase = 520000, BuildPerMeter = 920, RidersPerHour = 3600, UpkeepBase = 1850, UpkeepPerMeter = 3.6, StaffRequired = 6 };
                default:
                    return new LiftSpec { Kind = LiftKind.Gondola, Name = "Gondola", BuildBase = 780000, BuildPerMeter = 1320, RidersPerHour = 3000, UpkeepBase = 2400, UpkeepPerMeter = 4.4, StaffRequired = 8 };
            }
        }

        public static readonly LiftKind[] All =
        {
            LiftKind.Drag, LiftKind.Chair2, LiftKind.Chair4, LiftKind.HighSpeedQuad, LiftKind.Gondola
        };
    }

    [Serializable]
    public sealed class Lift
    {
        public int Id;
        public string Name;
        public LiftKind Kind;
        public float BaseX;
        public float BaseZ;
        public float TopX;
        public float TopZ;
        public double LengthM;
        public double VerticalM;
        public double Condition = 1.0;
        public bool IsOpen = true;

        public LiftSpec Spec
        {
            get { return LiftSpec.Get(Kind); }
        }

        public double RidersPerHour
        {
            get { return Spec.RidersPerHour * (0.55 + 0.45 * Condition); }
        }

        public double DailyUpkeep
        {
            get { return Spec.Upkeep(LengthM); }
        }

        public double RepairCost
        {
            get { return Spec.BuildCost(LengthM) * 0.22 * (1.0 - Condition); }
        }

        public double ScrapValue
        {
            get { return Spec.BuildCost(LengthM) * 0.28 * Condition; }
        }
    }

    [Serializable]
    public sealed class Run
    {
        public int Id;
        public string Name;
        public float TopX;
        public float TopZ;
        public float BottomX;
        public float BottomZ;
        public double LengthM;
        public double VerticalM;
        public double SteepnessDeg;
        public double SnowQuality = 94.0;
        public double SnowDepthCm = 95.0;
        public bool IsOpen = true;
        public bool AutoGroom = true;
        public bool AutoClosedForSnow;
        public bool Served;
        public double VisitsYesterday;
        public double LifetimeVisits;

        /// <summary>0 = bunny slope, 1 = expert. 40 degrees of pitch is the top of the scale.</summary>
        public double Difficulty
        {
            get { return MathUtil.Clamp((SteepnessDeg - 6.0) / 34.0, 0.0, 1.0); }
        }

        public string DifficultyLabel
        {
            get
            {
                double d = Difficulty;
                if (d < 0.25) return "Green";
                if (d < 0.5) return "Blue";
                if (d < 0.78) return "Black";
                return "Double Black";
            }
        }

        /// <summary>Runs that are steep and well groomed draw skiers; quality dominates.</summary>
        public double Appeal
        {
            get
            {
                if (!IsOpen || !Served || SnowQuality < 18.0 || SnowDepthCm < 24.0)
                    return 0.0;
                double quality = (SnowQuality / 100.0);
                return VerticalM * quality * (0.85 + 0.45 * Difficulty);
            }
        }

        public double BuildValue
        {
            get { return LengthM * 24.0 + VerticalM * 42.0 + 8000.0; }
        }
    }

    public enum SnowGunType
    {
        // Keep lance at zero so older save data without this field retains its existing machine type.
        Lance = 0,
        FanGun = 1
    }

    public sealed class SnowGunSpec
    {
        public SnowGunType Type;
        public string Name;
        public double BuildCost;
        public double CoverageRangeM;
        public double MaxSnowStockCm;
        public double ProductionPerDayCm;
        public double WaterPerSnowCm;
        public double PowerCostPerSnowCm;
        public double WindLimitKph;

        public static SnowGunSpec Get(SnowGunType type)
        {
            if (type == SnowGunType.FanGun)
                return new SnowGunSpec
                {
                    Type = type, Name = "Fan gun", BuildCost = 42000.0, CoverageRangeM = 68.0,
                    MaxSnowStockCm = 180.0, ProductionPerDayCm = 52.0, WaterPerSnowCm = 0.27,
                    PowerCostPerSnowCm = 34.0, WindLimitKph = 42.0
                };
            return new SnowGunSpec
            {
                Type = SnowGunType.Lance, Name = "Air-water lance", BuildCost = SnowCannon.BuildCost,
                CoverageRangeM = 48.0, MaxSnowStockCm = 120.0, ProductionPerDayCm = 28.0,
                WaterPerSnowCm = 0.16, PowerCostPerSnowCm = 22.0, WindLimitKph = 50.0
            };
        }
    }

    [Serializable]
    public sealed class SnowCannon
    {
        public int Id;
        public float X;
        public float Z;
        public float Yaw;
        public SnowGunType Type;
        // Zero is migrated to the original 105 m operating reach for existing saves.
        public double CoverageRangeM;
        public double ElevationM;
        public double SnowStockCm;
        public double WaterUsedM3;
        public double ProductionLastDayCm;
        public bool IsOperating;
        public const double BuildCost = 18000.0;
    }

    [Serializable]
    public sealed class DayReport
    {
        public int Day;
        public WeatherKind Weather;
        public double Temperature;
        public double Guests;
        public double Capacity;
        public double TicketRevenue;
        public double AncillaryRevenue;
        public double StaffCost;
        public double LiftCost;
        public double GroomingCost;
        public double SnowCost;
        public double EventCost;
        public double EventRevenue;
        public double MarketingCost;
        public double InterestCost;
        public double PrincipalPaid;
        public double Net;
        public double Cash;
        public double Reputation;
        public double Satisfaction;
        public double ReputationChange;
        public double SnowpackChange;
        public double QueueRatio;
        public double EventDemandChange;
        public double EventCapacityChange;
        public double BeginnerService, FamilyService, ExpertService;
        public double BeginnerGuests, FamilyGuests, ExpertGuests;
        public double ChallengeProgress, ChallengeProgressChange;
        public double AverageQuality;
        public double SnowmakingWaterUsedM3, SnowmakingProducedCm;
        public int SnowmakingMachinesOperating;
        public int RunsServed;
        public int RunsGroomed;
        public string Headline = "";
        public string EventName = "";
        public string EventEffect = "";
        public string EventAdvice = "";
        public string GuestFeedback = "";
        public string NextAction = "";
        public string OperationsChange = "";
        public string VisitorMix = "";

        public double Revenue
        {
            get { return TicketRevenue + AncillaryRevenue; }
        }

        public double Expenses
        {
            get { return StaffCost + LiftCost + GroomingCost + SnowCost + EventCost + MarketingCost + InterestCost; }
        }
    }

    public enum WeatherKind
    {
        Clear,
        Flurries,
        PowderDump,
        Overcast,
        WarmSpell,
        Storm,
        Rain
    }

    [Serializable]
    public sealed class Bank
    {
        public string Name;
        public string Blurb;
        public double BaseRate;
        public double MaxPrincipal;
        public double CreditSensitivity;
        public int MinTermDays;
        public int MaxTermDays;
        public string Colour;
    }

    [Serializable]
    public sealed class Loan
    {
        public int Id;
        public string BankName;
        public double OriginalPrincipal;
        public double Balance;
        public double AnnualRate;
        public int TermDays;
        public int DaysElapsed;
        public double InterestPaid;
        public double PrincipalPaid;

        public double DailyInterest
        {
            get { return Balance * AnnualRate / 100.0 / 365.0; }
        }

        public double MonthlyPayment
        {
            get
            {
                int daysLeft = Math.Max(1, TermDays - DaysElapsed);
                double monthsLeft = Math.Max(1.0, daysLeft / 30.0);
                return Math.Min(Balance, Balance / monthsLeft);
            }
        }

        public bool IsEmergency
        {
            get { return BankName == LoanBook.EmergencyBank; }
        }
    }

    public sealed class LoanBook
    {
        public const string EmergencyBank = "Front Range Credit (emergency)";

        public readonly List<Bank> Banks = new List<Bank>();
        public readonly List<Loan> Loans = new List<Loan>();
        public double CreditScore = 658.0;
        public string Message = "";
        private int _nextLoanId = 1;

        public LoanBook()
        {
            Banks.Add(new Bank
            {
                Name = "Alpine Mutual",
                Blurb = "Steady local lender. Modest limits, fair rates.",
                BaseRate = 6.4,
                MaxPrincipal = 320000,
                CreditSensitivity = 1.0,
                MinTermDays = 180,
                MaxTermDays = 900,
                Colour = "#7fd1c4"
            });
            Banks.Add(new Bank
            {
                Name = "Summit Credit Union",
                Blurb = "Member owned. Cheapest money, strict on credit.",
                BaseRate = 5.2,
                MaxPrincipal = 240000,
                CreditSensitivity = 1.9,
                MinTermDays = 240,
                MaxTermDays = 1200,
                Colour = "#9ec5ff"
            });
            Banks.Add(new Bank
            {
                Name = "Glacier Capital",
                Blurb = "Deep pockets for risky mountains. Expensive.",
                BaseRate = 10.4,
                MaxPrincipal = 900000,
                CreditSensitivity = 0.45,
                MinTermDays = 120,
                MaxTermDays = 600,
                Colour = "#ffc978"
            });
        }

        public void RestoreState(Loan[] loans, double creditScore, string message)
        {
            Loans.Clear();
            int nextId = 1;
            if (loans != null)
            {
                for (int i = 0; i < loans.Length; i++)
                {
                    Loans.Add(loans[i]);
                    nextId = Math.Max(nextId, loans[i].Id + 1);
                }
            }
            CreditScore = creditScore;
            Message = message ?? string.Empty;
            _nextLoanId = nextId;
        }

        public double RateFor(Bank bank, double aprDiscount = 0.0)
        {
            double adjust = (CreditScore - 660.0) / 100.0 * bank.CreditSensitivity;
            return MathUtil.Clamp(bank.BaseRate - adjust - Math.Max(0.0, aprDiscount), 2.4, 26.0);
        }

        public double MaxBorrowFor(Bank bank, double creditLimitBonus = 0.0)
        {
            double rating = MathUtil.Clamp(0.35 + (CreditScore - 480.0) / 340.0 * 1.05, 0.1, 1.55);
            double exposure = 0.0;
            foreach (Loan loan in Loans)
                if (loan.BankName == bank.Name)
                    exposure += loan.Balance;
            double limit = bank.MaxPrincipal * rating + Math.Max(0.0, creditLimitBonus);
            return MathUtil.Clamp(limit - exposure, 0.0, bank.MaxPrincipal * 1.6 + Math.Max(0.0, creditLimitBonus));
        }

        public double TotalDebt
        {
            get
            {
                double total = 0.0;
                foreach (Loan loan in Loans)
                    total += loan.Balance;
                return total;
            }
        }

        public bool CanTakeEmergency
        {
            get { return true; }
        }

        public Loan TakeEmergency(double amount)
        {
            Loan loan = new Loan
            {
                Id = _nextLoanId++,
                BankName = EmergencyBank,
                OriginalPrincipal = amount,
                Balance = amount,
                AnnualRate = 21.5,
                TermDays = 90,
                DaysElapsed = 0
            };
            Loans.Add(loan);
            CreditScore = MathUtil.Clamp(CreditScore - 28.0, 300.0, 850.0);
            Message = "Emergency credit drawn at 21.5% - your credit score dropped.";
            return loan;
        }

        public bool TryBorrow(Bank bank, double amount, int termDays, out Loan loan, out string error)
        {
            return TryBorrow(bank, amount, termDays, 0.0, 0.0, out loan, out error);
        }

        public bool TryBorrow(Bank bank, double amount, int termDays, double aprDiscount, double creditLimitBonus, out Loan loan, out string error)
        {
            loan = null;
            error = null;
            if (bank == null)
            {
                error = "Pick a bank first.";
                return false;
            }
            if (amount < 1000.0)
            {
                error = "Minimum loan is $1,000.";
                return false;
            }
            double max = MaxBorrowFor(bank, creditLimitBonus);
            if (amount > max + 0.5)
            {
                error = bank.Name + " will only lend up to " + FormatMoney(max) + " right now.";
                return false;
            }
            termDays = MathUtil.Clamp(termDays, bank.MinTermDays, bank.MaxTermDays);
            loan = new Loan
            {
                Id = _nextLoanId++,
                BankName = bank.Name,
                OriginalPrincipal = amount,
                Balance = amount,
                AnnualRate = RateFor(bank, aprDiscount),
                TermDays = termDays,
                DaysElapsed = 0
            };
            Loans.Add(loan);
            Message = "Borrowed " + FormatMoney(amount) + " from " + bank.Name + " at " + loan.AnnualRate.ToString("0.00") + "%.";
            return true;
        }

        public double AccrueInterest()
        {
            double total = 0.0;
            foreach (Loan loan in Loans)
            {
                double interest = loan.DailyInterest;
                loan.InterestPaid += interest;
                total += interest;
            }
            return total;
        }

        /// <summary>Pays down principal across all loans, oldest first. Returns principal actually paid.</summary>
        public double Pay(double amount)
        {
            double remainingCash = amount;
            double paid = 0.0;
            for (int i = 0; i < Loans.Count && remainingCash > 0.01; i++)
            {
                Loan loan = Loans[i];
                double payment = Math.Min(remainingCash, loan.Balance);
                loan.Balance -= payment;
                loan.PrincipalPaid += payment;
                remainingCash -= payment;
                paid += payment;
            }
            CleanupLoans();
            return paid;
        }

        public double PayLoan(int loanId, double amount)
        {
            for (int i = 0; i < Loans.Count; i++)
            {
                if (Loans[i].Id != loanId)
                    continue;
                Loan loan = Loans[i];
                double payment = Math.Min(amount, loan.Balance);
                loan.Balance -= payment;
                loan.PrincipalPaid += payment;
                CleanupLoans();
                return payment;
            }
            return 0.0;
        }

        public double ScheduledPayments(int day)
        {
            if (day % 30 != 0)
                return 0.0;
            double total = 0.0;
            foreach (Loan loan in Loans)
                total += loan.MonthlyPayment;
            return total;
        }

        public void AdvanceMonth()
        {
            foreach (Loan loan in Loans)
                loan.DaysElapsed += 30;
            CleanupLoans();
        }

        public void AdjustCredit(double delta)
        {
            CreditScore = MathUtil.Clamp(CreditScore + delta, 300.0, 850.0);
        }

        private void CleanupLoans()
        {
            for (int i = Loans.Count - 1; i >= 0; i--)
            {
                if (Loans[i].Balance <= 0.5)
                {
                    Loans[i].Balance = 0.0;
                    Loans.RemoveAt(i);
                }
            }
        }

        public string CreditBand
        {
            get
            {
                if (CreditScore >= 780) return "Excellent";
                if (CreditScore >= 700) return "Good";
                if (CreditScore >= 640) return "Fair";
                if (CreditScore >= 560) return "Weak";
                return "Distressed";
            }
        }

        public static string FormatMoney(double value)
        {
            bool negative = value < 0.0;
            double absolute = Math.Abs(value);
            string text;
            if (absolute >= 1_000_000.0)
                text = "$" + (absolute / 1_000_000.0).ToString("0.00") + "M";
            else if (absolute >= 10_000.0)
                text = "$" + (absolute / 1000.0).ToString("0.0") + "k";
            else
                text = "$" + absolute.ToString("N0");
            return negative ? "-" + text : text;
        }
    }
}
