using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Puzzle3D
{
    /// <summary>
    /// VOICE LINK 시연 모드. 실제 Whisper/모델 결과 대신 A 키 두 번마다 정해진 시나리오를 한 번 실행한다.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    [DisallowMultipleComponent]
    public sealed class DemoFlowController : MonoBehaviour
    {
        const float LobbyCameraHeight = 8.2f;
        const float BlendSeconds = 2.45f;
        const float HudRevealAt = 0.7f;

        public enum Phase
        {
            MainLobby = 0,
            Listening = 1,
            EnteringStage = 2,
            AwaitingVoice = 3,
            RunningScenario = 4,
            StageClear = 5,
            SessionEnded = 6
        }

        [SerializeField] bool _demoMode = true;

        PuzzleSession _session;
        MapFlow _flow;
        DevCommandConsole _console;
        Camera _camera;
        DemoLobbyView _lobby;
        DemoHudView _hud;
        DemoListenWave _listenWave;
        DemoScenarioPlayer _player;
        Vector3 _playPosition;
        Quaternion _playRotation;
        float _playFov;
        Vector3 _lobbyPosition;
        Quaternion _lobbyRotation;
        int _scenarioIndex;
        bool _hudShown;
        bool _configured;

        public bool DemoMode => _demoMode;
        public Phase CurrentPhase { get; private set; } = Phase.MainLobby;
        public int ScenarioIndex => _scenarioIndex;
        public string ScenarioTitle => DemoScenarioCatalog.Title(_scenarioIndex);
        public string ScenarioLine => DemoScenarioCatalog.Line(_scenarioIndex);
        public bool IsListening => CurrentPhase == Phase.Listening;
        public string ActiveCommand => _player == null ? string.Empty : _player.ActiveCommand;
        public string LastError => _player == null ? string.Empty : _player.LastError;
        public float PlaybackSpeed => Time.timeScale;
        public bool ScenarioBusy => CurrentPhase == Phase.EnteringStage || CurrentPhase == Phase.RunningScenario;

        void Awake()
        {
            if (!_demoMode)
            {
                return;
            }

            Time.timeScale = 1f;
            _session = GetComponent<PuzzleSession>();
            _flow = GetComponent<MapFlow>();
            _console = GetComponent<DevCommandConsole>();
            SilenceRecognition();

            if (_flow != null)
            {
                _flow.HoldAutomation = true;
            }

            if (_session != null)
            {
                _session.SetClockRunning(false);
            }

            CacheCamera();
        }

        void Start()
        {
            if (!_demoMode || _configured)
            {
                return;
            }

            _configured = true;
            _hud = gameObject.AddComponent<DemoHudView>();
            _hud.Build(_session, _console);
            _lobby = gameObject.AddComponent<DemoLobbyView>();
            _lobby.Build();
            _player = new DemoScenarioPlayer(_session, _flow, _console, _hud);
            if (_camera != null)
            {
                _listenWave = DemoListenWave.Create(_camera);
            }

            ApplyLobbyPose(0f);
#if UNITY_EDITOR
            int runs = UnityEditor.SessionState.GetInt("VoiceLinkDemoRuns", 0);
            if (runs > 0)
            {
                StartCoroutine(Rehearse(runs));
            }
#endif
        }

        void Update()
        {
            if (!_demoMode || !_configured)
            {
                return;
            }

            if (CurrentPhase == Phase.MainLobby)
            {
                ApplyLobbyPose(Time.unscaledTime);
            }

            _hud.Tick();
            if (Keyboard.current != null && Keyboard.current.aKey.wasPressedThisFrame)
            {
                PressA();
            }
        }

        public void PressA()
        {
            if (!_demoMode || CurrentPhase == Phase.SessionEnded || ScenarioBusy)
            {
                return;
            }

            if (CurrentPhase != Phase.Listening)
            {
                CurrentPhase = Phase.Listening;
                SetListening(true);
                return;
            }

            SetListening(false);
            StartCoroutine(RunCurrent());
        }

        IEnumerator RunCurrent()
        {
            if (_scenarioIndex >= DemoScenarioCatalog.Count)
            {
                CurrentPhase = Phase.SessionEnded;
                yield break;
            }

            int index = _scenarioIndex;
            if (index == 0)
            {
                CurrentPhase = Phase.EnteringStage;
                yield return EnterStage();
            }
            else
            {
                CurrentPhase = Phase.RunningScenario;
                yield return _player.Play(index);
            }

            if (_scenarioIndex != index)
            {
                yield break;
            }

            _scenarioIndex++;
            if (_scenarioIndex >= DemoScenarioCatalog.Count)
            {
                CurrentPhase = Phase.SessionEnded;
                yield break;
            }

            CurrentPhase = _flow != null && _flow.IsCleared ? Phase.StageClear : Phase.AwaitingVoice;
            Debug.Log("[VoiceLinkDemo] " + DemoScenarioCatalog.Title(index) + " 완료. 실패 " + _session.FailureCount + " 명령 " + _session.CommandCount + " " + _player.ActiveCommand);
            if (!string.IsNullOrEmpty(_player.LastError))
            {
                Debug.LogError("[VoiceLinkDemo] " + _player.LastError);
            }
        }

        IEnumerator EnterStage()
        {
            yield return _lobby.HighlightContinue();
            StartCoroutine(_lobby.Disperse());
            float elapsed = 0f;
            bool revealed = false;
            while (elapsed < BlendSeconds)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / BlendSeconds));
                _camera.transform.SetPositionAndRotation(
                    Vector3.Lerp(_lobbyPosition, _playPosition, t),
                    Quaternion.Slerp(_lobbyRotation, _playRotation, t));
                _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, _playFov, t);
                if (!revealed && t >= HudRevealAt)
                {
                    revealed = true;
                    StartCoroutine(_hud.Reveal());
                    _hudShown = true;
                }

                yield return null;
            }

            _camera.transform.SetPositionAndRotation(_playPosition, _playRotation);
            _camera.fieldOfView = _playFov;
            if (!_hudShown)
            {
                StartCoroutine(_hud.Reveal());
            }

            _lobby.Hide();
            _session.BeginStageClock();
            _console.SetSpeed(1f);
        }

        void SetListening(bool listening)
        {
            _lobby.SetListening(false);
            _hud.SetListening(false);
            if (_listenWave != null)
            {
                _listenWave.SetShown(listening);
            }
        }

        void SilenceRecognition()
        {
            MonoBehaviour[] behaviours = GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour == null || behaviour == this)
                {
                    continue;
                }

                string name = behaviour.GetType().Name;
                if (name == "WhisperSpeechInput" || name == "WhisperManager" || name == "MicrophoneRecord")
                {
                    behaviour.enabled = false;
                }
            }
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

#if UNITY_EDITOR
        IEnumerator Rehearse(int runs)
        {
            yield return null;
            for (int i = 0; i < DemoScenarioCatalog.Count; i++)
            {
                PressA();
                yield return new WaitForSecondsRealtime(0.12f);
                PressA();
                while (ScenarioBusy)
                {
                    yield return null;
                }

                yield return new WaitForSecondsRealtime(0.15f);
            }

            int left = runs - 1;
            UnityEditor.SessionState.SetInt("VoiceLinkDemoRuns", left);
            Debug.Log("[VoiceLinkDemo] 리허설 1회 종료. 남은 횟수 " + left + " 실패 " + _session.FailureCount + " 명령 " + _session.CommandCount + " 클리어 " + (_flow != null && _flow.IsCleared));
            if (!string.IsNullOrEmpty(LastError))
            {
                Debug.LogError("[VoiceLinkDemo] 리허설 오류: " + LastError);
            }

            if (left > 0)
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.name);
            }
        }
#endif
    }
}
