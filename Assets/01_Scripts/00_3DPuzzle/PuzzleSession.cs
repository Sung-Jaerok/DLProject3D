using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class PuzzleSession : MonoBehaviour
    {
        public const string TutorialText = "로봇 색을 말한 뒤 이동, 회전, 공격을 이어서 말하면 됩니다. 배속, 정지, 동시에, 떨어지기 직전도 말할 수 있습니다.";

        [SerializeField] RobotAgent[] _robots = Array.Empty<RobotAgent>();

        CommandSequencePlayer _player;
        BreakableWall[] _walls = Array.Empty<BreakableWall>();
        int _attemptGeneration;
        bool _initialized;
        bool _outcomeLatched;

        public event Action<RobotAgent> RobotFell;
        public event Action<RobotAgent> RobotHit;
        public event Action<RobotFailureKind> OutcomeBegan;
        public event Action AttemptRestarted;
        public event Action ExitRequested;
        public event Action<GameCommand> SystemIssued;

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
        public SessionPhase Phase { get; private set; } = SessionPhase.Playing;
        public float PlaybackSpeed => Time.timeScale;
        public bool CanAcceptTranscript => Phase != SessionPhase.SessionEnded;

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
                ElapsedSeconds += Time.unscaledDeltaTime;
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

        public void SetPhase(SessionPhase phase)
        {
            Phase = phase;
            IsAcceptingInput = phase == SessionPhase.Playing;
        }

        public void Submit(IReadOnlyList<GameCommand> commands, bool validSequence)
        {
            if (!CanAcceptTranscript)
            {
                return;
            }

            CommandCount++;
            if (!validSequence || commands == null || commands.Count == 0)
            {
                Status = "실행 유지";
                return;
            }

            Apply(commands);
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
            Selected = FindRobot(color);
            Status = Selected == null ? "선택 해제" : ColorLabel(color);
        }

        public RobotAgent FindRobot(RobotColor color)
        {
            for (int i = 0; i < _robots.Length; i++)
            {
                RobotAgent robot = _robots[i];
                if (robot != null && robot.gameObject.activeInHierarchy && robot.Color == color)
                {
                    return robot;
                }
            }

            return null;
        }

        public List<RobotColor> PresentColors()
        {
            var colors = new List<RobotColor>();
            for (int i = 0; i < _robots.Length; i++)
            {
                RobotAgent robot = _robots[i];
                if (robot != null && robot.gameObject.activeInHierarchy)
                {
                    colors.Add(robot.Color);
                }
            }

            return colors;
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
            if (!CanAcceptTranscript)
            {
                return;
            }

            CommandCount++;
        }

        public void ApplyParsed(IReadOnlyList<GameCommand> commands, bool validSequence, int generation)
        {
            if (!CanAcceptTranscript || generation != _attemptGeneration)
            {
                return;
            }

            if (!validSequence || commands == null || commands.Count == 0)
            {
                Status = "실행 유지";
                return;
            }

            Apply(commands);
        }

        public void SetPlaybackSpeed(float speed)
        {
            DevCommandConsole console = GetComponent<DevCommandConsole>();
            if (console != null)
            {
                console.SetSpeed(speed);
            }
            else
            {
                Time.timeScale = speed;
            }

            Status = "배속 " + speed.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public void DispatchSystem(GameCommand command)
        {
            switch (command.Kind)
            {
                case GameCommandKind.SetSpeed:
                    SetPlaybackSpeed(command.Amount);
                    break;
                case GameCommandKind.StartGame:
                case GameCommandKind.ContinueGame:
                case GameCommandKind.AdvanceStage:
                    DispatchProgress(command);
                    break;
                case GameCommandKind.Tutorial:
                    Notice = TutorialText;
                    Status = "튜토리얼";
                    break;
                case GameCommandKind.ResetGame:
                    RestartFromCommand();
                    break;
                case GameCommandKind.ExitGame:
                    ExitFromCommand();
                    break;
                case GameCommandKind.UndoLast:
                    Status = _player != null && _player.TryUndoLastPending()
                        ? "마지막 대기 명령을 취소"
                        : "되돌릴 대기 명령 없음";
                    break;
                case GameCommandKind.ClearQueue:
                    _player.Cancel();
                    Status = "대기열 삭제";
                    break;
                case GameCommandKind.EndTurn:
                    Status = "입력 완료";
                    break;
            }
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
            _attemptGeneration++;
            IsClockRunning = false;
            SetPhase(SessionPhase.StageCleared);
            Notice = notice ?? string.Empty;
            _player.Cancel();
            DiscardVoice();
            Status = "클리어";
            return true;
        }

        public void RestartAttempt()
        {
            _attemptGeneration++;
            _outcomeLatched = false;
            SetPhase(SessionPhase.Playing);
            IsClockRunning = true;
            Notice = string.Empty;
            _player.Cancel();
            RestoreWorld();
            Selected = null;
            CommandCount = 0;
            ElapsedSeconds = 0f;
            Status = "재시작";
            DiscardVoice();
            AttemptRestarted?.Invoke();
        }

        public void RestartFromCommand()
        {
            if (Phase == SessionPhase.StageFailed)
            {
                RestartAttempt();
                return;
            }

            ResetFromCommand();
        }

        public void ResetFromCommand()
        {
            _attemptGeneration++;
            _outcomeLatched = false;
            SetPhase(SessionPhase.Playing);
            IsClockRunning = true;
            Notice = string.Empty;
            _player.Cancel();
            RestoreWorld();
            Selected = null;
            CommandCount = 0;
            ElapsedSeconds = 0f;
            FailureCount++;
            Status = "재시작";
            DiscardVoice();
            AttemptRestarted?.Invoke();
        }

        public void ExitFromCommand()
        {
            _attemptGeneration++;
            SetPhase(SessionPhase.SessionEnded);
            _player.Cancel();
            DiscardVoice();
            Status = "종료";
            if (ExitRequested != null)
            {
                ExitRequested.Invoke();
                return;
            }

            QuitNow();
        }

        public static void QuitNow()
        {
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

        void Apply(IReadOnlyList<GameCommand> commands)
        {
            List<GameCommand> folded = CommandIntake.Fold(commands, out int runningUndos, out bool endTurn);
            bool removedPending = false;
            for (int i = 0; i < runningUndos; i++)
            {
                if (_player != null && _player.TryUndoLastPending())
                {
                    removedPending = true;
                    continue;
                }

                if (folded.Count == 0)
                {
                    Status = "되돌릴 대기 명령 없음";
                    return;
                }

                break;
            }

            if (folded.Count == 0)
            {
                Status = endTurn && !removedPending ? "입력 완료" : "마지막 대기 명령을 취소";
                return;
            }

            bool selected = Selected != null && Selected.gameObject.activeInHierarchy;
            ValidationResult validation = CommandValidator.Validate(folded, Phase, PresentColors(), selected);
            if (!validation.Valid)
            {
                Status = validation.Error;
                return;
            }

            if (CommandClassifier.IsImmediateOnly(folded))
            {
                _player.ApplyImmediate(folded);
                if (endTurn)
                {
                    Status = "입력 완료";
                }

                return;
            }

            if (CommandClassifier.IsStopOnly(folded))
            {
                _player.ApplyStops(folded);
                Status = "정지";
                return;
            }

            _player.Replace(folded);
            Status = "실행 중";
        }

        void DispatchProgress(GameCommand command)
        {
            if (SystemIssued != null)
            {
                SystemIssued.Invoke(command);
                return;
            }

            MapFlow flow = GetComponent<MapFlow>();
            switch (command.Kind)
            {
                case GameCommandKind.StartGame:
                    if (Phase == SessionPhase.Playing)
                    {
                        Status = "이미 진행 중";
                        return;
                    }

                    SetPhase(SessionPhase.Playing);
                    BeginStageClock();
                    Status = "진행";
                    return;
                case GameCommandKind.ContinueGame:
                    if (Phase == SessionPhase.StageCleared)
                    {
                        flow?.TryAdvanceNow();
                        return;
                    }

                    string current = gameObject.scene.name;
                    string target = MapProgress.ResolveResumeScene(current);
                    if (!string.IsNullOrEmpty(target) && target != current && Application.CanStreamedLevelBeLoaded(target))
                    {
                        SceneManager.LoadScene(target);
                        return;
                    }

                    if (Phase != SessionPhase.Playing)
                    {
                        SetPhase(SessionPhase.Playing);
                        BeginStageClock();
                    }

                    Status = "이어하기";
                    return;
                case GameCommandKind.AdvanceStage:
                    flow?.TryAdvanceNow();
                    Status = "다음 스테이지";
                    return;
            }
        }

        void HandleFailed(RobotAgent robot, RobotFailureKind kind)
        {
            if (_outcomeLatched)
            {
                return;
            }

            _outcomeLatched = true;
            _attemptGeneration++;
            IsClockRunning = false;
            SetPhase(SessionPhase.StageFailed);
            _player.Cancel();
            DiscardVoice();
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

        void DiscardVoice()
        {
            WhisperSpeechInput speech = GetComponent<WhisperSpeechInput>();
            if (speech != null)
            {
                speech.DiscardPending();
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
