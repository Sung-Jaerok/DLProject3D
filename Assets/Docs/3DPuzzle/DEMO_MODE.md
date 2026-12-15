# VOICE LINK Demo Mode

이 문서는 제거된 시연 전용 구현의 기록이다. `DemoFlowController`, `DemoScenarioPlayer`, `DemoScenarioCatalog`, A 키 시나리오, 자동 리허설 메뉴는 더 이상 없다. 현재 로비와 HUD는 `GameFlowController`가 실제 세션 상태로 연다. 아래 내용은 그때의 시연 절차를 남긴 것이다.

시연은 `DemoFlowController`가 맡는다. Whisper와 명령 파서는 씬에 그대로 있고, Demo Mode가 켜져 있으면 마이크 전사를 끄고 시나리오 명령만 `PuzzleSession.Submit`으로 넣는다.

A 키는 한 번 누르면 듣는 중, 다시 누르면 현재 시나리오를 한 번 실행한다. 스테이지 재시작은 `RestartAttempt`라서 시나리오 인덱스는 유지되고, 실패 횟수는 낙하 기록이 남으며 명령 수와 시간은 기존 재시작 규칙대로 0이 된다.

Stage 8 칸은 2m, 이동은 초당 2m다. 대사와 칸이 어긋나는 구간은 `DemoScenarioPlayer` 주석에 적혀 있다.

- 초록 낙하 경로는 C8에서 남쪽으로 한 칸, 동쪽으로 돌아 I7 구멍이다. 걷는 도중 배속을 2배로 바꾸고, 떨어진 뒤에 STAGE FAILED를 띄운다. 재시작은 그 다음이다. 4배속 재시도는 같은 경로에서 H7에 멈춘다.
- 빨강은 C3의 빨간 벽을 부수고 C7 버튼에 선다. 파랑 벽은 B2다.
- 초록은 올라온 I7을 건너 J5를 누르고, 마지막에 J8로 간다.
- 파랑과 빨강은 같이 돌아 바로 걷는다. 빨강이 C7을 비워도 파랑이 I7을 지날 때까지 다리를 붙잡아 둔다.
- 성공 UI는 `GoalSet`이 실제로 만족된 뒤에만 연다. 클리어 후 Map09 로드는 Demo Mode에서 막는다.
