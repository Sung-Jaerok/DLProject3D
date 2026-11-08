# 로봇 명령 파서 v2 (알파): Unity 연동

작성 2026-11-03. 정확도를 맞춘 첫 판이다. 최종판은 11/16 예정이며 그때도 같은 이름의 파일만 바꾸면 된다.
결과 구조(`ParseResult`, `RobotCall`, `Segments()`)는 최종판까지 유지한다.

v1(소코반 파서, 10/06)에서 바뀐 것. 출력이 달라져 이번에는 모델 파일만 바꾸면 되는 업데이트가 아니다.
- 출력: U D L R 반복에서 API 호출열(`RobotCall[]`)로. 클래스는 `CommandParser`에서 `RobotCommandParser`로,
  네임스페이스는 `SokobanAI`에서 `RobotAI`로 바뀌었다. v1 파일(`parser.onnx`, `CommandParser.cs`,
  `CommandParserExample.cs`, `TextNormalizer.cs`)은 지우고 이 폴더의 파일을 넣는다.
- 모델 파일: `parser.onnx`(442MB)에서 `parser_kv_int8.onnx`(KV 캐시 + int8, 111MB)로. 백엔드는 `OrtKvBackend`.
- 결과: `needsConfirm`(재시작·종료), `truncated`(너무 김), `Segments()`(로봇별 구간)가 생겼다. 명령이 아닌 말은 빈 결과다.
- 확신도: 기하평균에서 스텝 최소값으로, 기본 임계값은 0.8에서 0.97로 (4절).
- 음성: `TextNormalizer.cs`를 쓰지 않는다. Whisper initialPrompt 문장이 바뀌었고(`whisper_initial_prompt.txt`),
  프롬프트 에코 검사 `RobotCommandParser.IsPromptEcho`가 생겼다 (README_음성.md 3절).
- 그대로인 것: `vocab.json`·`merges.txt`(v1과 같은 파일), `Microsoft.ML.OnnxRuntime` 패키지 하나, StreamingAssets 배치,
  동기 호출(스레드 안전하지 않음).
- v1 문서의 제약(이동 1~5칸, '앞으로·뒤로' 금지, 음성은 명령 하나씩)은 없어졌다. 수량은 1~99, 방향은 앞·뒤·왼쪽·오른쪽이다.

## 1. 무엇을 하나

한국어 명령 한 문장을 API 호출열로 바꾼다. 서버와 인터넷 없이 빌드 안에서 돈다.

| 말 | 결과 |
|---|---|
| 빨강 앞으로 2m가서 공격하고 초록 앞으로 2m이동 | `Select(red) Move(Front,2) Interact() Select(green) Move(Front,2)` |
| 앞으로 가 | `Move(Front,-1)` |
| 오른쪽으로 90도 돌아 | `Rotate(R,90)` |
| 뒤로 돌아 | `Rotate(B,-1)` |
| 파란 버튼 눌러 | `Interact()` (색이 버튼을 꾸미므로 Select 없음) |
| 파랑아 버튼 눌러 | `Select(blue) Interact()` |
| 게임 다시 시작 | `ResetGame()` (needsConfirm) |
| 오늘 날씨 좋다 | 빈 결과 (명령 아님) |

규칙
- 로봇 이름을 말하지 않으면 Select 를 내지 않는다. 지금 선택된 로봇에 적용하는 것은 게임 쪽 일이다.
- 한 문장 안에서 같은 로봇을 다시 말해도 Select 는 한 번만 낸다.
- 수량을 말하지 않으면 `amount = -1` 이다. Move 수량은 1~99, Rotate 각도는 1~99와 120, 135, 150, 180, 360 이다.
- API 에 없는 말(멈춰, 스톱, 점프, 모두 앞으로, 위로, 방향 없는 '두 칸 가', '버튼까지 가')은 빈 결과다.
- 색 이름 바로 뒤에 대상이 오면('빨강 버튼 눌러') 대상을 꾸미는 말로 본다. 로봇에게 시키려면 '빨강아', '빨강,',
  '빨강 로봇'처럼 말한다. 이 기본값은 확인 요청 문서의 9번 항목이다.

## 2. 파일

