using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    public enum FacilityKind
    {
        Restaurant,
        Rental,
        Lodge,
        TerrainPark,
        Hotel,
        Spa
    }

    /// <summary>Buildings bought once that earn from every guest on the mountain.</summary>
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
                        Kind = FacilityKind.Spa, Name = "Alpine Spa",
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

    [Serializable]
    public sealed class Facility
    {
        public int Id;
        public FacilityKind Kind;
        /// <summary>Which reserved base-area pad this building occupies.</summary>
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
        public bool BoardMeetingPending;
        public int BoardMeetingMonth, BoardGroomingLevel, BoardSnowmakingLevel, BoardLiftLevel, BoardStaffLevel;
        public bool SeasonChallengeServedRun;
        public bool StaffResearchOfferUsed;
        public Run[] Runs;
        public Lift[] Lifts;
        public Facility[] Facilities;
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

    /// <summary>How a lift grips the haul rope, which drives speed, wear and wind sensitivity.</summary>
    public enum LiftDriveType
    {
        SurfaceTow,
        FixedGrip,
        Detachable,
        Gondola
    }

    /// <summary>
    /// Shared immutable lift class definition. Every number here is the manufacturer's
    /// nameplate value: line speed, carrier spacing, motor size and design life. Runtime
    /// wear and weather are applied by <see cref="LiftEngineering"/> instead of mutating
    /// the class data, so the catalogue stays comparable between lifts.
    /// </summary>
    public sealed class LiftSpec
    {
        public readonly LiftKind Kind;
        public readonly string Name;
        public readonly double BuildBase;
        public readonly double BuildPerMeter;
        public readonly double RidersPerHour;
        public readonly double UpkeepBase;
        public readonly double UpkeepPerMeter;
        public readonly int StaffRequired;
        public readonly LiftDriveType Drive;
        public readonly int SeatsPerCarrier;
        public readonly double LineSpeedMps;
        public readonly double TowerSpacingM;
        public readonly double MaxSpanM;
        public readonly double MotorKw;
        public readonly double WindLimitKph;
        public readonly double DesignLifeDays;
        public readonly double ServiceIntervalDays;
        public readonly double LoadFactor;
        public readonly double CarrierSpacingM;
        public readonly string Blurb;
        public readonly string Character;

        private LiftSpec(LiftKind kind, string name, double buildBase, double buildPerMeter,
            double ridersPerHour, double upkeepBase, double upkeepPerMeter, int staffRequired,
            LiftDriveType drive, int seatsPerCarrier, double lineSpeedMps, double towerSpacingM,
            double maxSpanM, double motorKw, double windLimitKph, double designLifeDays,
            double serviceIntervalDays, double loadFactor, string blurb, string character)
        {
            Kind = kind;
            Name = name;
            BuildBase = buildBase;
            BuildPerMeter = buildPerMeter;
            RidersPerHour = ridersPerHour;
            UpkeepBase = upkeepBase;
            UpkeepPerMeter = upkeepPerMeter;
            StaffRequired = staffRequired;
            Drive = drive;
            SeatsPerCarrier = seatsPerCarrier;
            LineSpeedMps = lineSpeedMps;
            TowerSpacingM = towerSpacingM;
            MaxSpanM = maxSpanM;
            MotorKw = motorKw;
            WindLimitKph = windLimitKph;
            DesignLifeDays = designLifeDays;
            ServiceIntervalDays = serviceIntervalDays;
            LoadFactor = loadFactor;
            Blurb = blurb;
            Character = character;
            // Carriers are spaced so the nameplate hourly capacity is met at line speed.
            CarrierSpacingM = ridersPerHour > 0.0
                ? Math.Max(8.0, seatsPerCarrier * 3600.0 / ridersPerHour * lineSpeedMps)
                : 24.0;
        }

        private static readonly LiftSpec[] Specs =
        {
            new LiftSpec(LiftKind.Drag, "T-Bar", 42000, 125, 900, 360, 1.1, 2,
                LiftDriveType.SurfaceTow, 2, 3.2, 38, 110, 45, 64, 6500, 34, 0.58,
                "Cheap surface tow for beginner terrain. Slow, wind tolerant and easy to maintain.",
                "Surface tow"),
            new LiftSpec(LiftKind.Chair2, "Double Chair", 96000, 245, 1250, 600, 1.6, 3,
                LiftDriveType.FixedGrip, 2, 2.4, 44, 130, 90, 57, 7500, 30, 0.62,
                "The dependable workhorse: modest cost, gentle loading and forgiving in weather.",
                "Fixed grip"),
            new LiftSpec(LiftKind.Chair4, "Quad Chair", 205000, 430, 2100, 880, 2.2, 4,
                LiftDriveType.FixedGrip, 4, 2.6, 50, 150, 135, 53, 8000, 28, 0.64,
                "Balanced uphill capacity for a growing mountain. Fixed chairs keep maintenance simple.",
                "Fixed grip"),
            new LiftSpec(LiftKind.HighSpeedQuad, "Express Quad", 520000, 920, 3600, 1850, 3.6, 6,
                LiftDriveType.Detachable, 4, 5.2, 56, 170, 330, 50, 9000, 25, 0.68,
                "Detachable quads double line speed and cut ride time, at the cost of grips and power.",
                "Detachable"),
            new LiftSpec(LiftKind.Gondola, "Gondola", 780000, 1320, 3000, 2400, 4.4, 8,
                LiftDriveType.Gondola, 8, 6.0, 62, 190, 480, 46, 9500, 22, 0.70,
                "Enclosed eight-passenger cabins: weather protection, big span capability, big bills.",
                "Enclosed")
        };

        public double BuildCost(double lengthM)
        {
            return BuildBase + BuildPerMeter * lengthM;
        }

        public double Upkeep(double lengthM)
        {
            return UpkeepBase + UpkeepPerMeter * lengthM;
        }

        /// <summary>Seconds between carriers, derived from spacing and line speed.</summary>
        public double CarrierIntervalSeconds
        {
            get { return CarrierSpacingM / Math.Max(0.5, LineSpeedMps); }
        }

        /// <summary>Nameplate ride time for a line of this length, including loading and unloading.</summary>
        public double RideTimeMinutes(double lengthM)
        {
            return lengthM / Math.Max(0.5, LineSpeedMps) / 60.0 + 0.85;
        }

        public string DriveLabel
        {
            get
            {
                switch (Drive)
                {
                    case LiftDriveType.SurfaceTow: return "Surface tow";
                    case LiftDriveType.FixedGrip: return "Fixed grip";
                    case LiftDriveType.Detachable: return "Detachable";
                    default: return "Gondola";
                }
            }
        }

        public static LiftSpec Get(LiftKind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < Specs.Length ? Specs[index] : Specs[(int)LiftKind.Gondola];
        }

        public static readonly LiftKind[] All =
        {
            LiftKind.Drag, LiftKind.Chair2, LiftKind.Chair4, LiftKind.HighSpeedQuad, LiftKind.Gondola
        };
    }

    /// <summary>One tower station on a lift line, with the span it supports.</summary>
    [Serializable]
    public sealed class LiftTower
    {
        public int Index;
        public double DistanceM;
        public double GroundM;
        public double CableM;
        public double HeightM;
        public double SpanFromPreviousM;
        public double FootingGrade;

        public double ClearanceM
        {
            get { return CableM - GroundM; }
        }
    }

    /// <summary>Individual assemblies that wear at different rates and can be replaced separately.</summary>
    public enum LiftComponent
    {
        Drive,
        Grips,
        Cable,
        Brakes,
        Towers
    }

    /// <summary>A row in the lift inspection card. Pure data so the HUD stays presentation only.</summary>
    public sealed class LiftMetric
    {
        public readonly string Label;
        public readonly string Value;
        public readonly string Note;
        public readonly double Fraction;

        public LiftMetric(string label, string value, string note, double fraction)
        {
            Label = label;
            Value = value;
            Note = note;
            Fraction = MathUtil.Clamp(fraction, 0.0, 1.0);
        }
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
        // Overall condition stays as the headline figure for valuation and legacy saves;
        // the four component values below let the inspector explain why it is falling.
        public double Condition = 1.0;
        public bool IsOpen = true;

        // ---- Mechanical state ---------------------------------------------
        public double DriveCondition = 1.0;
        public double GripCondition = 1.0;
        public double CableCondition = 1.0;
        public double BrakeCondition = 1.0;
        public double TowerCondition = 1.0;
        public double MotorLoadPercent = 62.0;
        public double Vibration = 0.0;
        public int DaysSinceService;
        public int ServiceIntervalDays;
        public int LastServiceDay;
        public int LastBreakdownDay = -1;
        public int BreakdownsLifetime;
        public int EmergencyRepairs;
        public int OverhaulsLifetime;
        public string MaintenanceLog = "";

        // ---- Yesterday's operations ---------------------------------------
        public double RidersYesterday;
        public double RidersLifetime;
        public double PeakQueue;
        public double QueueLength;
        public double WaitMinutes;
        public double UptimeMinutes;
        public double DowntimeMinutes;
        public double EnergyKwhYesterday;
        public double EnergyCostYesterday;
        public bool WindHold;
        public string StatusNote = "";

        // ---- Line engineering ---------------------------------------------
        public LiftTower[] Towers;

        public LiftSpec Spec
        {
            get { return LiftSpec.Get(Kind); }
        }

        /// <summary>Weighted blend of the four drive-line assemblies.</summary>
        public double MechanicalCondition
        {
            get
            {
                double sum = DriveCondition + GripCondition + CableCondition + BrakeCondition;
                if (sum <= 0.0001)
                    return Condition;
                return MathUtil.Clamp(DriveCondition * 0.32 + GripCondition * 0.24 + CableCondition * 0.26 + BrakeCondition * 0.18, 0.0, 1.0);
            }
        }

        public double RidersPerHour
        {
            get { return Spec.RidersPerHour * (0.55 + 0.45 * MechanicalCondition); }
        }

        /// <summary>Riders per hour once the manufacturer's load factor and staffing are applied.</summary>
        public double LoadedRidersPerHour
        {
            get { return RidersPerHour * Spec.LoadFactor; }
        }

        public double LineSpeedMps
        {
            get { return Spec.LineSpeedMps * MathUtil.Lerp(0.58, 1.0, DriveCondition); }
        }

        public double RideTimeMinutes
        {
            get { return LengthM / Math.Max(0.5, LineSpeedMps) / 60.0 + 0.85; }
        }

        public double CarrierSpacingM
        {
            get { return Spec.CarrierSpacingM; }
        }

        /// <summary>Carriers on the line, counting both the uphill and downhill sides.</summary>
        public int CarriersOnLine
        {
            get { return Math.Max(2, (int)Math.Round(LengthM * 2.0 / Math.Max(8.0, CarrierSpacingM))); }
        }

        public int TowerCount
        {
            get { return Towers == null ? 0 : Towers.Length; }
        }

        public double MaxSpanM
        {
            get
            {
                if (Towers == null || Towers.Length == 0) return LengthM;
                double span = 0.0;
                for (int i = 0; i < Towers.Length; i++)
                    if (Towers[i].SpanFromPreviousM > span) span = Towers[i].SpanFromPreviousM;
                return span;
            }
        }

        public double AverageSpanM
        {
            get { return TowerCount == 0 ? LengthM : LengthM / (TowerCount + 1); }
        }

        /// <summary>Instantaneous electrical draw for the current motor load and drive wear.</summary>
        public double PowerDrawKw
        {
            get { return Spec.MotorKw * (0.30 + 0.55 * (MotorLoadPercent / 100.0)) * (1.25 - 0.25 * DriveCondition); }
        }

        public double EnergyCostPerDay
        {
            get { return PowerDrawKw * 8.0 * 0.135; }
        }

        public bool ServiceDue
        {
            get { return ServiceIntervalDays > 0 && DaysSinceService >= ServiceIntervalDays; }
        }

        public int DaysUntilService
        {
            get { return Math.Max(0, (ServiceIntervalDays <= 0 ? (int)Math.Round(Spec.ServiceIntervalDays) : ServiceIntervalDays) - DaysSinceService); }
        }

        /// <summary>0 (sound) to 1 (about to fail), used for inspection and breakdown rolls.</summary>
        public double BreakdownRisk
        {
            get
            {
                double wear = (1.0 - MechanicalCondition) * 0.62;
                double overdue = ServiceIntervalDays > 0 && DaysSinceService > ServiceIntervalDays
                    ? Math.Min(0.30, (DaysSinceService - ServiceIntervalDays) / (double)ServiceIntervalDays * 0.30)
                    : 0.0;
                return MathUtil.Clamp(wear + overdue + (WindHold ? 0.04 : 0.0), 0.0, 1.0);
            }
        }

        public double DailyUpkeep
        {
            get { return Spec.Upkeep(LengthM); }
        }

        public double RepairCost
        {
            get { return Spec.BuildCost(LengthM) * 0.22 * (1.0 - MechanicalCondition) + Spec.BuildCost(LengthM) * 0.006; }
        }

        public double ScrapValue
        {
            get { return Spec.BuildCost(LengthM) * 0.28 * MechanicalCondition; }
        }

        /// <summary>Uphill metres a rider gains per minute at the current line speed.</summary>
        public double UphillMetresPerMinute
        {
            get
            {
                if (LengthM <= 0.01) return 0.0;
                return VerticalM / Math.Max(0.1, RideTimeMinutes);
            }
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
        // Populated from the sampled terrain profile for newly carved trails. Zero keeps
        // older saves on their original rating until they are rebuilt by the player.
        public double AveragePitchPercent;
        public double Steepest30mPitchPercent;
        public double SnowQuality = 94.0;
        public double SnowDepthCm = 95.0;
        public SnowSurface Surface = SnowSurface.Packed;
        public int LastGroomedDay = -1;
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
                if (AveragePitchPercent > 0.0 && Steepest30mPitchPercent > 0.0)
                    return TrailRatingLabel(AveragePitchPercent, Steepest30mPitchPercent);
                double d = Difficulty;
                if (d < 0.25) return "Green";
                if (d < 0.5) return "Blue";
                if (d < 0.78) return "Black";
                return "Double Black";
            }
        }

        public static string TrailRatingLabel(double averagePitchPercent, double steepest30mPitchPercent)
        {
            if (averagePitchPercent < 15.0 && steepest30mPitchPercent < 22.0)
                return "Green Circle";
            if (averagePitchPercent < 25.0 && steepest30mPitchPercent < 35.0)
                return "Blue Square";
            return "Black Diamond";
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
        public readonly SnowGunType Type;
        public readonly string Name;
        public readonly double BuildCost;
        public readonly double CoverageRangeM;
        public readonly double MaxSnowStockCm;
        public readonly double ProductionPerDayCm;
        public readonly double WaterPerSnowCm;
        public readonly double PowerCostPerSnowCm;
        public readonly double WindLimitKph;

        private SnowGunSpec(SnowGunType type, string name, double buildCost, double coverageRangeM,
            double maxSnowStockCm, double productionPerDayCm, double waterPerSnowCm,
            double powerCostPerSnowCm, double windLimitKph)
        {
            Type = type;
            Name = name;
            BuildCost = buildCost;
            CoverageRangeM = coverageRangeM;
            MaxSnowStockCm = maxSnowStockCm;
            ProductionPerDayCm = productionPerDayCm;
            WaterPerSnowCm = waterPerSnowCm;
            PowerCostPerSnowCm = powerCostPerSnowCm;
            WindLimitKph = windLimitKph;
        }

        private static readonly SnowGunSpec Lance = new SnowGunSpec(SnowGunType.Lance,
            "Air-water lance", SnowCannon.BuildCost, 48.0, 120.0, 28.0, 0.16, 22.0, 50.0);
        private static readonly SnowGunSpec FanGun = new SnowGunSpec(SnowGunType.FanGun,
            "Fan gun", 42000.0, 68.0, 180.0, 52.0, 0.27, 34.0, 42.0);

        public static SnowGunSpec Get(SnowGunType type)
        {
            return type == SnowGunType.FanGun ? FanGun : Lance;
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
        public double FacilityRevenue;
        public double FacilityCost;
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
        public double LiftRiders;
        public double LiftQueuePeak;
        public double LiftWaitMinutes;
        public double LiftEnergyCost;
        public double LiftEmergencyCost;
        public double LiftDowntimeMinutes;
        public int LiftBreakdowns;
        public int LiftsWindHeld;
        public int LiftTrips;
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
