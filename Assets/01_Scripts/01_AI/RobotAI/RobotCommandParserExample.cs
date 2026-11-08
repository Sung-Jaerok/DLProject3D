// Unity 사용 예 — RobotCommandParser 를 어떻게 붙이는지 보여주는 참조 구현.
// 핵심 로직은 RobotCommandParser.cs 에 있고 UnityEngine 에 의존하지 않는다.

using System.IO;
using UnityEngine;

namespace RobotAI
{
    public class RobotCommandParserExample : MonoBehaviour
    {
        RobotCommandParser _parser;
        string _whisperPrompt;

        void Start()
        {
            // 모델 로드는 한 번만. 로딩 화면에서 처리하는 게 좋다.
            string dir = Application.streamingAssetsPath;
            _parser = new RobotCommandParser(
                new OrtKvBackend(Path.Combine(dir, "parser_kv_int8.onnx"), 4),   // KV 캐시 + int8. int8 은 4스레드면 8스레드와 거의 같다
                Path.Combine(dir, "vocab.json"),
                Path.Combine(dir, "merges.txt"));                            // 확신도 임계값 기본값은 README 4절

            // Whisper 에 넘기는 initialPrompt 와 같은 문장. 에코 검사에도 쓴다.
            _whisperPrompt = File.ReadAllText(Path.Combine(dir, "whisper_initial_prompt.txt")).Trim();

            OnPlayerCommand("빨강 앞으로 2m가서 공격하고 초록 앞으로 2m이동");
        }

        public void OnPlayerCommand(string text)
        {
            // 무음·잡음에서 Whisper 가 initialPrompt 를 되풀이한 전사는 버린다 (README_음성.md 3절)
            if (RobotCommandParser.IsPromptEcho(text, _whisperPrompt)) { Debug.Log("프롬프트 에코 — 무시"); return; }

            // 백그라운드 스레드로 돌리면 프레임을 먹지 않는다. 결과를 메인 스레드로 되돌리는 처리는 게임 구조에 맞춘다.
            var r = _parser.Parse(text);

            if (r.error != null) { Debug.LogWarning($"파싱 실패: {r.error}"); return; }
            if (r.truncated) { Debug.LogWarning("명령이 너무 길어 잘렸다 — 실행하지 않는다"); return; }
            if (r.calls.Length == 0) { Debug.Log("명령이 아님 (잡담·군말·지원하지 않는 명령)"); return; }
            if (r.lowConfidence)
            {
                // 엉뚱한 로봇이 움직이는 것보다 되묻는 편이 낫다
                Debug.Log($"확신도 낮음 ({r.confidence:F2}) — 다시 말해 달라고 요청");
                return;
            }
            if (r.needsConfirm)
            {
                // ResetGame / ExitGame 은 확신도와 무관하게 확인 창을 띄운다
                Debug.Log($"확인 필요: {r.ToApi()}");
                return;
            }

            Debug.Log($"[{text}] → {r.ToApi()} (확신도 {r.confidence:F2})");

            // 로봇별 구간. id 가 null 이면 이름을 말하지 않은 구간 = 지금 선택된 로봇.
            foreach (var seg in r.Segments())
            {
                foreach (var c in seg.calls)
                {
                    // 여기서 게임의 Select/Move/Rotate/Interact 를 부른다.
                    // c.amount == -1 은 수량을 말하지 않았다는 뜻 (엔진 기본값으로 처리)
                    Debug.Log($"  {(seg.id ?? "(선택된 로봇)")}: {c.ToApi()}");
                }
            }
        }

        void OnDestroy() => _parser?.Dispose();
    }
}
