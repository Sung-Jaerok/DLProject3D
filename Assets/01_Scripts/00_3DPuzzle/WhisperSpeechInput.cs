using System;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using RobotAI;
using UnityEngine;
using Whisper;
using Whisper.Utils;

namespace Puzzle3D
{
    /// <summary>
    /// 마이크 한 구간을 Whisper로 전사하고, 확정된 한국어 문장만 기존 파서에 넘긴다.
    /// Whisper의 noContext는 이전 전사 문맥만 끊는다. 로봇 선택 같은 게임 상태는 건드리지 않는다.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    [DisallowMultipleComponent]
    public sealed class WhisperSpeechInput : MonoBehaviour
    {
        const string ModelFileName = "ggml-small.bin";
        const string PromptFileName = "whisper_initial_prompt.txt";
        const int MicrophoneFrequency = 16000;
        const long MinimumModelBytes = 400L * 1024L * 1024L;
        const float SpeechOverNoise = 1.7f;
        const float ReleaseBlend = 0.4f;
        const float MinimumRms = 0.005f;
        const float MinimumSpeechSeconds = 0.25f;
        const float LeadPaddingSeconds = 0.1f;
        const int SpeechChunksNeeded = 2;

        public enum Phase
        {
            Idle,
            Loading,
            Listening,
            Transcribing,
            Failed
        }

        [SerializeField] WhisperManager _whisper;
        [SerializeField] MicrophoneRecord _microphone;
        [SerializeField] NaturalLanguageInput _language;
        [SerializeField] PuzzleSession _session;
        [SerializeField] float _silenceSeconds = 0.4f;
        [SerializeField] float _chunkSeconds = 0.05f;

        string _prompt = string.Empty;
        bool _promptReady;
        bool _acceptCallbacks;
        bool _transcribing;
        bool _heardSpeech;
        bool _subscribed;
        bool _modelGateOpen = true;
        bool _endRequested;
        float _noiseRms = 0.004f;
        float _speechRmsPeak;
        float _noiseCalibratedSeconds;
        int _hotChunks;
        float _leadSeconds;
        double _recordStartTime;
        double _speechStartTime;
        double _quietSince = -1d;
        int _requestId;

        public Phase CurrentPhase { get; private set; } = Phase.Loading;
        public string PhaseLabel { get; private set; } = "모델";

        void Awake()
        {
            _acceptCallbacks = true;
            if (_session == null)
            {
                _session = GetComponent<PuzzleSession>();
            }

            if (_language == null)
            {
                _language = GetComponent<NaturalLanguageInput>();
            }

            if (_whisper == null)
            {
                _whisper = GetComponent<WhisperManager>();
            }

            if (_microphone == null)
            {
                _microphone = GetComponent<MicrophoneRecord>();
            }

            ApplySettings();
        }

        void Update()
        {
            if (!_modelGateOpen || _whisper == null)
            {
                return;
            }

            if (_whisper.IsLoading)
            {
                return;
            }

            _modelGateOpen = false;
            if (!_whisper.IsLoaded)
            {
                CurrentPhase = Phase.Failed;
                PhaseLabel = "음성 실패";
                Debug.LogError("Whisper 모델 로딩에 실패했습니다. StreamingAssets/ggml-small.bin 경로와 콘솔 예외를 확인하세요.");
                _session?.SetNotice("음성 모델 로딩 실패");
                return;
            }

            Debug.Log("Whisper 모델 로딩 완료. 마이크를 계속 엽니다. " + WhisperWrapper.GetSystemInfo());
            RaiseThreadCount();
        }

        void LateUpdate()
        {
            if (!_acceptCallbacks || _whisper == null || !_whisper.IsLoaded || _microphone == null)
            {
                return;
            }

            if (CurrentPhase == Phase.Failed)
            {
                return;
            }

            if (_endRequested && _microphone.IsRecording)
            {
                _endRequested = false;
                CurrentPhase = Phase.Transcribing;
                PhaseLabel = "인식 중";
                SafeStop();
                return;
            }

            if (_transcribing || _microphone.IsRecording)
            {
                return;
            }

            BeginListening();
        }

        void OnDisable()
        {
            _acceptCallbacks = false;
            _endRequested = false;
            _requestId++;
            Unsubscribe();
            SafeStop();
        }

