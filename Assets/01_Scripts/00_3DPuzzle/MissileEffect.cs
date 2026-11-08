using System.Collections.Generic;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class Missile : MonoBehaviour
    {
        static readonly List<Missile> Alive = new List<Missile>();

        readonly Collider[] _hits = new Collider[PuzzleTuning.AttackOverlapCapacity];

        Vector3 _direction = Vector3.forward;
        float _speed = PuzzleTuning.MissileSpeed;

        public static int Count => Alive.Count;

        public void Launch(Vector3 direction, float speed)
        {
            _direction = direction.sqrMagnitude < 0.0001f ? Vector3.forward : direction.normalized;
            _speed = speed;
            if (!Alive.Contains(this))
            {
                Alive.Add(this);
            }
        }

        void OnDestroy()
        {
            Alive.Remove(this);
        }

        void FixedUpdate()
        {
            transform.position += _direction * (_speed * Time.fixedDeltaTime);
            int count = Physics.OverlapSphereNonAlloc(
                transform.position,
                0.35f,
                _hits,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];
                if (hit == null)
                {
                    continue;
                }

                RobotAgent robot = hit.GetComponentInParent<RobotAgent>();
                if (robot == null)
                {
                    continue;
                }

                robot.NotifyHit();
                Destroy(gameObject);
                return;
            }
        }

        public static void DestroyAll()
        {
            for (int i = Alive.Count - 1; i >= 0; i--)
            {
                Missile missile = Alive[i];
                if (missile != null)
                {
                    Destroy(missile.gameObject);
                }
            }

            Alive.Clear();
        }
    }

    [DisallowMultipleComponent]
    public sealed class MissileEffect : MonoBehaviour, IEntryEffect
    {
        [SerializeField] Transform _origin;
        [SerializeField] Vector3 _direction = Vector3.right;
        [SerializeField] float _speed = PuzzleTuning.MissileSpeed;

        public Vector3 Direction => _direction;

        public void OnEntered(RobotAgent robot)
        {
            Vector3 origin = _origin != null ? _origin.position : transform.position + Vector3.up;
            var missileObject = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            missileObject.name = "Missile";
            missileObject.transform.SetPositionAndRotation(origin, Quaternion.LookRotation(_direction.sqrMagnitude < 0.0001f ? Vector3.forward : _direction.normalized));
            missileObject.transform.localScale = new Vector3(0.35f, 0.7f, 0.35f);
            Collider collider = missileObject.GetComponent<Collider>();
            if (collider != null)
            {
                DestroyImmediate(collider);
            }

            Missile missile = missileObject.AddComponent<Missile>();
            missile.Launch(_direction, _speed);
        }

        void OnDrawGizmosSelected()
        {
            Vector3 origin = _origin != null ? _origin.position : transform.position;
            Vector3 direction = _direction.sqrMagnitude < 0.0001f ? Vector3.forward : _direction.normalized;
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.95f);
            Gizmos.DrawLine(origin, origin + direction * 4f);
        }
    }
}
