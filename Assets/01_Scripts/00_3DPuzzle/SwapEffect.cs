using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class SwapEffect : MonoBehaviour, IEntryEffect
    {
        [SerializeField] RobotAgent _first;
        [SerializeField] RobotAgent _second;

        public void OnEntered(RobotAgent robot)
        {
            if (_first == null || _second == null || _first == _second)
            {
                return;
            }

            Vector3 firstPosition = _first.transform.position;
            Quaternion firstRotation = _first.transform.rotation;
            Vector3 secondPosition = _second.transform.position;
            Quaternion secondRotation = _second.transform.rotation;
            PuzzleInteraction.SuppressEntry = true;
            _first.Teleport(secondPosition);
            _second.Teleport(firstPosition);
            _first.transform.rotation = firstRotation;
            _second.transform.rotation = secondRotation;
            if (_first.TryGetComponent(out Rigidbody firstBody))
            {
                firstBody.rotation = firstRotation;
            }

            if (_second.TryGetComponent(out Rigidbody secondBody))
            {
                secondBody.rotation = secondRotation;
            }

            Physics.SyncTransforms();
            ColorOccupancy.RefreshAll(false);
            PuzzleInteraction.SuppressEntry = false;
        }

        void OnDrawGizmosSelected()
        {
            if (_first == null || _second == null)
            {
                return;
            }

            Gizmos.color = new Color(1f, 0.55f, 0.9f, 0.95f);
            Gizmos.DrawLine(_first.transform.position, _second.transform.position);
        }
    }
}
