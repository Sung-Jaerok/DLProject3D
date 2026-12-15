using System.Collections.Generic;

namespace Puzzle3D
{
    public enum PlanStepKind
    {
        Single = 0,
        Parallel = 1
    }

    public sealed class LanePlan
    {
        public RobotColor Color;
        public List<GameCommand> Commands = new List<GameCommand>();
    }

    public sealed class PlanStep
    {
        public PlanStepKind Kind;
        public GameCommand Command;
        public List<LanePlan> Lanes;
    }

    public sealed class CompiledPlan
    {
        public List<PlanStep> Steps = new List<PlanStep>();
    }

    public readonly struct ValidationResult
    {
        public ValidationResult(bool valid, string error)
        {
            Valid = valid;
            Error = error ?? string.Empty;
        }

        public bool Valid { get; }
        public string Error { get; }

        public static ValidationResult Ok()
        {
            return new ValidationResult(true, string.Empty);
        }

        public static ValidationResult Reject(string error)
        {
            return new ValidationResult(false, error);
        }
    }

    public static class CommandClassifier
    {
        public static bool IsSystem(GameCommandKind kind)
        {
            switch (kind)
            {
                case GameCommandKind.SetSpeed:
                case GameCommandKind.ResetGame:
                case GameCommandKind.ExitGame:
                case GameCommandKind.ContinueGame:
                case GameCommandKind.StartGame:
                case GameCommandKind.Tutorial:
                case GameCommandKind.UndoLast:
                case GameCommandKind.ClearQueue:
                case GameCommandKind.EndTurn:
                case GameCommandKind.AdvanceStage:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsMotion(GameCommandKind kind)
        {
            switch (kind)
            {
                case GameCommandKind.Move:
                case GameCommandKind.Rotate:
                case GameCommandKind.Interact:
                case GameCommandKind.IgnoredRotate:
                case GameCommandKind.MoveUntilEdge:
                case GameCommandKind.MoveUntilBlocked:
                case GameCommandKind.MoveWithAttack:
                case GameCommandKind.Wait:
                case GameCommandKind.Stop:
                    return true;
                default:
                    return false;
            }
        }

        public static bool IsImmediateOnly(IReadOnlyList<GameCommand> commands)
        {
            if (commands == null || commands.Count == 0)
            {
                return false;
            }

            for (int i = 0; i < commands.Count; i++)
            {
                if (!IsSystem(commands[i].Kind))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool IsStopOnly(IReadOnlyList<GameCommand> commands)
        {
            if (commands == null || commands.Count == 0)
            {
                return false;
            }

            bool sawStop = false;
            for (int i = 0; i < commands.Count; i++)
            {
                GameCommandKind kind = commands[i].Kind;
                if (kind == GameCommandKind.Stop)
                {
                    sawStop = true;
                    continue;
                }

                if (kind != GameCommandKind.Select)
                {
                    return false;
                }
            }

            return sawStop;
        }
    }

    public static class CommandAdmission
    {
        public static bool Allows(SessionPhase phase, GameCommandKind kind)
        {
            switch (phase)
            {
                case SessionPhase.MainLobby:
                    return kind == GameCommandKind.StartGame
                        || kind == GameCommandKind.ContinueGame
                        || kind == GameCommandKind.Tutorial
                        || kind == GameCommandKind.ExitGame;
                case SessionPhase.Playing:
                    return kind != GameCommandKind.AdvanceStage;
                case SessionPhase.StageFailed:
                    return kind == GameCommandKind.ResetGame || kind == GameCommandKind.ExitGame;
                case SessionPhase.StageCleared:
                    return kind == GameCommandKind.AdvanceStage
                        || kind == GameCommandKind.ExitGame
                        || kind == GameCommandKind.ContinueGame;
                default:
                    return false;
            }
        }
    }

    public static class CommandValidator
    {
        public static ValidationResult Validate(
            IReadOnlyList<GameCommand> commands,
            SessionPhase phase,
            IReadOnlyCollection<RobotColor> present,
            bool hasSelection)
        {
            if (commands == null || commands.Count == 0)
            {
                return ValidationResult.Reject("실행 유지");
            }

            int depth = 0;
            bool subject = hasSelection;
            var laneColors = new HashSet<RobotColor>();
            for (int i = 0; i < commands.Count; i++)
            {
                GameCommand command = commands[i];
                if (!IsFinite(command.Amount))
                {
                    return ValidationResult.Reject("명령 수치가 올바르지 않습니다");
                }

                if (!CommandAdmission.Allows(phase, command.Kind))
                {
                    return ValidationResult.Reject("지금은 그 명령을 받을 수 없습니다");
                }

                switch (command.Kind)
                {
                    case GameCommandKind.Select:
                        if (!Contains(present, command.Color))
                        {
                            return ValidationResult.Reject("로봇이 없습니다");
                        }

                        subject = true;
                        if (depth > 0)
                        {
                            laneColors.Add(command.Color);
                        }

                        break;
                    case GameCommandKind.ParallelBegin:
                        if (depth > 0)
                        {
                            return ValidationResult.Reject("병렬 그룹이 겹칩니다");
                        }

                        depth = 1;
                        laneColors.Clear();
                        break;
                    case GameCommandKind.ParallelEnd:
                        if (depth != 1 || laneColors.Count == 0)
                        {
                            return ValidationResult.Reject("병렬 그룹이 맞지 않습니다");
                        }

                        depth = 0;
                        break;
                    case GameCommandKind.Stop:
                        if (command.StopUsesSelection)
                        {
                            if (!subject)
                            {
                                return ValidationResult.Reject("멈출 로봇이 없습니다");
                            }
                        }
                        else if (!Contains(present, command.Color))
                        {
                            return ValidationResult.Reject("로봇이 없습니다");
                        }

                        break;
                    case GameCommandKind.Move:
                    case GameCommandKind.Rotate:
                    case GameCommandKind.Interact:
                    case GameCommandKind.IgnoredRotate:
                    case GameCommandKind.MoveUntilEdge:
                    case GameCommandKind.MoveUntilBlocked:
                    case GameCommandKind.MoveWithAttack:
                    case GameCommandKind.Wait:
                        if (depth == 0 && !subject)
                        {
                            return ValidationResult.Reject("로봇이 선택되지 않았습니다");
                        }

                        if (depth > 0 && laneColors.Count == 0)
                        {
                            return ValidationResult.Reject("병렬 명령에 로봇이 없습니다");
                        }

                        if (!AmountAllowed(command))
                        {
                            return ValidationResult.Reject("명령 범위가 아닙니다");
                        }

                        break;
                    case GameCommandKind.SetSpeed:
                        if (command.Amount < CommandUnits.MinSpeed || command.Amount > CommandUnits.MaxSpeed)
                        {
                            return ValidationResult.Reject("배속 범위가 아닙니다");
                        }

                        break;
                    case GameCommandKind.ResetGame:
                    case GameCommandKind.ExitGame:
                    case GameCommandKind.ContinueGame:
                    case GameCommandKind.StartGame:
                    case GameCommandKind.Tutorial:
                    case GameCommandKind.UndoLast:
                    case GameCommandKind.ClearQueue:
                    case GameCommandKind.EndTurn:
                    case GameCommandKind.AdvanceStage:
                        if (depth > 0)
                        {
                            return ValidationResult.Reject("병렬 그룹 안의 시스템 명령입니다");
                        }

                        break;
                    default:
                        return ValidationResult.Reject("지원하지 않는 명령입니다");
                }
            }

            if (depth != 0)
            {
                return ValidationResult.Reject("병렬 그룹이 닫히지 않았습니다");
            }

            return ValidationResult.Ok();
        }

        static bool AmountAllowed(GameCommand command)
        {
            switch (command.Kind)
            {
                case GameCommandKind.Move:
                    return command.Amount >= 0f && command.Amount <= CommandUnits.MaxMoveSeconds;
                case GameCommandKind.Rotate:
                    return command.Amount >= 0f && command.Amount <= CommandUnits.MaxRotateDegrees
                        && command.Direction != RelativeDirection.Front
                        && command.Direction != RelativeDirection.Back;
                case GameCommandKind.IgnoredRotate:
                case GameCommandKind.Interact:
                    return true;
                case GameCommandKind.Wait:
                    return command.Amount >= 0f && command.Amount <= CommandUnits.MaxWaitSeconds;
                case GameCommandKind.MoveWithAttack:
                    return command.Amount > 0f && command.Amount <= CommandUnits.MaxCells;
                case GameCommandKind.MoveUntilEdge:
                case GameCommandKind.MoveUntilBlocked:
                    return command.Amount >= 0f && command.Amount <= CommandUnits.MaxCells;
                default:
                    return false;
            }
        }

        static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        static bool Contains(IReadOnlyCollection<RobotColor> present, RobotColor color)
        {
            if (present == null)
            {
                return false;
            }

            foreach (RobotColor robot in present)
            {
                if (robot == color)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public static class CommandPlanCompiler
    {
        public static CompiledPlan Compile(IReadOnlyList<GameCommand> commands)
        {
            var plan = new CompiledPlan();
            if (commands == null)
            {
                return plan;
            }

            List<LanePlan> lanes = null;
            LanePlan current = null;
            for (int i = 0; i < commands.Count; i++)
            {
                GameCommand command = commands[i];
                if (command.Kind == GameCommandKind.ParallelBegin)
                {
                    lanes = new List<LanePlan>();
                    current = null;
                    continue;
                }

                if (command.Kind == GameCommandKind.ParallelEnd)
                {
                    if (lanes != null && lanes.Count > 0)
                    {
                        plan.Steps.Add(new PlanStep
                        {
                            Kind = PlanStepKind.Parallel,
                            Lanes = lanes
                        });
                    }

                    lanes = null;
                    current = null;
                    continue;
                }

                if (lanes != null)
                {
                    if (command.Kind == GameCommandKind.Select)
                    {
                        current = FindLane(lanes, command.Color);
                        continue;
                    }

                    if (current != null && CommandClassifier.IsMotion(command.Kind))
                    {
                        current.Commands.Add(command);
                    }

                    continue;
                }

                plan.Steps.Add(new PlanStep
                {
                    Kind = PlanStepKind.Single,
                    Command = command
                });
            }

            return plan;
        }

        static LanePlan FindLane(List<LanePlan> lanes, RobotColor color)
        {
            for (int i = 0; i < lanes.Count; i++)
            {
                if (lanes[i].Color == color)
                {
                    return lanes[i];
                }
            }

            var created = new LanePlan { Color = color };
            lanes.Add(created);
            return created;
        }
    }

    public static class CommandIntake
    {
        public static List<GameCommand> Fold(IReadOnlyList<GameCommand> commands, out int runningUndos, out bool endTurn)
        {
            var folded = new List<GameCommand>();
            runningUndos = 0;
            endTurn = false;
            if (commands == null)
            {
                return folded;
            }

            for (int i = 0; i < commands.Count; i++)
            {
                GameCommand command = commands[i];
                if (command.Kind == GameCommandKind.EndTurn)
                {
                    endTurn = true;
                    continue;
                }

                if (command.Kind != GameCommandKind.UndoLast)
                {
                    folded.Add(command);
                    continue;
                }

                if (folded.Count > 0)
                {
                    folded.RemoveAt(folded.Count - 1);
                    continue;
                }

                runningUndos++;
            }

            return folded;
        }
    }
}
