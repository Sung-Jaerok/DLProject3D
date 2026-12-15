using System;
using System.Collections.Generic;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class RobotAgent : MonoBehaviour
    {
        [SerializeField] RobotColor _color = RobotColor.Red;
        [SerializeField] float _moveSpeed = PuzzleTuning.MoveSpeed;
        [SerializeField] float _rotateSpeed = PuzzleTuning.RotateSpeedDegreesPerSecond;
        [SerializeField] float _attackLength = PuzzleTuning.AttackLength;
        [SerializeField] float _attackCrossSection = PuzzleTuning.AttackCrossSection;
        [SerializeField] float _fallDistance = PuzzleTuning.FallDistance;

        readonly Collider[] _overlaps = new Collider[PuzzleTuning.AttackOverlapCapacity];
        readonly HashSet<BreakableWall> _attackTargets = new HashSet<BreakableWall>();

        enum MotionKind
        {
            None = 0,
            Move = 1,
            Rotate = 2,
            Guided = 3
        }

        Rigidbody _body;
        Vector3 _initialPosition;
        Quaternion _initialRotation;
        int _activeRunId;
        bool _fallen;
        MotionKind _motion;
        RelativeDirection _motionDirection;
        float _motionRemaining;
        int _motionRunId;
        Vector3 _moveDirection;
        GuidedMoveMode _guidedMode;
        float _guidedLimit;
        float _guidedTraveled;
        float _bodyRadius = 0.3f;

        public event Action<RobotAgent> Fell;
        public event Action<RobotAgent> HitReceived;
        public event Action<RobotAgent, RobotFailureKind> Failed;

        public RobotColor Color => _color;
        public bool IsDead => _fallen;
        public RobotFailureKind LastFailure { get; private set; }
        public int ActiveRunId => _activeRunId;
        public bool IsBusy => _motion != MotionKind.None;
        public Vector3 InitialPosition => _initialPosition;
        public Quaternion InitialRotation => _initialRotation;

        public void AssignColor(RobotColor color)
        {
            _color = color;
        }

        public void BeginRun(int runId)
        {
            _activeRunId = runId;
        }

        public void HaltMotion()
        {
            _motion = MotionKind.None;
            StopPlanarVelocity();
        }

        public void BeginMove(RelativeDirection direction, float seconds, int runId)
        {
            _motion = MotionKind.Move;
            _motionDirection = direction;
            _motionRemaining = Mathf.Max(0f, seconds);
            _motionRunId = runId;
            _moveDirection = DirectionBasis.PlanarVector(transform, direction);
        }

        public void BeginGuided(RelativeDirection direction, GuidedMoveMode mode, float cells, int runId)
        {
            _motion = MotionKind.Guided;
            _guidedMode = mode;
            _motionRunId = runId;
            _moveDirection = DirectionBasis.PlanarVector(transform, direction);
            float span = cells <= 0f ? CommandUnits.MaxCells : cells;
            _guidedLimit = Mathf.Max(PuzzleTuning.CellSize, span * PuzzleTuning.CellSize);
            _guidedTraveled = 0f;
            StopPlanarVelocity();
        }

        public void BeginRotate(RelativeDirection direction, float degrees, int runId)
        {
            _motion = MotionKind.Rotate;
            _motionDirection = direction;
            _motionRemaining = Mathf.Max(0f, degrees);
            _motionRunId = runId;
            StopPlanarVelocity();
        }

        public void NotifyHit()
        {
            Fail(RobotFailureKind.Missile);
        }

        void Awake()
        {
            EnsureBody();
            Animator animator = GetComponent<Animator>();
            if (animator != null)
            {
                animator.applyRootMotion = false;
            }

            _initialPosition = transform.position;
            _initialRotation = transform.rotation;
            CacheRadius();
        }

        void FixedUpdate()
        {
            if (_body == null)
            {
                return;
            }

            if (_motion != MotionKind.None && _motionRunId != _activeRunId)
            {
                HaltMotion();
            }

            if (_motion == MotionKind.Move)
            {
                StepMove();
            }
            else if (_motion == MotionKind.Rotate)
            {
                StepRotate();
            }
            else if (_motion == MotionKind.Guided)
            {
                StepGuided();
            }

            if (_fallen)
            {
                return;
            }

            if (transform.position.y < _initialPosition.y - _fallDistance)
            {
                Fail(RobotFailureKind.Fall);
            }
        }

        public void Fail(RobotFailureKind kind)
        {
            if (_fallen)
            {
                return;
            }

            _fallen = true;
            LastFailure = kind;
            HaltMotion();
            Failed?.Invoke(this, kind);
            if (kind == RobotFailureKind.Fall)
            {
                Fell?.Invoke(this);
            }
            else if (kind == RobotFailureKind.Missile)
            {
                HitReceived?.Invoke(this);
            }
        }

        public void Teleport(Vector3 position)
        {
            if (_body != null)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
                _body.position = position;
            }

            transform.position = position;
            Physics.SyncTransforms();
        }

        public void MoveWithPlatform(Vector3 delta)
        {
            if (_body == null || delta.sqrMagnitude <= 0f)
            {
                return;
            }

            Vector3 next = _body.position + delta;
            _body.MovePosition(next);
            Vector3 velocity = _body.linearVelocity;
            velocity.y = delta.y / Mathf.Max(Time.fixedDeltaTime, 0.0001f);
            _body.linearVelocity = velocity;
        }

        void StepMove()
        {
            _motionRemaining -= Time.fixedDeltaTime;
            Vector3 velocity = _body.linearVelocity;
            velocity.x = _moveDirection.x * _moveSpeed;
            velocity.z = _moveDirection.z * _moveSpeed;
            _body.linearVelocity = velocity;
            if (_motionRemaining <= 0f)
            {
                _motion = MotionKind.None;
                StopPlanarVelocity();
            }
        }

        void StepGuided()
        {
            float step = _moveSpeed * Time.fixedDeltaTime;
            float lookAhead = _bodyRadius + step + 0.12f;
            if (!RobotEnvironmentSensor.HasFloorAhead(transform, _moveDirection, lookAhead))
            {
                HaltMotion();
                return;
            }

            if (RobotEnvironmentSensor.IsBlocked(transform, _bodyRadius, _moveDirection, step + 0.08f))
            {
                if (_guidedMode == GuidedMoveMode.WithAttack && Attack() > 0)
                {
                    return;
                }

                HaltMotion();
                return;
            }

            Vector3 velocity = _body.linearVelocity;
            velocity.x = _moveDirection.x * _moveSpeed;
            velocity.z = _moveDirection.z * _moveSpeed;
            _body.linearVelocity = velocity;
            _guidedTraveled += step;
            if (_guidedTraveled >= _guidedLimit)
            {
                HaltMotion();
            }
        }

        void StepRotate()
        {
            float step = Mathf.Min(_rotateSpeed * Time.fixedDeltaTime, _motionRemaining);
            float yawSign = DirectionBasis.YawSign(_motionDirection);
            _body.MoveRotation(_body.rotation * Quaternion.Euler(0f, yawSign * step, 0f));
            _motionRemaining -= step;
            if (_motionRemaining <= 0.001f)
            {
                _motion = MotionKind.None;
            }
        }

        public int Attack()
        {
            _attackTargets.Clear();
            Vector3 origin = transform.position + Vector3.up * PuzzleTuning.AttackVerticalCenterOffset;
            Vector3 center = origin + transform.forward * (_attackLength * 0.5f);
            Vector3 halfExtents = new Vector3(
                _attackCrossSection * 0.5f,
                _attackCrossSection * 0.5f,
                _attackLength * 0.5f);
            PhysicsScene physics = gameObject.scene.GetPhysicsScene();
            int overlapCount = physics.OverlapBox(
                center,
                halfExtents,
                _overlaps,
                transform.rotation,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < overlapCount; i++)
            {
                CollectWall(_overlaps[i]);
            }

            int brokenCount = 0;
            foreach (BreakableWall wall in _attackTargets)
            {
                if (!wall.CanBeBrokenBy(_color))
                {
                    continue;
                }

                wall.Break();
                brokenCount++;
            }

            return brokenCount;
        }

        public void RestoreInitial()
        {
            _fallen = false;
            _activeRunId = 0;
            _motion = MotionKind.None;
            if (_body != null)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
                _body.position = _initialPosition;
                _body.rotation = _initialRotation;
            }

            transform.SetPositionAndRotation(_initialPosition, _initialRotation);
        }

        void CollectWall(Collider collider)
        {
            if (collider == null || collider.transform.IsChildOf(transform))
            {
                return;
            }

            BreakableWall wall = collider.GetComponentInParent<BreakableWall>();
            if (wall != null)
            {
                _attackTargets.Add(wall);
            }
        }

        void EnsureBody()
        {
            _body = GetComponent<Rigidbody>();
            if (_body == null)
            {
                _body = gameObject.AddComponent<Rigidbody>();
            }

            _body.useGravity = true;
            _body.constraints = RigidbodyConstraints.FreezeRotation;
            _body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.linearDamping = 0f;
            _body.angularDamping = 0f;

            Collider bodyCollider = GetComponent<Collider>();
            if (bodyCollider == null)
            {
                CapsuleCollider capsule = gameObject.AddComponent<CapsuleCollider>();
                capsule.direction = 1;
                capsule.height = 1f;
                capsule.radius = 0.3f;
                capsule.center = new Vector3(0f, 0.5f, 0f);
                bodyCollider = capsule;
            }

            var slide = new PhysicsMaterial("RobotSlide")
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounciness = 0f,
                bounceCombine = PhysicsMaterialCombine.Minimum
            };
            bodyCollider.material = slide;
        }

        void CacheRadius()
        {
            Collider bodyCollider = GetComponent<Collider>();
            CapsuleCollider capsule = bodyCollider as CapsuleCollider;
            if (capsule != null)
            {
                _bodyRadius = Mathf.Max(0.2f, capsule.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z));
                return;
            }

            if (bodyCollider != null)
            {
                Vector3 extents = bodyCollider.bounds.extents;
                _bodyRadius = Mathf.Max(0.2f, Mathf.Max(extents.x, extents.z));
            }
        }

        void StopPlanarVelocity()
        {
            if (_body == null)
            {
                return;
            }

            Vector3 velocity = _body.linearVelocity;
            velocity.x = 0f;
            velocity.z = 0f;
            _body.linearVelocity = velocity;
        }

        void OnDrawGizmosSelected()
        {
            Vector3 origin = transform.position + Vector3.up * PuzzleTuning.AttackVerticalCenterOffset;
            Vector3 center = origin + transform.forward * (_attackLength * 0.5f);
            Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.95f);
            Matrix4x4 previous = Gizmos.matrix;
            Gizmos.matrix = Matrix4x4.TRS(center, transform.rotation, Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(_attackCrossSection, _attackCrossSection, _attackLength));
            Gizmos.matrix = previous;
        }
    }
}
