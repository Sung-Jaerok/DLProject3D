using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SampleGame.SPuzzle
{
    public sealed class SPuzzleView : MonoBehaviour
    {
        private const int CircleTextureSize = 32;
        private const float TileScale = 0.92f;
        private const float GoalScale = 0.42f;
        private const float CrateScale = 0.72f;
        private const float PlayerScale = 0.68f;

        private static readonly Color FloorColor = new(0.82f, 0.84f, 0.87f);
        private static readonly Color AlternateFloorColor = new(0.76f, 0.79f, 0.82f);
        private static readonly Color WallColor = new(0.12f, 0.25f, 0.42f);
        private static readonly Color GoalColor = new(1f, 0.78f, 0.16f);
        private static readonly Color CrateColor = new(0.75f, 0.31f, 0.08f);
        private static readonly Color SolvedCrateColor = new(0.25f, 0.72f, 0.35f);
        private static readonly Color PlayerColor = new(0.1f, 0.72f, 0.92f);

        private readonly List<SpriteRenderer> crateRenderers = new();
        private readonly Dictionary<Vector2Int, SpriteRenderer>
            crateRenderersByPosition = new();
        private SPuzzleGameState state;
        private Sprite squareSprite;
        private Sprite circleSprite;
        private Texture2D squareTexture;
        private Texture2D circleTexture;
        private Transform boardRoot;
        private Transform actorRoot;
        private Transform playerTransform;

        public Vector3 PlayerWorldPosition =>
            playerTransform == null
                ? Vector3.zero
                : playerTransform.position;

        public void Initialize(SPuzzleGameState gameState)
        {
            state = gameState;
            CreateRuntimeSprites();
            BuildBoard();
            state.MapChanged += RebuildBoard;
            state.StateChanged += RefreshActors;
            RefreshActors();
        }

        public async Task<bool> AnimateMoveAsync(
            SPuzzleMoveResult moveResult,
            float duration,
            CancellationToken cancellationToken)
        {
            Vector3 playerOrigin = GridToWorld(moveResult.PlayerOrigin);
            Vector3 playerDestination = GridToWorld(moveResult.PlayerDestination);
            SpriteRenderer crateRenderer = null;
            Vector3 crateOrigin = default;
            Vector3 crateDestination = default;

            if (moveResult.PushedCrate)
            {
                crateRenderer =
                    crateRenderersByPosition[moveResult.CrateOrigin];
                crateOrigin = GridToWorld(moveResult.CrateOrigin);
                crateDestination = GridToWorld(moveResult.CrateDestination);
            }

            float elapsed = 0f;

            while (elapsed < duration)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return false;
                }

                float progress = duration <= 0f
                    ? 1f
                    : Mathf.Clamp01(elapsed / duration);
                playerTransform.position =
                    Vector3.Lerp(playerOrigin, playerDestination, progress);

                if (crateRenderer != null)
                {
                    crateRenderer.transform.position =
                        Vector3.Lerp(crateOrigin, crateDestination, progress);
                }

                await Task.Yield();
                elapsed += Time.unscaledDeltaTime;
            }

            playerTransform.position = playerDestination;

            if (crateRenderer != null)
            {
                crateRenderer.transform.position = crateDestination;
                crateRenderer.color = state.Map.IsGoal(moveResult.CrateDestination)
                    ? SolvedCrateColor
                    : CrateColor;
                crateRenderersByPosition.Remove(moveResult.CrateOrigin);
                crateRenderersByPosition.Add(
                    moveResult.CrateDestination,
                    crateRenderer);
            }

            return true;
        }

        private void OnDestroy()
        {
            if (state != null)
            {
                state.MapChanged -= RebuildBoard;
                state.StateChanged -= RefreshActors;
            }

            Destroy(squareSprite);
            Destroy(circleSprite);
            Destroy(squareTexture);
            Destroy(circleTexture);
        }

        private void CreateRuntimeSprites()
        {
            squareTexture = new Texture2D(1, 1)
            {
                name = "SPuzzle_SquareTexture",
                filterMode = FilterMode.Point
            };
            squareTexture.SetPixel(0, 0, Color.white);
            squareTexture.Apply();
            squareSprite = Sprite.Create(
                squareTexture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                1f);
            squareSprite.name = "SPuzzle_SquareSprite";

            circleTexture = CreateCircleTexture();
            circleSprite = Sprite.Create(
                circleTexture,
                new Rect(0f, 0f, CircleTextureSize, CircleTextureSize),
                new Vector2(0.5f, 0.5f),
                CircleTextureSize);
            circleSprite.name = "SPuzzle_CircleSprite";
        }

        private static Texture2D CreateCircleTexture()
        {
            var texture = new Texture2D(
                CircleTextureSize,
                CircleTextureSize,
                TextureFormat.RGBA32,
                false)
            {
                name = "SPuzzle_CircleTexture",
                filterMode = FilterMode.Point
            };
            var pixels = new Color32[CircleTextureSize * CircleTextureSize];
            float radius = CircleTextureSize * 0.46f;
            var center = new Vector2(
                (CircleTextureSize - 1) * 0.5f,
                (CircleTextureSize - 1) * 0.5f);

            for (int y = 0; y < CircleTextureSize; y++)
            {
                for (int x = 0; x < CircleTextureSize; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    pixels[(y * CircleTextureSize) + x] =
                        distance <= radius
                            ? new Color32(255, 255, 255, 255)
                            : new Color32(255, 255, 255, 0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private void BuildBoard()
        {
            boardRoot = CreateContainer("Board");
            Transform floorRoot = CreateContainer("Floors", boardRoot);
            Transform goalRoot = CreateContainer("Goals", boardRoot);
            Transform wallRoot = CreateContainer("Walls", boardRoot);
            actorRoot = CreateContainer("Actors");

            for (int y = 0; y < state.Map.Height; y++)
            {
                for (int x = 0; x < state.Map.Width; x++)
                {
                    var gridPosition = new Vector2Int(x, y);
                    SPuzzleCellType cellType = state.Map.GetCell(gridPosition);

                    if (cellType == SPuzzleCellType.Wall)
                    {
                        CreateTile(
                            $"Wall_{x}_{y}",
                            gridPosition,
                            wallRoot,
                            WallColor,
                            TileScale,
                            2);
                        continue;
                    }

                    Color floorColor = (x + y) % 2 == 0
                        ? FloorColor
                        : AlternateFloorColor;
                    CreateTile(
                        $"Floor_{x}_{y}",
                        gridPosition,
                        floorRoot,
                        floorColor,
                        TileScale,
                        0);

                    if (cellType == SPuzzleCellType.Goal)
                    {
                        SpriteRenderer goal = CreateTile(
                            $"Goal_{x}_{y}",
                            gridPosition,
                            goalRoot,
                            GoalColor,
                            GoalScale,
                            1);
                        goal.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
                    }
                }
            }

            playerTransform = CreateTile(
                "Player",
                state.PlayerPosition,
                actorRoot,
                PlayerColor,
                PlayerScale,
                5,
                circleSprite).transform;

            int crateIndex = 1;

            foreach (Vector2Int cratePosition in state.Map.CrateStartPositions)
            {
                SpriteRenderer crateRenderer = CreateTile(
                    $"Crate_{crateIndex:00}",
                    cratePosition,
                    actorRoot,
                    CrateColor,
                    CrateScale,
                    4);
                crateRenderers.Add(crateRenderer);
                crateRenderersByPosition.Add(cratePosition, crateRenderer);
                crateIndex++;
            }
        }

        private void RebuildBoard()
        {
            if (boardRoot != null)
            {
                DestroyImmediate(boardRoot.gameObject);
            }

            if (actorRoot != null)
            {
                DestroyImmediate(actorRoot.gameObject);
            }

            crateRenderers.Clear();
            crateRenderersByPosition.Clear();
            BuildBoard();
            RefreshActors();
        }

        private Transform CreateContainer(string objectName, Transform parent = null)
        {
            var container = new GameObject(objectName);
            container.transform.SetParent(parent == null ? transform : parent, false);
            return container.transform;
        }

        private SpriteRenderer CreateTile(
            string objectName,
            Vector2Int gridPosition,
            Transform parent,
            Color color,
            float scale,
            int sortingOrder,
            Sprite sprite = null)
        {
            var tile = new GameObject(objectName);
            tile.transform.SetParent(parent, false);
            tile.transform.position = GridToWorld(gridPosition);
            tile.transform.localScale = Vector3.one * scale;

            SpriteRenderer renderer = tile.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite == null ? squareSprite : sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return renderer;
        }

        private void RefreshActors()
        {
            playerTransform.position = GridToWorld(state.PlayerPosition);
            crateRenderersByPosition.Clear();

            for (int index = 0;
                 index < state.Map.CrateStartPositions.Count;
                 index++)
            {
                Vector2Int cratePosition =
                    state.Map.CrateStartPositions[index];
                SpriteRenderer renderer = crateRenderers[index];
                renderer.transform.position = GridToWorld(cratePosition);
                renderer.color = CrateColor;
                crateRenderersByPosition.Add(cratePosition, renderer);
            }
        }

        private Vector3 GridToWorld(Vector2Int gridPosition)
        {
            float offsetX = (state.Map.Width - 1) * 0.5f;
            float offsetY = (state.Map.Height - 1) * 0.5f;
            return new Vector3(
                gridPosition.x - offsetX,
                gridPosition.y - offsetY,
                0f);
        }
    }
}
