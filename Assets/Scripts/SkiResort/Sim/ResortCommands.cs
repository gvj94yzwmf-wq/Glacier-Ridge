using System;
using System.Collections.Generic;

namespace AlpineResort.Sim
{
    /// <summary>Every player action that changes resort state goes through one of these.</summary>
    public enum ResortCommandKind
    {
        BuildRun,
        BuildLift,
        BuildSnowCannon,
        BuildFacility,
        RemoveRun,
        RemoveLift,
        RepairLift,
        ReplaceLiftComponent,
        GroomRun,
        HireStaff,
        FireStaff,
        BuyGroomer,
        StartResearch,
        UseStaffResearchOffer,
        Borrow,
        Repay,
        BuyStock,
        SellStock,
        AcceptBoardUpgrade,
        DeclineBoardUpgrade,
        ToggleRunOpen,
        ToggleAutoGroom,
        ToggleLiftOpen,
        SetTicketPrice,
        SetMarketingSpend,
        ToggleSnowmaking,
        CloseSeason,
        NextSeason
    }

    /// <summary>One immutable player command. Static factories keep call sites readable.</summary>
    public sealed class ResortCommand
    {
        public ResortCommandKind Kind { get; private set; }
        public int IntA { get; private set; }
        public int IntB { get; private set; }
        public float FloatA { get; private set; }
        public float FloatB { get; private set; }
        public float FloatC { get; private set; }
        public float FloatD { get; private set; }
        public double DoubleA { get; private set; }
        public double DoubleB { get; private set; }
        public double DoubleC { get; private set; }
        public string Text { get; private set; }
        public bool Flag { get; private set; }
        public LiftKind LiftKind { get; private set; }
        public SnowGunType SnowGunType { get; private set; }
        public LiftComponent LiftComponent { get; private set; }
        public FacilityKind FacilityKind { get; private set; }

        private ResortCommand(ResortCommandKind kind)
        {
            Kind = kind;
            Text = string.Empty;
        }

        public static ResortCommand BuildRun(float topX, float topZ, float bottomX, float bottomZ,
            double lengthM, double verticalM, double steepDeg, bool free = false)
        {
            return new ResortCommand(ResortCommandKind.BuildRun)
            {
                FloatA = topX, FloatB = topZ, FloatC = bottomX, FloatD = bottomZ,
                DoubleA = lengthM, DoubleB = verticalM, DoubleC = steepDeg, Flag = free
            };
        }

        public static ResortCommand BuildLift(LiftKind kind, float baseX, float baseZ, float topX, float topZ,
            double lengthM, double verticalM, bool free = false)
        {
            return new ResortCommand(ResortCommandKind.BuildLift)
            {
                LiftKind = kind, FloatA = baseX, FloatB = baseZ, FloatC = topX, FloatD = topZ,
                DoubleA = lengthM, DoubleB = verticalM, Flag = free
            };
        }

        public static ResortCommand BuildSnowCannon(float x, float z, SnowGunType type, bool free = false)
        {
            return new ResortCommand(ResortCommandKind.BuildSnowCannon)
            {
                FloatA = x, FloatB = z, SnowGunType = type, Flag = free
            };
        }

        public static ResortCommand BuildFacility(FacilityKind kind)
        {
            return new ResortCommand(ResortCommandKind.BuildFacility) { FacilityKind = kind };
        }

        public static ResortCommand RemoveRun(int runId)
        {
            return new ResortCommand(ResortCommandKind.RemoveRun) { IntA = runId };
        }

        public static ResortCommand RemoveLift(int liftId)
        {
            return new ResortCommand(ResortCommandKind.RemoveLift) { IntA = liftId };
        }

        public static ResortCommand RepairLift(int liftId)
        {
            return new ResortCommand(ResortCommandKind.RepairLift) { IntA = liftId };
        }

        public static ResortCommand ReplaceLiftComponent(int liftId, LiftComponent component)
        {
            return new ResortCommand(ResortCommandKind.ReplaceLiftComponent) { IntA = liftId, LiftComponent = component };
        }

        public static ResortCommand GroomRun(int runId)
        {
            return new ResortCommand(ResortCommandKind.GroomRun) { IntA = runId };
        }

        public static ResortCommand HireStaff(int count)
        {
            return new ResortCommand(ResortCommandKind.HireStaff) { IntA = count };
        }

        public static ResortCommand FireStaff(int count)
        {
            return new ResortCommand(ResortCommandKind.FireStaff) { IntA = count };
        }

