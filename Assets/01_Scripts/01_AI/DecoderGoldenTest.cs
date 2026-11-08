
using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace SokobanAI
{
    public class DecoderGoldenTest : MonoBehaviour
    {
        private const string FileName = "decode_golden.tsv";
        private const float ConfidenceTolerance = 0.001f;

        [SerializeField]
        private int testsPerFrame = 5;

        private CommandParser _parser;

        private IEnumerator Start()
        {
            string dir = Application.streamingAssetsPath;

            string modelPath = Path.Combine(dir, "parser.onnx");
            string vocabPath = Path.Combine(dir, "vocab.json");
            string mergesPath = Path.Combine(dir, "merges.txt");
            string goldenPath = Path.Combine(dir, FileName);

            if (!File.Exists(goldenPath))
            {
                Debug.LogError("Golden 파일이 없습니다: " + goldenPath);
                yield break;
            }

            Debug.Log("Decoder Golden Test 시작");

            Stopwatch loadWatch = Stopwatch.StartNew();

            try
            {
                _parser = new CommandParser(
                    new OrtBackend(modelPath),
                    vocabPath,
                    mergesPath
                );
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                yield break;
            }

            loadWatch.Stop();

            Debug.Log(
                $"모델 초기화 시간: {loadWatch.ElapsedMilliseconds} ms"
            );

            int total = 0;
            int passed = 0;
            int actionFailed = 0;
            int confidenceFailed = 0;
            int errorCount = 0;

            double totalParseMs = 0;
            double maxParseMs = 0;
            double confidenceErrorSum = 0;

            Stopwatch totalWatch = Stopwatch.StartNew();

            foreach (string rawLine in File.ReadLines(goldenPath))
            {
                string line = rawLine.Trim();

                if (string.IsNullOrWhiteSpace(line) ||
                    line.StartsWith("#"))
                    continue;

                string[] columns = line.Split('\t');

                if (columns.Length != 3)
                {
                    errorCount++;
                    Debug.LogError(
                        $"잘못된 TSV 형식: {line}"
                    );
                    continue;
                }

                total++;

                string input = columns[0];

                string expectedActions = string.Join(
                    " ",
                    columns[1].Split(
                        new[] { ' ' },
                        StringSplitOptions.RemoveEmptyEntries
                    )
                );

                if (!float.TryParse(
                    columns[2],
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out float expectedConfidence))
                {
                    errorCount++;
                    Debug.LogError(
                        $"[#{total}] 신뢰도 파싱 실패: {columns[2]}"
                    );
                    continue;
                }

                Stopwatch parseWatch = Stopwatch.StartNew();

                ParseResult result = _parser.Parse(input);

                parseWatch.Stop();

                double elapsedMs = parseWatch.Elapsed.TotalMilliseconds;

                totalParseMs += elapsedMs;
                maxParseMs = Math.Max(maxParseMs, elapsedMs);

                if (result.error != null)
                {
                    errorCount++;

                    Debug.LogError(
                        $"[ERROR #{total}]\n" +
                        $"Input: {input}\n" +
                        $"Error: {result.error}"
                    );
                }
                else
                {
                    string actualActions =
                        string.Join(" ", result.actions);

                    bool actionsMatch =
                        actualActions == expectedActions;

                    float confidenceDifference =
                        Math.Abs(
                            result.confidence - expectedConfidence
                        );

                    bool confidenceMatch =
                        confidenceDifference < ConfidenceTolerance;

                    confidenceErrorSum += confidenceDifference;

                    if (!actionsMatch)
                        actionFailed++;

                    if (!confidenceMatch)
                        confidenceFailed++;

                    if (actionsMatch && confidenceMatch)
                    {
                        passed++;
                    }
                    else
                    {
                        Debug.LogError(
                            $"[FAIL #{total}]\n" +
                            $"Input: {input}\n" +
                            $"Expected Actions: {expectedActions}\n" +
                            $"Actual Actions: {actualActions}\n" +
                            $"Expected Confidence: {expectedConfidence:F4}\n" +
                            $"Actual Confidence: {result.confidence:F4}\n" +
                            $"Confidence Difference: {confidenceDifference:F6}\n" +
                            $"Parse Time: {elapsedMs:F2} ms"
                        );
                    }
                }

                if (total % Math.Max(1, testsPerFrame) == 0)
                {
                    Debug.Log($"진행 상황: {total}개 처리");
                    yield return null;
                }
            }

            totalWatch.Stop();

            double averageParseMs =
                total > 0 ? totalParseMs / total : 0;

            double averageConfidenceError =
                total > 0 ? confidenceErrorSum / total : 0;

            float successRate =
                total > 0 ? passed * 100f / total : 0f;

            Debug.Log(
                "===== Decoder Golden Test =====\n" +
                $"Total: {total}\n" +
                $"Passed: {passed}\n" +
                $"Action Failed: {actionFailed}\n" +
                $"Confidence Failed: {confidenceFailed}\n" +
                $"Errors: {errorCount}\n" +
                $"Success Rate: {successRate:F2}%\n" +
                "-------------------------------\n" +
                $"Average Parse Time: {averageParseMs:F2} ms\n" +
                $"Max Parse Time: {maxParseMs:F2} ms\n" +
                $"Total Parse Time: {totalParseMs:F2} ms\n" +
                $"Total Test Time: {totalWatch.Elapsed.TotalSeconds:F2} sec\n" +
                $"Average Confidence Error: {averageConfidenceError:F6}"
            );
        }

        private void OnDestroy()
        {
            _parser?.Dispose();
        }
    }
}
