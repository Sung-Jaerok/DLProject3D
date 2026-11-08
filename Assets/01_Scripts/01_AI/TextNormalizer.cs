// 음성 입력 정규화 — STT 출력을 CommandParser 에 넣기 전에 다듬는다.
//
// ┌─ 왜 이게 필요한가 ───────────────────────────────────────────────────┐
// │ 파서는 STT 가 만드는 표기 변형에 **이미 강건하다**. 실측으로 확인했다 —  │
// │ `3칸`·`삼칸`·`가죠`·`가져`·`두칸`·선행 공백·마침표·물음표 전부          │
// │ 확신도 1.00 으로 통과한다. 학습 데이터가 아라비아·고유어·한자어 수사를   │
// │ 모두 포함하기 때문이다.                                               │
// │                                                                      │
// │ **딱 하나가 문제다: 쉼표.**                                           │
// │ 쉼표는 학습 데이터에서 **명령 연결어**다. 그래서 STT 가 흔히 내놓는      │
// │ `어, 위로 세 칸 가줘` 를 모델이 두 명령으로 읽어 `U U U U` 를 만든다.   │
// │ (3칸인데 4칸)                                                         │
// └──────────────────────────────────────────────────────────────────────┘
//
// 규칙은 하나다:
//   **쉼표로 나눈 조각 중 방향어도 숫자도 없는 것은 군말이므로 버린다.**
//
// 진짜 다중 명령(`위로 세 칸 가고, 아래로 한 칸`)은 두 조각 모두 방향어가 있어 보존된다.
//
// 이 파일은 `eval/normalize.py` 와 **출력이 같아야 한다**.
// `normalize_golden.tsv` 로 대조 검증한다.
//
// 사용:
//   string clean = TextNormalizer.Normalize(sttOutput);
//   ParseResult r = parser.Parse(clean);

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SokobanAI
{
    public static class TextNormalizer
    {
        // 방향어 — data/pools.py 의 DIR_TRAIN + DIR_HO_LEX 에서 생성. 긴 것부터는 불필요
        // (여기서는 '포함 여부'만 보므로 순서가 결과를 바꾸지 않는다)
        static readonly string[] DirWords = {
            "좌측면", "오른편", "아래편", "우측면", "바른쪽", "오른쪽", "아래쪽", "오른켠",
            "위쪽", "하단", "서쪽", "좌향", "하측", "상방", "왼편", "동방", "남쪽", "우측",
            "윗켠", "윗쪽", "좌측", "상측", "밑쪽", "상단", "외쪽", "위편", "왼쪽", "왼켠",
            "북방", "우향", "북쪽", "오른", "동쪽", "남방", "하방", "아래", "서방",
            "왼", "위", "밑",
        };

        // 수 표기 글자 — 고유어·한자어·아라비아
        static readonly HashSet<char> NumChars = new HashSet<char>(
            "0123456789곱구네다덟두사삼섯세십아여열오육이일칠팔한홉");

        static readonly char[] TrailPunct = { '.', '?', '!', '。', '．' };

        /// <summary>조각에 방향 의도가 있는가 — 방향어나 수 표기가 하나라도 있으면 참.</summary>
        public static bool HasCommandSignal(string seg)
        {
            foreach (string d in DirWords)
                if (seg.IndexOf(d, StringComparison.Ordinal) >= 0) return true;
            foreach (char c in seg)
                if (NumChars.Contains(c)) return true;
            return false;
        }

        /// <summary>STT 출력 → 파서 입력.</summary>
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";

            // 1. NFC · 개행 통일 · 앞뒤 공백
            string t = text.Replace("\r\n", "\n").Replace('\r', '\n')
                           .Normalize(NormalizationForm.FormC).Trim();
            // 2. 문장 끝 문장부호
            t = t.TrimEnd(TrailPunct).Trim();
            if (t.Length == 0) return "";

            // 3. 쉼표 군말 제거
            var parts = t.Split(',');
            var kept = new List<string>();
            var nonEmpty = new List<string>();
            foreach (string raw in parts)
            {
                string p = raw.Trim();
                if (p.Length == 0) continue;
                nonEmpty.Add(p);
                if (HasCommandSignal(p)) kept.Add(p);
            }
            // 전부 군말이면 파서가 판단하게 원문을 넘긴다 (빈 문자열을 주면 안 된다)
            t = string.Join(", ", (kept.Count > 0 ? kept : nonEmpty).ToArray());

            // 4. 공백 정리 — 연속 공백을 하나로
            var sb = new StringBuilder(t.Length);
            bool ws = false;
            foreach (char c in t)
            {
                if (char.IsWhiteSpace(c)) { ws = true; continue; }
                if (ws && sb.Length > 0) sb.Append(' ');
                ws = false;
                sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