        public static ResortCommand BuyGroomer()
        {
            return new ResortCommand(ResortCommandKind.BuyGroomer);
        }

        public static ResortCommand StartResearch(string nodeId)
        {
            return new ResortCommand(ResortCommandKind.StartResearch) { Text = nodeId ?? string.Empty };
        }

        public static ResortCommand UseStaffResearchOffer(string nodeId)
        {
            return new ResortCommand(ResortCommandKind.UseStaffResearchOffer) { Text = nodeId ?? string.Empty };
        }

        public static ResortCommand Borrow(int bankIndex, double amount, int termDays)
        {
            return new ResortCommand(ResortCommandKind.Borrow) { IntA = bankIndex, DoubleA = amount, IntB = termDays };
        }

        public static ResortCommand Repay(int loanId, double amount)
        {
            return new ResortCommand(ResortCommandKind.Repay) { IntA = loanId, DoubleA = amount };
        }

        public static ResortCommand BuyStock(string symbol, int shares)
        {
            return new ResortCommand(ResortCommandKind.BuyStock) { Text = symbol ?? string.Empty, IntA = shares };
        }

        public static ResortCommand SellStock(string symbol, int shares)
        {
            return new ResortCommand(ResortCommandKind.SellStock) { Text = symbol ?? string.Empty, IntA = shares };
        }

        public static ResortCommand AcceptBoardUpgrade(string projectId)
        {
            return new ResortCommand(ResortCommandKind.AcceptBoardUpgrade) { Text = projectId ?? string.Empty };
        }

        public static ResortCommand DeclineBoardUpgrade()
        {
            return new ResortCommand(ResortCommandKind.DeclineBoardUpgrade);
        }

        public static ResortCommand ToggleRunOpen(int runId)
        {
            return new ResortCommand(ResortCommandKind.ToggleRunOpen) { IntA = runId };
        }

        public static ResortCommand ToggleAutoGroom(int runId)
        {
            return new ResortCommand(ResortCommandKind.ToggleAutoGroom) { IntA = runId };
        }

        public static ResortCommand ToggleLiftOpen(int liftId)
        {
            return new ResortCommand(ResortCommandKind.ToggleLiftOpen) { IntA = liftId };
        }

        public static ResortCommand SetTicketPrice(double price)
        {
            return new ResortCommand(ResortCommandKind.SetTicketPrice) { DoubleA = price };
        }

        public static ResortCommand SetMarketingSpend(double spend)
        {
            return new ResortCommand(ResortCommandKind.SetMarketingSpend) { DoubleA = spend };
        }

        public static ResortCommand ToggleSnowmaking()
        {
            return new ResortCommand(ResortCommandKind.ToggleSnowmaking);
        }

        public static ResortCommand CloseSeason()
        {
            return new ResortCommand(ResortCommandKind.CloseSeason);
        }

        public static ResortCommand NextSeason()
        {
            return new ResortCommand(ResortCommandKind.NextSeason);
        }

        public string Describe()
        {
            switch (Kind)
            {
                case ResortCommandKind.BuildRun: return "BuildRun(" + FloatA.ToString("0.#") + "," + FloatB.ToString("0.#") + ")";
                case ResortCommandKind.BuildLift: return "BuildLift(" + LiftKind + ")";
                case ResortCommandKind.BuildSnowCannon: return "BuildSnowCannon(" + SnowGunType + ")";
                case ResortCommandKind.BuildFacility: return "BuildFacility(" + FacilityKind + ")";
                case ResortCommandKind.RemoveRun: return "RemoveRun(" + IntA + ")";
                case ResortCommandKind.RemoveLift: return "RemoveLift(" + IntA + ")";
                case ResortCommandKind.RepairLift: return "RepairLift(" + IntA + ")";
                case ResortCommandKind.ReplaceLiftComponent: return "ReplaceLiftComponent(" + IntA + "," + LiftComponent + ")";
                case ResortCommandKind.GroomRun: return "GroomRun(" + IntA + ")";
                case ResortCommandKind.HireStaff: return "HireStaff(" + IntA + ")";
                case ResortCommandKind.FireStaff: return "FireStaff(" + IntA + ")";
                case ResortCommandKind.BuyGroomer: return "BuyGroomer";
                case ResortCommandKind.StartResearch: return "StartResearch(" + Text + ")";
                case ResortCommandKind.UseStaffResearchOffer: return "UseStaffResearchOffer(" + Text + ")";
                case ResortCommandKind.Borrow: return "Borrow(" + IntA + "," + DoubleA.ToString("0") + ")";
                case ResortCommandKind.Repay: return "Repay(" + IntA + "," + DoubleA.ToString("0") + ")";
                case ResortCommandKind.BuyStock: return "BuyStock(" + Text + "," + IntA + ")";
                case ResortCommandKind.SellStock: return "SellStock(" + Text + "," + IntA + ")";
                case ResortCommandKind.AcceptBoardUpgrade: return "AcceptBoardUpgrade(" + Text + ")";
                case ResortCommandKind.DeclineBoardUpgrade: return "DeclineBoardUpgrade";
                case ResortCommandKind.ToggleRunOpen: return "ToggleRunOpen(" + IntA + ")";
                case ResortCommandKind.ToggleAutoGroom: return "ToggleAutoGroom(" + IntA + ")";
                case ResortCommandKind.ToggleLiftOpen: return "ToggleLiftOpen(" + IntA + ")";
                case ResortCommandKind.SetTicketPrice: return "SetTicketPrice(" + DoubleA.ToString("0.##") + ")";
                case ResortCommandKind.SetMarketingSpend: return "SetMarketingSpend(" + DoubleA.ToString("0.##") + ")";
                case ResortCommandKind.ToggleSnowmaking: return "ToggleSnowmaking";
                case ResortCommandKind.CloseSeason: return "CloseSeason";
                case ResortCommandKind.NextSeason: return "NextSeason";
                default: return Kind.ToString();
            }
        }
    }

