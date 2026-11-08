using UnityEngine;

namespace SampleGame.SPuzzle
{
    public sealed class SPuzzleInput : MonoBehaviour
    {
        private static readonly string[] UpAction = { "U" };
        private static readonly string[] DownAction = { "D" };
        private static readonly string[] LeftAction = { "L" };
        private static readonly string[] RightAction = { "R" };

        private SPuzzleCommandExecutor commandExecutor;

        public void Initialize(SPuzzleCommandExecutor executor)
        {
            commandExecutor = executor;
        }

        private void OnGUI()
        {
            if (commandExecutor == null)
            {
                return;
            }

            HandleKeyboard(Event.current);
        }

        private void HandleKeyboard(Event currentEvent)
        {
            if (currentEvent.type != EventType.KeyDown ||
                commandExecutor.IsInputBlocked)
            {
                return;
            }

            string[] action;

            switch (currentEvent.keyCode)
            {
                case KeyCode.LeftArrow:
                case KeyCode.A:
                    action = LeftAction;
                    break;
                case KeyCode.RightArrow:
                case KeyCode.D:
                    action = RightAction;
                    break;
                case KeyCode.UpArrow:
                case KeyCode.W:
                    action = UpAction;
                    break;
                case KeyCode.DownArrow:
                case KeyCode.S:
                    action = DownAction;
                    break;
                case KeyCode.R:
                    commandExecutor.ResetPuzzle();
                    currentEvent.Use();
                    return;
                default:
                    return;
            }

            _ = commandExecutor.ExecuteActionsAsync(action);
            currentEvent.Use();
        }
    }
}
