using System.Collections.Generic;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class SpawnedWall : MonoBehaviour
    {
        static readonly List<SpawnedWall> Alive = new List<SpawnedWall>();

        public static int Count => Alive.Count;

        void OnEnable()
        {
            if (!Alive.Contains(this))
            {
                Alive.Add(this);
            }
        }

        void OnDisable()
        {
            Alive.Remove(this);
        }

        public static void DestroyAll()
        {
            for (int i = Alive.Count - 1; i >= 0; i--)
            {
                SpawnedWall wall = Alive[i];
                if (wall != null)
                {
                    Destroy(wall.gameObject);
                }
            }

            Alive.Clear();
        }
    }

    [DisallowMultipleComponent]
    public sealed class SpawnWallEffect : MonoBehaviour, IEntryEffect
    {
        [SerializeField] GameObject _wallPrefab;
        [SerializeField] Transform[] _points = System.Array.Empty<Transform>();

        readonly Collider[] _hits = new Collider[PuzzleTuning.AttackOverlapCapacity];

        public void OnEntered(RobotAgent robot)
        {
            for (int i = 0; i < _points.Length; i++)
            {
                Transform point = _points[i];
                if (point == null || _wallPrefab == null)
                {
                    continue;
                }

                GameObject spawned = Instantiate(_wallPrefab, point.position, point.rotation);
                if (spawned.GetComponent<SpawnedWall>() == null)
                {
                    spawned.AddComponent<SpawnedWall>();
                }

                if (spawned.GetComponent<BreakableWall>() == null)
                {
                    spawned.AddComponent<BreakableWall>();
                }

                CrushRobots(point.position);
            }
        }

        void CrushRobots(Vector3 center)
        {
            int count = Physics.OverlapBoxNonAlloc(
                center,
                Vector3.one,
                _hits,
                Quaternion.identity,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];
                if (hit == null)
                {
                    continue;
                }

                RobotAgent occupant = hit.GetComponentInParent<RobotAgent>();
                if (occupant != null)
                {
                    occupant.Fail(RobotFailureKind.Crushed);
                }
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.35f, 0.25f, 0.95f);
            for (int i = 0; i < _points.Length; i++)
            {
                if (_points[i] == null)
                {
                    continue;
                }

                Gizmos.DrawWireCube(_points[i].position, Vector3.one * PuzzleTuning.CellSize);
                Gizmos.DrawLine(transform.position, _points[i].position);
            }
        }
    }
}