    /// <summary>Outcome of one command, including what the presentation layer should refresh.</summary>
    public sealed class ResortCommandResult
    {
        public bool Success;
        public string Message = string.Empty;
        public string Error = string.Empty;
        public bool RefreshMap;
        public bool StructureChanged;
        public object Payload;

        public static ResortCommandResult Ok(string message, ResortCommand command)
        {
            return new ResortCommandResult
            {
                Success = true,
                Message = message ?? string.Empty,
                RefreshMap = command != null && CommandEffects.RefreshesMap(command.Kind),
                StructureChanged = command != null && CommandEffects.ChangesStructures(command.Kind)
            };
        }

        public static ResortCommandResult Fail(string error)
        {
            return new ResortCommandResult { Success = false, Error = string.IsNullOrEmpty(error) ? "That action is not available." : error };
        }
    }

    /// <summary>Shared rules for which commands need map or world structure refreshes.</summary>
    public static class CommandEffects
    {
        public static bool ChangesStructures(ResortCommandKind kind)
        {
            switch (kind)
            {
                case ResortCommandKind.BuildRun:
                case ResortCommandKind.BuildLift:
                case ResortCommandKind.BuildSnowCannon:
                case ResortCommandKind.BuildFacility:
                case ResortCommandKind.RemoveRun:
                case ResortCommandKind.RemoveLift:
                case ResortCommandKind.AcceptBoardUpgrade:
                case ResortCommandKind.CloseSeason:
                case ResortCommandKind.NextSeason:
                    return true;
                default:
                    return false;
            }
        }

        public static bool RefreshesMap(ResortCommandKind kind)
        {
            switch (kind)
            {
                case ResortCommandKind.BuildRun:
                case ResortCommandKind.BuildLift:
                case ResortCommandKind.BuildSnowCannon:
                case ResortCommandKind.BuildFacility:
                case ResortCommandKind.RemoveRun:
                case ResortCommandKind.RemoveLift:
                case ResortCommandKind.RepairLift:
                case ResortCommandKind.ReplaceLiftComponent:
                case ResortCommandKind.GroomRun:
                case ResortCommandKind.AcceptBoardUpgrade:
                case ResortCommandKind.ToggleRunOpen:
                case ResortCommandKind.ToggleLiftOpen:
                case ResortCommandKind.ToggleSnowmaking:
                case ResortCommandKind.CloseSeason:
                case ResortCommandKind.NextSeason:
                    return true;
                default:
                    return false;
            }
        }
    }

    /// <summary>One entry in the dispatcher's short audit log.</summary>
    public sealed class ResortCommandRecord
    {
        public readonly int Day;
        public readonly ResortCommandKind Kind;
        public readonly string Summary;
        public readonly bool Success;

        public ResortCommandRecord(int day, ResortCommandKind kind, string summary, bool success)
        {
            Day = day;
            Kind = kind;
            Summary = summary;
            Success = success;
        }
    }

