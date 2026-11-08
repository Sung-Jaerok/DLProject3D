using System;
using System.IO;
using System.Threading;
using RobotAI;
using UnityEngine;

namespace Puzzle3D
{
    [DisallowMultipleComponent]
    public sealed class NaturalLanguageInput : MonoBehaviour
    {
        [SerializeField] PuzzleSession _session;

        readonly object _gate = new object();

        RobotCommandParser _parser;
        Thread _thread;
        string _modelDir;
        bool _stop;
        volatile bool _loadFailed;
        bool _ready;
        string _loadError = string.Empty;
        int _latestId;
        int _latestGeneration;
        string _latestText;
        bool _hasWork;
        bool _hasApply;
        PendingResult _apply;

        public bool IsReady => _ready;
        public string LoadError => _loadError;

        void Awake()
        {
            if (_session == null)
            {
                _session = GetComponent<PuzzleSession>();
            }

            _modelDir = Application.streamingAssetsPath;
            try
            {
                _parser = new RobotCommandParser(
                    new OrtKvBackend(Path.Combine(_modelDir, "parser_kv_int8.onnx"), 4),
                    Path.Combine(_modelDir, "vocab.json"),
                    Path.Combine(_modelDir, "merges.txt"));
                _ready = true;
            }
            catch (Exception exception)
            {
                _loadFailed = true;
                _loadError = exception.Message;
                return;
            }

            _thread = new Thread(Worker)
            {
                IsBackground = true,
                Name = "RobotAI.Parse"
            };
            _thread.Start();
        }

        void OnDestroy()
        {
            _stop = true;
            lock (_gate)
            {
                Monitor.Pulse(_gate);
            }

            if (_thread != null && _thread.IsAlive)
            {
                _thread.Join(2000);
            }

            _parser?.Dispose();
            _parser = null;
        }

        public bool Submit(string text)
        {
            if (_session == null || !_session.IsAcceptingInput || string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            _session.NoteInput();
            if (_loadFailed)
            {
                _session.SetStatus("모델 로드 실패");
                _session.SetNotice(_loadError);
                return true;
            }

            lock (_gate)
            {
                _latestId++;
                _latestGeneration = _session.AttemptGeneration;
                _latestText = text;
                _hasWork = true;
                Monitor.Pulse(_gate);
            }

            _session.SetStatus("추론 중");
            return true;
        }

        void Worker()
        {
            while (!_stop)
            {
                int id;
                int generation;
                string text;
                lock (_gate)
                {
                    while (!_hasWork && !_stop)
                    {
                        Monitor.Wait(_gate);
                    }

                    if (_stop)
                    {
                        return;
                    }

                    id = _latestId;
                    generation = _latestGeneration;
                    text = _latestText;
                    _hasWork = false;
                }

                ParseResult result;
                try
                {
                    result = _parser.Parse(text);
                }
                catch (Exception exception)
                {
                    result = new ParseResult
                    {
                        calls = Array.Empty<RobotCall>(),
                        symbols = Array.Empty<string>(),
                        error = exception.Message
                    };
                }

                lock (_gate)
                {
                    if (id != _latestId || _stop)
                    {
                        continue;
                    }

                    _apply = new PendingResult(id, generation, result);
                    _hasApply = true;
                }
            }
        }

        void Update()
        {
            if (_session == null)
            {
                return;
            }

            if (_loadFailed)
            {
                _session.SetNotice(_loadError);
            }

            PendingResult pending;
            int latestId;
            lock (_gate)
            {
                if (!_hasApply)
                {
                    return;
                }

                pending = _apply;
                latestId = _latestId;
                _hasApply = false;
            }

            if (pending.Id != latestId || pending.Generation != _session.AttemptGeneration || !_session.IsAcceptingInput)
            {
                return;
            }

            ParseResult result = pending.Result;
            if (!string.IsNullOrEmpty(result.error) || result.truncated || result.lowConfidence || result.calls == null || result.calls.Length == 0)
            {
                _session.SetStatus(HoldStatus(result));
                return;
            }

            if (!RobotCallTranslator.TryConvert(result.calls, out var commands))
            {
                _session.SetStatus("실행 유지");
                return;
            }

            _session.ApplyParsed(commands, true, pending.Generation);
        }

        static string HoldStatus(ParseResult result)
        {
            if (!string.IsNullOrEmpty(result.error))
            {
                return "파싱 실패";
            }

            if (result.truncated)
            {
                return "명령 잘림";
            }

            if (result.lowConfidence)
            {
                return "확신도 낮음";
            }

            return "실행 유지";
        }

        readonly struct PendingResult
        {
            public PendingResult(int id, int generation, ParseResult result)
            {
                Id = id;
                Generation = generation;
                Result = result;
            }

            public int Id { get; }
            public int Generation { get; }
            public ParseResult Result { get; }
        }
    }
}
