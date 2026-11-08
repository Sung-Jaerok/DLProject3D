using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using RobotAI;
using UnityEditor;
using UnityEngine;

namespace Puzzle3D.Editor
{
    public static class RobotAiGoldenRunner
    {
        const float ConfidenceTolerance = 0.001f;

        static int _running;

        [MenuItem("Tools/3D Puzzle/Run RobotAI Golden")]
        public static void RunFromMenu()
        {
            Start();
        }

        public static void Start()
        {
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0)
            {
                return;
            }

            string project = Directory.GetParent(Application.dataPath).FullName;
            string reportPath = Path.Combine(project, "Logs", "P05Golden.txt");
            string streaming = Application.streamingAssetsPath;
            string reference = Path.Combine(Application.dataPath, "Docs", "3DPuzzle", "References", "RobotAI");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath) ?? project);
            File.WriteAllText(reportPath, "실행 중\n", Encoding.UTF8);
            var thread = new Thread(() => Run(streaming, reference, reportPath))
            {
                IsBackground = true,
                Name = "RobotAI.Golden"
            };
            thread.Start();
        }

        static void Run(string streaming, string reference, string reportPath)
        {
            var report = new StringBuilder();
            try
            {
                string vocab = Path.Combine(streaming, "vocab.json");
                string merges = Path.Combine(streaming, "merges.txt");
                string model = Path.Combine(streaming, "parser_kv_int8.onnx");
                string tokenizerGolden = Path.Combine(reference, "tokenizer_golden.tsv");
                string decodeGolden = Path.Combine(reference, "decode_golden_int8.tsv");

                int tokenizerRows = 0;
                int tokenizerMismatch = 0;
                var tokenizer = new BytePairTokenizer(vocab, merges);
                int[] ids = new int[RobotGrammar.BufferLen];
                foreach (string line in File.ReadLines(tokenizerGolden, Encoding.UTF8))
                {
                    if (!TryDataLine(line, out string[] columns) || columns.Length < 2)
                    {
                        continue;
                    }

                    tokenizerRows++;
                    Array.Clear(ids, 0, ids.Length);
                    int count = tokenizer.Encode(RobotGrammar.PromptHead, Unescape(columns[0]), RobotGrammar.PromptTail, ids);
                    string[] expected = columns[1].Split(',');
                    if (expected.Length != count)
                    {
                        tokenizerMismatch++;
                        continue;
                    }

                    for (int i = 0; i < count; i++)
                    {
                        if (ids[i] != int.Parse(expected[i], CultureInfo.InvariantCulture))
                        {
                            tokenizerMismatch++;
                            break;
                        }
                    }
                }

                report.Append("토크나이저 데이터 행 ").Append(tokenizerRows)
                    .Append(" 불일치 ").Append(tokenizerMismatch).Append('\n');

                var parser = new RobotCommandParser(new OrtKvBackend(model, 4), vocab, merges);
                int decodeRows = 0;
                int decodeMismatch = 0;
                var buckets = new Dictionary<string, List<double>>();
                var watch = Stopwatch.StartNew();
                foreach (string line in File.ReadLines(decodeGolden, Encoding.UTF8))
                {
                    if (!TryDataLine(line, out string[] columns) || columns.Length < 6)
                    {
                        continue;
                    }

                    decodeRows++;
                    var one = Stopwatch.StartNew();
                    ParseResult result = parser.Parse(Unescape(columns[0]));
                    one.Stop();
                    AddBucket(buckets, result.symbols == null ? 0 : result.symbols.Length, one.Elapsed.TotalMilliseconds);
                    if (!Matches(result, columns))
                    {
                        decodeMismatch++;
                        if (decodeMismatch <= 8)
                        {
                            report.Append("불일치 ").Append(decodeRows).Append(" 기대 ").Append(columns[2])
                                .Append(" 실제 ").Append(result.ToApi()).Append(" 오류 ").Append(result.error).Append('\n');
                        }
                    }

                    if (decodeRows % 100 == 0)
                    {
                        File.WriteAllText(reportPath, report + "진행 " + decodeRows + "\n", Encoding.UTF8);
                    }
                }

                watch.Stop();
                parser.Dispose();
                report.Append("INT8 디코드 데이터 행 ").Append(decodeRows)
                    .Append(" 불일치 ").Append(decodeMismatch)
                    .Append(" 신뢰도 허용 ").Append(ConfidenceTolerance.ToString("0.000", CultureInfo.InvariantCulture))
                    .Append('\n');
                report.Append("이 PC 측정 전체 ").Append(watch.Elapsed.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture))
                    .Append("초, 문장 평균 ").Append((watch.Elapsed.TotalMilliseconds / Math.Max(1, decodeRows)).ToString("0.0", CultureInfo.InvariantCulture))
                    .Append("ms\n");
                report.Append("이 PC 측정 중앙값/p95 ms. 문서의 KV int8 4스레드 32코어 수치는 별도다.\n");
                AppendBucket(report, buckets, "0-2", "문서 16/20");
                AppendBucket(report, buckets, "3-5", "문서 33/45");
                AppendBucket(report, buckets, "6-9", "문서 63/80");
                AppendBucket(report, buckets, "10+", "문서 124/176");
                report.Append("음성 코드 없음. 키보드 입력에는 IsPromptEcho를 적용하지 않는다.\n");
            }
            catch (Exception exception)
            {
                report.Append("실패 ").Append(exception.GetType().Name).Append(": ").Append(exception.Message).Append('\n');
            }
            finally
            {
                File.WriteAllText(reportPath, report.ToString(), Encoding.UTF8);
                Interlocked.Exchange(ref _running, 0);
            }
        }

        static bool Matches(ParseResult result, string[] columns)
        {
            if (!string.IsNullOrEmpty(result.error))
            {
                return false;
            }

            string symbols = result.symbols == null ? string.Empty : string.Join(" ", result.symbols);
            if (symbols != columns[1] || result.ToApi() != columns[2])
            {
                return false;
            }

            if (!float.TryParse(columns[3], NumberStyles.Float, CultureInfo.InvariantCulture, out float confidence))
            {
                return false;
            }

            if (Math.Abs(result.confidence - confidence) > ConfidenceTolerance)
            {
                return false;
            }

            bool truncated = columns[5] == "1";
            return result.truncated == truncated;
        }

        static void AddBucket(Dictionary<string, List<double>> buckets, int symbols, double milliseconds)
        {
            string key = symbols <= 2 ? "0-2" : symbols <= 5 ? "3-5" : symbols <= 9 ? "6-9" : "10+";
            if (!buckets.TryGetValue(key, out List<double> values))
            {
                values = new List<double>();
                buckets[key] = values;
            }

            values.Add(milliseconds);
        }

        static void AppendBucket(StringBuilder report, Dictionary<string, List<double>> buckets, string key, string documented)
        {
            if (!buckets.TryGetValue(key, out List<double> values) || values.Count == 0)
            {
                report.Append(key).Append(" 측정 없음 ").Append(documented).Append('\n');
                return;
            }

            values.Sort();
            double median = values[values.Count / 2];
            double p95 = values[Math.Min(values.Count - 1, (int)Math.Ceiling(values.Count * 0.95) - 1)];
            report.Append(key).Append(" 측정 ").Append(median.ToString("0", CultureInfo.InvariantCulture))
                .Append('/').Append(p95.ToString("0", CultureInfo.InvariantCulture))
                .Append("ms, ").Append(documented).Append('\n');
        }

        static bool TryDataLine(string line, out string[] columns)
        {
            columns = null;
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
            {
                return false;
            }

            columns = line.Split('\t');
            return true;
        }

        static string Unescape(string value)
        {
            var builder = new StringBuilder(value.Length);
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] != '\\' || i + 1 >= value.Length)
                {
                    builder.Append(value[i]);
                    continue;
                }

                char next = value[++i];
                switch (next)
                {
                    case 'n':
                        builder.Append('\n');
                        break;
                    case 't':
                        builder.Append('\t');
                        break;
                    case 'r':
                        builder.Append('\r');
                        break;
                    case '\\':
                        builder.Append('\\');
                        break;
                    default:
                        builder.Append(next);
                        break;
                }
            }

            return builder.ToString();
        }
    }
}
