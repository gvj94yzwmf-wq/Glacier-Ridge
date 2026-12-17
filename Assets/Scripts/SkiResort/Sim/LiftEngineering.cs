using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    /// <summary>
    /// Engineering and day-to-day operations for the lift fleet. Everything here is pure
    /// C# so the Unity layer can only render what the simulation decides: line geometry,
    /// carrier spacing, drive-line wear, wind holds, power draw, queues and service history.
    /// </summary>
    public static class LiftEngineering
    {
        public const double ElectricityDollarsPerKwh = 0.135;
        public const double DesignOperatingHours = 8.0;
        public const double LoadUnloadMinutes = 0.85;

        // Surface tows need less clearance than a chair, gondolas need the most.
        private const double SurfaceTowClearanceM = 4.6;
        private const double ChairClearanceM = 6.4;
        private const double GondolaClearanceM = 9.0;

        /// <summary>Design tower layout for a straight lift line. The Unity layer replaces the
        /// ground elevations with surveyed terrain but keeps this spacing and count.</summary>
        public static LiftTower[] BuildTowerPlan(LiftKind kind, double lengthM, double verticalM)
        {
            LiftSpec spec = LiftSpec.Get(kind);
            if (lengthM < 1.0)
                return new LiftTower[0];

            int spans = Math.Max(2, (int)Math.Round(lengthM / Math.Max(20.0, spec.TowerSpacingM)));
            int towerCount = Math.Max(1, spans - 1);
            // Never let a span exceed the manufacturer's maximum, even on a long line.
            int minimumForSpans = Math.Max(1, (int)Math.Ceiling(lengthM / Math.Max(30.0, spec.MaxSpanM)) - 1);
            towerCount = Math.Max(towerCount, minimumForSpans);

            double clearance = ClearanceFor(kind);
            LiftTower[] towers = new LiftTower[towerCount];
            for (int i = 0; i < towerCount; i++)
            {
                double t = (i + 1.0) / (towerCount + 1.0);
                double distance = lengthM * t;
                double ground = verticalM * t;
                double sag = SpanSagM(spec, lengthM / (towerCount + 1.0));
                towers[i] = new LiftTower
                {
                    Index = i,
                    DistanceM = distance,
                    GroundM = ground,
                    CableM = ground + clearance + sag,
                    HeightM = clearance + sag,
                    SpanFromPreviousM = i == 0 ? distance : distance - towers[i - 1].DistanceM,
                    FootingGrade = 0.0
                };
            }
            return towers;
        }

        /// <summary>Replaces the design plan with surveyed tower positions from the terrain layer.</summary>
        public static void ApplyTowerSurvey(Lift lift, LiftTower[] towers)
        {
            if (lift == null)
                return;
            if (towers == null || towers.Length == 0)
            {
                lift.Towers = BuildTowerPlan(lift.Kind, lift.LengthM, lift.VerticalM);
                return;
            }

            double previous = 0.0;
            for (int i = 0; i < towers.Length; i++)
            {
                LiftTower tower = towers[i];
                tower.Index = i;
                tower.SpanFromPreviousM = Math.Max(0.0, tower.DistanceM - previous);
                previous = tower.DistanceM;
                if (tower.HeightM <= 0.0)
                    tower.HeightM = Math.Max(0.0, tower.CableM - tower.GroundM);
            }
            lift.Towers = towers;
        }

        public static double ClearanceFor(LiftKind kind)
        {
            if (kind == LiftKind.Drag)
                return SurfaceTowClearanceM;
            if (kind == LiftKind.Gondola)
                return GondolaClearanceM;
            return ChairClearanceM;
        }

        /// <summary>Approximate mid-span catenary sag for a given span.</summary>
        public static double SpanSagM(LiftSpec spec, double spanM)
        {
            double ratio = MathUtil.Clamp(spanM / Math.Max(40.0, spec.MaxSpanM), 0.0, 1.4);
            return 0.35 + ratio * ratio * 1.6;
        }

        /// <summary>Called once when a lift is commissioned.</summary>
        public static void Initialize(Lift lift, int day)
        {
            if (lift == null)
                return;
            LiftSpec spec = lift.Spec;
            lift.Condition = 1.0;
            lift.DriveCondition = 1.0;
            lift.GripCondition = 1.0;
            lift.CableCondition = 1.0;
            lift.BrakeCondition = 1.0;
            lift.TowerCondition = 1.0;
            lift.MotorLoadPercent = 58.0;
            lift.ServiceIntervalDays = (int)Math.Round(spec.ServiceIntervalDays);
            lift.DaysSinceService = 0;
            lift.LastServiceDay = day;
            lift.LastBreakdownDay = -1;
            lift.Towers = BuildTowerPlan(lift.Kind, lift.LengthM, lift.VerticalM);
            lift.StatusNote = "Ready";
            lift.MaintenanceLog = "Commissioned on day " + day + " · " + lift.TowerCount + " towers · " +
                LiftText.Number(lift.CarriersOnLine) + " carriers on line.";
        }

        /// <summary>Fills any missing detail on lifts restored from an older save.</summary>
        public static void Migrate(Lift lift)
        {
            if (lift == null)
                return;
            LiftSpec spec = lift.Spec;
            if (string.IsNullOrEmpty(lift.Name))
                lift.Name = spec.Name + " " + lift.Id;
            if (lift.Condition <= 0.0)
                lift.Condition = 1.0;
            if (lift.DriveCondition <= 0.0)
                lift.DriveCondition = lift.Condition;
            if (lift.GripCondition <= 0.0)
                lift.GripCondition = lift.Condition;
            if (lift.CableCondition <= 0.0)
                lift.CableCondition = lift.Condition;
            if (lift.BrakeCondition <= 0.0)
                lift.BrakeCondition = lift.Condition;
            if (lift.TowerCondition <= 0.0)
                lift.TowerCondition = lift.Condition;
            if (lift.ServiceIntervalDays <= 0)
                lift.ServiceIntervalDays = (int)Math.Round(spec.ServiceIntervalDays);
            if (lift.MotorLoadPercent <= 0.0)
                lift.MotorLoadPercent = 58.0;
            if (lift.Towers == null || lift.Towers.Length == 0)
                lift.Towers = BuildTowerPlan(lift.Kind, lift.LengthM, lift.VerticalM);
            if (string.IsNullOrEmpty(lift.StatusNote))
                lift.StatusNote = lift.IsOpen ? "Running" : "Stopped";
            if (string.IsNullOrEmpty(lift.MaintenanceLog))
                lift.MaintenanceLog = "No service history recorded before this season.";
            // Keep the headline figure honest for saves that only stored a single condition value.
            lift.Condition = lift.MechanicalCondition;
        }

        /// <summary>Riders per hour the lift can actually move today.</summary>
        public static double EffectiveHourlyCapacity(Lift lift, double staffingRatio, double techThroughputBonus)
        {
            if (lift == null || !lift.IsOpen || lift.WindHold)
                return 0.0;
            double staff = MathUtil.Clamp(staffingRatio, 0.25, 1.25);
            return lift.LoadedRidersPerHour * staff * (1.0 + techThroughputBonus);
        }

        /// <summary>Daily design seats for a proposed line, used by the construction preview.</summary>
        public static double ProjectedDailySeats(LiftKind kind, double staffingRatio, double techThroughputBonus, double openHours)
        {
            LiftSpec spec = LiftSpec.Get(kind);
            return spec.RidersPerHour * spec.LoadFactor * MathUtil.Clamp(staffingRatio, 0.25, 1.25) *
                (1.0 + techThroughputBonus) * openHours;
        }

        public static double ProjectedRideMinutes(LiftKind kind, double lengthM)
        {
            return LiftSpec.Get(kind).RideTimeMinutes(lengthM);
        }

        /// <summary>
        /// Overnight maintenance, weather and reliability pass. Mutates the lift's wear,
        /// energy use and service state, and reports anything the resort should pay for.
        /// Traffic is recorded later, once the day's guest demand is known.
        /// </summary>
        public static LiftOperationsResult PrepareDay(Lift lift, int day, double windKph, double staffingRatio,
            double techThroughputBonus, double openHours, bool operating, Rng rng,
            double breakdownRiskMultiplier = 1.0, double emergencyCostMultiplier = 1.0, double energyCostMultiplier = 1.0)
        {
            LiftOperationsResult result = new LiftOperationsResult();
            if (lift == null)
                return result;

            lift.WindHold = false;
            lift.QueueLength = 0.0;
            lift.PeakQueue = 0.0;
            lift.WaitMinutes = 0.0;
            lift.RidersYesterday = 0.0;
            lift.UptimeMinutes = 0.0;
            lift.DowntimeMinutes = 0.0;
            lift.EnergyKwhYesterday = 0.0;
            lift.EnergyCostYesterday = 0.0;
            lift.MotorLoadPercent = 0.0;

            if (!operating || !lift.IsOpen)
            {
                lift.StatusNote = operating ? "Stopped" : "Winter closed";
                lift.Condition = lift.MechanicalCondition;
                return result;
            }

            LiftSpec spec = lift.Spec;
            double effectiveWind = windKph * (1.0 + 0.18 * (1.0 - lift.TowerCondition));
            double mps = effectiveWind / 3.6;
            result.EffectiveWindKph = effectiveWind;

            if (effectiveWind >= spec.WindLimitKph)
            {
                lift.WindHold = true;
                lift.DowntimeMinutes = openHours * 60.0;
                result.DowntimeMinutes = lift.DowntimeMinutes;
                result.WindHeld = true;
                lift.StatusNote = "Wind hold · " + Math.Round(effectiveWind) + " kph exceeds " +
                    Math.Round(spec.WindLimitKph) + " kph limit";
                Log(lift, day, "Wind hold all day at " + Math.Round(effectiveWind) + " kph.");
                lift.Condition = lift.MechanicalCondition;
                return result;
            }

            bool derated = effectiveWind > spec.WindLimitKph * 0.82;
            double windFactor = derated ? MathUtil.Clamp(1.0 - (effectiveWind - spec.WindLimitKph * 0.82) /
                Math.Max(1.0, spec.WindLimitKph * 0.18) * 0.35, 0.6, 1.0) : 1.0;
            result.CapacityFactor = windFactor;
            result.WindDerated = derated;

            double hours = openHours;
            bool breakdown = false;
            double risk = lift.BreakdownRisk;
            double failureChance = Math.Min(0.06, risk * 0.038) + (lift.ServiceDue ? 0.004 : 0.0);
            if (spec.Drive == LiftDriveType.Detachable || spec.Drive == LiftDriveType.Gondola)
                failureChance *= 1.18;
            failureChance *= MathUtil.Clamp(breakdownRiskMultiplier, 0.05, 1.0);
            if (rng != null && rng.Chance((float)failureChance))
            {
                breakdown = true;
                double lostHours = Math.Min(hours * 0.7, 2.2 + risk * 2.5);
                result.DowntimeMinutes = lostHours * 60.0;
                result.EmergencyCost = Math.Round((spec.BuildCost(lift.LengthM) * (0.012 + risk * 0.018) + 1800.0) *
                    Math.Max(0.0, emergencyCostMultiplier));
                result.Breakdown = true;
                lift.BreakdownsLifetime++;
                lift.EmergencyRepairs++;
                lift.LastBreakdownDay = day;
                // The breakdown strikes the weakest assembly and shaves extra life off it.
                LiftComponent weakest = WeakestComponent(lift);
                DamageComponent(lift, weakest, 0.12 + risk * 0.18);
                hours = Math.Max(0.0, hours - lostHours);
                lift.StatusNote = "Repaired after a " + ComponentName(weakest).ToLowerInvariant() + " failure";
                Log(lift, day, "Unscheduled " + ComponentName(weakest).ToLowerInvariant() +
                    " failure · " + Math.Round(lostHours, 1) + " h lost · " + LiftText.Money(result.EmergencyCost) + " repair.");
            }
            else if (derated)
            {
                lift.StatusNote = "Running · wind restricted";
                Log(lift, day, "Running at reduced speed in " + Math.Round(effectiveWind) + " kph wind.");
            }
            else if (lift.ServiceDue)
            {
                lift.StatusNote = "Running · service overdue";
            }
            else
            {
                lift.StatusNote = "Running";
            }

            // Rope wear follows carrier loads, not the number of carriers hanging on the line:
            // one loaded carrier per interval is the cycle count that bends the strand.
            double carrierPasses = Math.Max(1.0, spec.RidersPerHour / Math.Max(1, spec.SeatsPerCarrier) * hours * 0.78);
            double load = MathUtil.Clamp(0.55 + 0.35 * windFactor, 0.0, 1.0);
            double wearMultiplier = lift.ServiceDue ? 1.65 : 1.0;
            if (lift.DaysSinceService > lift.ServiceIntervalDays)
                wearMultiplier += Math.Min(0.55, (lift.DaysSinceService - lift.ServiceIntervalDays) /
                    Math.Max(1.0, lift.ServiceIntervalDays) * 0.55);

            // Each assembly wears for a different reason: hours under load, carrier cycles,
            // braking events, or freeze-thaw on the tower foundations.
            lift.DriveCondition -= 0.00004 * hours * (0.6 + load) * wearMultiplier *
                (spec.Drive == LiftDriveType.Detachable ? 1.12 : 1.0);
            double gripRate = spec.Drive == LiftDriveType.Detachable ? 0.00016
                : spec.Drive == LiftDriveType.Gondola ? 0.00012
                : spec.Drive == LiftDriveType.FixedGrip ? 0.00005 : 0.00003;
            lift.GripCondition -= gripRate * hours * (0.55 + load) * wearMultiplier;
            // A haul rope should lose roughly a tenth of its service life per season of
            // heavy use, not fail in one winter, so cycles count for very little each.
            lift.CableCondition -= carrierPasses * 1.0e-7 * (1.0 + Math.Max(0.0, 1.0 - lift.TowerCondition) * 0.8);
            lift.BrakeCondition -= (0.00005 * hours + (breakdown ? 0.004 : 0.0) + (derated ? 0.0012 : 0.0)) * wearMultiplier;
            lift.TowerCondition -= 0.000016 * hours * (1.0 + Math.Abs(lift.VerticalM) / Math.Max(1.0, lift.LengthM) * 2.0);

            lift.DriveCondition = MathUtil.Clamp(lift.DriveCondition, 0.04, 1.0);
            lift.GripCondition = MathUtil.Clamp(lift.GripCondition, 0.04, 1.0);
            lift.CableCondition = MathUtil.Clamp(lift.CableCondition, 0.04, 1.0);
            lift.BrakeCondition = MathUtil.Clamp(lift.BrakeCondition, 0.04, 1.0);
            lift.TowerCondition = MathUtil.Clamp(lift.TowerCondition, 0.04, 1.0);
            lift.MotorLoadPercent = MathUtil.Clamp(52.0 + 22.0 * load + (1.0 - lift.DriveCondition) * 18.0, 20.0, 112.0);
            lift.Vibration = MathUtil.Clamp((1.0 - lift.CableCondition) * 0.65 + (1.0 - lift.GripCondition) * 0.35, 0.0, 1.0);
            lift.Condition = lift.MechanicalCondition;

            lift.DaysSinceService++;
            if (lift.DaysSinceService == lift.ServiceIntervalDays + 1)
                Log(lift, day, "Service interval exceeded; friction and failure risk are climbing.");

            double poweredHours = hours * 0.86 + (derated ? 0.15 : 0.0);
            lift.EnergyKwhYesterday = lift.PowerDrawKw * poweredHours;
            lift.EnergyCostYesterday = lift.EnergyKwhYesterday * ElectricityDollarsPerKwh * Math.Max(0.0, energyCostMultiplier);
            lift.UptimeMinutes = hours * 60.0;
            lift.DowntimeMinutes = Math.Max(0.0, openHours * 60.0 - lift.UptimeMinutes);

            result.DowntimeMinutes = lift.DowntimeMinutes;
            result.EnergyKwh = lift.EnergyKwhYesterday;
            result.EnergyCost = lift.EnergyCostYesterday;
            result.MotorLoadPercent = lift.MotorLoadPercent;
            result.HourlyCapacity = EffectiveHourlyCapacity(lift, staffingRatio, techThroughputBonus) * windFactor;
            result.OperatingHours = hours;
            return result;
        }

        /// <summary>Records the guests the lift actually carried and the queue they left behind.</summary>
        public static void RecordTraffic(Lift lift, double riders, double demandRiders, double hourlyCapacity, double openHours)
        {
            if (lift == null)
                return;
            double capacity = Math.Max(0.0, hourlyCapacity);
            double carried = Math.Max(0.0, Math.Min(riders, demandRiders));
            lift.RidersYesterday = carried;
            lift.RidersLifetime += carried;
            lift.QueueLength = Math.Max(0.0, demandRiders - carried);
            lift.PeakQueue = lift.QueueLength;
            double perMinute = capacity / 60.0;
            lift.WaitMinutes = perMinute > 0.01 ? MathUtil.Clamp(lift.QueueLength / perMinute, 0.0, 240.0) : 0.0;
            if (lift.QueueLength > 0.5 && lift.WaitMinutes < 0.5)
                lift.WaitMinutes = 0.5;
            if (openHours <= 0.0)
                lift.WaitMinutes = 0.0;
        }

        /// <summary>Full mechanical overhaul: restores every assembly and resets the service clock.</summary>
        public static void Overhaul(Lift lift, int day, string note)
        {
            if (lift == null)
                return;
            lift.DriveCondition = 1.0;
            lift.GripCondition = 1.0;
            lift.CableCondition = 1.0;
            lift.BrakeCondition = 1.0;
            lift.TowerCondition = Math.Min(1.0, lift.TowerCondition + 0.35);
            lift.Condition = lift.MechanicalCondition;
            lift.DaysSinceService = 0;
            lift.LastServiceDay = day;
            lift.Vibration = 0.0;
            lift.OverhaulsLifetime++;
            lift.StatusNote = "Freshly serviced";
            Log(lift, day, string.IsNullOrEmpty(note) ? "Full drive-line overhaul completed." : note);
        }

        public static double OverhaulCost(Lift lift)
        {
            if (lift == null)
                return 0.0;
            return lift.Spec.BuildCost(lift.LengthM) * (0.02 + 0.22 * (1.0 - lift.MechanicalCondition));
        }

        public static double ComponentReplacementCost(Lift lift, LiftComponent component)
        {
            if (lift == null)
                return 0.0;
            double build = lift.Spec.BuildCost(lift.LengthM);
            double fraction;
            double condition;
            switch (component)
            {
                case LiftComponent.Drive:
                    fraction = 0.11; condition = lift.DriveCondition; break;
                case LiftComponent.Grips:
                    fraction = 0.055; condition = lift.GripCondition; break;
                case LiftComponent.Cable:
                    fraction = 0.09; condition = lift.CableCondition; break;
                case LiftComponent.Brakes:
                    fraction = 0.032; condition = lift.BrakeCondition; break;
                default:
                    fraction = 0.07; condition = lift.TowerCondition; break;
            }
            return build * fraction * (0.30 + 0.70 * (1.0 - condition));
        }

        public static double GetComponentCondition(Lift lift, LiftComponent component)
        {
            if (lift == null)
                return 0.0;
            switch (component)
            {
                case LiftComponent.Drive: return lift.DriveCondition;
                case LiftComponent.Grips: return lift.GripCondition;
                case LiftComponent.Cable: return lift.CableCondition;
                case LiftComponent.Brakes: return lift.BrakeCondition;
                default: return lift.TowerCondition;
            }
        }

        public static void SetComponentCondition(Lift lift, LiftComponent component, double value)
        {
            if (lift == null)
                return;
            value = MathUtil.Clamp(value, 0.04, 1.0);
            switch (component)
            {
                case LiftComponent.Drive: lift.DriveCondition = value; break;
                case LiftComponent.Grips: lift.GripCondition = value; break;
                case LiftComponent.Cable: lift.CableCondition = value; break;
                case LiftComponent.Brakes: lift.BrakeCondition = value; break;
                default: lift.TowerCondition = value; break;
            }
            lift.Condition = lift.MechanicalCondition;
        }

        public static string ComponentName(LiftComponent component)
        {
            switch (component)
            {
                case LiftComponent.Drive: return "Drive";
                case LiftComponent.Grips: return "Grips";
                case LiftComponent.Cable: return "Haul rope";
                case LiftComponent.Brakes: return "Brakes";
                default: return "Foundations";
            }
        }

        public static string ComponentNote(Lift lift, LiftComponent component)
        {
            switch (component)
            {
                case LiftComponent.Drive:
                    return "Motor, gearbox and bullwheel · " + Math.Round(lift.PowerDrawKw) + " kW draw";
                case LiftComponent.Grips:
                    return lift.Spec.Drive == LiftDriveType.Detachable
                        ? "Detachable grips and carriage assemblies"
                        : "Fixed grips and carrier hangers";
                case LiftComponent.Cable:
                    return lift.TowerCount + " spans · max " + Math.Round(lift.MaxSpanM) + " m";
                case LiftComponent.Brakes:
                    return "Service and emergency braking systems";
                default:
                    return "Tower footings, sheave trains and alignment";
            }
        }

        public static LiftComponent WeakestComponent(Lift lift)
        {
            if (lift == null)
                return LiftComponent.Drive;
            LiftComponent weakest = LiftComponent.Drive;
            double lowest = lift.DriveCondition;
            if (lift.GripCondition < lowest) { lowest = lift.GripCondition; weakest = LiftComponent.Grips; }
            if (lift.CableCondition < lowest) { lowest = lift.CableCondition; weakest = LiftComponent.Cable; }
            if (lift.BrakeCondition < lowest) { lowest = lift.BrakeCondition; weakest = LiftComponent.Brakes; }
            if (lift.TowerCondition < lowest) { lowest = lift.TowerCondition; weakest = LiftComponent.Towers; }
            return weakest;
        }

        private static void DamageComponent(Lift lift, LiftComponent component, double amount)
        {
            SetComponentCondition(lift, component, GetComponentCondition(lift, component) - amount);
        }

        public static string ConditionBand(double condition)
        {
            if (condition >= 0.92) return "Excellent";
            if (condition >= 0.78) return "Good";
            if (condition >= 0.62) return "Fair";
            if (condition >= 0.45) return "Worn";
            if (condition >= 0.28) return "Poor";
            return "Critical";
        }

        public static string RiskBand(double risk)
        {
            if (risk >= 0.55) return "Severe";
            if (risk >= 0.38) return "High";
            if (risk >= 0.22) return "Elevated";
            if (risk >= 0.10) return "Moderate";
            return "Low";
        }

        private static void Log(Lift lift, int day, string message)
        {
            string entry = "D" + day + " " + message;
            lift.MaintenanceLog = string.IsNullOrEmpty(lift.MaintenanceLog) ? entry
                : lift.MaintenanceLog + "\n" + entry;
            if (lift.MaintenanceLog.Length > 420)
                lift.MaintenanceLog = lift.MaintenanceLog.Substring(lift.MaintenanceLog.Length - 420);
        }

        /// <summary>Everything the inspection card needs, with no Unity dependencies.</summary>
        public static LiftInspectionReport Inspect(Lift lift, IList<Run> runs, double staffingRatio,
            double techThroughputBonus, double openHours, double windKph, ResortSpatialIndex spatial = null)
        {
            LiftInspectionReport report = new LiftInspectionReport();
            if (lift == null)
            {
                report.Headline = "No lift selected";
                report.Status = "Select a lift from the fleet list.";
                return report;
            }
            Migrate(lift);
            LiftSpec spec = lift.Spec;
            double design = spec.RidersPerHour;
            double current = EffectiveHourlyCapacity(lift, staffingRatio, techThroughputBonus);
            int served = 0;
            double servedVertical = 0.0;
            List<Run> spatialRuns = null;
            if (spatial != null && spatial.IsBuilt)
            {
                spatialRuns = new List<Run>(8);
                spatial.QueryRunsNearTop(lift.TopX, lift.TopZ, ResortSim.LiftServiceRadiusM, spatialRuns);
            }
            for (int i = 0; i < (spatialRuns != null ? spatialRuns.Count : (runs != null ? runs.Count : 0)); i++)
            {
                Run run = spatialRuns != null ? spatialRuns[i] : runs[i];
                if (run == null || !run.IsOpen)
                    continue;
                if (spatialRuns == null)
                {
                    double dx = lift.TopX - run.TopX;
                    double dz = lift.TopZ - run.TopZ;
                    if (dx * dx + dz * dz > ResortSim.LiftServiceRadiusM * ResortSim.LiftServiceRadiusM)
                        continue;
                }
                served++;
                servedVertical += run.VerticalM;
            }

            report.Headline = lift.Name;
            report.Status = lift.WindHold ? "Wind hold"
                : !lift.IsOpen ? "Stopped"
                : lift.ServiceDue ? "Running · service overdue"
                : lift.StatusNote;
            report.Condition = lift.MechanicalCondition;
            report.ConditionText = ConditionBand(lift.MechanicalCondition);
            report.Risk = lift.BreakdownRisk;
            report.RiskText = RiskBand(lift.BreakdownRisk);
            report.ServedRuns = served;
            report.ServedVerticalM = servedVertical;
            report.StaffRequired = spec.StaffRequired;
            report.WindLimitKph = spec.WindLimitKph;
            report.CurrentWindKph = windKph;
            report.DesignCapacity = design;
            report.EffectiveCapacity = current;
            report.RideTimeMinutes = lift.RideTimeMinutes;
            report.LineSpeedMps = lift.LineSpeedMps;
            report.CarrierSpacingM = lift.CarrierSpacingM;
            report.Carriers = lift.CarriersOnLine;
            report.TowerCount = lift.TowerCount;
            report.MaxSpanM = lift.MaxSpanM;
            report.AverageSpanM = lift.AverageSpanM;
            report.GradePercent = lift.LengthM > 0.01 ? lift.VerticalM / lift.LengthM * 100.0 : 0.0;
            report.UphillMetresPerMinute = lift.UphillMetresPerMinute;
            report.RidersYesterday = lift.RidersYesterday;
            report.RidersLifetime = lift.RidersLifetime;
            report.Queue = lift.QueueLength;
            report.WaitMinutes = lift.WaitMinutes;
            report.UptimeMinutes = lift.UptimeMinutes;
            report.DowntimeMinutes = lift.DowntimeMinutes;
            report.EnergyKwh = lift.EnergyKwhYesterday;
            report.EnergyCost = lift.EnergyCostYesterday;
            report.BreakdownRisk = lift.BreakdownRisk;
            report.ServiceDue = lift.ServiceDue;
            report.DaysUntilService = lift.DaysUntilService;
            report.LastServiceDay = lift.LastServiceDay;
            report.BreakdownsLifetime = lift.BreakdownsLifetime;
            report.OverhaulsLifetime = lift.OverhaulsLifetime;
            report.MaintenanceLog = lift.MaintenanceLog;
            report.MechanicalCondition = lift.MechanicalCondition;

            report.Metrics.Add(new LiftMetric("Line", Math.Round(lift.LengthM).ToString("N0") + " m",
                Math.Round(lift.VerticalM).ToString("N0") + " m vertical · " + report.GradePercent.ToString("0.0") + "% grade", 1.0));
            report.Metrics.Add(new LiftMetric("Ride time", report.RideTimeMinutes.ToString("0.0") + " min",
                lift.LineSpeedMps.ToString("0.0") + " m/s · " + spec.SeatsPerCarrier + " per carrier", 1.0));
            report.Metrics.Add(new LiftMetric("Capacity", Math.Round(current).ToString("N0") + "/hr",
                Math.Round(design).ToString("N0") + " design · " + Math.Round(current * openHours).ToString("N0") + " seats/day", design > 0.0 ? current / design : 0.0));
            report.Metrics.Add(new LiftMetric("Carriers", lift.CarriersOnLine.ToString("N0"),
                lift.CarrierSpacingM.ToString("0") + " m spacing · " + lift.TowerCount + " towers", 1.0));
            report.Metrics.Add(new LiftMetric("Queue", Math.Round(lift.QueueLength).ToString("N0"),
                lift.WaitMinutes.ToString("0") + " min wait · " + Math.Round(lift.RidersYesterday).ToString("N0") + " riders yesterday",
                lift.WaitMinutes <= 0.1 ? 1.0 : MathUtil.Clamp(1.0 - lift.WaitMinutes / 45.0, 0.0, 1.0)));
            report.Metrics.Add(new LiftMetric("Uptime", UptimePercent(lift).ToString("0") + "%",
                Math.Round(lift.DowntimeMinutes).ToString("N0") + " min down · " + Math.Round(lift.EnergyKwhYesterday).ToString("N0") + " kWh",
                UptimePercent(lift) / 100.0));
            report.Metrics.Add(new LiftMetric("Service", lift.ServiceDue ? "OVERDUE" : lift.DaysUntilService + " days",
                "interval " + lift.ServiceIntervalDays + " days · last day " + lift.LastServiceDay,
                lift.ServiceIntervalDays > 0 ? 1.0 - MathUtil.Clamp(lift.DaysSinceService / (double)lift.ServiceIntervalDays, 0.0, 1.0) : 1.0));
            report.Metrics.Add(new LiftMetric("Reliability", report.RiskText,
                lift.BreakdownsLifetime + " failures · " + lift.EmergencyRepairs + " emergency repairs", 1.0 - lift.BreakdownRisk));
            report.Metrics.Add(new LiftMetric("Terrain", served + " trail" + (served == 1 ? "" : "s"),
                served > 0 ? Math.Round(servedVertical).ToString("N0") + " m of served vertical" : "No open trail top within 140 m", served > 0 ? 1.0 : 0.0));

            for (int i = 0; i < 5; i++)
            {
                LiftComponent component = (LiftComponent)i;
                double condition = GetComponentCondition(lift, component);
                report.Components.Add(new LiftMetric(ComponentName(component),
                    Math.Round(condition * 100.0) + "%",
                    ComponentNote(lift, component) + " · replace " + LiftText.Money(ComponentReplacementCost(lift, component)),
                    condition));
            }

            if (lift.WindHold)
                report.Warnings.Add("Wind hold: gusts of " + Math.Round(windKph) + " kph are above this lift's " +
                    Math.Round(spec.WindLimitKph) + " kph operating limit.");
            if (lift.ServiceDue)
                report.Warnings.Add("Service overdue by " + Math.Max(0, lift.DaysSinceService - lift.ServiceIntervalDays) +
                    " days. Wear and breakdown risk are accelerating.");
            if (lift.MechanicalCondition < 0.5)
                report.Warnings.Add("Drive-line condition is poor. Overhaul before the next busy period.");
            if (lift.MaxSpanM > spec.MaxSpanM + 0.5)
                report.Warnings.Add("Longest span " + Math.Round(lift.MaxSpanM) + " m exceeds the " +
                    Math.Round(spec.MaxSpanM) + " m design limit. Add a tower.");
            if (served == 0)
                report.Warnings.Add("No open trail tops out within 140 m, so this lift currently carries no skiers to terrain.");
            if (report.Warnings.Count == 0)
                report.Warnings.Add("No mechanical or alignment warnings. Keep the service interval on schedule.");

            if (lift.WindHold)
                report.Recommendation = "Wait for the wind to ease; a lower-profile lift on this exposure would run more often.";
            else if (lift.ServiceDue)
                report.Recommendation = "Book a " + LiftText.Money(OverhaulCost(lift)) + " overhaul to reset the service clock.";
            else if (lift.MechanicalCondition < 0.72)
                report.Recommendation = "Replace " + ComponentName(WeakestComponent(lift)).ToLowerInvariant() +
                    " or overhaul for " + LiftText.Money(OverhaulCost(lift)) + ".";
            else if (served == 0)
                report.Recommendation = "Cut a trail from this top station or move the top terminal closer to an existing trail.";
            else if (lift.WaitMinutes > 18.0)
                report.Recommendation = "Queues are long. Add capacity or shift demand with pricing before marketing.";
            else
                report.Recommendation = "Lift is in good order. Next service in " + lift.DaysUntilService + " days.";
            return report;
        }

        /// <summary>Adds a timestamped line to the lift's visible maintenance history.</summary>
        public static void NoteService(Lift lift, int day, string message)
        {
            if (lift == null || string.IsNullOrEmpty(message))
                return;
            Log(lift, day, message);
            lift.Condition = lift.MechanicalCondition;
        }

        public static double UptimePercent(Lift lift)
        {
            if (lift == null)
                return 0.0;
            double total = lift.UptimeMinutes + lift.DowntimeMinutes;
            return total <= 0.01 ? 100.0 : MathUtil.Clamp(lift.UptimeMinutes / total * 100.0, 0.0, 100.0);
        }

        /// <summary>Fleet-level totals and bottleneck advice for the Resort tab.</summary>
        public static LiftFleetReport BuildFleetReport(IList<Lift> lifts, double staffingRatio,
            double techThroughputBonus, double openHours, double windKph, double energyCostMultiplier = 1.0)
        {
            LiftFleetReport report = new LiftFleetReport();
            if (lifts == null || lifts.Count == 0)
            {
                report.Recommendation = "No lifts yet. Build one that reaches an open trail top.";
                return report;
            }

            double capacity = 0.0;
            double design = 0.0;
            double condition = 0.0;
            double energy = 0.0;
            int towers = 0;
            int carriers = 0;
            int windHolds = 0;
            int serviceDue = 0;
            int breakdowns = 0;
            Lift lowest = lifts[0];
            Lift busiest = lifts[0];
            for (int i = 0; i < lifts.Count; i++)
            {
                Lift lift = lifts[i];
                double current = EffectiveHourlyCapacity(lift, staffingRatio, techThroughputBonus);
                capacity += current;
                design += lift.Spec.RidersPerHour * lift.Spec.LoadFactor;
                condition += lift.MechanicalCondition;
                energy += lift.EnergyCostPerDay * Math.Max(0.0, energyCostMultiplier);
                towers += lift.TowerCount;
                carriers += lift.CarriersOnLine;
                breakdowns += lift.BreakdownsLifetime;
                if (lift.WindHold) windHolds++;
                if (lift.ServiceDue) serviceDue++;
                if (lift.MechanicalCondition < lowest.MechanicalCondition) lowest = lift;
                if (lift.WaitMinutes > busiest.WaitMinutes) busiest = lift;
            }

            report.Count = lifts.Count;
            report.OpenCount = 0;
            for (int i = 0; i < lifts.Count; i++)
                if (lifts[i].IsOpen) report.OpenCount++;
            report.HourlyCapacity = capacity;
            report.DesignHourlyCapacity = design;
            report.DailySeats = capacity * openHours;
            report.AverageCondition = condition / lifts.Count;
            report.AverageConditionText = ConditionBand(report.AverageCondition);
            report.EnergyCostPerDay = energy;
            report.TowerCount = towers;
            report.CarrierCount = carriers;
            report.WindHolds = windHolds;
            report.ServiceDueCount = serviceDue;
            report.BreakdownsLifetime = breakdowns;
            report.Utilisation = design > 0.01 ? capacity / design : 0.0;
            report.LowestLift = lowest.Name;
            report.LowestCondition = lowest.MechanicalCondition;
            report.LongestQueueLift = busiest.Name;
            report.LongestQueueWait = busiest.WaitMinutes;

            report.Metrics.Add(new LiftMetric("Uphill capacity", Math.Round(capacity).ToString("N0") + "/hr",
                Math.Round(report.DailySeats).ToString("N0") + " seats/day at " + openHours.ToString("0") + " h", report.Utilisation));
            report.Metrics.Add(new LiftMetric("Fleet condition", Math.Round(report.AverageCondition * 100.0) + "%",
                report.AverageConditionText + " · " + report.ServiceDueCount + " service due", report.AverageCondition));
            report.Metrics.Add(new LiftMetric("Power", LiftText.Money(energy) + "/day",
                "motors and drives at " + windKph.ToString("0") + " kph wind", 1.0));
            report.Metrics.Add(new LiftMetric("Hardware", towers + " towers",
                carriers + " carriers · " + report.WindHolds + " wind holds", 1.0));

            if (windHolds > 0)
                report.Recommendation = windHolds + " lift" + (windHolds == 1 ? " is" : "s are") +
                    " held by wind. Expect displaced queues on sheltered lifts.";
            else if (serviceDue > 0)
                report.Recommendation = serviceDue + " lift" + (serviceDue == 1 ? " needs" : "s need") +
                    " service; schedule it before reliability drops.";
            else if (busiest.WaitMinutes > 18.0)
                report.Recommendation = busiest.Name + " has the longest queue at " + busiest.WaitMinutes.ToString("0") +
                    " minutes. Add capacity there before more marketing.";
            else if (report.AverageCondition < 0.7)
                report.Recommendation = "Fleet condition is " + report.AverageConditionText.ToLowerInvariant() +
                    ". Prioritise " + lowest.Name + ".";
            else if (capacity < 1000.0)
                report.Recommendation = "Capacity is light for anything beyond a local hill. Consider a faster lift.";
            else
                report.Recommendation = "Lift fleet is healthy and matched to current demand.";
            return report;
        }
    }

    /// <summary>Outcome of one lift's overnight maintenance and reliability pass.</summary>
    public sealed class LiftOperationsResult
    {
        public double HourlyCapacity;
        public double OperatingHours;
        public double DowntimeMinutes;
        public double EnergyKwh;
        public double EnergyCost;
        public double EmergencyCost;
        public double CapacityFactor = 1.0;
        public double MotorLoadPercent;
        public double EffectiveWindKph;
        public bool WindHeld;
        public bool WindDerated;
        public bool Breakdown;
    }

    public sealed class LiftInspectionReport
    {
        public string Headline = "";
        public string Status = "";
        public string ConditionText = "";
        public string RiskText = "";
        public string Recommendation = "";
        public string MaintenanceLog = "";
        public double Condition;
        public double MechanicalCondition;
        public double Risk;
        public double BreakdownRisk;
        public int ServedRuns;
        public double ServedVerticalM;
        public int StaffRequired;
        public double WindLimitKph;
        public double CurrentWindKph;
        public double DesignCapacity;
        public double EffectiveCapacity;
        public double RideTimeMinutes;
        public double LineSpeedMps;
        public double CarrierSpacingM;
        public int Carriers;
        public int TowerCount;
        public double MaxSpanM;
        public double AverageSpanM;
        public double GradePercent;
        public double UphillMetresPerMinute;
        public double RidersYesterday;
        public double RidersLifetime;
        public double Queue;
        public double WaitMinutes;
        public double UptimeMinutes;
        public double DowntimeMinutes;
        public double EnergyKwh;
        public double EnergyCost;
        public bool ServiceDue;
        public int DaysUntilService;
        public int LastServiceDay;
        public int BreakdownsLifetime;
        public int OverhaulsLifetime;
        public readonly List<LiftMetric> Metrics = new List<LiftMetric>();
        public readonly List<LiftMetric> Components = new List<LiftMetric>();
        public readonly List<string> Warnings = new List<string>();
    }

    public sealed class LiftFleetReport
    {
        public string Recommendation = "";
        public string AverageConditionText = "";
        public string LowestLift = "";
        public string LongestQueueLift = "";
        public double LongestQueueWait;
        public double LowestCondition;
        public double HourlyCapacity;
        public double DesignHourlyCapacity;
        public double DailySeats;
        public double AverageCondition;
        public double EnergyCostPerDay;
        public double Utilisation;
        public int Count;
        public int OpenCount;
        public int TowerCount;
        public int CarrierCount;
        public int WindHolds;
        public int ServiceDueCount;
        public int BreakdownsLifetime;
        public readonly List<LiftMetric> Metrics = new List<LiftMetric>();
    }

    /// <summary>Small formatting helpers shared by the pure reports.</summary>
    public static class LiftText
    {
        public static string Number(double value)
        {
            return Math.Round(value).ToString("N0");
        }

        public static string Money(double value)
        {
            return LoanBook.FormatMoney(value);
        }

        public static string Percent(double fraction)
        {
            return Math.Round(MathUtil.Clamp(fraction, 0.0, 1.0) * 100.0).ToString("0") + "%";
        }
    }
}
