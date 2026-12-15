using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class MapFlow : MonoBehaviour
    {
        enum Phase
        {
            Playing = 0,
            Failed = 1,
            Cleared = 2
        }

        [SerializeField] PuzzleSession _session;
        [SerializeField] GoalSet _goals;
        [SerializeField] string _mapId = "Map01";
        [SerializeField] string _nextSceneName;
        [SerializeField] CampaignResults _results;

        Phase _phase = Phase.Playing;
        Coroutine _pending;

        /// <summary>
        /// 켜져 있으면 추락 자동 재시작과 클리어 후 다음 씬 로드를 막는다.
        /// 실패 집계와 클리어 판정은 그대로 둔다.
        /// </summary>
        public bool HoldAutomation { get; set; }

        public bool IsCleared => _phase == Phase.Cleared;
        public string MapId => _mapId;
        public string NextSceneName => _nextSceneName;

        public event Action StageCleared;

        void Awake()
        {
            if (_session == null)
            {
                _session = GetComponent<PuzzleSession>();
            }
        }

        void OnEnable()
        {
            if (_session != null)
            {
                _session.OutcomeBegan += HandleOutcome;
                _session.AttemptRestarted += HandleRestart;
            }
        }

        void OnDisable()
        {
            if (_session != null)
            {
                _session.OutcomeBegan -= HandleOutcome;
                _session.AttemptRestarted -= HandleRestart;
            }
        }

        void Update()
        {
            if (_phase != Phase.Playing || _goals == null || !_goals.AllSatisfied || _session == null)
            {
                return;
            }

            BeginClear();
        }

        public bool TryAdvanceNow()
        {
            if (_phase != Phase.Cleared || _session == null)
            {
                return false;
            }

            if (_pending != null)
            {
                StopCoroutine(_pending);
                _pending = null;
            }

            if (string.IsNullOrEmpty(_nextSceneName) || !Application.CanStreamedLevelBeLoaded(_nextSceneName))
            {
                _session.SetNotice(_session.Notice + "\n다음 맵 없음");
                _session.SetStatus("다음 맵 없음");
                return false;
            }

            SceneManager.LoadScene(_nextSceneName);
            return true;
        }

        void HandleRestart()
        {
            if (_pending != null)
            {
                StopCoroutine(_pending);
                _pending = null;
            }

            _phase = Phase.Playing;
        }

        void HandleOutcome(RobotFailureKind kind)
        {
            if (_phase != Phase.Playing || _session == null)
            {
                return;
            }

            _phase = Phase.Failed;
            _session.AddFailure();
            MapProgress.RememberFailure(_mapId, _session.FailureCount);
            if (HoldAutomation)
            {
                return;
            }

            int generation = _session.AttemptGeneration;
            ReplacePending(RestartAfterDelay(generation));
        }

        void BeginClear()
        {
            int commands = _session.CommandCount;
            float time = _session.ElapsedSeconds;
            int failures = _session.FailureCount;
            string notice = $"{_mapId} 클리어\n명령 {commands}  {time:0.0}초\n실패 {failures}";
            if (!_session.BeginClear(notice))
            {
                return;
            }

            _phase = Phase.Cleared;
            MapProgress.RememberClear(_mapId, commands, time, failures);
            StageCleared?.Invoke();
            if (HoldAutomation)
            {
                return;
            }

            int generation = _session.AttemptGeneration;
            ReplacePending(AdvanceAfterDelay(generation, notice));
        }

        IEnumerator RestartAfterDelay(int generation)
        {
            yield return new WaitForSeconds(PuzzleTuning.FailRestartDelay);
            if (_session == null || _session.AttemptGeneration != generation || _phase != Phase.Failed)
            {
                yield break;
            }

            _session.RestartAttempt();
            _phase = Phase.Playing;
            _pending = null;
        }

        IEnumerator AdvanceAfterDelay(int generation, string notice)
        {
            yield return new WaitForSeconds(PuzzleTuning.ClearAdvanceDelay);
            if (_session == null || _session.AttemptGeneration != generation || _phase != Phase.Cleared)
            {
                yield break;
            }

            if (string.IsNullOrEmpty(_nextSceneName) || !Application.CanStreamedLevelBeLoaded(_nextSceneName))
            {
                string ending = _results != null
                    ? _results.BuildText()
                    : notice + "\n다음 맵 없음 (개발 중)";
                _session.SetNotice(ending);
                _pending = null;
                yield break;
            }

            SceneManager.LoadScene(_nextSceneName);
        }

        void ReplacePending(IEnumerator routine)
        {
            if (_pending != null)
            {
                StopCoroutine(_pending);
            }

            _pending = StartCoroutine(routine);
        }
    }
}
