# VOICE LINK

세 대의 로봇에게 한국어로 말해 협동 퍼즐을 푸는 Unity 게임이다. 한 칸은 2m이고, 로봇은 초당 2m로 움직인다. 같은 색 버튼을 밟고, 같은 색의 부술 수 있는 벽을 깨고, 목적 칸을 색 조건대로 채우면 스테이지가 끝난다.

## 주요 기능

- 마이크 음성을 Whisper가 한국어 텍스트로 옮긴다.
- 기존 ONNX 모델이 선택, 이동, 회전, 공격, 재시작, 종료를 만든다.
- 규칙 해석기가 배속, 정지, 낙하 직전 이동, 장애물 직전 이동, 이동 중 공격, 병렬 이동, 시작과 이어하기를 만든다.
- 두 결과를 하나의 `GameCommand` 목록으로 검증한 뒤 로봇과 게임 흐름이 실행한다.
- Map08은 로비, HUD, 실패, 클리어, 종료 화면을 실제 세션 상태에 연결한다.

## 아키텍처

```text
마이크
  -> WhisperSpeechInput
  -> NaturalLanguageInput
       -> RobotCommandParser (parser_kv_int8.onnx)
       -> HybridCommandParser
            -> 규칙 해석기
  -> PuzzleSession
       -> CommandValidator
       -> CommandSequencePlayer
            -> RobotAgent / MapFlow
  -> GameFlowController, LobbyView, GameHudView
```

Whisper는 전사를 맡는다. 명령 종류를 결정하지 않는다.

ONNX 모델은 기본 여섯 명령만 만든다. `Move`의 수량은 초다. 확장 명령은 아직 모델이 만들지 않으며, 추가 학습과 ONNX 재변환은 이후 작업이다.

규칙 해석기는 문장 전체를 정답과 비교하지 않는다. 색, 방향, 수, 단위를 읽어 확장 명령을 만든다. 확장 의미가 있으면 그 발화는 규칙 결과를 쓰고, 기본 이동이고 모델 결과가 유효하면 모델 결과를 쓴다.

순차 명령은 한 로봇의 앞 동작이 끝난 뒤 다음을 시작한다. 병렬 명령은 로봇마다 큐를 두고, 그룹이 끝난 뒤 다음 순차 명령으로 간다. 조건부 이동은 바닥과 전방 충돌을 보고 떨어지거나 막히기 전에 선다.

자세한 계약은 `Assets/Docs/3DPuzzle/HYBRID_COMMAND_SYSTEM.md`와 `COMMAND_INTERFACE_SPEC.md`에 있다.

## 개발 환경

- Unity 6000.3.26f1
- 작업 브랜치 `feature/capstone_jaerok`
- URP, Input System, UniTask, UniRx, DOTween, ONNX Runtime 1.31, whisper.unity

## 프로젝트 구조

```text
Assets/00_Scenes/01_3DPuzzle/   맵 씬. 시작 화면은 Map08
Assets/01_Scripts/00_3DPuzzle/ 게임, 세션, 로봇
Assets/01_Scripts/00_3DPuzzle/Flow/  로비, HUD, 음성 파동
Assets/01_Scripts/00_3DPuzzle/Hybrid/  명령, 규칙 해석, EditMode 테스트
Assets/01_Scripts/01_AI/  ONNX 파서. 가중치와 문법은 유지한다
Assets/StreamingAssets/  parser_kv_int8.onnx, vocab.json, merges.txt, ggml-small.bin
Assets/Docs/3DPuzzle/  현재 명세와 이전 개발 기록
```

`DEMO_MODE.md`, `ARCHITECTURE.md`, `PROGRESS.md`, `TEST_RESULTS.md`의 앞부분은 이전 기록이다. 현재 사용 절차는 이 문서와 `HYBRID_COMMAND_SYSTEM.md`를 본다.

## 실행

1. Unity 6000.3.26f1로 이 폴더를 연다.
2. `Assets/00_Scenes/01_3DPuzzle/Map08.unity`를 연다.
3. Play를 누른다. 로비에서 `게임 시작해`라고 말한다.
4. 로봇 색과 이동, 회전, 배속, 정지를 이어서 말한다. 한 발화의 끝은 무음이거나 `오버`다.

`Assets/StreamingAssets/`의 `parser_kv_int8.onnx`, `vocab.json`, `merges.txt`가 명령 모델이다. `ggml-small.bin`은 Git LFS 파일이다. `git lfs pull` 뒤 크기는 487,601,967바이트다. 그 실파일이 있으면 Map08 플레이에서 Whisper가 로드되고 마이크가 열린다. 받기 전에는 마이크 전사가 열리지 않는다. 텍스트를 `NaturalLanguageInput.Submit`에 넣는 명령 경로는 그 파일 없이 동작한다.

EditMode 테스트는 `Window/General/Test Runner`에서 `HybridCommandEditTests`를 실행한다.

## 구현과 검증 범위

명령 인터페이스, 규칙 해석, 순차와 병렬 실행, 조건부 이동, 배속, 개별 정지, 실패 후 재시작의 코드는 연결되어 있다.

EditMode 16개, 미리보기 물리 씬의 이동과 병렬, ONNX 기본 문장, Map08 로비와 텍스트 명령, Whisper 로드는 확인했다. 사람이 말한 한 문장의 전사, 목표 발판 클리어, 다른 맵, 빌드는 아직 확인하지 않았다. 최신 검증 표는 `HYBRID_COMMAND_SYSTEM.md`를 본다.

## 이후 모델

새 모델 패키지는 `ModelCall` 배열을 채우면 된다. 이름, 인자 순서, 소수 초와 배속 범위는 `COMMAND_INTERFACE_SPEC.json`과 같다. 이번 프로젝트는 기존 ONNX 파일을 바꾸지 않는다.
