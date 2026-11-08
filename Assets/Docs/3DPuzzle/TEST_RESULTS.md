# 검증 기록

미실행은 통과가 아니다. P01은 구현 전이므로 G 항목의 플레이 검증은 모두 미실행이다.

| ID | 준비 | 기대 | 실제 | 방식 | 결과 |
|---|---|---|---|---|---|
| P01-PATH | 프로젝트 루트 | Assets, Packages, ProjectSettings와 Unity 6000.3.26f1 | `dlproject3dg`, `ProjectVersion.txt`가 6000.3.26f1 | 파일 확인 | 확인 |
| P01-PDF | 최신 맵 PDF | 참고본과 프로젝트 복사본이 같음 | SHA-256 `226BC84909146CC90318C7F1ACC62FAF25BD97B49663E012D686B30ABD3D0417` 일치. 15쪽 | 해시와 페이지 렌더 | 확인 |
| P01-VOCAB | v1과 v2 vocab | 같으면 중복 복사하지 않음 | SHA-256 `533FFCA1DAD3524A77D07E92B8ACF906635655AEAED8927AC9CB0F8C979CCC95` 일치 | 해시 | 확인 |
| P01-MERGES | v2 merges와 StreamingAssets | 내용 차이 여부 | 줄 수 31,744로 같고 프로젝트 파일만 CRLF | 바이트 비교 | 확인 |
| P01-VOICE | 프로젝트 C# | 실제 음성 진입점 | Whisper, Microphone, VAD 검색 결과 없음 | 검색 | 없음으로 확인 |
| P01-CONSOLE | Unity 콘솔 | 기존 컴파일 오류 구분 | MCP 연결 시간 초과. `Logs`에 `error CS` 검색 결과 없음. 에디터 콘솔 미확인 | 로그 검색 | 미실행에 가깝다 |
| P01-GOLDEN | tokenizer 300행, INT8 1,054행 | 실행 대조 | 파일을 읽지 않고 추론하지 않음. 줄 수는 tokenizer 303, decode 1,056, int8 1,055이며 주석 헤더가 있다 | 줄 수 | 미실행 |
| CMD01~BUILD01 | 구현 후 | `CURSOR_PROMPTS.md` G | 해당 없음 | 없음 | 미실행 |
| P02-PLAY | `P02_Command` 씬, `P02Checklist` | 무선택 무시, 1초 이동, 왼손 90도, 45도 로컬 이동, Front 무시, 없는 로봇 해제, 벽 앞 5초, 무스냅 교체, 빈 입력 유지, 연속 취소 | 12항목 모두 PASS. `Rotate(Left)` yaw=-90.0. 생략 Move 1.00초, 이동 1.88. 벽 앞 Move 5는 5.00초, z=0.40에서 정지. 로봇 y=0, 바닥 중심 y=-1, 벽 중심 y=1 | Play | 통과 |
| P03-PLAY | `P03_Gizmos` 씬, `P03Checklist` | 잘못된 색, 진입 1회, 재진입, 다중 Collider, 교환 방향과 연쇄, 유지 효과, OR, 벽 생성, 미사일, 목적지, 다리 하강 추락, Reset | 12항목 PASS. 다리 위 로봇은 0.25초에 y=-1.47, 하강 끝 y=-6에서 추락. 미사일은 벽 통과 후 제거. Reset 실패 +1 | Play | 통과 |

P02에서 처음 실행할 항목은 무선택 Move 무시, Select 후 생략 Move 1초, Rotate 생략 90도, 45도 회전 후 로컬 이동, Front/Back 회전 무시, 없는 로봇 선택, 벽 앞 Move 5초, 실행 중 교체와 무스냅, 빈 결과의 기존 실행 유지, 연속 취소 후 이전 완료 처리가 새 실행을 덮지 않는 것이다.
