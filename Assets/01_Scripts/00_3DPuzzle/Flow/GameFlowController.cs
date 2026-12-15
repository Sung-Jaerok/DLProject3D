using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Puzzle3D
{
    /// <summary>
    /// 로비, 인게임, 실패, 클리어, 종료를 실제 세션 상태로 연다.
    /// 음성 인식은 끄지 않고, 고정 시나리오는 실행하지 않는다.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    [DisallowMultipleComponent]
    public sealed class GameFlowController : MonoBehaviour
    {
        const float LobbyCameraHeight = 8.2f;
        const float BlendSeconds = 2.45f;
        const float HudRevealAt = 0.7f;
        const float EndHoldSeconds = 1.6f;

        [SerializeField] bool _holdAutomation = true;

        PuzzleSession _session;
        MapFlow _flow;
        DevCommandConsole _console;
        WhisperSpeechInput _speech;
        Camera _camera;
        LobbyView _lobby;
        GameHudView _hud;
        VoiceInputVisualizer _listenWave;
        Vector3 _playPosition;
        Quaternion _playRotation;
        float _playFov;
        Vector3 _lobbyPosition;
        Quaternion _lobbyRotation;
        bool _hudShown;
        bool _configured;
        Coroutine _enter;

        void Awake()
        {
            Time.timeScale = 1f;
            _session = GetComponent<PuzzleSession>();
            _flow = GetComponent<MapFlow>();
            _console = GetComponent<DevCommandConsole>();
            _speech = GetComponent<WhisperSpeechInput>();
            if (_flow != null)
            {
                _flow.HoldAutomation = _holdAutomation;
            }

            if (_session != null)
            {
                _session.SetPhase(SessionPhase.MainLobby);
                _session.SetClockRunning(false);
                _session.SystemIssued += HandleSystem;
                _session.OutcomeBegan += HandleFailed;
                _session.AttemptRestarted += HandleRestarted;
                _session.ExitRequested += HandleExit;
            }

            if (_flow != null)
            {
                _flow.StageCleared += HandleCleared;
            }

            CacheCamera();
        }

        void Start()
        {
            if (_configured)
            {
                return;
            }

            _configured = true;
            _hud = gameObject.AddComponent<GameHudView>();
            _hud.Build(_session, _console);
            _lobby = gameObject.AddComponent<LobbyView>();
            _lobby.Build();
            if (_camera != null)
            {
                _listenWave = VoiceInputVisualizer.Create(_camera);
            }

            ApplyLobbyPose(0f);
        }

        void OnDestroy()
        {
            if (_session != null)
            {
                _session.SystemIssued -= HandleSystem;
                _session.OutcomeBegan -= HandleFailed;
                _session.AttemptRestarted -= HandleRestarted;
                _session.ExitRequested -= HandleExit;
            }

            if (_flow != null)
            {
                _flow.StageCleared -= HandleCleared;
            }
        }

        void Update()
        {
            if (!_configured)
            {
                return;
            }

            if (_session != null && _session.Phase == SessionPhase.MainLobby)
            {
                ApplyLobbyPose(Time.unscaledTime);
            }

            _hud.Tick();
            bool listening = _speech != null && (_speech.CurrentPhase == WhisperSpeechInput.Phase.Listening || _speech.CurrentPhase == WhisperSpeechInput.Phase.Transcribing);
            _hud.SetVoiceStatus(_speech == null ? _session.Status : _speech.PhaseLabel);
            _hud.SetListening(listening && _session.Phase == SessionPhase.Playing);
            if (_listenWave != null)
            {
                _listenWave.SetShown(listening && _session.Phase != SessionPhase.SessionEnded);
                _listenWave.SetLevel(_speech == null ? 0.35f : _speech.CurrentLevel);
            }
        }

        void HandleSystem(GameCommand command)
        {
            switch (command.Kind)
            {
                case GameCommandKind.StartGame:
                    if (_session.Phase == SessionPhase.MainLobby)
                    {
                        BeginEnter(restartWorld: true);
                    }
                    else if (_session.Phase == SessionPhase.Playing)
                    {
                        _session.SetStatus("이미 진행 중");
                    }

                    break;
                case GameCommandKind.ContinueGame:
                    if (_session.Phase == SessionPhase.StageCleared)
                    {
                        _flow?.TryAdvanceNow();
                        break;
                    }

                    if (_session.Phase == SessionPhase.MainLobby)
                    {
                        Continue();
                    }

                    break;
                case GameCommandKind.AdvanceStage:
                    _flow?.TryAdvanceNow();
                    break;
                case GameCommandKind.Tutorial:
                    _session.SetNotice(PuzzleSession.TutorialText);
                    break;
            }
        }

        void Continue()
        {
            string current = gameObject.scene.name;
            string target = MapProgress.ResolveResumeScene(current);
            if (!string.IsNullOrEmpty(target) && target != current && Application.CanStreamedLevelBeLoaded(target))
            {
                SceneManager.LoadScene(target);
                return;
            }

            BeginEnter(restartWorld: true);
        }

        void BeginEnter(bool restartWorld)
        {
            if (_enter != null)
            {
                StopCoroutine(_enter);
            }

            _enter = StartCoroutine(Enter(restartWorld));
        }

        IEnumerator Enter(bool restartWorld)
        {
            if (restartWorld && _session != null)
            {
                _session.RestartAttempt();
                _session.SetPhase(SessionPhase.MainLobby);
                _session.SetClockRunning(false);
            }

            if (_lobby != null)
            {
                yield return _lobby.HighlightContinue();
                StartCoroutine(_lobby.Disperse());
            }

            float elapsed = 0f;
            bool revealed = false;
            while (_camera != null && elapsed < BlendSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / BlendSeconds));
                _camera.transform.SetPositionAndRotation(
                    Vector3.Lerp(_lobbyPosition, _playPosition, t),
                    Quaternion.Slerp(_lobbyRotation, _playRotation, t));
                _camera.fieldOfView = Mathf.Lerp(_playFov, _playFov, t);
                if (!revealed && t >= HudRevealAt && _hud != null)
                {
                    revealed = true;
                    StartCoroutine(_hud.Reveal());
                    _hudShown = true;
                }

                yield return null;
            }

            if (_camera != null)
            {
                _camera.transform.SetPositionAndRotation(_playPosition, _playRotation);
                _camera.fieldOfView = _playFov;
            }

            if (!_hudShown && _hud != null)
            {
                StartCoroutine(_hud.Reveal());
                _hudShown = true;
            }

            _lobby?.Hide();
            _session.SetPhase(SessionPhase.Playing);
            _session.BeginStageClock();
            _console?.SetSpeed(1f);
            _session.SetStatus("진행");
            _enter = null;
        }

        void HandleFailed(RobotFailureKind kind)
        {
            if (_hud == null)
            {
                return;
            }

            StartCoroutine(_hud.ShowFailed());
        }

        void HandleRestarted()
        {
            if (_hud != null)
            {
                StartCoroutine(_hud.DismissFailed());
            }
        }

        void HandleCleared()
        {
            if (_hud != null)
            {
                StartCoroutine(_hud.ShowClear());
            }
        }

        void HandleExit()
        {
            StartCoroutine(EndAndQuit());
        }

        IEnumerator EndAndQuit()
        {
            if (_hud != null)
            {
                yield return _hud.ShowEnded();
            }

            yield return new WaitForSecondsRealtime(EndHoldSeconds);
            PuzzleSession.QuitNow();
        }

        void CacheCamera()
        {
            _camera = Camera.main;
            if (_camera == null)
            {
                return;
            }

            _playPosition = _camera.transform.position;
            _playRotation = _camera.transform.rotation;
            _playFov = _camera.fieldOfView;
            Vector3 look = new Vector3(11f, 0.6f, 7f);
            _lobbyPosition = new Vector3(15.5f, LobbyCameraHeight, -9.5f);
            _lobbyRotation = Quaternion.LookRotation(look - _lobbyPosition, Vector3.up);
        }

        void ApplyLobbyPose(float time)
        {
            if (_camera == null)
            {
                return;
            }

            float bob = Mathf.Sin(time * 0.37f) * 0.12f;
            float sway = Mathf.Sin(time * 0.21f) * 0.18f;
            _camera.transform.SetPositionAndRotation(_lobbyPosition + new Vector3(sway, bob, 0f), _lobbyRotation);
            _camera.fieldOfView = _playFov;
        }
    }
}
