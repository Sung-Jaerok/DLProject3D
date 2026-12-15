# 결정 기록

아래는 조사 당시의 결정이다. 마이크와 Whisper는 그 뒤에 연결되었다. 현재 실행은 `HYBRID_COMMAND_SYSTEM.md`를 본다.

2026-11-08 P01. 네 종류를 섞지 않는다.

## 사용자 확정

게임 규칙의 본문은 `SPEC.md`다. 아래는 조사 중 다시 확인한 확정만 적는다.

- Move 숫자는 초다. 모델 문서의 미터와 칸 때문에 바꾸지 않는다. 생략은 1초, Rotate 생략은 90도다.
- Rotate Front/Back은 그 동작만 무시한다.
- 빈 결과와 변환 실패는 횟수만 증가하고 기존 실행은 유지한다.
- 시작 선택은 없다. 없는 로봇 선택은 해제로 처리한다.
- ResetGame과 ExitGame은 지원한다. 파서의 needsConfirm은 확인 창 필수 조건이 아니다.
- 수동 ResetGame은 실패 횟수에 포함된다. 재시작 횟수는 따로 표시하지 않는다. Reset이 누적 실패 횟수를 0으로 만들지는 않는다.
- 실패 횟수는 맵마다 누적되고 다음 맵에서 0이다. 완료 기록은 남긴다.
- 명령 Left는 로봇의 왼손 방향이다. 도식 문장의 Left=오른쪽보다 이 확인을 따른다.
- 로봇 기본 높이는 y=0이다. 바닥 윗면도 y=0이고, 막는 벽은 그 위에 둔다.
- B의 공격은 전방 약 1칸이다. 이후 답변으로 그 칸은 길이 2이고, 그 범위에 닿은 같은 색 파괴 가능 벽은 모두 파괴한다.
- B4는 수동 Reset 집계를 F로 미뤘다. 이후 답변으로 Reset은 실패 횟수에 포함하고, 재시작 횟수는 따로 보이지 않는다.
- 미사일은 벽에 닿아도 사라지지 않는다. 외형은 임시 캡슐을 써도 된다.
- 바닥과 다리는 `Unbreakable_Wall`을 사용한다.
- C의 배치 기준과 같다. 맵에 놓는 프리팹은 폴더와 파일 이름이다. 일부 프리팹의 Inspector 루트 이름은 폴더와 반대지만, 이름에 맞춰 파일을 옮기거나 고치지 않는다.
- C 표의 Default 프리팹은 빨강, 초록, 파랑 변형의 원본으로만 둔다. 맵 칸에는 놓지 않는다.
- `Button_Block_White.prefab`은 C 표에 없고, 맵에 쓰지 않는다. 흰색 목적지는 `03_Goal/Goal_Block_White.prefab`이다.
- 흰색 목적지는 `Assets/03_Prefab/00_3DPuzzle/03_Goal/Goal_Block_White.prefab`이다. `02_Button/Button_Block_White.prefab`은 사용하지 않는다.
- `Button_Block_Default`와 `Goal_Block_Default`는 빨강, 파랑, 초록 변형을 한꺼번에 수정하는 원본이다. 맵에 배치하지 않는다.
- 사용자가 임의로 열어 둔 Scene은 사용하지 않는다. 맵 씬은 `Assets/00_Scenes/01_3DPuzzle`에 새로 만든다.
- D의 입력은 지금 텍스트만이다. 음성 인식, 발화 종료 처리, PTT, 키보드에 대한 프롬프트 에코 검사는 넣지 않는다. 음성은 나중에 같은 명령 실행기 앞에 붙인다.
- truncated와 lowConfidence는 실행하지 않고 기존 동작을 유지한다. 기본 임계값 0.97은 유지한다. 이것은 D가 사용자 규칙에서 확장하라고 한 구현 선택이다.
- 키보드로 넣은 문장에는 `IsPromptEcho`를 적용하지 않는다. 에코 필터는 음성 전사가 연결된 뒤에만 그 전사에 쓴다. 프로젝트에는 마이크, VAD, Whisper 실행 코드가 없다.
- 추론 대기열에 확정 텍스트가 여러 개면 마지막 결과만 실행한다. 앞의 입력도 횟수는 이미 올라간 상태로 둔다. 결과를 조용히 버리면서 횟수까지 지우지는 않는다.
- Map09 뒤에는 전체 결과를 보여주고 Map10으로 가지 않는다.
- 최신 맵 PDF의 Map03 마지막 도착은 H6, Map07 G 목적지는 L7, Map08 S는 J5다. 이번에 연 파일에서 세 좌표가 도식과 규칙 문장에 있다.
- 개발 기준 문서가 “Map03 마지막이 아직 G6 완료”라고 적은 부분은 이 PDF와 다르다. PDF와 공통 명세를 따른다.

