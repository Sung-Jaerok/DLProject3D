// 소코반 한국어 명령 파서 — Unity 연동 (PC 전용 / ONNX Runtime)
//
//   "오른쪽으로 세 칸 가고 위로 한 칸"  →  ["R","R","R","U"]
//
// 서버·인터넷 불필요. 빌드 안에서 돈다.
//
// ┌─ 구조 ──────────────────────────────────────────────────────────────┐
// │ CommandParser        전처리 → 그리디 루프 → 확신도                   │
// │ BytePairTokenizer    한국어 BPE (별도 파일, 의존성 0)                │
// │ OrtBackend           ONNX Runtime 추론                               │
// └─────────────────────────────────────────────────────────────────────┘
//
// 필요한 패키지
//   Microsoft.ML.OnnxRuntime  (NuGetForUnity)
//
// 이 파일은 UnityEngine 에 의존하지 않는다 — 콘솔에서 그대로 컴파일·검증된다.
// Unity 쪽 사용 예는 CommandParserExample.cs 에 있다.
//
// StreamingAssets 에 넣을 파일
//   parser.onnx · vocab.json · merges.txt
//
// ★ 모델이 허용 5토큰(U/D/L/R/EOS)의 로짓만 내놓도록 구워져 있다.
//   그래서 C# 에 마스킹 코드가 없다 — 파이썬과 어긋날 여지가 구조적으로 없다.

using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;

namespace SokobanAI
{
    /// <summary>파싱 결과. 게임 코드는 이것만 보면 된다.</summary>
    public struct ParseResult
    {
        public string[] actions;      // ["R","R","R","U"] — 한 글자가 한 칸 이동
        public float confidence;      // 0~1 (길이 정규화됨)
        public bool lowConfidence;    // 임계값 미만 → 플레이어에게 되묻기
        public string error;          // 실패 시에만. 평소 null
    }

    public interface IParserBackend : IDisposable
    {
        /// <param name="ids">토큰 배열</param><param name="len">유효 길이</param>
        /// <returns>허용 5토큰의 로짓 [U, D, L, R, EOS]</returns>
        float[] Run(int[] ids, int len);
    }

    // ────────────────────────────────────────────────────────────────────
    public sealed class OrtBackend : IParserBackend
    {
        readonly InferenceSession _session;
        readonly float[] _out = new float[5];
        readonly string[] _outNames = { "logits_allowed" };

        public OrtBackend(string onnxPath, int threads = 0)
        {
            var so = new SessionOptions
            {
                IntraOpNumThreads = threads > 0 ? threads : Math.Max(1, Environment.ProcessorCount / 2),
                GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL,
            };
            _session = new InferenceSession(onnxPath, so);
        }

        public float[] Run(int[] ids, int len)
        {
            var buf = new long[len];
            for (int i = 0; i < len; i++) buf[i] = ids[i];

            var tensor = new DenseTensor<long>(buf, new[] { 1, len });
            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input_ids", tensor)
            };

            using var results = _session.Run(inputs, _outNames);
            var e = results.GetEnumerator();
            e.MoveNext();
            var arr = e.Current.AsEnumerable<float>();
            int k = 0;
            foreach (float v in arr) { if (k >= 5) break; _out[k++] = v; }
            return _out;
        }

        public void Dispose() => _session?.Dispose();
    }

    // ────────────────────────────────────────────────────────────────────
    public sealed class CommandParser : IDisposable
    {
        // model_info.json 과 반드시 일치해야 한다
        const string PromptHead = "명령: ";
        const string PromptTail = "\n행동:";
        const int MaxSteps = 20;
        const int BufferLen = 96;                          // 실측 최대 프롬프트 39 + 20스텝 + 여유
        const int EosIndex = 4;

        static readonly int[] AllowedIds = { 1673, 1187, 1208, 1299, 0 };   // U D L R EOS
        static readonly string[] ActionNames = { "U", "D", "L", "R", null };

        readonly IParserBackend _backend;
        readonly BytePairTokenizer _tokenizer;
        readonly float _threshold;
        readonly int[] _ids = new int[BufferLen];          // 한 번만 할당
        readonly string[] _acts = new string[MaxSteps];    // 한 번만 할당

        public CommandParser(IParserBackend backend, string vocabPath, string mergesPath,
                             float lowConfidenceThreshold = 0.8f)
        {
            _backend = backend;
            _tokenizer = new BytePairTokenizer(vocabPath, mergesPath);
            _threshold = lowConfidenceThreshold;
        }

        /// <summary>한국어 명령을 행동 시퀀스로 바꾼다. 스레드 안전하지 않다 — 한 번에 하나씩.</summary>
        public ParseResult Parse(string koreanText)
        {
            if (string.IsNullOrWhiteSpace(koreanText))
                return new ParseResult { actions = Array.Empty<string>(), error = "빈 입력" };

            try
            {
                // 정규화는 여기서 한다. 게임 쪽은 사용자 입력을 그대로 넘기면 된다.
                int len = _tokenizer.Encode(PromptHead, koreanText, PromptTail, _ids);
                if (len >= BufferLen)
                    return new ParseResult { actions = Array.Empty<string>(),
                                             error = $"입력이 너무 김 ({len} 토큰)" };

                int n = 0, steps = 0;
                double logSum = 0.0;

                for (int s = 0; s < MaxSteps; s++)
                {
                    float[] lg = _backend.Run(_ids, len);

                    int k = 0; float best = lg[0];
                    for (int i = 1; i < 5; i++) if (lg[i] > best) { best = lg[i]; k = i; }

                    logSum += Math.Log(SoftmaxAt(lg, k));
                    steps++;

                    if (k == EosIndex) break;                 // EOS 는 입력에 붙이지 않는다
                    _acts[n++] = ActionNames[k];
                    if (len >= BufferLen) break;
                    _ids[len++] = AllowedIds[k];
                }

                // 길이 정규화 — 명령이 길다고 확신도가 낮아지지 않게 한다
                float conf = steps > 0 ? (float)Math.Exp(logSum / steps) : 0f;

                var actions = new string[n];
                Array.Copy(_acts, actions, n);
                return new ParseResult
                {
                    actions = actions,
                    confidence = conf,
                    lowConfidence = conf < _threshold,
                    error = null,
                };
            }
            catch (Exception e)
            {
                return new ParseResult { actions = Array.Empty<string>(), error = e.Message };
            }
        }

        static float SoftmaxAt(float[] lg, int k)
        {
            float m = lg[0];
            for (int i = 1; i < 5; i++) if (lg[i] > m) m = lg[i];
            float sum = 0f;
            for (int i = 0; i < 5; i++) sum += (float)Math.Exp(lg[i] - m);
            return (float)Math.Exp(lg[k] - m) / sum;
        }

        public void Dispose() => _backend?.Dispose();
    }
}
