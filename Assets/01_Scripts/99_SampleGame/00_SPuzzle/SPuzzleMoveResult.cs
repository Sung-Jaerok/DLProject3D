using UnityEngine;

namespace SampleGame.SPuzzle
{
    public readonly struct SPuzzleMoveResult
    {
        public SPuzzleMoveResult(
            Vector2Int playerOrigin,
            Vector2Int playerDestination,
            bool pushedCrate,
            Vector2Int crateOrigin,
            Vector2Int crateDestination)
        {
            PlayerOrigin = playerOrigin;
            PlayerDestination = playerDestination;
            PushedCrate = pushedCrate;
            CrateOrigin = crateOrigin;
            CrateDestination = crateDestination;
        }

        public Vector2Int PlayerOrigin { get; }

        public Vector2Int PlayerDestination { get; }

        public bool PushedCrate { get; }

        public Vector2Int CrateOrigin { get; }

        public Vector2Int CrateDestination { get; }
    }
}
