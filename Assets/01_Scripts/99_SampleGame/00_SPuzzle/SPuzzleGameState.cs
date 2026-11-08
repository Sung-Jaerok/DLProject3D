using System;
using System.Collections.Generic;
using UnityEngine;

namespace SampleGame.SPuzzle
{
    public sealed class SPuzzleGameState
    {
        private readonly HashSet<Vector2Int> cratePositions = new();

        public SPuzzleGameState(SPuzzleMapDefinition map)
        {
            Map = map;
            Reset();
        }

        public event Action MapChanged;

        public event Action StateChanged;

        public SPuzzleMapDefinition Map { get; private set; }

        public Vector2Int PlayerPosition { get; private set; }

        public IEnumerable<Vector2Int> CratePositions => cratePositions;

        public bool IsSolved
        {
            get
            {
                foreach (Vector2Int cratePosition in cratePositions)
                {
                    if (!Map.IsGoal(cratePosition))
                    {
                        return false;
                    }
                }

                return cratePositions.Count > 0;
            }
        }

        public bool IsCrateAt(Vector2Int position)
        {
            return cratePositions.Contains(position);
        }

        public void Reset()
        {
            ResetPositions();
            StateChanged?.Invoke();
        }

        public void LoadMap(SPuzzleMapDefinition map)
        {
            Map = map;
            ResetPositions();
            MapChanged?.Invoke();
        }

        private void ResetPositions()
        {
            PlayerPosition = Map.PlayerStartPosition;
            cratePositions.Clear();

            foreach (Vector2Int cratePosition in Map.CrateStartPositions)
            {
                cratePositions.Add(cratePosition);
            }
        }

        internal void MovePlayer(Vector2Int destination)
        {
            PlayerPosition = destination;
        }

        internal void MoveCrate(Vector2Int origin, Vector2Int destination)
        {
            cratePositions.Remove(origin);
            cratePositions.Add(destination);
        }
    }
}
