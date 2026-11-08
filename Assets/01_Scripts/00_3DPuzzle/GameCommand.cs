using System.Collections.Generic;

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
        IgnoredRotate = 6
    }

    public readonly struct GameCommand
    {
        public GameCommandKind Kind { get; }
        public RobotColor Color { get; }
        public RelativeDirection Direction { get; }
        public float Amount { get; }

        GameCommand(
            GameCommandKind kind,
            RobotColor color,
            RelativeDirection direction,
            float amount)
        {
            Kind = kind;
            Color = color;
            Direction = direction;
            Amount = amount;
        }

        public static GameCommand Select(RobotColor color)
        {
            return new GameCommand(GameCommandKind.Select, color, RelativeDirection.Front, 0f);
        }

        public static GameCommand Move(RelativeDirection direction, float seconds)
        {
            return new GameCommand(GameCommandKind.Move, RobotColor.Red, direction, seconds);
        }

        public static GameCommand Rotate(RelativeDirection direction, float degrees)
        {
            return new GameCommand(GameCommandKind.Rotate, RobotColor.Red, direction, degrees);
        }

        public static GameCommand IgnoredRotate()
        {
            return new GameCommand(GameCommandKind.IgnoredRotate, RobotColor.Red, RelativeDirection.Front, 0f);
        }

        public static GameCommand Interact()
        {
            return new GameCommand(GameCommandKind.Interact, RobotColor.Red, RelativeDirection.Front, 0f);
        }

        public static GameCommand ResetGame()
        {
            return new GameCommand(GameCommandKind.ResetGame, RobotColor.Red, RelativeDirection.Front, 0f);
        }

        public static GameCommand ExitGame()
        {
            return new GameCommand(GameCommandKind.ExitGame, RobotColor.Red, RelativeDirection.Front, 0f);
        }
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

            string[] tokens = text.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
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

        static bool TryParseToken(string token, out GameCommand command)
        {
            command = default;
            int open = token.IndexOf('(');
            int close = token.EndsWith(")") ? token.Length - 1 : -1;
            if (open <= 0 || close <= open)
            {
                return false;
            }

            string name = token.Substring(0, open);
            string args = token.Substring(open + 1, close - open - 1);
            string[] parts = string.IsNullOrEmpty(args)
                ? System.Array.Empty<string>()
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
                    if (parts.Length != 0)
                    {
                        return false;
                    }

                    command = GameCommand.Interact();
                    return true;
                case "ResetGame":
                    if (parts.Length != 0)
                    {
                        return false;
                    }

                    command = GameCommand.ResetGame();
                    return true;
                case "ExitGame":
                    if (parts.Length != 0)
                    {
                        return false;
                    }

                    command = GameCommand.ExitGame();
                    return true;
                default:
                    return false;
            }
        }

        static bool TryParseMove(string[] parts, out RelativeDirection direction, out float seconds)
        {
            direction = RelativeDirection.Front;
            seconds = PuzzleTuning.DefaultMoveSeconds;
            if (parts.Length < 1 || parts.Length > 2 || !TryParseDirection(parts[0], out direction))
            {
                return false;
            }

            if (parts.Length == 1)
            {
                return true;
            }

            if (!int.TryParse(parts[1], out int wholeSeconds) || wholeSeconds < 0)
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

            float degrees = PuzzleTuning.DefaultRotateDegrees;
            if (parts.Length == 2)
            {
                if (!float.TryParse(parts[1], out degrees))
                {
                    return false;
                }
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
    }
}
