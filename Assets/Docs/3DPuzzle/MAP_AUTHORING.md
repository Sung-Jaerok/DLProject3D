# 맵 편집 안내

P01에는 아직 게임 컴포넌트가 없다. 필드 이름과 복제 절차는 컴포넌트가 생긴 뒤, P09에서 실제 이름과 경로로 다시 쓴다.

지금 정해진 제작 순서만 적는다.

1. `Assets/00_Scenes/01_3DPuzzle`의 맵 씬을 복제한다.
2. 배치된 프리팹의 위치와 색을 바꾼다. 개별 Pad를 맵에 새로 올리지 않는다.
3. 버튼의 대상과 효과는 Inspector 참조로 연결한다. 오브젝트 이름이나 맵 번호로 연결하지 않는다.
4. 맵 목록에 씬 참조를 추가한다.
5. 재생성 도구를 만들더라도 자동으로 실행하지 않는다. 저장한 씬의 수동 수정을 덮어쓰지 않는다.

배치 파일은 폴더와 파일 이름으로 고른다. 버튼은 `02_Button/Button_Block_Red`, `Button_Block_Green`, `Button_Block_Blue`다. 목적지는 `03_Goal/Goal_Block_Red`, `Goal_Block_Green`, `Goal_Block_Blue`, `Goal_Block_White`다. `Button_Block_White`와 Default 원본, Pad 폴더는 맵에 놓지 않는다. 바닥과 다리는 `00_Wall/Unbreakable_Wall`이다. 복제 원본은 `Assets/00_Scenes/01_3DPuzzle`의 맵 씬만 쓴다. `00_Demo`는 복제하지 않는다. 컴포넌트 필드 이름은 구현 후에 이 문서에 적는다.