        void ApplySettings()
        {
            if (_whisper == null)
            {
                CurrentPhase = Phase.Failed;
                PhaseLabel = "음성 실패";
                Debug.LogError("WhisperManager가 없습니다. 같은 오브젝트에 컴포넌트를 연결하세요.");
                return;
            }

            _whisper.language = "ko";
            _whisper.translateToEnglish = false;
            _whisper.noContext = true;
            _whisper.singleSegment = true;
            _whisper.useVad = false;
            _whisper.updatePrompt = false;
            EnableGpu();
            LoadPrompt();
            TrySetModelPath();

            if (_microphone == null)
            {
                Debug.LogError("MicrophoneRecord가 없습니다. 같은 오브젝트에 컴포넌트를 연결하세요.");
                return;
            }

            // 패키지 VAD Stop은 상대 에너지가 내려간 뒤에 한 번 더 기다리므로 말이 끝난 뒤가 길어진다.
            _microphone.echo = false;
            _microphone.useVad = false;
            _microphone.vadStop = false;
            _microphone.frequency = MicrophoneFrequency;
            _microphone.chunksLengthSec = Mathf.Max(0.05f, _chunkSeconds);
        }

        void TrySetModelPath()
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, ModelFileName);
            if (!File.Exists(fullPath))
            {
                Debug.LogError($"Whisper 모델 파일이 없습니다: {fullPath}");
                return;
            }

            long length = new FileInfo(fullPath).Length;
            if (length < MinimumModelBytes)
            {
                Debug.LogError($"Whisper 모델 크기가 비정상입니다. 경로={fullPath}, 크기={length} bytes");
                return;
            }

            Debug.Log($"Whisper 모델 확인: {fullPath} ({length} bytes)");
            if (_whisper.IsLoaded || _whisper.IsLoading)
            {
                return;
            }

