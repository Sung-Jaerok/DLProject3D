using System.Collections.Generic;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class PuzzleWorld : MonoBehaviour
    {
        readonly List<IPuzzleSnapshot> _snapshots = new List<IPuzzleSnapshot>();

        void Awake()
        {
            MonoBehaviour[] behaviours = GetComponentsInChildren<MonoBehaviour>(true);
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] is IPuzzleSnapshot snapshot && !_snapshots.Contains(snapshot))
                {
                    _snapshots.Add(snapshot);
                }
            }
        }

        public void BeginRestore()
        {
            PuzzleInteraction.SuppressEntry = true;
            for (int i = 0; i < _snapshots.Count; i++)
            {
                _snapshots[i].RestoreSnapshot();
            }

            Missile.DestroyAll();
            SpawnedWall.DestroyAll();
        }

        public void FinishRestore()
        {
            Physics.SyncTransforms();
            ColorOccupancy.RefreshAll(false);
            PuzzleInteraction.SuppressEntry = false;
        }
    }
}
