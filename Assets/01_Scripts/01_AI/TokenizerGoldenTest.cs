
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace SokobanAI
{
    public class TokenizerGoldenTest : MonoBehaviour
    {
        private const string FileName = "tokenizer_golden.tsv";
        private const int BufferSize = 1024;

        private void Start()
        {
            RunTest();
        }

        private void RunTest()
        {
            string dir = Application.streamingAssetsPath;

            string vocabPath = Path.Combine(dir, "vocab.json");
            string mergesPath = Path.Combine(dir, "merges.txt");
            string goldenPath = Path.Combine(dir, FileName);

            if (!File.Exists(goldenPath))
            {
                Debug.LogError("Golden 파일이 없습니다: " + goldenPath);
                return;
            }

            try
            {
                var tokenizer = new BytePairTokenizer(
                    vocabPath,
                    mergesPath
                );

                int total = 0;
                int passed = 0;
                int failed = 0;

                int[] buffer = new int[BufferSize];

                foreach (string line in File.ReadLines(
                    goldenPath, Encoding.UTF8))
                {
                    // 주석 및 빈 줄 제외
                    if (string.IsNullOrWhiteSpace(line) ||
                        line.StartsWith("#"))
                        continue;

                    int tabIndex = line.IndexOf('\t');

                    if (tabIndex < 0)
                    {
                        Debug.LogError("잘못된 TSV 형식: " + line);
                        failed++;
                        continue;
                    }

                    total++;

                    string input = Unescape(
                        line.Substring(0, tabIndex));

                    string expectedText =
                        line.Substring(tabIndex + 1).Trim();

                    int[] expected = expectedText
                        .Split(',')
                        .Select(int.Parse)
                        .ToArray();

                    Array.Clear(buffer, 0, buffer.Length);

                    int count = tokenizer.Encode(
                        "명령: ",
                        input,
                        "\n행동:",
                        buffer
                    );

                    int[] actual = buffer.Take(count).ToArray();

                    if (expected.SequenceEqual(actual))
                    {
                        passed++;
                    }
                    else
                    {
                        failed++;

                        Debug.LogError(
                            $"[FAIL #{total}]\n" +
                            $"Input: {input}\n" +
                            $"Expected: {string.Join(",", expected)}\n" +
                            $"Actual: {string.Join(",", actual)}"
                        );
                    }
                }

                Debug.Log(
                    "===== Tokenizer Golden Test =====\n" +
                    $"Total: {total}\n" +
                    $"Passed: {passed}\n" +
                    $"Failed: {failed}\n" +
                    $"Success Rate: {(total > 0 ? passed * 100f / total : 0f):F2}%"
                );
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        // Golden 파일에 이스케이프된 특수문자 복원
        private static string Unescape(string text)
        {
            var result = new StringBuilder();

            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\\' && i + 1 < text.Length)
                {
                    char next = text[i + 1];

                    if (next == 'n')
                    {
                        result.Append('\n');
                        i++;
                        continue;
                    }

                    if (next == 't')
                    {
                        result.Append('\t');
                        i++;
                        continue;
                    }

                    if (next == '\\')
                    {
                        result.Append('\\');
                        i++;
                        continue;
                    }
                }

                result.Append(text[i]);
            }

            return result.ToString();
        }
    }
}
