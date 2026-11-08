using System.Collections.Generic;
using UnityEngine;

namespace Puzzle3D
{
    public sealed class MapProgress : MonoBehaviour
    {
        public readonly struct MapRecord
        {
            public MapRecord(string mapId, int failures, bool cleared, int clearCommands, float clearSeconds)
            {
                MapId = mapId;
                Failures = failures;
                Cleared = cleared;
                ClearCommands = clearCommands;
                ClearSeconds = clearSeconds;
            }

            public string MapId { get; }
            public int Failures { get; }
            public bool Cleared { get; }
            public int ClearCommands { get; }
            public float ClearSeconds { get; }
        }

        static MapProgress _instance;

        readonly List<MapRecord> _records = new List<MapRecord>();

        public static IReadOnlyList<MapRecord> Records => Ensure()._records;

        void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public static void RememberFailure(string mapId, int failures)
        {
            Ensure().Save(mapId, failures, false, 0, 0f, keepClear: true);
        }

        public static void RememberClear(string mapId, int commands, float seconds, int failures)
        {
            Ensure().Save(mapId, failures, true, commands, seconds, keepClear: false);
        }

        static MapProgress Ensure()
        {
            if (_instance != null)
            {
                return _instance;
            }

            var progressObject = new GameObject("MapProgress");
            return progressObject.AddComponent<MapProgress>();
        }

        void Save(string mapId, int failures, bool cleared, int commands, float seconds, bool keepClear)
        {
            for (int i = 0; i < _records.Count; i++)
            {
                MapRecord current = _records[i];
                if (current.MapId != mapId)
                {
                    continue;
                }

                bool wasCleared = keepClear && current.Cleared;
                _records[i] = new MapRecord(
                    mapId,
                    failures,
                    cleared || wasCleared,
                    cleared ? commands : current.ClearCommands,
                    cleared ? seconds : current.ClearSeconds);
                return;
            }

            _records.Add(new MapRecord(mapId, failures, cleared, commands, seconds));
        }
    }
}