| 파일 | 넣을 곳 | 설명 |
|---|---|---|
| `parser_kv_int8.onnx` | StreamingAssets | 모델 111MB. 문법 마스크가 그래프 안에 들어 있다 |
| `vocab.json`, `merges.txt` | StreamingAssets | 토크나이저 (v1 과 같은 내용) |
| `whisper_initial_prompt.txt` | StreamingAssets | Whisper initialPrompt 문장. 에코 검사에도 쓴다 |
| `RobotCommandParser.cs` | Scripts | 파서 본체와 백엔드. UnityEngine 에 의존하지 않는다 |
| `RobotGrammar.cs` | Scripts | 출력 칸 표. 자동 생성 파일이라 손으로 고치지 않는다 |
| `BytePairTokenizer.cs` | Scripts | 한국어 BPE. v1 과 같고 네임스페이스만 `RobotAI` |
| `RobotCommandParserExample.cs` | Scripts | MonoBehaviour 사용 예 |
| `README_음성.md` | 참고용 | 음성 입력 연동 (Whisper 설정, VAD, 에코, 임계값) |
| `model_info.json`, `grammar.json` | 참고용 | 출력 칸, 상태 표, 검증 결과 |
| `*_golden.tsv` | 참고용 | 파이썬과 같은 결과가 나오는지 확인하는 대조표 |

필요한 패키지는 `Microsoft.ML.OnnxRuntime`(NuGetForUnity) 하나다. v1 과 같다. 검증은 1.30.0 으로 했다.

## 3. 사용법

```csharp
using RobotAI;

var dir = Application.streamingAssetsPath;
var parser = new RobotCommandParser(new OrtKvBackend(Path.Combine(dir, "parser_kv_int8.onnx"), 4),   // 4스레드 (6절)
                                    Path.Combine(dir, "vocab.json"), Path.Combine(dir, "merges.txt"));
string prompt = File.ReadAllText(Path.Combine(dir, "whisper_initial_prompt.txt")).Trim();

// text = Whisper 전사 또는 키보드 입력
if (RobotCommandParser.IsPromptEcho(text, prompt)) return;           // 무음에서 프롬프트를 되풀이한 전사
ParseResult r = parser.Parse(text);
if (r.error != null || r.truncated || r.calls.Length == 0) return;    // 실패, 너무 김, 명령 아님
if (r.lowConfidence) { /* 다시 말해 달라고 한다 */ return; }
if (r.needsConfirm)  { /* ResetGame·ExitGame 확인 창 */ return; }
foreach (var seg in r.Segments())          // 로봇별 구간. seg.id == null 이면 지금 선택된 로봇
    foreach (var c in seg.calls)            // c.type, c.dir, c.amount(-1 = 말 안 함)
        Debug.Log($"{seg.id}: {c.ToApi()}");
```

`ParseResult`

| 필드 | 뜻 |
|---|---|
| `calls` | `RobotCall[]`. Select 도 호출 하나다. 빈 배열이면 명령이 아니다 |
| `confidence` | 스텝별 선택 확률의 최소값. 오류가 색이나 수 한 토큰에 몰리므로 평균 대신 최소값을 쓴다 |
| `lowConfidence` | `confidence` 가 임계값보다 낮다. 기본 임계값은 0.97 이고 생성자 인자로 바꿀 수 있다 |
| `needsConfirm` | ResetGame 이나 ExitGame 이 들어 있다. 확신도와 무관하게 확인을 받는다 |
| `truncated` | 너무 길어 잘렸다. 실행하지 않는다 |
| `Segments()` | Select 를 기준으로 로봇별 구간을 묶는다. 로봇별 인터럽트를 구현할 때 쓴다 |

`RobotCall` 은 `type`(Select, Move, Rotate, Interact, ResetGame, ExitGame), `id`(red, green, blue),
`dir`(Front, Back, Left, Right), `amount`, `confidence`(호출별 최소 확률), `ToApi()` 를 가진다.

`Parse` 는 동기 호출이고 스레드 안전하지 않다. 백그라운드 스레드에서 하나씩 돌리면 프레임을 먹지 않는다.
모델 로드는 생성자에서 한 번만 하고, 실패하면 생성자에서 예외가 난다.

백엔드는 둘이다. `OrtKvBackend` 는 프롬프트를 한 번만 계산하고 그 뒤에는 새 토큰 하나씩만 계산한다(권장).
`OrtBackend` 는 v1 처럼 매 스텝 전체를 다시 계산하는 방식이며 캐시 없는 `parser.onnx` 용이다. 같은 가중치면 결과가 같다.
스레드 인자를 생략하면 min(8, 코어 수)다. 캐시 없는 `parser.onnx`(442MB)와 fp32 KV 그래프는 골든 대조에만 쓰고
이 패키지에는 넣지 않았다. 필요하면 따로 보낸다.

## 4. 확신도와 되묻기

`lowConfidence` 의 기본 임계값은 0.97 이다. 음성 보정셋(stt_dev 300문장, 합성 음성, Whisper small 과 권장 프롬프트)에서
미리 정한 규칙으로 골랐다. 규칙은 '맞게 알아들은 명령을 되묻는 비율이 5% 이하인 임계값 중 가장 높은 것'이다.
후보는 0.5~0.97 이었고 규칙이 후보의 맨 위를 골랐다.

