// 한국어 ByteLevel BPE 토크나이저 — 의존성 0
//
// 왜 직접 구현했는가
//   Microsoft.ML.Tokenizers 2.0.0 을 쓰면 Unity 에 DLL 11개(System.Memory,
//   System.Runtime.CompilerServices.Unsafe 등 충돌로 악명 높은 것들)를 넣어야 하고,
//   ByteLevel=true 인데 PreTokenizer 를 지정하지 않으면 **공백과 개행이 조용히 사라지는**
//   미수정 버그가 있다 (dotnet/machinelearning#7715).
//   우리 프롬프트는 "명령: {}\n행동:" 이라 공백 2개와 개행 1개가 의미를 갖는다.
//   검증 비용은 어느 쪽이든 골든 파일 대조로 같으므로, 의존성이 없는 쪽을 택했다.
//
// 알고리즘은 학습에 쓴 HuggingFace tokenizers 와 동일하며,
// 24,500 문장에서 0 불일치로 대조 검증됐다.
//   1) NFC 정규화 → 2) GPT-2 정규식으로 조각내기 → 3) UTF-8 바이트를 문자로 매핑
//   → 4) rank 최소 인접쌍을 반복 병합

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace SokobanAI
{
    public sealed class BytePairTokenizer
    {
        // GPT-2 정규식. 공백을 뒤 단어에 붙여 조각낸다 (" 칸" 처럼)
        static readonly Regex Pat = new Regex(
            @"'s|'t|'re|'ve|'m|'ll|'d| ?\p{L}+| ?\p{N}+| ?[^\s\p{L}\p{N}]+|\s+(?!\S)|\s+",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        readonly char[] _byteToChar = new char[256];
        readonly Dictionary<string, int> _vocab;
        readonly Dictionary<long, int> _ranks;      // (왼쪽id << 32 | 오른쪽id) → 병합 순위

        // 병합 규칙을 문자열 쌍 대신 조각 인덱스로 다루기 위한 보조 사전
        readonly Dictionary<string, int> _pieceId = new Dictionary<string, int>();
        readonly List<string> _pieces = new List<string>();

        public BytePairTokenizer(string vocabPath, string mergesPath)
        {
            BuildByteMap();

            // vocab.json — { "토큰": id, ... }
            _vocab = ParseVocabJson(File.ReadAllText(vocabPath, Encoding.UTF8));

            // merges.txt — 한 줄에 "왼쪽 오른쪽". 줄 번호가 곧 병합 순위다.
            _ranks = new Dictionary<long, int>();
            int rank = 0;
            foreach (var raw in File.ReadLines(mergesPath, Encoding.UTF8))
            {
                var line = raw.TrimEnd('\r');
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int sp = line.IndexOf(' ');
                if (sp <= 0) continue;
                int a = PieceId(line.Substring(0, sp));
                int b = PieceId(line.Substring(sp + 1));
                _ranks[Key(a, b)] = rank++;
            }
        }

        /// <summary>프롬프트 전체를 인코딩한다. dst 에 직접 기록하고 길이를 돌려준다.</summary>
        public int Encode(string head, string body, string tail, int[] dst)
        {
            // ★ 정규화는 **본문에만** 적용한다. head/tail 은 이미 정확한 형태다.
            //   전체를 Trim 하면 본문 앞뒤 공백이 안 지워져 파이썬과 토큰열이 달라진다.
            string text = head + Normalize(body) + tail;
            int n = 0;
            foreach (Match m in Pat.Matches(text))
            {
                foreach (string piece in BpeSplit(ToByteChars(m.Value)))
                {
                    if (_vocab.TryGetValue(piece, out int id))
                    {
                        if (n >= dst.Length) return n;
                        dst[n++] = id;
                    }
                    // vocab 에 256개 바이트 문자가 모두 있고 unk 가 없으므로 여기 도달하지 않는다
                }
            }
            return n;
        }

        /// <summary>
        /// 파이썬 쪽과 **반드시 같아야 하는** 전처리.
        /// 한글 NFD 입력(macOS IME, 일부 안드로이드 키보드, 클립보드 경유)은 NFC 와
        /// 완전히 다른 토큰열이 된다 — 같은 문장이 10토큰 vs 55토큰.
        /// </summary>
        public static string Normalize(string s) =>
            s.Replace("\r\n", "\n").Replace('\r', '\n').Trim().Normalize(NormalizationForm.FormC);

        // ── 내부 ─────────────────────────────────────────────────────────

        void BuildByteMap()
        {
            // GPT-2 bytes_to_unicode: 출력 가능한 구간은 그대로, 나머지는 256+n 으로 밀어낸다
            var used = new bool[256];
            for (int b = 0; b < 256; b++)
            {
                bool keep = (b >= 33 && b <= 126) || (b >= 161 && b <= 172) || (b >= 174 && b <= 255);
                if (keep) { _byteToChar[b] = (char)b; used[b] = true; }
            }
            int n = 0;
            for (int b = 0; b < 256; b++)
                if (!used[b]) _byteToChar[b] = (char)(256 + n++);
        }

        string ToByteChars(string s)
        {
            var bytes = Encoding.UTF8.GetBytes(s);
            var sb = new StringBuilder(bytes.Length);
            foreach (byte b in bytes) sb.Append(_byteToChar[b]);
            return sb.ToString();
        }

        int PieceId(string p)
        {
            if (_pieceId.TryGetValue(p, out int id)) return id;
            id = _pieces.Count;
            _pieces.Add(p);
            _pieceId[p] = id;
            return id;
        }

        static long Key(int a, int b) => ((long)a << 32) | (uint)b;

        /// <summary>rank 가 가장 낮은 인접쌍을 반복 병합한다.</summary>
        List<string> BpeSplit(string word)
        {
            var parts = new List<int>(word.Length);
            foreach (char c in word) parts.Add(PieceId(c.ToString()));

            while (parts.Count > 1)
            {
                int bestRank = int.MaxValue, bestAt = -1;
                for (int i = 0; i < parts.Count - 1; i++)
                    if (_ranks.TryGetValue(Key(parts[i], parts[i + 1]), out int r) && r < bestRank)
                    { bestRank = r; bestAt = i; }

                if (bestAt < 0) break;

                // 같은 쌍이 여러 곳에 있으면 한 번에 전부 병합한다 (HF 구현과 동일)
                int left = parts[bestAt], right = parts[bestAt + 1];
                int merged = PieceId(_pieces[left] + _pieces[right]);
                var next = new List<int>(parts.Count);
                for (int i = 0; i < parts.Count; )
                {
                    if (i < parts.Count - 1 && parts[i] == left && parts[i + 1] == right)
                    { next.Add(merged); i += 2; }
                    else { next.Add(parts[i]); i += 1; }
                }
                parts = next;
            }

            var outPieces = new List<string>(parts.Count);
            foreach (int p in parts) outPieces.Add(_pieces[p]);
            return outPieces;
        }

        /// <summary>vocab.json 파서. 값이 전부 정수인 평평한 객체라 최소 구현으로 충분하다.</summary>
        static Dictionary<string, int> ParseVocabJson(string json)
        {
            var d = new Dictionary<string, int>(32768, StringComparer.Ordinal);
            int i = json.IndexOf('{') + 1;
            var key = new StringBuilder(32);
            while (i < json.Length)
            {
                while (i < json.Length && json[i] != '"' && json[i] != '}') i++;
                if (i >= json.Length || json[i] == '}') break;
                i++;                                             // 여는 따옴표
                key.Clear();
                while (json[i] != '"')
                {
                    if (json[i] == '\\')
                    {
                        i++;
                        switch (json[i])
                        {
                            case 'n': key.Append('\n'); break;
                            case 't': key.Append('\t'); break;
                            case 'r': key.Append('\r'); break;
                            case 'b': key.Append('\b'); break;
                            case 'f': key.Append('\f'); break;
                            case 'u':
                                key.Append((char)Convert.ToInt32(json.Substring(i + 1, 4), 16));
                                i += 4; break;
                            default: key.Append(json[i]); break;  // \" \\ \/
                        }
                    }
                    else key.Append(json[i]);
                    i++;
                }
                i++;                                             // 닫는 따옴표
                while (json[i] != ':') i++;
                i++;
                while (json[i] == ' ') i++;
                int start = i;
                while (i < json.Length && (char.IsDigit(json[i]) || json[i] == '-')) i++;
                d[key.ToString()] = int.Parse(json.Substring(start, i - start));
            }
            return d;
        }
    }
}
