using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class GoalPad : MonoBehaviour
    {
        [SerializeField] ColorOccupancy _occupancy;

        public bool IsSatisfied => _occupancy != null && _occupancy.IsHeld;

        void Awake()
        {
            if (_occupancy == null)
            {
                _occupancy = GetComponent<ColorOccupancy>();
            }
        }
    }
}
