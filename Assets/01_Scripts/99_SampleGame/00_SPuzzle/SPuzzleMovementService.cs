using UnityEngine;

namespace SampleGame.SPuzzle
{
    public sealed class SPuzzleMovementService
    {
        private readonly SPuzzleGameState state;

        public SPuzzleMovementService(SPuzzleGameState state)
        {
            this.state = state;
        }

        public bool TryMove(
            Vector2Int direction,
            out SPuzzleMoveResult moveResult)
        {
            Vector2Int playerOrigin = state.PlayerPosition;
            Vector2Int playerDestination = playerOrigin + direction;
            moveResult = default;

            if (!state.Map.IsInside(playerDestination) ||
                state.Map.IsWall(playerDestination))
            {
                return false;
            }

            bool pushedCrate = state.IsCrateAt(playerDestination);
            Vector2Int crateDestination = default;

            if (pushedCrate)
            {
                crateDestination = playerDestination + direction;

                if (!state.Map.IsInside(crateDestination) ||
                    state.Map.IsWall(crateDestination) ||
                    state.IsCrateAt(crateDestination))
                {
                    return false;
                }

                state.MoveCrate(playerDestination, crateDestination);
            }

            state.MovePlayer(playerDestination);
            moveResult = new SPuzzleMoveResult(
                playerOrigin,
                playerDestination,
                pushedCrate,
                playerDestination,
                crateDestination);
            return true;
        }
    }
}
