using System;
using System.Collections.Generic;
using UnityEngine;

namespace SampleGame.SPuzzle
{
    [DisallowMultipleComponent]
    public sealed class SPuzzleHazardController : MonoBehaviour
    {
        private const int MaximumMissileCount = 30;
        private const float InitialSpawnDelay = 1.5f;
        private const float InitialSpawnInterval = 2.4f;
        private const float MinimumSpawnInterval = 0.35f;
        private const float DifficultyRampDuration = 60f;
        private const float MissileSpeed = 3.4f;
        private const float SpawnHorizontalPosition = 5.8f;
        private const float DespawnHorizontalPosition = 6.4f;
        private const float MinimumSpawnHeight = -3.35f;
        private const float MaximumSpawnHeight = 3.35f;
        private const float CollisionDistance = 0.5f;
        private const int MissileSortingOrder = 6;

        private static readonly Color MissileColor =
            new(0.95f, 0.08f, 0.08f, 1f);
        private static readonly Vector3 MissileScale =
            new(0.78f, 0.22f, 1f);

        private readonly List<MissileEntry> missilePool = new();
        private SPuzzleView view;
        private SPuzzleStageController stageController;
        private Transform missileRoot;
        private Texture2D missileTexture;
        private Sprite missileSprite;
        private float elapsedTime;
        private float spawnTimer;

        public event Action PlayerHit;

        public bool IsRunning { get; private set; }

        public int ActiveMissileCount { get; private set; }

        public void Initialize(
            SPuzzleView puzzleView,
            SPuzzleStageController stages)
        {
            view = puzzleView;
            stageController = stages;
            stageController.StageChanged += HandleStageChanged;
            CreateMissileSprite();

            var rootObject = new GameObject("Missiles");
            rootObject.transform.SetParent(transform, false);
            missileRoot = rootObject.transform;
            ResetHazards();
        }

        public void SetRunning(bool running)
        {
            IsRunning = running;
        }

        public void ResetHazards()
        {
            elapsedTime = 0f;
            spawnTimer = InitialSpawnDelay;
            DespawnAll();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void Tick(float deltaTime)
        {
            if (!IsRunning)
            {
                return;
            }

            elapsedTime += deltaTime;
            spawnTimer -= deltaTime;

            if (spawnTimer <= 0f)
            {
                SpawnMissile();
                float difficulty = Mathf.Clamp01(
                    elapsedTime / DifficultyRampDuration);
                spawnTimer = Mathf.Lerp(
                    InitialSpawnInterval,
                    MinimumSpawnInterval,
                    difficulty);
            }

            MoveMissiles(deltaTime);
        }

        private void MoveMissiles(float deltaTime)
        {
            float collisionDistanceSquared =
                CollisionDistance * CollisionDistance;
            Vector3 playerPosition = view.PlayerWorldPosition;

            foreach (MissileEntry missile in missilePool)
            {
                if (!missile.IsActive)
                {
                    continue;
                }

                missile.Transform.position +=
                    missile.Direction * (MissileSpeed * deltaTime);

                if (Mathf.Abs(missile.Transform.position.x) >
                    DespawnHorizontalPosition)
                {
                    Despawn(missile);
                    continue;
                }

                Vector2 difference =
                    missile.Transform.position - playerPosition;

                if (difference.sqrMagnitude <= collisionDistanceSquared)
                {
                    SetRunning(false);
                    DespawnAll();
                    PlayerHit?.Invoke();
                    return;
                }
            }
        }

        private void SpawnMissile()
        {
            if (ActiveMissileCount >= MaximumMissileCount)
            {
                return;
            }

            MissileEntry missile = GetAvailableMissile();
            bool travelsRight = UnityEngine.Random.Range(0, 2) == 0;
            float spawnX = travelsRight
                ? -SpawnHorizontalPosition
                : SpawnHorizontalPosition;
            float spawnY = UnityEngine.Random.Range(
                MinimumSpawnHeight,
                MaximumSpawnHeight);

            missile.Direction = travelsRight
                ? Vector3.right
                : Vector3.left;
            missile.Transform.position =
                new Vector3(spawnX, spawnY, 0f);
            missile.GameObject.SetActive(true);
            missile.IsActive = true;
            ActiveMissileCount++;
        }

        private MissileEntry GetAvailableMissile()
        {
            foreach (MissileEntry missile in missilePool)
            {
                if (!missile.IsActive)
                {
                    return missile;
                }
            }

            var missileObject =
                new GameObject($"Missile_{missilePool.Count + 1:00}");
            missileObject.transform.SetParent(missileRoot, false);
            missileObject.transform.localScale = MissileScale;

            SpriteRenderer renderer =
                missileObject.AddComponent<SpriteRenderer>();
            renderer.sprite = missileSprite;
            renderer.color = MissileColor;
            renderer.sortingOrder = MissileSortingOrder;

            var newMissile = new MissileEntry(missileObject);
            missilePool.Add(newMissile);
            return newMissile;
        }

        private void DespawnAll()
        {
            foreach (MissileEntry missile in missilePool)
            {
                Despawn(missile);
            }

            ActiveMissileCount = 0;
        }

        private void Despawn(MissileEntry missile)
        {
            if (!missile.IsActive)
            {
                return;
            }

            missile.IsActive = false;
            missile.GameObject.SetActive(false);
            ActiveMissileCount--;
        }

        private void CreateMissileSprite()
        {
            missileTexture = new Texture2D(1, 1)
            {
                name = "SPuzzle_MissileTexture",
                filterMode = FilterMode.Point
            };
            missileTexture.SetPixel(0, 0, Color.white);
            missileTexture.Apply();
            missileSprite = Sprite.Create(
                missileTexture,
                new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                1f);
            missileSprite.name = "SPuzzle_MissileSprite";
        }

        private void HandleStageChanged()
        {
            ResetHazards();
        }

        private void OnDestroy()
        {
            if (stageController != null)
            {
                stageController.StageChanged -= HandleStageChanged;
            }

            Destroy(missileSprite);
            Destroy(missileTexture);
        }

        private sealed class MissileEntry
        {
            public MissileEntry(GameObject gameObject)
            {
                GameObject = gameObject;
                Transform = gameObject.transform;
                gameObject.SetActive(false);
            }

            public GameObject GameObject { get; }

            public Transform Transform { get; }

            public Vector3 Direction { get; set; }

            public bool IsActive { get; set; }
        }
    }
}
