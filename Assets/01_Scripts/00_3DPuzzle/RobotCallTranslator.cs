using System.Collections.Generic;
using RobotAI;

namespace Puzzle3D
{
    public static class RobotCallTranslator
    {
        public static bool TryConvert(RobotCall[] calls, out List<GameCommand> commands)
        {
            commands = new List<GameCommand>();
            if (calls == null || calls.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < calls.Length; i++)
            {
                RobotCall call = calls[i];
                switch (call.type)
                {
                    case CallType.Select:
                        if (!GameCommandText.TryParseColor(call.id, out RobotColor color))
                        {
                            return false;
                        }

                        commands.Add(GameCommand.Select(color));
                        break;
                    case CallType.Move:
                        if (!GameCommandText.TryParseDirection(call.dir, out RelativeDirection moveDirection))
                        {
                            return false;
                        }

                        float seconds = call.amount < 0 ? PuzzleTuning.DefaultMoveSeconds : call.amount;
                        commands.Add(GameCommand.Move(moveDirection, seconds));
                        break;
                    case CallType.Rotate:
                        if (!GameCommandText.TryParseDirection(call.dir, out RelativeDirection rotateDirection))
                        {
                            return false;
                        }

                        if (rotateDirection == RelativeDirection.Front || rotateDirection == RelativeDirection.Back)
                        {
                            commands.Add(GameCommand.IgnoredRotate());
                            break;
                        }

                        float degrees = call.amount < 0 ? PuzzleTuning.DefaultRotateDegrees : call.amount;
                        commands.Add(GameCommand.Rotate(rotateDirection, degrees));
                        break;
                    case CallType.Interact:
                        commands.Add(GameCommand.Interact());
                        break;
                    case CallType.ResetGame:
                        commands.Add(GameCommand.ResetGame());
                        break;
                    case CallType.ExitGame:
                        commands.Add(GameCommand.ExitGame());
                        break;
                    default:
                        return false;
                }
            }

            return true;
        }
    }
}
