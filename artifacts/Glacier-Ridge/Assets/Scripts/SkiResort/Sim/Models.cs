using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    public enum DifficultyPreset
    {
        Standard = 0,
        Relaxed = 1,
        Challenging = 2
    }

    public static class DifficultyPresets
    {
        public static string Name(DifficultyPreset preset)
        {
            switch (preset)
            {
                case DifficultyPreset.Relaxed: return "Relaxed";
                case DifficultyPreset.Challenging: return "Challenging";
                default: return "Standard";
            }
        }

        public static string Description(DifficultyPreset preset)
        {
            switch (preset)
            {
                case DifficultyPreset.Relaxed: return "$1.7M start - milder winter, steadier crowds.";
                case DifficultyPreset.Challenging: return "$850k start - harsher winter, lower demand.";
                default: return "$1.25M start - balanced weather and demand.";
            }
        }

        public static DifficultyPreset Normalize(DifficultyPreset preset)
        {
            return preset == DifficultyPreset.Relaxed || preset == DifficultyPreset.Challenging
                ? preset
                : DifficultyPreset.Standard;
        }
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
        public bool IsOpen = true;
        public bool AutoGroom = true;
        public bool Served;
        public double VisitsYesterday;
        public double LifetimeVisits;
        /// <summary>Your best timed descent of this run, in seconds. 0 means you have not skied it yet.</summary>
        public double BestTimeSeconds;
        public double BestSpeedKmh;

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
                if (!IsOpen || !Served || SnowQuality < 18.0)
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

    public enum FacilityKind
    {
        Restaurant,
        Rental,
        Lodge,
        TerrainPark,
        Hotel,
        Spa
    }

    /// <summary>Buildings you buy once and that earn money from every guest who turns up.</summary>
    public sealed class FacilitySpec
    {
        public FacilityKind Kind;
        public string Name;
        public string Blurb;
        public double Cost;
        public double DailyUpkeep;
        public double RevenuePerGuest;
        public double AppealBonus;
        public int StaffRequired;
        public string RequiresTech;

        public static FacilitySpec Get(FacilityKind kind)
        {
            switch (kind)
            {
                case FacilityKind.Restaurant:
                    return new FacilitySpec
                    {
                        Kind = kind, Name = "Base Restaurant",
                        Blurb = "Sit-down dining and a bar at the bottom of the lift.",
                        Cost = 240000, DailyUpkeep = 900, RevenuePerGuest = 7.5,
                        AppealBonus = 0.03, StaffRequired = 3, RequiresTech = "lodge"
                    };
                case FacilityKind.Rental:
                    return new FacilitySpec
                    {
                        Kind = kind, Name = "Rental Shop",
                        Blurb = "Demo fleets and boot fitting turn lookers into paying skiers.",
                        Cost = 165000, DailyUpkeep = 600, RevenuePerGuest = 6.0,
                        AppealBonus = 0.02, StaffRequired = 2, RequiresTech = "rental"
                    };
                case FacilityKind.Lodge:
                    return new FacilitySpec
                    {
                        Kind = kind, Name = "Base Lodge",
                        Blurb = "Lockers, a fireplace and a captive audience buying cocoa.",
                        Cost = 320000, DailyUpkeep = 1200, RevenuePerGuest = 9.0,
                        AppealBonus = 0.06, StaffRequired = 4, RequiresTech = "lodge"
                    };
                case FacilityKind.TerrainPark:
                    return new FacilitySpec
                    {
                        Kind = kind, Name = "Terrain Park",
                        Blurb = "Kickers, rails and a boardercross line pull in a younger crowd.",
                        Cost = 210000, DailyUpkeep = 500, RevenuePerGuest = 4.0,
                        AppealBonus = 0.07, StaffRequired = 2, RequiresTech = "park"
                    };
                case FacilityKind.Hotel:
                    return new FacilitySpec
                    {
                        Kind = kind, Name = "Slope-side Hotel",
                        Blurb = "Rooms on the snow: multi-day guests who spend on everything.",
                        Cost = 780000, DailyUpkeep = 2600, RevenuePerGuest = 18.0,
                        AppealBonus = 0.12, StaffRequired = 8, RequiresTech = "hotel"
                    };
                default:
                    return new FacilitySpec
                    {
                        Kind = FacilityKind.Spa,
                        Name = "Alpine Spa",
                        Blurb = "A pool and spa turns a ski day into a weekend.",
                        Cost = 540000, DailyUpkeep = 1900, RevenuePerGuest = 12.0,
                        AppealBonus = 0.05, StaffRequired = 5, RequiresTech = "spa"
                    };
            }
        }

        public static readonly FacilityKind[] All =
        {
            FacilityKind.Restaurant, FacilityKind.Rental, FacilityKind.Lodge,
            FacilityKind.TerrainPark, FacilityKind.Hotel, FacilityKind.Spa
        };
    }

    public sealed class Facility
    {
        public int Id;
        public FacilityKind Kind;
        /// <summary>Which of the reserved pads around the base area this building occupies.</summary>
        public int Slot;
        public int BuiltDay;
        public int Level = 1;

        public FacilitySpec Spec
        {
            get { return FacilitySpec.Get(Kind); }
        }

        public double RevenuePerGuest
        {
            get { return Spec.RevenuePerGuest * (Level >= 2 ? 1.6 : 1.0); }
        }

        public double DailyUpkeep
        {
            get { return Spec.DailyUpkeep * (Level >= 2 ? 1.25 : 1.0); }
        }

        public int StaffRequired
        {
            get { return Spec.StaffRequired + (Level >= 2 ? 2 : 0); }
        }

        public double UpgradeCost
        {
            get { return Spec.Cost * 0.6; }
        }

        public string LevelLabel
        {
            get { return Level >= 2 ? "Level 2" : "Level 1"; }
        }
    }

    public sealed class DayReport
    {
        public int Day;
        public WeatherKind Weather;
        public double Temperature;
        public double Guests;
        public double Capacity;
        public double TicketRevenue;
        public double AncillaryRevenue;
        public double FacilityRevenue;
        public double FacilityCost;
        public double StaffCost;
        public double LiftCost;
        public double GroomingCost;
        public double SnowCost;
        public double MarketingCost;
        public double InterestCost;
        public double PrincipalPaid;
        public double Net;
        public double Cash;
        public double Reputation;
        public double AverageQuality;
        public int RunsServed;
        public int RunsGroomed;
        public string Headline = "";
        public string Event = "";

        public double Revenue
        {
            get { return TicketRevenue + AncillaryRevenue + FacilityRevenue; }
        }

        public double Expenses
        {
            get { return StaffCost + LiftCost + GroomingCost + SnowCost + FacilityCost + MarketingCost + InterestCost; }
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

        public double RateFor(Bank bank)
        {
            double adjust = (CreditScore - 660.0) / 100.0 * bank.CreditSensitivity;
            return MathUtil.Clamp(bank.BaseRate - adjust, 2.4, 26.0);
        }

        public double MaxBorrowFor(Bank bank)
        {
            double rating = MathUtil.Clamp(0.35 + (CreditScore - 480.0) / 340.0 * 1.05, 0.1, 1.55);
            double exposure = 0.0;
            foreach (Loan loan in Loans)
                if (loan.BankName == bank.Name)
                    exposure += loan.Balance;
            return MathUtil.Clamp(bank.MaxPrincipal * rating - exposure, 0.0, bank.MaxPrincipal * 1.6);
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

        /// <summary>Exposed for the save codec so a reloaded season never reuses a loan id.</summary>
        public int NextLoanId
        {
            get { return _nextLoanId; }
            set { _nextLoanId = Math.Max(1, value); }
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
            double max = MaxBorrowFor(bank);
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
                AnnualRate = RateFor(bank),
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