## 프로젝트에서 확인

- 열린 프로젝트는 `C:\Users\Master\Desktop\unityprojects\dlproject3dg`다. 공유 경로 `DLProject3D\DLProject3D`와 다르다. `Assets`, `Packages`, `ProjectSettings`가 이 루트에 있다.
- `ProjectSettings/ProjectVersion.txt`는 `6000.3.26f1 (de8167e7440c)`이다.
- Git은 저장소다. 조사 시작 시점의 작업 트리 변경은 추적되지 않은 `Assets/Docs`뿐이었다. 기존 커밋은 Init, Commit&Push, Initial commit이다.
- 소코반 파서는 `Assets/01_Scripts/01_AI`, 네임스페이스 `SokobanAI`다. 샘플 게임은 `Assets/01_Scripts/99_SampleGame/00_SPuzzle`다.
- 음성, 마이크, Whisper, VAD를 프로젝트 C#과 텍스트 설정에서 찾지 못했다. `TextNormalizer`는 인식기가 아니다. 소코반 입력은 키보드 U/D/L/R과 TMP 텍스트다.
- `로봇_명령파서_v2_alpha`에도 음성을 텍스트로 바꾸는 코드는 없다. 그 폴더는 이미 받은 문자열을 명령으로 바꾼다. `README_음성.md`와 `whisper_initial_prompt.txt`는 Whisper를 붙일 때의 안내와 예시 문장이다. `IsPromptEcho`는 전사 문자열이 그 예시 문장을 되풀이하면 버리라는 검사다. 말이 끝났는지 판단하는 코드는 없다.
- 기존 런타임 모델은 `Assets/StreamingAssets/parser.onnx`(441,836,360 bytes)다. `vocab.json` SHA-256은 새 패키지와 같다. `merges.txt`는 줄 내용이 같고 프로젝트 파일만 CRLF다. 토크나이저는 줄 끝 `\r`을 제거한다.
- 프로젝트의 `decode_golden.tsv`, `tokenizer_golden.tsv`는 v1 크기(29,828과 31,265 bytes)다. v2 Golden은 아직 StreamingAssets에 없다.
- ONNX Runtime 설치본은 1.31.0이다. 모델 README의 검증 표기는 1.30.0이다.
- `Assets/00_Scenes/01_3DPuzzle`, `Assets/01_Scripts/00_3DPuzzle`, `Assets/04_Sprite/01_3DPuzzle`는 비어 있다.
- 벽은 스케일 2의 BoxCollider 큐브다. 로봇은 `Drone_Guard` 애니메이터를 쓰는 변형이고 물리 컴포넌트가 없다.
- Unity MCP `read_console`은 연결 대기에서 시간 초과했다. `mcpforunity://instances`는 찾지 못했다. 프로젝트 `Logs`에서 `error CS`는 검색되지 않았다. 에디터 콘솔을 직접 읽지는 못했다.
- 맵 PDF 15쪽을 이미지로 봤다. 프로젝트에 복사된 PDF와 참고 폴더 PDF의 SHA-256이 같다.
- 버튼과 목적지 프리팹은 폴더 및 파일 이름과 내부 `m_Name`이 서로 반대인 파일이 있다. 배치 기준은 폴더와 파일 이름이다. 흰색 목적지 파일 `03_Goal/Goal_Block_White.prefab`은 2026-11-08 답변 이후 확인했다.

## F 항목 처리

F의 표는 확정 규칙이 아니다. 이미 답했거나 파일로 확인한 것만 규칙으로 올린다.