| 임계값 | 실행되는 문장 | 실행된 것 중 정답 | 오답 중 되묻는 것 | 정답 중 되묻는 것 |
|---|---|---|---|---|
| 쓰지 않음 | 91.7% | 89.8% | 0% | 0% |
| 0.9 | 88.0% | 92.0% | 25.0% | 1.6% |
| 0.97 | 85.7% | 93.8% | 42.9% | 2.4% |

(권장 모델 `parser_kv_int8.onnx` 기준. 실행되는 문장은 명령이 아닌 문장까지 포함한 전체 대비 비율이다.)

임계값으로 거를 수 있는 음성 오답은 절반이 안 된다. 오답 28건 중 12건은 Whisper 가 이미 수를 잘못 적은 경우
('사 미터'를 '3미터'로)라서, 파서는 틀린 전사를 확신을 갖고 맞게 읽는다. 실행 전에 인식 결과를 화면에 잠깐 보여 주면
플레이어가 이런 오답을 알아챌 수 있다.

타이핑 입력(dev-cal 2,000문장)에서 0.97 은 맞은 문장의 5.1% 를 되묻고 오답의 92% 를 거른다. 되묻는 문장 95개 중
83개가 명령 4개 이상인 긴 문장이다. 짧은 명령은 69개 중 되물은 것이 없다. 키보드 입력에 다른 기준을 쓰려면
`lowConfidence` 대신 `r.confidence` 를 원하는 값과 직접 비교하면 된다. 파서를 둘 만들 필요는 없다.

## 5. 정확도

배포 모델 하나의 수치다. 같은 설정으로 3개를 학습해 dev-cal 이 가장 높은 것을 골랐고, 다른 둘은 dev-cal 95.1%,
97.8% 였다. 정확일치는 호출열 전체가 정답과 같은 비율이라 수 하나만 틀려도 오답이다.

타이핑 (평가 전용 합성 문장. int8 은 fp32 와 호출열 99.5% 가 같고 dev-cal 은 98.7% 대 98.55%)

| 평가 | 정확일치 |
|---|---|
| test 2,000문장 | 98.55% |
| 명령 1~4개 문장 | 99.5~100% |
| 명령 5개 / 6개 / 7개 | 94.0% / 92.7% / 91.2% |
| 명령 8개 / 9개 (학습보다 긴 문장) | 82.5% / 68.3% |
| 학습에 없는 접속어 '이어서' 를 쓴 문장 | 99.8% |
| 기본 명령 격자 238개 ('앞으로 가', '파랑아 오른쪽으로 90도 돌아' 등) | 100% |
| 색이 대상을 꾸미는 문장 ('빨간 벽 부숴') | 92.9% |

명령이 아닌 말을 명령으로 받은 비율 (학습에 없는 표현)

| 평가 | 거짓 수락 |
|---|---|
| 잡담 400문장 | 0.2% |
| API 밖 명령 300문장 ('스톱', '모두 공격') | 2.0% |
| 재시작·종료와 닮은 말 150문장 | 4.0% |

마지막 줄의 6문장은 띄어쓰기가 틀린 두 문장('게임 언 제 끝나', '처음부터 다시 하면어때')의 변형이고, 띄어쓰기가
맞으면 통과한다. 재시작과 종료는 `needsConfirm` 으로 확인 창을 거친다.

음성 (합성 음성, Whisper small, 권장 프롬프트, `parser_kv_int8.onnx`)

| 평가 | 정확일치 | 흔한 말만 쓴 문장 |
|---|---|---|
| stt_dev 300문장 (임계값을 정하는 데 씀) | 90.7% | 95.7% |
| stt_test 400문장 (보고용, 마지막에 한 번) | 89.2% [86.2, 92.2] | 92.7% |

stt_test 에서 명령 1개 문장은 92.1%, 2개 85.5%, 3개 87.6% 이고, 명령이 아닌 29문장을 받아들인 경우는 없었다.
오답 43건 중 28건은 Whisper 가 수를 이미 틀리게 적은 경우다.

## 6. 지연

C# 과 ONNX Runtime 1.30 CPU, 개발 PC(32코어)에서 다른 작업 없이 잰 중앙값 / p95 (ms) 다. 출력 심볼 수는 대략
호출 수의 1.5배다. 명령 2~3개 문장이 보통 3~5 심볼이다.

