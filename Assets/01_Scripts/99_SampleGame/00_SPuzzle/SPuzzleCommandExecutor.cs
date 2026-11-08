using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SampleGame.SPuzzle
{
    [DisallowMultipleComponent]
    public sealed class SPuzzleCommandExecutor : MonoBehaviour
    {
        private const float MinimumMoveDuration = 0.01f;

        [SerializeField, Min(MinimumMoveDuration)]
        private float moveDuration = 0.12f;

        [SerializeField]
        private string[] testActions = { "U" };

        private SPuzzleGameState state;
        private SPuzzleMovementService movementService;
        private SPuzzleView view;
        private CancellationTokenSource activeSequence;

        public bool IsExecuting { get; private set; }

        public bool IsInputBlocked { get; private set; }

        public bool IsSolved => state != null && state.IsSolved;

        public Vector2Int PlayerPosition =>
            state == null ? default : state.PlayerPosition;

        public void SetInputBlocked(bool blocked)
        {
            IsInputBlocked = blocked;
        }

        public void Initialize(
            SPuzzleGameState gameState,
            SPuzzleMovementService service,
            SPuzzleView puzzleView)
        {
            state = gameState;
            movementService = service;
            view = puzzleView;
        }

        public async Task ExecuteActionsAsync(
            string[] actions,
            CancellationToken cancellationToken = default)
        {
            if (actions == null ||
                actions.Length == 0 ||
                IsExecuting ||
                state == null)
            {
                return;
            }

            string[] queuedActions = (string[])actions.Clone();
            IsExecuting = true;
            activeSequence = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken);
            CancellationToken sequenceToken = activeSequence.Token;

            try
            {
                foreach (string action in queuedActions)
                {
                    if (sequenceToken.IsCancellationRequested)
                    {
                        return;
                    }

                    if (!TryGetDirection(action, out Vector2Int direction) ||
                        !movementService.TryMove(
                            direction,
                            out SPuzzleMoveResult moveResult))
                    {
                        continue;
                    }

                    bool animationCompleted = await view.AnimateMoveAsync(
                        moveResult,
                        moveDuration,
                        sequenceToken);

                    if (!animationCompleted)
                    {
                        return;
                    }
                }
            }
            finally
            {
                activeSequence.Dispose();
                activeSequence = null;
                IsExecuting = false;
            }
        }

        [ContextMenu("Run Test Actions")]
        private void RunTestActions()
        {
            _ = ExecuteActionsAsync(testActions);
        }

        [ContextMenu("Reset Puzzle")]
        public void ResetPuzzle()
        {
            activeSequence?.Cancel();
            state?.Reset();
        }

        private void OnDestroy()
        {
            activeSequence?.Cancel();
        }

        private static bool TryGetDirection(
            string action,
            out Vector2Int direction)
        {
            direction = default;

            if (string.IsNullOrWhiteSpace(action))
            {
                return false;
            }

            switch (action.Trim().ToUpperInvariant())
            {
                case "U":
                    direction = Vector2Int.up;
                    return true;
                case "D":
                    direction = Vector2Int.down;
                    return true;
                case "L":
                    direction = Vector2Int.left;
                    return true;
                case "R":
                    direction = Vector2Int.right;
                    return true;
                default:
                    return false;
            }
        }
    }
}
