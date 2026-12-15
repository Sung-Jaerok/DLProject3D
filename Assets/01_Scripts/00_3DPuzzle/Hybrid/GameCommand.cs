using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Puzzle3D
{
    public enum GameCommandKind
    {
        Select = 0,
        Move = 1,
        Rotate = 2,
        Interact = 3,
        ResetGame = 4,
        ExitGame = 5,
        IgnoredRotate = 6,
        SetSpeed = 7,
        Stop = 8,
        MoveUntilEdge = 9,
        MoveUntilBlocked = 10,
        MoveWithAttack = 11,
        ParallelBegin = 12,
        ParallelEnd = 13,
        Wait = 14,
        ContinueGame = 15,
        StartGame = 16,
        Tutorial = 17,
        UndoLast = 18,
        ClearQueue = 19,
        EndTurn = 20,
        AdvanceStage = 21
    }

    public readonly struct GameCommand
    {
        public GameCommandKind Kind { get; }
        public RobotColor Color { get; }
        public RelativeDirection Direction { get; }
        public float Amount { get; }
        public CommandOrigin Origin { get; }

        GameCommand(
            GameCommandKind kind,
            RobotColor color,
            RelativeDirection direction,
            float amount,
            CommandOrigin origin)
        {
            Kind = kind;
            Color = color;
            Direction = direction;
            Amount = amount;
            Origin = origin;
        }

        public GameCommand WithOrigin(CommandOrigin origin)
        {
            return new GameCommand(Kind, Color, Direction, Amount, origin);
        }

        public static GameCommand Select(RobotColor color)
        {
            return new GameCommand(GameCommandKind.Select, color, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand Move(RelativeDirection direction, float seconds)
        {
            return new GameCommand(GameCommandKind.Move, RobotColor.Red, direction, seconds, CommandOrigin.Unspecified);
        }

        public static GameCommand Rotate(RelativeDirection direction, float degrees)
        {
            return new GameCommand(GameCommandKind.Rotate, RobotColor.Red, direction, degrees, CommandOrigin.Unspecified);
        }

        public static GameCommand IgnoredRotate()
        {
            return new GameCommand(GameCommandKind.IgnoredRotate, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand Interact()
        {
            return new GameCommand(GameCommandKind.Interact, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand ResetGame()
        {
            return new GameCommand(GameCommandKind.ResetGame, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand ExitGame()
        {
            return new GameCommand(GameCommandKind.ExitGame, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand SetSpeed(float multiplier)
        {
            return new GameCommand(GameCommandKind.SetSpeed, RobotColor.Red, RelativeDirection.Front, multiplier, CommandOrigin.Unspecified);
        }

        public static GameCommand StopSelected()
        {
            return new GameCommand(GameCommandKind.Stop, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand Stop(RobotColor color)
        {
            return new GameCommand(GameCommandKind.Stop, color, RelativeDirection.Front, 1f, CommandOrigin.Unspecified);
        }

        public static GameCommand MoveUntilEdge(RelativeDirection direction)
        {
            return new GameCommand(GameCommandKind.MoveUntilEdge, RobotColor.Red, direction, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand MoveUntilBlocked(RelativeDirection direction)
        {
            return new GameCommand(GameCommandKind.MoveUntilBlocked, RobotColor.Red, direction, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand MoveWithAttack(RelativeDirection direction, float cells)
        {
            return new GameCommand(GameCommandKind.MoveWithAttack, RobotColor.Red, direction, cells, CommandOrigin.Unspecified);
        }

        public static GameCommand ParallelBegin()
        {
            return new GameCommand(GameCommandKind.ParallelBegin, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand ParallelEnd()
        {
            return new GameCommand(GameCommandKind.ParallelEnd, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand Wait(float seconds)
        {
            return new GameCommand(GameCommandKind.Wait, RobotColor.Red, RelativeDirection.Front, seconds, CommandOrigin.Unspecified);
        }

        public static GameCommand ContinueGame()
        {
            return new GameCommand(GameCommandKind.ContinueGame, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand StartGame()
        {
            return new GameCommand(GameCommandKind.StartGame, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand Tutorial()
        {
            return new GameCommand(GameCommandKind.Tutorial, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand UndoLast()
        {
            return new GameCommand(GameCommandKind.UndoLast, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand ClearQueue()
        {
            return new GameCommand(GameCommandKind.ClearQueue, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand EndTurn()
        {
            return new GameCommand(GameCommandKind.EndTurn, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public static GameCommand AdvanceStage()
        {
            return new GameCommand(GameCommandKind.AdvanceStage, RobotColor.Red, RelativeDirection.Front, 0f, CommandOrigin.Unspecified);
        }

        public bool StopUsesSelection => Kind == GameCommandKind.Stop && Amount < 0.5f;
    }

    public static class GameCommandText
    {
        public static bool TryParse(string text, out List<GameCommand> commands)
        {
            commands = new List<GameCommand>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            string[] tokens = text.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                if (!TryParseToken(tokens[i], out GameCommand command))
                {
                    commands = null;
                    return false;
                }

                commands.Add(command);
            }

            return commands.Count > 0;
        }

        public static string Format(GameCommand command)
        {
            switch (command.Kind)
            {
                case GameCommandKind.Select:
                    return "Select(" + ColorName(command.Color) + ")";
                case GameCommandKind.Move:
                    return "Move(" + command.Direction + "," + Number(command.Amount) + ")";
                case GameCommandKind.Rotate:
                    return "Rotate(" + command.Direction + "," + Number(command.Amount) + ")";
                case GameCommandKind.SetSpeed:
                    return "SetSpeed(" + Number(command.Amount) + ")";
                case GameCommandKind.Stop:
                    return command.StopUsesSelection ? "Stop()" : "Stop(" + ColorName(command.Color) + ")";
                case GameCommandKind.MoveUntilEdge:
                    return "MoveUntilEdge(" + command.Direction + ")";
                case GameCommandKind.MoveUntilBlocked:
                    return "MoveUntilBlocked(" + command.Direction + ")";
                case GameCommandKind.MoveWithAttack:
                    return "MoveWithAttack(" + command.Direction + "," + Number(command.Amount) + ")";
                case GameCommandKind.Wait:
                    return "Wait(" + Number(command.Amount) + ")";
                case GameCommandKind.IgnoredRotate:
                    return "IgnoredRotate()";
                default:
                    return command.Kind + "()";
            }
        }

        public static string FormatSequence(IReadOnlyList<GameCommand> commands)
        {
            if (commands == null || commands.Count == 0)
            {
                return string.Empty;
            }

            var builder = new StringBuilder();
            for (int i = 0; i < commands.Count; i++)
            {
                if (i > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(Format(commands[i]));
            }

            return builder.ToString();
        }

        static bool TryParseToken(string token, out GameCommand command)
        {
            command = default;
            int open = token.IndexOf('(');
            int close = token.EndsWith(")", StringComparison.Ordinal) ? token.Length - 1 : -1;
            if (open <= 0 || close <= open)
            {
                return false;
            }

            string name = token.Substring(0, open);
            string args = token.Substring(open + 1, close - open - 1);
            string[] parts = string.IsNullOrEmpty(args)
                ? Array.Empty<string>()
                : args.Split(',');

            switch (name)
            {
                case "Select":
                    if (parts.Length != 1 || !TryParseColor(parts[0], out RobotColor color))
                    {
                        return false;
                    }

                    command = GameCommand.Select(color);
                    return true;
                case "Move":
                    if (!TryParseMove(parts, out RelativeDirection moveDirection, out float seconds))
                    {
                        return false;
                    }

                    command = GameCommand.Move(moveDirection, seconds);
                    return true;
                case "Rotate":
                    if (!TryParseRotate(parts, out GameCommand rotate))
                    {
                        return false;
                    }

                    command = rotate;
                    return true;
                case "Interact":
                    return Empty(parts, out command, GameCommand.Interact());
                case "ResetGame":
                    return Empty(parts, out command, GameCommand.ResetGame());
                case "ExitGame":
                    return Empty(parts, out command, GameCommand.ExitGame());
                case "SetSpeed":
                    if (parts.Length != 1 || !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float speed))
                    {
                        return false;
                    }

                    command = GameCommand.SetSpeed(speed);
                    return true;
                case "Stop":
                    if (parts.Length == 0)
                    {
                        command = GameCommand.StopSelected();
                        return true;
                    }

                    if (parts.Length == 1 && TryParseColor(parts[0], out RobotColor stopColor))
                    {
                        command = GameCommand.Stop(stopColor);
                        return true;
                    }

                    return false;
                case "MoveUntilEdge":
                    return DirectionOnly(parts, out command, GameCommand.MoveUntilEdge);
                case "MoveUntilBlocked":
                    return DirectionOnly(parts, out command, GameCommand.MoveUntilBlocked);
                case "MoveWithAttack":
                    if (parts.Length != 2 || !TryParseDirection(parts[0], out RelativeDirection attackDirection))
                    {
                        return false;
                    }

                    if (!float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float cells))
                    {
                        return false;
                    }

                    command = GameCommand.MoveWithAttack(attackDirection, cells);
                    return true;
                case "ParallelBegin":
                    return Empty(parts, out command, GameCommand.ParallelBegin());
                case "ParallelEnd":
                    return Empty(parts, out command, GameCommand.ParallelEnd());
                case "Wait":
                    if (parts.Length != 1 || !float.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out float wait))
                    {
                        return false;
                    }

                    command = GameCommand.Wait(wait);
                    return true;
                case "ContinueGame":
                    return Empty(parts, out command, GameCommand.ContinueGame());
                case "StartGame":
                    return Empty(parts, out command, GameCommand.StartGame());
                case "Tutorial":
                    return Empty(parts, out command, GameCommand.Tutorial());
                case "UndoLast":
                    return Empty(parts, out command, GameCommand.UndoLast());
                case "ClearQueue":
                    return Empty(parts, out command, GameCommand.ClearQueue());
                case "EndTurn":
                    return Empty(parts, out command, GameCommand.EndTurn());
                case "AdvanceStage":
                    return Empty(parts, out command, GameCommand.AdvanceStage());
                case "IgnoredRotate":
                    return Empty(parts, out command, GameCommand.IgnoredRotate());
                default:
                    return false;
            }
        }

        static bool Empty(string[] parts, out GameCommand command, GameCommand value)
        {
            command = value;
            return parts.Length == 0;
        }

        static bool DirectionOnly(string[] parts, out GameCommand command, Func<RelativeDirection, GameCommand> factory)
        {
            command = default;
            if (parts.Length != 1 || !TryParseDirection(parts[0], out RelativeDirection direction))
            {
                return false;
            }

            command = factory(direction);
            return true;
        }

        static bool TryParseMove(string[] parts, out RelativeDirection direction, out float seconds)
        {
            direction = RelativeDirection.Front;
            seconds = CommandUnits.DefaultMoveSeconds;
            if (parts.Length < 1 || parts.Length > 2 || !TryParseDirection(parts[0], out direction))
            {
                return false;
            }

            if (parts.Length == 1)
            {
                return true;
            }

            if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int wholeSeconds) || wholeSeconds < 0)
            {
                return false;
            }

            seconds = wholeSeconds;
            return true;
        }

        static bool TryParseRotate(string[] parts, out GameCommand command)
        {
            command = default;
            if (parts.Length < 1 || parts.Length > 2 || !TryParseDirection(parts[0], out RelativeDirection direction))
            {
                return false;
            }

            if (direction == RelativeDirection.Front || direction == RelativeDirection.Back)
            {
                command = GameCommand.IgnoredRotate();
                return true;
            }

            float degrees = CommandUnits.DefaultRotateDegrees;
            if (parts.Length == 2 && !float.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out degrees))
            {
                return false;
            }

            command = GameCommand.Rotate(direction, degrees);
            return true;
        }

        public static bool TryParseColor(string value, out RobotColor color)
        {
            switch (value)
            {
                case "red":
                    color = RobotColor.Red;
                    return true;
                case "green":
                    color = RobotColor.Green;
                    return true;
                case "blue":
                    color = RobotColor.Blue;
                    return true;
                default:
                    color = RobotColor.Red;
                    return false;
            }
        }

        public static bool TryParseDirection(string value, out RelativeDirection direction)
        {
            switch (value)
            {
                case "Front":
                    direction = RelativeDirection.Front;
                    return true;
                case "Back":
                    direction = RelativeDirection.Back;
                    return true;
                case "Left":
                    direction = RelativeDirection.Left;
                    return true;
                case "Right":
                    direction = RelativeDirection.Right;
                    return true;
                default:
                    direction = RelativeDirection.Front;
                    return false;
            }
        }

        public static string ColorName(RobotColor color)
        {
            switch (color)
            {
                case RobotColor.Green:
                    return "green";
                case RobotColor.Blue:
                    return "blue";
                default:
                    return "red";
            }
        }

        static string Number(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                return "NaN";
            }

            double rounded = Math.Round(value);
            if (Math.Abs(value - rounded) < 0.001d)
            {
                return ((int)rounded).ToString(CultureInfo.InvariantCulture);
            }

            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