| 백엔드 (스레드) | 심볼 0~2 | 3~5 | 6~9 | 10 이상 |
|---|---|---|---|---|
| KV int8 (4) | 16 / 20 | 33 / 45 | 63 / 80 | 124 / 176 |
| KV int8 (8) | 16 / 19 | 32 / 43 | 59 / 77 | 118 / 168 |
| KV fp32 (8) | 39 / 42 | 70 / 90 | 124 / 156 | 233 / 322 |
| 캐시 없음 fp32 (8), v1 과 같은 방식 | 41 / 46 | 86 / 129 | 196 / 275 | 506 / 839 |

int8 은 4스레드와 8스레드가 거의 같다. Whisper 와 게임이 CPU 를 같이 쓰므로 `new OrtKvBackend(path, 4)` 처럼
4스레드로 두기를 권한다. 음성 경로에서는 Whisper small 전사 시간(이 PC 의 faster-whisper 로 문장당 약 1.5초)이
더해지므로, 파서는 전체 지연의 10% 안쪽이다.

## 7. 음성 입력

자세한 것은 `README_음성.md` 에 있다. 요점만 적는다.
- Whisper small, 언어 ko, initialPrompt 는 `whisper_initial_prompt.txt`, noContext true.
- large-v3-turbo 는 합성 음성에서 정확일치가 6%p 쯤 높지만(stt_test 95.8% 대 89.2%) CPU 전사가 3배 느리다(5.3초 대
  1.7초). GPU 에서는 둘 다 0.2초 안팎이다. 게임 PC 에서 전사 시간을 재 보고 고른다(README_음성.md 2.1절).
- VAD(음성 구간 검출)는 필수다. 무음에서 Whisper 가 initialPrompt 를 그대로 내놓은 사례가 있다.
- 전사가 프롬프트를 되풀이한 것이면 `IsPromptEcho` 로 버린다.
- v1 의 `TextNormalizer.cs` 는 쓰지 않는다. 새 문장에서 색 이름과 '공격하고'를 지운다.

## 8. 검증

`release/verify_v2` 에서 `~/.dotnet/dotnet run -c Release -- ../v2` 로 파이썬 골든과 대조한다.

| 대조 | 결과 |
|---|---|
| 토크나이저 골든 | 300/300 |
| 에코 검사 | 8/8 |
| 디코딩 골든, `OrtBackend` + `parser.onnx` | 1,054/1,054 |
| 디코딩 골든, `OrtKvBackend` + `parser_kv.onnx` | 1,054/1,054 |
| 디코딩 골든, `OrtKvBackend` + `parser_kv_int8.onnx` | 1,054/1,054 (`decode_golden_int8.tsv`) |

디코딩 골든은 심볼열, API 문자열, 확신도(차이 1e-3 미만), truncated 를 모두 비교한다. 파이썬과 ONNX 는 1,045문장에서
호출열과 확신도가 모두 같았다. int8 그래프는 fp32 와 결과가 0.5% 쯤 달라 자기 골든으로 대조한다.

## 9. 아직 확인하지 않은 것

- 음성 수치는 모두 합성 음성(gTTS, 화자 한 명)으로 쟀다. 학습에 넣은 음성 증강도 같은 합성 음성이라, 실제 사람
  목소리에서는 더 낮을 수 있다. 모델 완성 뒤 테스트 담당자의 녹음으로 확인한다.
- 지연은 개발 PC(32코어) 기준이다. 게임이 도는 PC 에서 다시 재 주면 좋다. Whisper small 과 turbo 의 전사 시간도
  게임 PC 의 whisper.unity 로 재 주면 모델을 정할 수 있다.
- 확인 요청 문서(`로봇파서_v2_확인요청_1103.pdf`)의 12개 항목은 아직 기본값으로 두었다. 답이 오면 데이터만
  다시 만들어 같은 파일 이름으로 바꾼다.

## 10. 라이선스

| 구성 | 출처 | 라이선스 |
|---|---|---|
| 파서 모델(GPT 110M), 토크나이저 | 직접 학습 | 팀 소유 |
| 사전학습 코퍼스 | FineWeb-2 한국어, 한국어 위키백과 | ODC-By, CC BY-SA |
| 미세조정 데이터 | 직접 만든 합성 문장 | 팀 소유 |
| 음성 증강 전사문 약 2,000개 | gTTS 로 만든 음성을 Whisper 로 전사한 텍스트 | 아래 참고 |
| ONNX Runtime | Microsoft | MIT |
| Whisper 모델 (게임 쪽에서 사용) | OpenAI | MIT |

음성 증강 전사문은 gTTS(구글 번역의 음성 합성을 쓰는 비공식 라이브러리)로 만든 음성에서 나왔다. 배포물에는 음성도
전사문도 들어가지 않고 모델 가중치에만 반영되어 있다. 상업 출시(Steam 등)를 할 경우 이 부분을 미리 확인하고, 필요하면
다른 음성으로 증강을 다시 만들어 재학습할 수 있다(약 1시간).