            _whisper.IsModelPathInStreamingAssets = true;
            _whisper.ModelPath = ModelFileName;
        }

        void LoadPrompt()
        {
            string path = Path.Combine(Application.streamingAssetsPath, PromptFileName);
            if (!File.Exists(path))
            {
                _promptReady = false;
                Debug.LogError($"Whisper initial prompt 파일이 없습니다: {path}");
                return;
            }

            try
            {
                _prompt = File.ReadAllText(path, Encoding.UTF8).Trim();
            }
            catch (Exception exception)
            {
                _promptReady = false;
                Debug.LogError($"Whisper initial prompt를 읽지 못했습니다: {path} / {exception.Message}");
                return;
            }

            if (string.IsNullOrEmpty(_prompt))
            {
                _promptReady = false;
                Debug.LogError($"Whisper initial prompt가 비어 있습니다: {path}");
                return;
            }

            _promptReady = true;
            _whisper.initialPrompt = _prompt;
        }

        void BeginListening()
        {
            if (!_acceptCallbacks || _microphone == null || _whisper == null || !_whisper.IsLoaded)
            {
                return;
            }

            if (_transcribing)
            {
                return;
            }

            if (_microphone.IsRecording)
            {
                CurrentPhase = Phase.Listening;
                PhaseLabel = "듣는 중";
                return;
            }

            if (Microphone.devices == null || Microphone.devices.Length == 0)
            {
                CurrentPhase = Phase.Failed;
                PhaseLabel = "음성 실패";
                Debug.LogError("마이크가 연결되어 있지 않습니다.");
                _session?.SetNotice("마이크가 없습니다");
                return;
            }

            Subscribe();
            _heardSpeech = false;
            _hotChunks = 0;
            _speechRmsPeak = 0f;
            _noiseCalibratedSeconds = 0f;
            _leadSeconds = 0f;
            _quietSince = -1d;
            _endRequested = false;
            _recordStartTime = Time.realtimeSinceStartupAsDouble;
            _microphone.enabled = true;
            try
            {
                _microphone.StartRecord();
            }
            catch (Exception exception)
            {
                CurrentPhase = Phase.Failed;
                PhaseLabel = "음성 실패";
                Debug.LogError($"마이크를 시작하지 못했습니다: {exception.Message}");
                _session?.SetNotice("마이크 시작 실패");
                return;
            }

            if (!_microphone.IsRecording || !Microphone.IsRecording(_microphone.RecordStartMicDevice))
            {
                CurrentPhase = Phase.Failed;
                PhaseLabel = "음성 실패";
                _microphone.enabled = false;
                Debug.LogError("마이크 접근에 실패했습니다. 장치 연결을 확인하세요.");
                _session?.SetNotice("마이크 접근 실패");
                return;
            }

            CurrentPhase = Phase.Listening;
            PhaseLabel = "듣는 중";
        }

        void OnChunkReady(AudioChunk chunk)
        {
            if (!_acceptCallbacks || chunk.Data == null || chunk.Data.Length == 0)
            {
                return;
            }

            float rms = Rms(chunk.Data);
            if (!_heardSpeech && _noiseCalibratedSeconds < 0.3f)
            {
                bool louderThanRoom = _noiseCalibratedSeconds > 0f && rms > _noiseRms * SpeechOverNoise;
                if (!louderThanRoom)
                {
                    _noiseRms = _noiseCalibratedSeconds <= 0f ? rms : Mathf.Lerp(_noiseRms, rms, 0.5f);
                    _noiseCalibratedSeconds += chunk.Length;
                    if (_noiseCalibratedSeconds >= 0.3f)
                    {
                        Debug.Log($"마이크 바닥 rms={_noiseRms:0.000}");
                    }

                    return;
                }
            }

            if (!_heardSpeech)
            {
                float gate = Mathf.Max(_noiseRms * SpeechOverNoise, MinimumRms);
                if (rms < gate)
                {
                    _hotChunks = 0;
                    _noiseRms = Mathf.Lerp(_noiseRms, rms, 0.25f);
                    return;
                }

                _hotChunks++;
                if (_hotChunks < SpeechChunksNeeded)
                {
                    return;
                }

                _heardSpeech = true;
                _speechRmsPeak = rms;
                _leadSeconds = Mathf.Max(0f, (float)(Time.realtimeSinceStartupAsDouble - _recordStartTime) - chunk.Length * SpeechChunksNeeded);
                _speechStartTime = Time.realtimeSinceStartupAsDouble - chunk.Length * SpeechChunksNeeded;
                _quietSince = -1d;
                Debug.Log($"말 감지. rms={rms:0.000} noise={_noiseRms:0.000}");
                return;
            }

            _speechRmsPeak = Mathf.Max(_speechRmsPeak, rms);
            // 끝 기준은 방 소음과 말 크기 사이에 둔다. 소음보다 낮으면 말이 끝난 뒤에도 계속 말하는 중으로 남는다.
            float release = Mathf.Lerp(_noiseRms, _speechRmsPeak, ReleaseBlend);
            if (rms >= release)
            {
                _quietSince = -1d;
                return;
            }

            if (_quietSince < 0d)
            {
                _quietSince = Time.realtimeSinceStartupAsDouble;
            }

            if (!_endRequested && Time.realtimeSinceStartupAsDouble - _quietSince >= _silenceSeconds)
            {
                _endRequested = true;
                Debug.Log($"말 끝. rms={rms:0.000} release={release:0.000} noise={_noiseRms:0.000}");
            }
        }

        void OnRecordStop(AudioChunk audio)
        {
            if (!_acceptCallbacks)
            {
                return;
            }

            double spoken = _heardSpeech ? Time.realtimeSinceStartupAsDouble - _speechStartTime : 0d;
            float lead = _leadSeconds;
            bool speech = _heardSpeech && spoken >= MinimumSpeechSeconds;
            BeginListening();
            if (!speech)
            {
                Debug.Log(spoken > 0d ? "말이 너무 짧아 건너뜁니다." : "인식할 음성이 없습니다.");
                return;
            }

            Transcribe(audio, lead, ++_requestId).Forget();
        }

        async UniTask Transcribe(AudioChunk audio, float leadSeconds, int requestId)
        {
            _transcribing = true;
            CurrentPhase = Phase.Transcribing;
            PhaseLabel = "인식 중";
            CancellationToken cancellation = this.GetCancellationTokenOnDestroy();
            try
            {
                float[] samples = TrimLead(audio.Data, audio.Frequency, audio.Channels, leadSeconds);
                float seconds = samples.Length / (float)Math.Max(1, audio.Frequency * Math.Max(1, audio.Channels));
                Debug.Log($"음성 인식 시작. 구간 {seconds:0.00}초");
                WhisperResult result = await _whisper.GetTextAsync(samples, audio.Frequency, audio.Channels);
                await UniTask.SwitchToMainThread(cancellation);
                if (!_acceptCallbacks || requestId != _requestId)
                {
                    return;
                }

                string text = result == null ? string.Empty : result.Result.Trim();
                if (string.IsNullOrWhiteSpace(text))
                {
                    Debug.Log("Whisper가 빈 문자열을 반환했습니다.");
                    return;
                }

                if (_promptReady && RobotCommandParser.IsPromptEcho(text, _prompt))
                {
                    Debug.Log("프롬프트 에코 — 무시");
                    return;
                }

                string language = result.Language ?? string.Empty;
                Debug.Log($"Whisper 인식({language}): {text}");
                if (_session != null)
                {
                    _session.SetNotice(text);
                }

                if (_language == null)
                {
                    Debug.LogError("NaturalLanguageInput이 없어 인식 결과를 전달하지 못했습니다.");
                    return;
                }

                try
                {
                    if (!_language.Submit(text))
                    {
                        Debug.LogWarning("인식 결과를 명령 파서에 전달하지 못했습니다. 입력을 받지 않는 상태이거나 빈 문장입니다.");
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogError($"인식 결과 전달 중 예외: {exception.Message}");
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception exception)
            {
                Debug.LogError($"음성 인식 중 오류: {exception.Message}");
            }
            finally
            {
                _transcribing = false;
                if (_acceptCallbacks && requestId == _requestId)
                {
                    if (_microphone != null && _microphone.IsRecording)
                    {
                        CurrentPhase = Phase.Listening;
                        PhaseLabel = "듣는 중";
                    }
                    else
                    {
                        BeginListening();
                    }
                }
            }
        }

        static float[] TrimLead(float[] data, int frequency, int channels, float leadSeconds)
        {
            if (data == null || data.Length == 0)
            {
                return data;
            }

            int stride = Math.Max(1, frequency * Math.Max(1, channels));
            int lead = Mathf.Max(0, Mathf.RoundToInt((leadSeconds - LeadPaddingSeconds) * stride));
            if (lead <= 0 || lead >= data.Length - stride / 2)
            {
                return data;
            }

            var trimmed = new float[data.Length - lead];
            Array.Copy(data, lead, trimmed, 0, trimmed.Length);
            return trimmed;
        }

        static float Rms(float[] samples)
        {
            double sum = 0d;
            for (int i = 0; i < samples.Length; i++)
            {
                double sample = samples[i];
                sum += sample * sample;
            }

            return Mathf.Sqrt((float)(sum / samples.Length));
        }

        void Subscribe()
        {
            if (_subscribed || _microphone == null)
            {
                return;
            }

            _microphone.OnRecordStop += OnRecordStop;
            _microphone.OnChunkReady += OnChunkReady;
            _subscribed = true;
        }

        void Unsubscribe()
        {
            if (!_subscribed || _microphone == null)
            {
                return;
            }

            _microphone.OnRecordStop -= OnRecordStop;
            _microphone.OnChunkReady -= OnChunkReady;
            _subscribed = false;
        }

        void EnableGpu()
        {
            if (_whisper.IsLoaded || _whisper.IsLoading)
            {
                return;
            }

            SetPrivate("useGpu", true);
            SetPrivate("flashAttention", true);
        }

        void RaiseThreadCount()
        {
            object param = typeof(WhisperManager).GetField("_params", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(_whisper);
            if (param is not WhisperParams whisperParams)
            {
                return;
            }

            int threads = Mathf.Clamp(SystemInfo.processorCount, 4, 8);
            whisperParams.ThreadsCount = threads;
            Debug.Log($"Whisper 추론 스레드 {threads}");
        }

        void SetPrivate(string name, object value)
        {
            typeof(WhisperManager).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(_whisper, value);
        }

        void SafeStop()
        {
            if (_microphone == null || !_microphone.IsRecording)
            {
                return;
            }

            try
            {
                _microphone.StopRecord();
            }
            catch (Exception exception)
            {
                _microphone.enabled = false;
                Debug.LogError($"마이크 정지에 실패했습니다: {exception.Message}");
            }
        }
    }
}