    /// <summary>
    /// Single entry point for player commands. It validates and executes each action
    /// against the simulation, returns a uniform result, and keeps a short audit log.
    /// The HUD and world layer call this instead of changing simulation fields directly.
    /// </summary>
    public sealed class ResortCommandDispatcher
    {
        private readonly ResortSim _sim;
        private readonly List<ResortCommandRecord> _history = new List<ResortCommandRecord>(64);

        public const int HistoryLimit = 64;
        public int ExecutedCount { get; private set; }
        public int RejectedCount { get; private set; }
        public IList<ResortCommandRecord> History { get { return _history; } }

        public ResortCommandDispatcher(ResortSim sim)
        {
            _sim = sim;
        }

        public ResortCommandResult Execute(ResortCommand command)
        {
            if (command == null)
            {
                RejectedCount++;
                return ResortCommandResult.Fail("No command was given.");
            }
            if (_sim == null)
                return Reject(command, "No resort is loaded.");

            ResortCommandResult result = Dispatch(command);
            if (result == null)
                result = ResortCommandResult.Fail("That command is not supported.");
            if (result.Success)
                ExecutedCount++;
            else
                RejectedCount++;
            Record(command, result);
            return result;
        }

        private ResortCommandResult Dispatch(ResortCommand command)
        {
            string error;
            switch (command.Kind)
            {
                case ResortCommandKind.BuildRun:
                    {
                        if (!_sim.TryBuildRun(command.FloatA, command.FloatB, command.FloatC, command.FloatD,
                            command.DoubleA, command.DoubleB, command.DoubleC, command.Flag, out Run run, out error))
                            return ResortCommandResult.Fail(error);
                        ResortCommandResult result = ResortCommandResult.Ok(_sim.Message, command);
                        result.Payload = run;
                        return result;
                    }
                case ResortCommandKind.BuildLift:
                    {
                        if (!_sim.TryBuildLift(command.LiftKind, command.FloatA, command.FloatB, command.FloatC, command.FloatD,
                            command.DoubleA, command.DoubleB, command.Flag, out Lift lift, out error))
                            return ResortCommandResult.Fail(error);
                        ResortCommandResult result = ResortCommandResult.Ok(_sim.Message, command);
                        result.Payload = lift;
                        return result;
                    }
                case ResortCommandKind.BuildSnowCannon:
                    {
                        if (!_sim.TryBuildSnowCannon(command.FloatA, command.FloatB, command.SnowGunType, command.Flag,
                            out SnowCannon cannon, out error))
                            return ResortCommandResult.Fail(error);
                        ResortCommandResult result = ResortCommandResult.Ok(_sim.Message, command);
                        result.Payload = cannon;
                        return result;
                    }
                case ResortCommandKind.BuildFacility:
                    {
                        if (!_sim.TryBuildFacility(command.FacilityKind, out Facility facility, out error))
                            return ResortCommandResult.Fail(error);
                        ResortCommandResult result = ResortCommandResult.Ok(_sim.Message, command);
                        result.Payload = facility;
                        return result;
                    }
                case ResortCommandKind.RemoveRun:
                    return _sim.TryRemoveRun(command.IntA, out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.RemoveLift:
                    return _sim.TryRemoveLift(command.IntA, out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.RepairLift:
                    return _sim.TryRepairLift(command.IntA, out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.ReplaceLiftComponent:
                    return _sim.TryReplaceLiftComponent(command.IntA, command.LiftComponent, out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.GroomRun:
                    return _sim.TryGroomNow(command.IntA, out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.HireStaff:
                    return _sim.TryHire(Math.Max(1, command.IntA), out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.FireStaff:
                    return _sim.TryFire(Math.Max(1, command.IntA), out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.BuyGroomer:
                    return _sim.TryBuyGroomer(out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.StartResearch:
                    return _sim.TryStartResearch(command.Text, out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.UseStaffResearchOffer:
                    return _sim.TryUseStaffResearchOffer(command.Text, out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.Borrow:
                    return _sim.TryBorrow(command.IntA, command.DoubleA, command.IntB, out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.Repay:
                    return _sim.TryRepay(command.IntA, command.DoubleA, out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.BuyStock:
                    return _sim.TryBuyStock(command.Text, Math.Max(1, command.IntA), out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.SellStock:
                    return _sim.TrySellStock(command.Text, command.IntA, out error)
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail(error);
                case ResortCommandKind.AcceptBoardUpgrade:
                    {
                        bool accepted = _sim.AcceptBoardUpgrade(command.Text);
                        return accepted
                            ? ResortCommandResult.Ok(_sim.Message, command)
                            : ResortCommandResult.Fail(string.IsNullOrEmpty(_sim.Message) ? "That board proposal was not accepted." : _sim.Message);
                    }
                case ResortCommandKind.DeclineBoardUpgrade:
                    {
                        if (!_sim.BoardMeetingPending)
                            return ResortCommandResult.Fail("No board meeting is open.");
                        _sim.DeclineBoardMeeting();
                        return ResortCommandResult.Ok(_sim.Message, command);
                    }
                case ResortCommandKind.ToggleRunOpen:
                    return ToggleRunOpen(_sim.FindRun(command.IntA), command);
                case ResortCommandKind.ToggleAutoGroom:
                    {
                        Run run = _sim.FindRun(command.IntA);
                        if (run == null)
                            return ResortCommandResult.Fail("Run not found.");
                        run.AutoGroom = !run.AutoGroom;
                        return ResortCommandResult.Ok("Auto grooming for " + run.Name + " is now " +
                            (run.AutoGroom ? "on" : "manual") + ".", command);
                    }
                case ResortCommandKind.ToggleLiftOpen:
                    {
                        Lift lift = _sim.FindLift(command.IntA);
                        if (lift == null)
                            return ResortCommandResult.Fail("Lift not found.");
                        lift.IsOpen = !lift.IsOpen;
                        _sim.RefreshServedRuns();
                        return ResortCommandResult.Ok(lift.Name + (lift.IsOpen ? " started." : " stopped."), command);
                    }
                case ResortCommandKind.SetTicketPrice:
                    {
                        double price = double.IsNaN(command.DoubleA) || double.IsInfinity(command.DoubleA)
                            ? _sim.TicketPrice : MathUtil.Clamp(command.DoubleA, 35.0, 180.0);
                        _sim.TicketPrice = price;
                        return ResortCommandResult.Ok(string.Empty, command);
                    }
                case ResortCommandKind.SetMarketingSpend:
                    {
                        double spend = double.IsNaN(command.DoubleA) || double.IsInfinity(command.DoubleA)
                            ? _sim.MarketingSpend : MathUtil.Clamp(command.DoubleA, 0.0, 8000.0);
                        _sim.MarketingSpend = Math.Round(spend / 250.0) * 250.0;
                        return ResortCommandResult.Ok(string.Empty, command);
                    }
                case ResortCommandKind.ToggleSnowmaking:
                    {
                        if (!_sim.Tech.SnowmakingUnlocked)
                            return ResortCommandResult.Fail("Research Snowmaking before switching the plant.");
                        if (_sim.SnowCannons.Count == 0)
                            return ResortCommandResult.Fail("Install a snow gun before switching the plant.");
                        _sim.SnowmakingEnabled = !_sim.SnowmakingEnabled;
                        return ResortCommandResult.Ok("Automatic snowmaking is " + (_sim.SnowmakingEnabled ? "on." : "off."), command);
                    }
                case ResortCommandKind.CloseSeason:
                    return _sim.CloseWinterOperations()
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail("Winter operations are already closed.");
                case ResortCommandKind.NextSeason:
                    return _sim.StartNextSeason()
                        ? ResortCommandResult.Ok(_sim.Message, command)
                        : ResortCommandResult.Fail("The next season is not ready to start.");
                default:
                    return ResortCommandResult.Fail("That command is not supported.");
            }
        }

        private ResortCommandResult ToggleRunOpen(Run run, ResortCommand command)
        {
            if (run == null)
                return ResortCommandResult.Fail("Run not found.");
            if (!run.IsOpen && run.SnowDepthCm < 24.0)
                return ResortCommandResult.Fail("This trail needs at least 24 cm of snow before it can open.");
            run.IsOpen = !run.IsOpen;
            run.AutoClosedForSnow = false;
            return ResortCommandResult.Ok(run.Name + (run.IsOpen ? " opened." : " closed."), command);
        }

        private ResortCommandResult Reject(ResortCommand command, string error)
        {
            if (command != null)
                Record(command, ResortCommandResult.Fail(error));
            return ResortCommandResult.Fail(error);
        }

        private void Record(ResortCommand command, ResortCommandResult result)
        {
            string summary = command.Describe();
            if (!result.Success && !string.IsNullOrEmpty(result.Error))
                summary += " -> " + result.Error;
            _history.Add(new ResortCommandRecord(_sim != null ? _sim.Day : 0, command.Kind, summary, result.Success));
            if (_history.Count > HistoryLimit)
                _history.RemoveAt(0);
        }
    }
}
