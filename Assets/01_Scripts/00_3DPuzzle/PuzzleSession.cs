using System;
using System.Collections.Generic;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class PuzzleSession : MonoBehaviour
    {
        [SerializeField] RobotAgent[] _robots = Array.Empty<RobotAgent>();

        CommandSequencePlayer _player;
        BreakableWall[] _walls = Array.Empty<BreakableWall>();
        int _attemptGeneration;
        bool _initialized;
        bool _outcomeLatched;

        public event Action<RobotAgent> RobotFell;
        public event Action<RobotAgent> RobotHit;

        public IReadOnlyList<RobotAgent> Robots => _robots;
        public RobotAgent Selected { get; private set; }
        public int CommandCount { get; private set; }
        public int FailureCount { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int AttemptGeneration => _attemptGeneration;
        public bool IsRunning => _player != null && _player.IsRunning;
        public bool IsAcceptingInput { get; private set; } = true;
        public bool IsClockRunning { get; private set; } = true;
        public string Notice { get; private set; } = string.Empty;
        public string Status { get; private set; } = "대기";

        public event Action<RobotFailureKind> OutcomeBegan;

        void Awake()
        {
            Initialize();
        }

        void OnEnable()
        {
            Initialize();
        }

        void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            if (_robots == null || _robots.Length == 0)
            {
                _robots = GetComponentsInChildren<RobotAgent>(true);
            }

            _walls = GetComponentsInChildren<BreakableWall>(true);
            _player = new CommandSequencePlayer(this);
            for (int i = 0; i < _robots.Length; i++)
            {
                if (_robots[i] == null)
                {
                    continue;
                }

                _robots[i].Failed += HandleFailed;
            }

            _initialized = true;
        }

        void Update()
        {
            if (IsClockRunning)
            {
                ElapsedSeconds += Time.deltaTime;
            }

            _player?.Tick();
        }

        void OnDestroy()
        {
            if (_robots == null)
            {
                return;
            }

            for (int i = 0; i < _robots.Length; i++)
            {
                if (_robots[i] == null)
                {
                    continue;
                }

                _robots[i].Failed -= HandleFailed;
            }

            _player?.Cancel();
        }

        public void Submit(IReadOnlyList<GameCommand> commands, bool validSequence)
        {
            if (!IsAcceptingInput)
            {
                return;
            }

            CommandCount++;
            if (!validSequence || commands == null || commands.Count == 0)
            {
                Status = "실행 유지";
                return;
            }

            _player.Replace(commands);
            Status = "실행 중";
        }

        public void SubmitText(string text)
        {
            if (!GameCommandText.TryParse(text, out List<GameCommand> commands))
            {
                Submit(null, false);
                return;
            }

            Submit(commands, true);
        }

        public void Select(RobotColor color)
        {
            RobotAgent next = null;
            for (int i = 0; i < _robots.Length; i++)
            {
                RobotAgent robot = _robots[i];
                if (robot != null && robot.gameObject.activeInHierarchy && robot.Color == color)
                {
                    next = robot;
                    break;
                }
            }

            Selected = next;
            Status = next == null ? "선택 해제" : ColorLabel(color);
        }

        public void AddFailure()
        {
            FailureCount++;
        }

        public void SetClockRunning(bool running)
        {
            IsClockRunning = running;
        }

        public void BeginStageClock()
        {
            ElapsedSeconds = 0f;
            IsClockRunning = true;
        }

        public void SetStatus(string status)
        {
            Status = status ?? string.Empty;
        }

        public void NoteInput()
        {
            if (!IsAcceptingInput)
            {
                return;
            }

            CommandCount++;
        }

        public void ApplyParsed(IReadOnlyList<GameCommand> commands, bool validSequence, int generation)
        {
            if (!IsAcceptingInput || generation != _attemptGeneration)
            {
                return;
            }

            if (!validSequence || commands == null || commands.Count == 0)
            {
                Status = "실행 유지";
                return;
            }

            _player.Replace(commands);
            Status = "실행 중";
        }

        public void SetNotice(string notice)
        {
            Notice = notice ?? string.Empty;
        }

        public bool BeginClear(string notice)
        {
            if (_outcomeLatched)
            {
                return false;
            }

            _outcomeLatched = true;
            IsClockRunning = false;
            IsAcceptingInput = false;
            Notice = notice ?? string.Empty;
            _player.Cancel();
            Status = "클리어";
            return true;
        }

        public void RestartAttempt()
        {
            _attemptGeneration++;
            _outcomeLatched = false;
            IsAcceptingInput = true;
            IsClockRunning = true;
            Notice = string.Empty;
            _player.Cancel();
            RestoreWorld();
            Selected = null;
            CommandCount = 0;
            ElapsedSeconds = 0f;
            Status = "재시작";
        }

        public void ResetFromCommand()
        {
            _attemptGeneration++;
            _outcomeLatched = false;
            IsAcceptingInput = true;
            IsClockRunning = true;
            Notice = string.Empty;
            _player.Cancel();
            RestoreWorld();
            Selected = null;
            CommandCount = 0;
            ElapsedSeconds = 0f;
            FailureCount++;
            Status = "재시작";
        }

        public void ExitFromCommand()
        {
            _attemptGeneration++;
            _player.Cancel();
            Status = "종료";
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void RestoreWorld()
        {
            PuzzleWorld world = GetComponent<PuzzleWorld>();
            world?.BeginRestore();
            for (int i = 0; i < _robots.Length; i++)
            {
                if (_robots[i] != null)
                {
                    _robots[i].RestoreInitial();
                }
            }

            for (int i = 0; i < _walls.Length; i++)
            {
                if (_walls[i] != null)
                {
                    _walls[i].Restore();
                }
            }

            world?.FinishRestore();
            _outcomeLatched = false;
        }

        void HandleFailed(RobotAgent robot, RobotFailureKind kind)
        {
            if (_outcomeLatched)
            {
                return;
            }

            _outcomeLatched = true;
            IsClockRunning = false;
            IsAcceptingInput = false;
            _player.Cancel();
            Status = FailureLabel(kind);
            OutcomeBegan?.Invoke(kind);
            if (kind == RobotFailureKind.Fall)
            {
                RobotFell?.Invoke(robot);
            }
            else if (kind == RobotFailureKind.Missile)
            {
                RobotHit?.Invoke(robot);
            }
        }

        static string FailureLabel(RobotFailureKind kind)
        {
            switch (kind)
            {
                case RobotFailureKind.Missile:
                    return "피격";
                case RobotFailureKind.Crushed:
                    return "압사";
                default:
                    return "추락";
            }
        }

        public static string ColorLabel(RobotColor color)
        {
            switch (color)
            {
                case RobotColor.Green:
                    return "초록";
                case RobotColor.Blue:
                    return "파랑";
                default:
                    return "빨강";
            }
        }
    }
}
