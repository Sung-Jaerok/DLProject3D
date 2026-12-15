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
            if (_session == null || !_session.CanAcceptTranscript || string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            _session.NoteInput();
            if (_loadFailed)
            {
                ApplyTranscript(text, _session.AttemptGeneration, new ModelTranscript { Error = _loadError });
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

                    _apply = new PendingResult(id, generation, text, result);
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

            if (pending.Id != latestId || pending.Generation != _session.AttemptGeneration || !_session.CanAcceptTranscript)
            {
                return;
            }

            ParseResult result = pending.Result;
            ApplyTranscript(pending.Text, pending.Generation, ToTranscript(result));
        }

        void ApplyTranscript(string text, int generation, ModelTranscript transcript)
        {
            if (_session == null || generation != _session.AttemptGeneration || !_session.CanAcceptTranscript)
            {
                return;
            }

            HybridParseResult hybrid = HybridCommandParser.Parse(text, transcript);
            if (!hybrid.Accepted)
            {
                _session.SetStatus(string.IsNullOrEmpty(hybrid.Status) ? "실행 유지" : hybrid.Status);
                return;
            }

            _session.ApplyParsed(hybrid.Commands, true, generation);
        }

        static ModelTranscript ToTranscript(ParseResult result)
        {
            RobotCall[] source = result.calls ?? Array.Empty<RobotCall>();
            var calls = new ModelCall[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                calls[i] = new ModelCall
                {
                    Name = source[i].type.ToString(),
                    Id = source[i].id,
                    Direction = source[i].dir,
                    Amount = source[i].amount
                };
            }

            bool usable = string.IsNullOrEmpty(result.error)
                && !result.truncated
                && !result.lowConfidence
                && calls.Length > 0;
            return new ModelTranscript
            {
                Usable = usable,
                LowConfidence = result.lowConfidence,
                Truncated = result.truncated,
                Error = result.error,
                Calls = calls
            };
        }

        readonly struct PendingResult
        {
            public PendingResult(int id, int generation, string text, ParseResult result)
            {
                Id = id;
                Generation = generation;
                Text = text ?? string.Empty;
                Result = result;
            }

            public int Id { get; }
            public int Generation { get; }
            public string Text { get; }
            public ParseResult Result { get; }
        }
    }
}
