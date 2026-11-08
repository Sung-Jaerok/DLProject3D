// 로봇 명령 파서 v2 — Unity 연동 (PC 전용 / ONNX Runtime)
//
//   "빨강 앞으로 2m가서 공격하고 초록 앞으로 2m이동"
//     → Select(red) Move(Front,2) Interact() Select(green) Move(Front,2)
//
// 서버·인터넷 불필요. 빌드 안에서 돈다.
//
// ┌─ 구조 ──────────────────────────────────────────────────────────────┐
// │ RobotCommandParser   전처리 → 그리디 루프 → 심볼 해석 → 확신도       │
// │ RobotGrammar         출력 칸 표 (export_onnx.py 가 spec.py 로 생성)   │
// │ BytePairTokenizer    한국어 BPE (v1 과 같은 파일)                    │
// │ OrtKvBackend         ONNX Runtime 추론, KV 캐시 (권장)               │
// │ OrtBackend           ONNX Runtime 추론, 캐시 없음 (parser.onnx 용)    │
// └─────────────────────────────────────────────────────────────────────┘
//
// 필요한 패키지: Microsoft.ML.OnnxRuntime (NuGetForUnity)
// StreamingAssets 에 넣을 파일: parser_kv_int8.onnx · vocab.json · merges.txt · whisper_initial_prompt.txt
//
// 이 파일은 UnityEngine 에 의존하지 않는다 — 콘솔에서 그대로 컴파일·검증된다 (release/verify_v2).
//
// ★ 모델이 문법 마스크까지 그래프 안에서 계산해 116칸의 로짓을 내놓는다.
//   그래서 C# 에 마스킹 코드가 없다 — 파이썬과 어긋날 여지가 구조적으로 없다.
//   C# 이 하는 일은 argmax, 고른 토큰을 입력 끝에 붙이기, 심볼열을 호출로 읽기뿐이다.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace RobotAI
{
    public enum CallType { Select, Move, Rotate, Interact, ResetGame, ExitGame }

    /// <summary>API 호출 하나. 미팅 문서의 Select·Move·Rotate·Interact·ResetGame·ExitGame.</summary>
    public struct RobotCall
    {
        public CallType type;
        public string id;          // Select: "red" | "green" | "blue". 그 밖에는 null
        public string dir;         // Move·Rotate: "Front" | "Back" | "Left" | "Right". 그 밖에는 null
        public int amount;         // Move·Rotate: 수량(Move 미터, Rotate 도). -1 = 말하지 않음
        public float confidence;   // 이 호출을 이루는 토큰들의 최소 확률

        /// <summary>미팅 문서 표기. Rotate 방향은 첫 글자 (Rotate(R,90)).</summary>
        public string ToApi()
        {
            switch (type)
            {
                case CallType.Select: return $"Select({id})";
                case CallType.Move: return $"Move({dir},{amount})";
                case CallType.Rotate: return $"Rotate({dir[0]},{amount})";
                default: return $"{type}()";
            }
        }
    }

    /// <summary>Select 로 나뉜 로봇별 구간. id 가 null 이면 이름을 말하지 않은 구간(지금 선택된 로봇).</summary>
    public struct Segment
    {
        public string id;
        public RobotCall[] calls;  // Select 자신은 들어가지 않는다
    }

    /// <summary>파싱 결과. 게임 코드는 이것만 보면 된다.</summary>
    public struct ParseResult
    {
        public RobotCall[] calls;     // 빈 배열 = 명령이 아님 (잡담·군말·API 밖 명령)
        public float confidence;      // 스텝별 선택 확률의 최소값 (EOS 스텝 포함)
        public float confidenceGeo;   // 참고: 기하평균. 한 토큰에 몰린 오류를 못 거르므로 판단에 쓰지 말 것
        public bool lowConfidence;    // confidence < 임계값 → 플레이어에게 되묻기
        public bool needsConfirm;     // ResetGame/ExitGame 포함 → 확신도와 무관하게 확인 창
        public bool truncated;        // 최대 스텝·버퍼에 걸려 잘림 → 실행하지 말 것
        public string error;          // 실패 시에만. 평소 null
        public string[] symbols;      // 모델이 낸 심볼열 (디버그·골든 검증용)

        public string ToApi()
        {
            if (calls == null || calls.Length == 0) return "";
            var sb = new StringBuilder();
            for (int i = 0; i < calls.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(calls[i].ToApi());
            }
            return sb.ToString();
        }

        /// <summary>Select 기준으로 로봇별 구간을 묶는다 (로봇별 인터럽트 구현용).</summary>
        public Segment[] Segments()
        {
            var segs = new List<Segment>();
            string cur = null;
            var buf = new List<RobotCall>();
            bool open = false;
            if (calls != null)
            {
                foreach (var c in calls)
                {
                    if (c.type == CallType.Select)
                    {
                        if (open && buf.Count > 0) segs.Add(new Segment { id = cur, calls = buf.ToArray() });
                        buf.Clear();
                        cur = c.id;
                        open = true;
                        continue;
                    }
                    open = true;
                    buf.Add(c);
                }
            }
            if (open && (buf.Count > 0 || cur != null)) segs.Add(new Segment { id = cur, calls = buf.ToArray() });
            return segs.ToArray();
        }
    }

    public interface IParserBackend : IDisposable
    {
        /// <param name="ids">토큰 배열</param><param name="len">유효 길이</param>
        /// <returns>출력 칸 RobotGrammar.K 개의 로짓 (문법 마스크 적용됨)</returns>
        float[] Run(int[] ids, int len);
    }

    // ────────────────────────────────────────────────────────────────────
    public sealed class OrtBackend : IParserBackend
    {
        readonly InferenceSession _session;
        readonly float[] _out = new float[RobotGrammar.K];
        readonly string[] _outNames = { "logits_allowed" };

        /// <param name="threads">0 이면 min(8, 코어 수). 실측상 8스레드가 4·16스레드보다 빠르다.</param>
        public OrtBackend(string onnxPath, int threads = 0)
        {
            var so = new SessionOptions
            {
                IntraOpNumThreads = threads > 0 ? threads : Math.Max(1, Math.Min(8, Environment.ProcessorCount)),
                GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            };
            _session = new InferenceSession(onnxPath, so);
        }

        public float[] Run(int[] ids, int len)
        {
            var buf = new long[len];
            for (int i = 0; i < len; i++) buf[i] = ids[i];
            var tensor = new DenseTensor<long>(buf, new[] { 1, len });
            var inputs = new List<NamedOnnxValue> { NamedOnnxValue.CreateFromTensor("input_ids", tensor) };
            using var results = _session.Run(inputs, _outNames);
            var e = results.GetEnumerator();
            e.MoveNext();
            int k = 0;
            foreach (float v in e.Current.AsEnumerable<float>()) { if (k >= _out.Length) break; _out[k++] = v; }
            return _out;
        }

        public void Dispose() => _session?.Dispose();
    }

    // ────────────────────────────────────────────────────────────────────
    /// <summary>KV 캐시 백엔드 (parser_kv.onnx). 파서 루프는 그대로 두고 백엔드가 이전 키·값을 들고 있다.
    /// 직전 호출의 토큰열 뒤에 한 토큰만 붙은 경우에만 캐시를 쓰고, 그 밖에는 처음부터 다시 계산한다.
    /// 긴 문장에서 절반 정도로 빨라진다 (출력 10심볼 이상 614 → 295ms, 파이썬 ORT 8스레드 11/03).</summary>
    public sealed class OrtKvBackend : IParserBackend
    {
        const int L = RobotGrammar.NLayer, H = RobotGrammar.NHead, D = RobotGrammar.HeadDim;   // 내보낸 모델 크기
        static readonly string[] InNames = { "input_ids", "prev_id", "past" };
        static readonly string[] OutNames = { "logits_allowed", "present" };
        readonly InferenceSession _session;
        readonly RunOptions _runOptions = new RunOptions();
        readonly OrtValue _emptyPast;                            // [L, 2, 1, H, 0, D] — 프리필용
        readonly float[] _out = new float[RobotGrammar.K];
        readonly int[] _prevIds = new int[RobotGrammar.BufferLen];
        int _prevLen = -1;
        // 직전 출력. present 를 다음 스텝의 past 로 **복사 없이** 그대로 넘기고, 그 스텝이 끝난 뒤에 해제한다.
        // (처음 판은 매 스텝 키·값 약 4MB 를 원소 단위로 복사해 C# 이득이 파이썬의 절반에 그쳤다)
        IDisposableReadOnlyCollection<OrtValue> _last;

        public OrtKvBackend(string onnxPath, int threads = 0)
        {
            var so = new SessionOptions
            {
                IntraOpNumThreads = threads > 0 ? threads : Math.Max(1, Math.Min(8, Environment.ProcessorCount)),
                GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            };
            _session = new InferenceSession(onnxPath, so);
            _emptyPast = OrtValue.CreateTensorValueFromMemory(Array.Empty<float>(), new long[] { L, 2, 1, H, 0, D });
        }

        public float[] Run(int[] ids, int len)
        {
            bool extend = _last != null && len == _prevLen + 1;
            for (int i = 0; extend && i < _prevLen; i++) if (ids[i] != _prevIds[i]) extend = false;
            int start = extend ? _prevLen : 0;
            int t = len - start;
            var idBuf = new long[t];
            for (int i = 0; i < t; i++) idBuf[i] = ids[start + i];
            using var idsVal = OrtValue.CreateTensorValueFromMemory(idBuf, new long[] { 1, t });
            using var prevVal = OrtValue.CreateTensorValueFromMemory(new long[] { ids[len - 2] }, new long[] { 1 });
            OrtValue past = extend ? _last[1] : _emptyPast;
            var outputs = _session.Run(_runOptions, InNames, new[] { idsVal, prevVal, past }, OutNames);
            var lg = outputs[0].GetTensorDataAsSpan<float>();
            for (int i = 0; i < _out.Length; i++) _out[i] = lg[i];
            _last?.Dispose();                                        // 입력으로 쓴 직전 present 는 여기서 버린다
            _last = outputs;
            Array.Copy(ids, _prevIds, len);
            _prevLen = len;
            return _out;
        }

        public void Dispose()
        {
            _last?.Dispose();
            _emptyPast?.Dispose();
            _runOptions?.Dispose();
            _session?.Dispose();
        }
    }

    // ────────────────────────────────────────────────────────────────────
    public sealed class RobotCommandParser : IDisposable
    {
        readonly IParserBackend _backend;
        readonly BytePairTokenizer _tokenizer;
        readonly float _threshold;
        readonly int[] _ids = new int[RobotGrammar.BufferLen];        // 한 번만 할당
        readonly int[] _syms = new int[RobotGrammar.MaxSteps];
        readonly float[] _probs = new float[RobotGrammar.MaxSteps + 1];

        /// <param name="lowConfidenceThreshold">음성 보정셋(stt_dev)에서 정한 값. 맞게 알아들은 명령을 되묻는 비율이
        /// 5% 이하인 임계값 중 가장 높은 것이다(알파 int8 모델: 되물음 2.4%, 오답의 43% 를 거름). README 4절.</param>
        public RobotCommandParser(IParserBackend backend, string vocabPath, string mergesPath,
                                  float lowConfidenceThreshold = 0.97f)
        {
            _backend = backend;
            _tokenizer = new BytePairTokenizer(vocabPath, mergesPath);
            _threshold = lowConfidenceThreshold;
        }

        /// <summary>한국어 명령을 호출열로 바꾼다. 스레드 안전하지 않다 — 한 번에 하나씩.</summary>
        public ParseResult Parse(string koreanText)
        {
            if (string.IsNullOrWhiteSpace(koreanText))
                return new ParseResult { calls = Array.Empty<RobotCall>(), symbols = Array.Empty<string>(),
                                         error = "빈 입력" };
            try
            {
                // 정규화(NFC·개행·앞뒤 공백)는 토크나이저 안에서 한다. 게임은 입력을 그대로 넘기면 된다.
                int len = _tokenizer.Encode(RobotGrammar.PromptHead, koreanText, RobotGrammar.PromptTail, _ids);
                if (len >= RobotGrammar.BufferLen - 1)
                    return new ParseResult { calls = Array.Empty<RobotCall>(), symbols = Array.Empty<string>(),
                                             error = $"입력이 너무 김 ({len} 토큰)" };

                int n = 0, steps = 0;
                bool eos = false;
                for (int s = 0; s < RobotGrammar.MaxSteps; s++)
                {
                    float[] lg = _backend.Run(_ids, len);
                    int k = 0; float best = lg[0];
                    for (int i = 1; i < RobotGrammar.K; i++) if (lg[i] > best) { best = lg[i]; k = i; }
                    _probs[steps++] = SoftmaxAt(lg, k);
                    if (k == RobotGrammar.EosIndex) { eos = true; break; }   // EOS 는 입력에 붙이지 않는다
                    _syms[n++] = k;
                    if (len >= RobotGrammar.BufferLen) break;
                    _ids[len++] = RobotGrammar.SlotIds[k];
                }

                var res = Interpret(n, steps);
                res.truncated = !eos;
                res.lowConfidence = res.truncated || res.confidence < _threshold;
                return res;
            }
            catch (Exception e)
            {
                return new ParseResult { calls = Array.Empty<RobotCall>(), symbols = Array.Empty<string>(),
                                         error = e.Message };
            }
        }

        /// <summary>심볼열 → 호출. spec.decode 와 같은 규칙. 그래프가 문법을 지키므로 실패하지 않지만,
        /// 잘린 경우 끝의 미완성 호출(T 뒤에서 끊김)은 버린다.</summary>
        ParseResult Interpret(int n, int steps)
        {
            var calls = new List<RobotCall>();
            var symbols = new string[n];
            for (int i = 0; i < n; i++) symbols[i] = RobotGrammar.Slots[_syms[i]];
            bool confirm = false;
            int p = 0;
            while (p < n)
            {
                string s = symbols[p];
                var c = new RobotCall { amount = -1 };
                float conf = _probs[p];
                int used = 1;
                if (s == "r" || s == "g" || s == "b")
                {
                    c.type = CallType.Select;
                    c.id = s == "r" ? "red" : s == "g" ? "green" : "blue";
                }
                else if (IsDir(s) || s == "T")
                {
                    int d = p;
                    if (s == "T")
                    {
                        if (p + 1 >= n || !IsDir(symbols[p + 1])) break;     // 잘린 회전
                        c.type = CallType.Rotate;
                        d = p + 1;
                        conf = Math.Min(conf, _probs[d]);
                        used = 2;
                    }
                    else c.type = CallType.Move;
                    c.dir = DirName(symbols[d]);
                    if (p + used < n && IsNum(symbols[p + used]))
                    {
                        c.amount = int.Parse(symbols[p + used], CultureInfo.InvariantCulture);
                        conf = Math.Min(conf, _probs[p + used]);
                        used++;
                    }
                }
                else if (s == "I") c.type = CallType.Interact;
                else if (s == "X") { c.type = CallType.ResetGame; confirm = true; }
                else if (s == "Q") { c.type = CallType.ExitGame; confirm = true; }
                else break;                                                   // 도달하지 않는다
                c.confidence = conf;
                calls.Add(c);
                p += used;
            }
            float mn = 1f; double logSum = 0;
            for (int i = 0; i < steps; i++) { mn = Math.Min(mn, _probs[i]); logSum += Math.Log(Math.Max(_probs[i], 1e-12)); }
            return new ParseResult
            {
                calls = calls.ToArray(),
                symbols = symbols,
                confidence = steps > 0 ? mn : 0f,
                confidenceGeo = steps > 0 ? (float)Math.Exp(logSum / steps) : 0f,
                needsConfirm = confirm,
                error = null,
            };
        }

        /// <summary>
        /// Whisper 가 무음·잡음에서 initialPrompt 를 되풀이한 전사인가. 글자와 숫자만 남겨 비교해, 전사가 프롬프트의
        /// 연속된 일부이고 길이가 프롬프트의 minCoverage 이상이면 true. 프롬프트가 명령 예문이라 파서 학습으로는 막을 수
        /// 없다(README_음성.md 3절). 길이 하한이 없으면 '버튼 눌러', '공격해' 같은 짧은 진짜 명령도 프롬프트의 일부라서 버려진다.
        /// </summary>
        public static bool IsPromptEcho(string transcript, string initialPrompt, float minCoverage = 0.5f)
        {
            string a = LettersOnly(transcript), b = LettersOnly(initialPrompt);
            return a.Length > 0 && b.Length > 0 && b.Contains(a) && a.Length >= minCoverage * b.Length;
        }

        static string LettersOnly(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var sb = new StringBuilder(s.Length);
            foreach (char ch in s.Normalize(NormalizationForm.FormC))
                if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            return sb.ToString();
        }

        static bool IsDir(string s) => s == "F" || s == "B" || s == "L" || s == "R";
        static bool IsNum(string s) => s.Length > 0 && char.IsDigit(s[0]);
        static string DirName(string s) => s == "F" ? "Front" : s == "B" ? "Back" : s == "L" ? "Left" : "Right";

        static float SoftmaxAt(float[] lg, int k)
        {
            float m = lg[0];
            for (int i = 1; i < RobotGrammar.K; i++) if (lg[i] > m) m = lg[i];
            double sum = 0;
            for (int i = 0; i < RobotGrammar.K; i++) sum += Math.Exp(lg[i] - m);   // -1e9 칸은 0
            return (float)(Math.Exp(lg[k] - m) / sum);
        }

        public void Dispose() => _backend?.Dispose();
    }
}
