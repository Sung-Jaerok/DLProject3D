# 진행

이 문서는 초기 진행 기록이다. 현재 명령 구조와 검증 범위는 `HYBRID_COMMAND_SYSTEM.md`를 본다.

## 현재

Map02부터 Map08까지 Play로 클리어했다. 맵 목록은 Map01부터 Map09까지 이어지고 Map10은 없다. Map09는 만들어 두었고, 첫 교환에서 Y가 내려가 빨강이 G7에서 추락한다.

중간에 작성했던 텍스트 명령 실행 스크립트는 씬이 만들어지지 않았고 플레이 검증도 하지 못했다. 단계 순서를 맞추기 위해 `Assets/01_Scripts/00_3DPuzzle`의 그 스크립트는 삭제했다. 테스트 씬은 없다. 기존 소코반 코드와 프리팹은 그대로다.

## 단계

| 단계 | 상태 | 메모 |
|---|---|---|
| B 확정 명세 | 완료 | `SPEC.md` 2~5절. 코드 변경 없음 |
| C 씬과 프리팹 | 완료 | `SPEC.md` 6절. 맵 씬은 만들지 않음 |
| D 기존 코드와 모델 | 완료 | 텍스트 입력만 확정. Golden은 미실행 |
| E 맵 PDF 기준 | 완료 | Map03 H6, Map05 H4, Map07 L7, Map08 J5를 이미지로 재확인. 씬 대조는 미실행 |
| F 미정 사항 | 완료 | 답변된 항목과 임시 항목을 `DECISIONS.md`에 분리. 새 질문은 없음 |
| P01 조사와 설계 | 완료 | 맵 좌표는 `MAP_MANIFEST.md` |
| P02 로봇과 명령 | Play 통과 | `Logs/P02Checklist.txt` 12항목 PASS. 맵 기믹과 음성은 아직 없음 |
| P03 기믹 | Play 통과 | `Logs/P03Checklist.txt` 12항목 PASS. 2초 자동 재시작은 P04 |
| P04 Map01 | Play 통과 | `Map01.unity`. 추락 재시작 2.02초, 클리어 후 다음 맵 없음. Map02는 만들지 않음 |
| P05 모델과 입력 | 텍스트 완료, 음성 미완 | `Logs/P05Golden.txt`. 마이크·Whisper·VAD 코드가 없다. 키보드에는 에코 필터를 적용하지 않음 |
| P06 Map02~04 | 세 맵 클리어 | Map03 다리는 F6. 다음은 Map02→Map03→Map04 |
| P07 Map05~07 | 세 맵 클리어 | Map04 클리어 후 Map05. 실패는 맵마다 0에서 시작 |
| P08 Map08~09 | Map08 클리어, Map09 막힘 | 미사일 속도 1. Map09 전체 결과 표는 클리어 전이 아니라 미확인 |
| P09 검수와 빌드 | 대기 | |

## 이번 변경 경로

- `Assets/Docs/3DPuzzle/SPEC.md`
- `Assets/Docs/3DPuzzle/ARCHITECTURE.md`
- `Assets/Docs/3DPuzzle/DECISIONS.md`
- `Assets/Docs/3DPuzzle/PROGRESS.md`
- `Assets/Docs/3DPuzzle/TEST_RESULTS.md`
- `Assets/Docs/3DPuzzle/MAP_MANIFEST.md`
- `Assets/Docs/3DPuzzle/MAP_AUTHORING.md`
- `Assets/Docs/3DPuzzle/References/로봇퍼즐_개발기준_2026-11-08.md`
- `Assets/Docs/3DPuzzle/References/RobotAI/` 아래 README, 음성 README, grammar, model_info, whisper 프롬프트, Golden 3개, 변경 설명 PDF

이미 있던 파일: `CURSOR_PROMPTS.md`, `References/딥러닝 게임&맵 디자인의 사본.pdf`.

## 막힌 항목

- 파서 패키지와 프로젝트 모두 음성을 텍스트로 바꾸지 않는다. P05 음성만 막힌다. 텍스트 입력은 진행할 수 있다.
- Unity MCP로 콘솔과 프리팹 바운드를 읽지 못했다. 로봇의 메시 앞축과 발 높이는 P02에서 에디터로 확인한다.
- 2026-11-08 사용자 답변으로 프리팹 기준, Reset 집계, 공격 범위, 미사일, 바닥 프리팹이 확정되었다. `SPEC.md`와 `DECISIONS.md`에 반영했다.