| 항목 | 상태 | 내용 |
|---|---|---|
| 음성, 발화 종료 | 답변으로 닫힘 | 프로젝트와 파서 폴더에 음성 코드가 없다. 지금은 텍스트 입력만 한다. 로봇과 맵 작업은 막지 않는다. |
| 바닥, 발판, 다리 | 답변으로 닫힘 | `Unbreakable_Wall`을 쓴다. |
| 미사일 외형과 벽 | 답변으로 닫힘 | 임시 캡슐을 써도 된다. 벽에 닿아도 사라지지 않는다. |
| Default | 답변으로 닫힘 | 빨강, 초록, 파랑 변형의 원본이다. 흰색이나 공용 색이 아니다. |
| 수동 ResetGame | 답변으로 닫힘 | 실패 횟수에 1을 더한다. 누적 실패를 0으로 만들지 않는다. 재시작 횟수는 따로 보이지 않는다. |
| 공격 대상 수 | 답변으로 닫힘 | 전방 길이 2 안에 닿은 같은 색 파괴 가능 벽은 모두 파괴한다. |
| 카메라 | 임시 | Map01의 `Camera_Temporary`는 맵 전체가 보이는 고정 시점이다. 확정 구도가 아니다. |
| 조정 수치 | 초기값 | 칸 2, 이동 2 units/sec는 명세다. 회전 180 deg/sec, 추락 3 units, 발판 이동 1초, 미사일 4 units/sec는 출발값이다. Inspector에 두고 확정 규칙으로 부르지 않는다. |
| 최종 결과 화면 | 임시 | 맵별 실패 횟수, 마지막 성공의 명령 횟수와 시간만 표로 보인다. 메뉴, 저장, 통계 서버는 만들지 않는다. 버튼 배치와 장식은 확정하지 않는다. |

## 조정 가능한 구현 선택

구현 전에 바꿀 수 있다. 확정 규칙으로 부르지 않는다.

- 열은 +X, 행은 +Z, 초기 전방은 +Z.
- 로봇은 Rigidbody 회전 고정과 Collider를 추가해 물리 이동한다. DOTween으로 로봇을 옮기지 않는다.
- 낮은 신뢰도와 truncated는 실행하지 않는다. 임계값 0.97은 유지한다.
- 추론 대기열에 확정 입력이 여러 개면 마지막 것을 실행한다. 횟수는 접수 때 이미 증가한 상태로 둔다.
- 문서 위치는 프롬프트가 말한 루트 `Docs/3DPuzzle`가 아니라, 이미 자료가 있는 `Assets/Docs/3DPuzzle`이다.

## 미해결

1. 실제 마이크 입력은 별도 Whisper 구현이 있어야 연결할 수 있다. 텍스트 명령과 맵 구현은 이 항목 때문에 멈추지 않는다.
2. Map01~09 도식에는 흰색 버튼이 없고 흰색 목적지만 있다. `Button_Block_White.prefab`은 쓰지 않는다.

## 자료 채택

원본 폴더 `C:\Users\Master\Desktop\SJR\01_University\퍼즐게임 개발 자료`는 수정하지 않았다.

| 원본 | 프로젝트 | 용도 | 상태 |
|---|---|---|---|
| `딥러닝 게임&맵 디자인의 사본.pdf` | `Assets/Docs/3DPuzzle/References/` 같은 파일명 | 맵 도식 | 이미 있었고 해시가 같다 |
| `로봇퍼즐_개발기준_2026-11-08 (참고)` | `Assets/Docs/3DPuzzle/References/로봇퍼즐_개발기준_2026-11-08.md` | 규칙 이력 | P01에 복사 |
| `AI 모델/로봇파서_v2_변경설명.pdf` | `Assets/Docs/3DPuzzle/References/RobotAI/` | 모델 변경 설명 | P01에 복사 |
| v2 `README.md`, `README_음성.md`, `grammar.json`, `model_info.json`, `whisper_initial_prompt.txt` | 같은 `References/RobotAI/` | 참고 | P01에 복사 |
| v2 Golden 3개 | 같은 폴더 | P05 대조 | P01에 복사. 런타임 아님 |
| v2 `parser_kv_int8.onnx` | `Assets/StreamingAssets/parser_kv_int8.onnx` | 런타임 모델 | 복사됨. 게임 오브젝트에는 아직 연결하지 않음. v1 `parser.onnx`는 유지 |
| v2 `vocab.json` | 복사 안 함 | 토크나이저 | 기존 StreamingAssets와 해시가 같음 |
| v2 `merges.txt` | 복사 안 함 | 토크나이저 | 내용은 같고 CRLF만 다름. 기존 파일 재사용 |
| v2 C# 4개 | `Assets/01_Scripts/01_AI/RobotAI/` | 파서 | 복사됨. 네임스페이스 `RobotAI`. 씬에는 아직 붙이지 않음 |
| `BytePairTokenizer(1).cs` | 없음 | 프롬프트에만 있는 이름 | 패키지 파일명은 `BytePairTokenizer.cs`, 네임스페이스 `RobotAI` |

구버전으로 유지할 것: `SokobanAI` 소스, `parser.onnx`, StreamingAssets의 v1 Golden. 새 게임은 `parser_kv_int8.onnx`와 `RobotAI`를 쓴다.
