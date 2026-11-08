using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SokobanAI;

namespace SampleGame.SPuzzle
{
    public sealed class SPuzzleOnnxCommandParserAdapter : IDisposable
    {
        private const string ModelFileName = "parser.onnx";
        private const string VocabularyFileName = "vocab.json";
        private const string MergesFileName = "merges.txt";

        private readonly object lifecycleLock = new();
        private readonly SemaphoreSlim parseGate = new(1, 1);
        private CommandParser parser;
        private bool initializationStarted;
        private bool disposed;

        public bool IsReady { get; private set; }

        public double LoadElapsedMilliseconds { get; private set; }

        public async Task InitializeAsync(
            string streamingAssetsPath,
            CancellationToken cancellationToken)
        {
            lock (lifecycleLock)
            {
                if (initializationStarted || disposed)
                {
                    return;
                }

                initializationStarted = true;
            }

            string modelPath = Path.Combine(
                streamingAssetsPath,
                ModelFileName);
            string vocabularyPath = Path.Combine(
                streamingAssetsPath,
                VocabularyFileName);
            string mergesPath = Path.Combine(
                streamingAssetsPath,
                MergesFileName);

            var stopwatch = Stopwatch.StartNew();
            CommandParser loadedParser = await Task.Run(
                    () => new CommandParser(
                        new OrtBackend(modelPath),
                        vocabularyPath,
                        mergesPath),
                    cancellationToken)
                .ConfigureAwait(false);
            stopwatch.Stop();

            lock (lifecycleLock)
            {
                if (disposed)
                {
                    loadedParser.Dispose();
                    return;
                }

                parser = loadedParser;
                LoadElapsedMilliseconds = stopwatch.Elapsed.TotalMilliseconds;
                IsReady = true;
            }
        }

        public async Task<SPuzzleOnnxParseResponse> ParseAsync(
            string text,
            CancellationToken cancellationToken)
        {
            await parseGate.WaitAsync(cancellationToken)
                .ConfigureAwait(false);

            try
            {
                CommandParser activeParser;

                lock (lifecycleLock)
                {
                    if (!IsReady || parser == null || disposed)
                    {
                        return new SPuzzleOnnxParseResponse(
                            Array.Empty<string>(),
                            0f,
                            false,
                            "모델이 준비되지 않았습니다.",
                            0d);
                    }

                    activeParser = parser;
                }

                return await Task.Run(
                        () =>
                        {
                            var stopwatch = Stopwatch.StartNew();
                            ParseResult result = activeParser.Parse(text);
                            stopwatch.Stop();

                            return new SPuzzleOnnxParseResponse(
                                result.actions,
                                result.confidence,
                                result.lowConfidence,
                                result.error,
                                stopwatch.Elapsed.TotalMilliseconds);
                        },
                        cancellationToken)
                    .ConfigureAwait(false);
            }
            finally
            {
                parseGate.Release();
            }
        }

        public void Dispose()
        {
            lock (lifecycleLock)
            {
                if (disposed)
                {
                    return;
                }

                disposed = true;
                IsReady = false;
            }

            parseGate.Wait();

            try
            {
                lock (lifecycleLock)
                {
                    parser?.Dispose();
                    parser = null;
                }
            }
            finally
            {
                parseGate.Release();
                parseGate.Dispose();
            }
        }
    }
}
