using System.Collections.Generic;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class ColorOccupancy : MonoBehaviour
    {
        static readonly List<ColorOccupancy> All = new List<ColorOccupancy>();

        [SerializeField] AcceptedColor _accepted = AcceptedColor.Red;
        [SerializeField] float _skin = PuzzleTuning.OccupancySkin;

        readonly HashSet<RobotAgent> _valid = new HashSet<RobotAgent>();
        readonly List<RobotAgent> _next = new List<RobotAgent>();
        readonly List<RobotAgent> _entered = new List<RobotAgent>();
        readonly Collider[] _hits = new Collider[PuzzleTuning.AttackOverlapCapacity];

        Collider[] _volumes = System.Array.Empty<Collider>();
        bool _primed;

        public event System.Action<RobotAgent> Entered;
        public event System.Action<bool> HeldChanged;

        public AcceptedColor Accepted => _accepted;
        public int ValidCount => _valid.Count;
        public bool IsHeld => _valid.Count > 0;

        public bool Contains(RobotAgent robot)
        {
            return robot != null && _valid.Contains(robot);
        }

        void Awake()
        {
            Rescan();
        }

        void OnEnable()
        {
            if (!All.Contains(this))
            {
                All.Add(this);
            }
        }

        void OnDisable()
        {
            All.Remove(this);
        }

        void FixedUpdate()
        {
            Refresh(!PuzzleInteraction.SuppressEntry);
        }

        public void Rescan()
        {
            Collider[] colliders = GetComponentsInChildren<Collider>(true);
            var volumes = new List<Collider>(colliders.Length);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (IsJudgmentVolume(colliders[i]))
                {
                    volumes.Add(colliders[i]);
                }
            }

            _volumes = volumes.ToArray();
        }

        static bool IsJudgmentVolume(Collider volume)
        {
            return volume != null && volume.gameObject.name == "Occupancy";
        }

        public static void RefreshAll(bool fireEntry)
        {
            for (int i = 0; i < All.Count; i++)
            {
                ColorOccupancy occupancy = All[i];
                if (occupancy != null && occupancy.isActiveAndEnabled)
                {
                    occupancy.Refresh(fireEntry && !PuzzleInteraction.SuppressEntry);
                }
            }
        }

        public void Refresh(bool fireEntry)
        {
            _next.Clear();
            Collect(_next);
            _entered.Clear();
            bool allowEntry = fireEntry && _primed;
            if (allowEntry)
            {
                for (int i = 0; i < _next.Count; i++)
                {
                    RobotAgent robot = _next[i];
                    if (!_valid.Contains(robot))
                    {
                        _entered.Add(robot);
                    }
                }
            }

            bool wasHeld = _valid.Count > 0;
            _valid.Clear();
            for (int i = 0; i < _next.Count; i++)
            {
                _valid.Add(_next[i]);
            }

            _primed = true;
            bool held = _valid.Count > 0;
            if (held != wasHeld)
            {
                HeldChanged?.Invoke(held);
            }

            if (_entered.Count == 0)
            {
                return;
            }

            RobotAgent[] pending = _entered.ToArray();
            for (int i = 0; i < pending.Length; i++)
            {
                Entered?.Invoke(pending[i]);
            }
        }

        void Collect(List<RobotAgent> into)
        {
            for (int volumeIndex = 0; volumeIndex < _volumes.Length; volumeIndex++)
            {
                Collider volume = _volumes[volumeIndex];
                if (!IsJudgmentVolume(volume) || !volume.enabled)
                {
                    continue;
                }

                Bounds bounds = volume.bounds;
                bounds.max += new Vector3(0.05f, _skin, 0.05f);
                bounds.min -= new Vector3(0.05f, 0.05f, 0.05f);
                Vector3 center = bounds.center;
                Vector3 half = bounds.extents;
                int count = Physics.OverlapBoxNonAlloc(
                    center,
                    half,
                    _hits,
                    Quaternion.identity,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Collide);
                for (int i = 0; i < count; i++)
                {
                    Collider hit = _hits[i];
                    if (hit == null)
                    {
                        continue;
                    }

                    RobotAgent robot = hit.GetComponentInParent<RobotAgent>();
                    if (robot == null || robot.IsDead || !ColorRules.Accepts(_accepted, robot.Color))
                    {
                        continue;
                    }

                    if (!into.Contains(robot))
                    {
                        into.Add(robot);
                    }
                }
            }
        }

        void OnDrawGizmosSelected()
        {
            Collider[] volumes = _volumes;
            if (volumes == null || volumes.Length == 0)
            {
                volumes = GetComponentsInChildren<Collider>(true);
            }

            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.9f);
            for (int i = 0; i < volumes.Length; i++)
            {
                if (!IsJudgmentVolume(volumes[i]))
                {
                    continue;
                }

                Bounds bounds = volumes[i].bounds;
                bounds.max += new Vector3(0.05f, _skin, 0.05f);
                Gizmos.DrawWireCube(bounds.center, bounds.size);
            }
        }
    }
}
