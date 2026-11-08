using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class MotionPlatform : MonoBehaviour, IHeldEffect, IPuzzleSnapshot
    {
        [SerializeField] Vector3 _heldOffset = new Vector3(PuzzleTuning.CellSize * 2f, 0f, 0f);
        [SerializeField] float _duration = PuzzleTuning.PlatformMoveSeconds;

        readonly HashSet<Object> _sources = new HashSet<Object>();

        Rigidbody _body;
        Vector3 _restPosition;
        Vector3 _lastPosition;
        float _halfHeight = 1f;
        float _horizontal = 1.2f;
        int _motionId;
        bool _held;
        bool _carry = true;

        public Vector3 RestPosition => _restPosition;
        public Vector3 HeldPosition => _restPosition + _heldOffset;
        public bool IsHeld => _held;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            if (_body == null)
            {
                _body = gameObject.AddComponent<Rigidbody>();
            }

            _body.useGravity = false;
            _body.isKinematic = true;
            _body.interpolation = RigidbodyInterpolation.None;
            _restPosition = transform.position;
            _lastPosition = _restPosition;
            _body.position = _restPosition;
            CacheSize();
        }

        void CacheSize()
        {
            Collider[] volumes = GetComponentsInChildren<Collider>();
            if (volumes.Length == 0)
            {
                return;
            }

            Bounds bounds = volumes[0].bounds;
            for (int i = 1; i < volumes.Length; i++)
            {
                if (volumes[i] != null)
                {
                    bounds.Encapsulate(volumes[i].bounds);
                }
            }

            _halfHeight = bounds.extents.y;
            _horizontal = Mathf.Max(bounds.extents.x, bounds.extents.z) + 0.4f;
        }

        void FixedUpdate()
        {
            if (_body == null)
            {
                return;
            }

            Vector3 current = _body.position;
            Vector3 delta = current - _lastPosition;
            if (_carry && delta.sqrMagnitude > 0.0000001f)
            {
                Carry(delta);
            }

            _lastPosition = current;
        }

        public void SetHeld(Object source, bool held)
        {
            if (source == null)
            {
                return;
            }

            if (held)
            {
                _sources.Add(source);
            }
            else
            {
                _sources.Remove(source);
            }

            Apply(_sources.Count > 0);
        }

        public void RestoreSnapshot()
        {
            _carry = false;
            _motionId++;
            _sources.Clear();
            _held = false;
            if (_body != null)
            {
                _body.DOKill();
                _body.position = _restPosition;
            }

            transform.position = _restPosition;
            _lastPosition = _restPosition;
            _carry = true;
        }

        void Apply(bool held)
        {
            if (held == _held)
            {
                return;
            }

            _held = held;
            Play(held ? HeldPosition : _restPosition);
        }

        void Play(Vector3 destination)
        {
            if (_body == null)
            {
                return;
            }

            int motionId = ++_motionId;
            _body.DOKill();
            float duration = Mathf.Max(0.05f, _duration);
            _body.DOMove(destination, duration, false)
                .SetEase(Ease.Linear)
                .OnComplete(() =>
                {
                    if (motionId != _motionId || _body == null)
                    {
                        return;
                    }

                    _body.position = destination;
                });
        }

        void Carry(Vector3 delta)
        {
            Vector3 previousCenter = _body.position - delta;
            float previousTop = previousCenter.y + _halfHeight;
            RobotAgent[] robots = Object.FindObjectsByType<RobotAgent>(FindObjectsSortMode.None);
            for (int i = 0; i < robots.Length; i++)
            {
                RobotAgent robot = robots[i];
                if (robot == null)
                {
                    continue;
                }

                Vector3 flat = robot.transform.position - previousCenter;
                flat.y = 0f;
                float foot = robot.transform.position.y;
                if (flat.magnitude > _horizontal || foot < previousTop - 0.8f || foot > previousTop + 2.2f)
                {
                    continue;
                }

                robot.MoveWithPlatform(delta);
            }
        }

        void OnDrawGizmosSelected()
        {
            Vector3 rest = Application.isPlaying ? _restPosition : transform.position;
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.95f);
            Gizmos.DrawLine(rest, rest + _heldOffset);
            Gizmos.DrawWireCube(rest + _heldOffset, Vector3.one);
        }
    }
}
