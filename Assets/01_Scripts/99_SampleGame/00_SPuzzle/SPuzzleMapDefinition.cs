using System.Collections.Generic;
using UnityEngine;

namespace SampleGame.SPuzzle
{
    public enum SPuzzleCellType
    {
        Floor,
        Wall,
        Goal
    }

    public sealed class SPuzzleMapDefinition
    {
        private static readonly string[][] StageRows =
        {
            new[]
            {
                "########",
                "#......#",
                "#..G...#",
                "#..B...#",
                "#..P.#.#",
                "#......#",
                "#......#",
                "########"
            },
            new[]
            {
                "########",
                "#......#",
                "#..G...#",
                "#..B...#",
                "#....P.#",
                "#......#",
                "#......#",
                "########"
            },
            new[]
            {
                "########",
                "#....G.#",
                "#..##..#",
                "#..B...#",
                "#..#...#",
                "#..P...#",
                "#......#",
                "########"
            },
            new[]
            {
                "########",
                "#..GG..#",
                "#......#",
                "#..BB..#",
                "#......#",
                "#..P...#",
                "#......#",
                "########"
            },
            new[]
            {
                "########",
                "#..G.G.#",
                "#......#",
                "#..B.B.#",
                "#.#.#..#",
                "#..P...#",
                "#......#",
                "########"
            }
        };

        private readonly HashSet<Vector2Int> wallPositions;
        private readonly HashSet<Vector2Int> goalPositions;
        private readonly Vector2Int[] crateStartPositions;

        private SPuzzleMapDefinition(
            int stageNumber,
            int width,
            int height,
            Vector2Int playerStartPosition,
            HashSet<Vector2Int> wallPositions,
            HashSet<Vector2Int> goalPositions,
            Vector2Int[] crateStartPositions)
        {
            StageNumber = stageNumber;
            Width = width;
            Height = height;
            PlayerStartPosition = playerStartPosition;
            this.wallPositions = wallPositions;
            this.goalPositions = goalPositions;
            this.crateStartPositions = crateStartPositions;
        }

        public int Width { get; }

        public int Height { get; }

        public int StageNumber { get; }

        public static int StageCount => StageRows.Length;

        public Vector2Int PlayerStartPosition { get; }

        public IReadOnlyList<Vector2Int> CrateStartPositions => crateStartPositions;

        public static SPuzzleMapDefinition CreateSample()
        {
            return CreateStage(1);
        }

        public static SPuzzleMapDefinition CreateStage(int stageNumber)
        {
            int stageIndex = Mathf.Clamp(
                stageNumber - 1,
                0,
                StageRows.Length - 1);
            string[] rows = StageRows[stageIndex];
            int height = rows.Length;
            int width = rows[0].Length;
            var walls = new HashSet<Vector2Int>();
            var goals = new HashSet<Vector2Int>();
            var crates = new List<Vector2Int>();
            Vector2Int playerStart = Vector2Int.zero;

            for (int row = 0; row < height; row++)
            {
                int y = height - row - 1;

                for (int x = 0; x < width; x++)
                {
                    var position = new Vector2Int(x, y);

                    switch (rows[row][x])
                    {
                        case '#':
                            walls.Add(position);
                            break;
                        case 'G':
                            goals.Add(position);
                            break;
                        case 'B':
                            crates.Add(position);
                            break;
                        case 'P':
                            playerStart = position;
                            break;
                    }
                }
            }

            return new SPuzzleMapDefinition(
                stageIndex + 1,
                width,
                height,
                playerStart,
                walls,
                goals,
                crates.ToArray());
        }

        public SPuzzleCellType GetCell(Vector2Int position)
        {
            if (wallPositions.Contains(position))
            {
                return SPuzzleCellType.Wall;
            }

            return goalPositions.Contains(position)
                ? SPuzzleCellType.Goal
                : SPuzzleCellType.Floor;
        }

        public bool IsWall(Vector2Int position)
        {
            return wallPositions.Contains(position);
        }

        public bool IsInside(Vector2Int position)
        {
            return position.x >= 0 &&
                   position.x < Width &&
                   position.y >= 0 &&
                   position.y < Height;
        }

        public bool IsGoal(Vector2Int position)
        {
            return goalPositions.Contains(position);
        }
    }
}
