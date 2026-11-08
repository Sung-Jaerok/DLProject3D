using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class EntryTally : MonoBehaviour, IEntryEffect, IPuzzleSnapshot
    {
        public int Count { get; private set; }

        public void OnEntered(RobotAgent robot)
        {
            Count++;
        }

        public void RestoreSnapshot()
        {
            Count = 0;
        }
    }
}
