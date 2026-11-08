using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class GoalSet : MonoBehaviour
    {
        [SerializeField] GoalPad[] _goals = System.Array.Empty<GoalPad>();

        public bool AllSatisfied { get; private set; }

        public int Count => _goals.Length;

        void Update()
        {
            bool satisfied = _goals.Length > 0;
            for (int i = 0; i < _goals.Length; i++)
            {
                if (_goals[i] == null || !_goals[i].IsSatisfied)
                {
                    satisfied = false;
                    break;
                }
            }

            AllSatisfied = satisfied;
        }
    }
}
