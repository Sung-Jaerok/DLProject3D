// Unity 사용 예 — CommandParser 를 어떻게 붙이는지 보여주는 참조 구현.
// 핵심 로직은 CommandParser.cs 에 있고 UnityEngine 에 의존하지 않는다.

using System.IO;
using UnityEngine;

namespace SokobanAI
{
    // ────────────────────────────────────────────────────────────────────
    //  사용 예
    // ────────────────────────────────────────────────────────────────────
    public class CommandParserExample : MonoBehaviour
    {
        CommandParser _parser;

        void Start()
        {
            // 모델 로드는 한 번만. 442MB 라 로딩 화면에서 처리하는 게 좋다.
            string dir = Application.streamingAssetsPath;
            _parser = new CommandParser(
                new OrtBackend(Path.Combine(dir, "parser.onnx")),
                Path.Combine(dir, "vocab.json"),
                Path.Combine(dir, "merges.txt"));

            OnPlayerCommand("오른쪽으로 세 칸 가고 위로 한 칸");
        }

        public void OnPlayerCommand(string text)
        {
            // PC 전용이므로 백그라운드 스레드로 돌려 프레임을 전혀 안 먹게 할 수 있다.
            // 결과를 메인 스레드로 되돌리는 처리는 게임 구조에 맞춰 추가할 것.
            var r = _parser.Parse(text);

            if (r.error != null) { Debug.LogWarning($"파싱 실패: {r.error}"); return; }

            if (r.lowConfidence)
            {
                // 생뚱맞은 방향으로 움직이는 것보다 되묻는 편이 낫다
                Debug.Log($"확신도 낮음 ({r.confidence:F2}) — 다시 말해 달라고 요청");
                return;
            }

            Debug.Log($"[{text}] → {string.Join(" ", r.actions)} (확신도 {r.confidence:F2})");
            // 여기서 r.actions 를 순서대로 캐릭터에 적용한다
        }

        void OnDestroy() => _parser?.Dispose();
    }
}
