# SIG:NA · 통하라

**Campus War: AI Game Build** · 2026년 12월 20일 · 서울대학교 39동

| 조 | 팀 번호 | 팀명 |
|---|---|---|
| A조 | A05 | 통하라 |

## 실행

Unity Hub에서 이 저장소의 `NO-AI` 폴더를 Unity **6000.7.1f1**로 연다. `Assets/Scenes/Main.unity`를 열고 **Play**를 누른다. 카메라는 재생할 때 생성된다. R8 숲·시장과 그네 비행 통합본은 Unity에서 확인한다. 기존 Windows 공개 실행 파일은 `SIGNA-Forest-R2.exe`이며 첫 화면에 **FOREST R2/R5 0.8**이 표시된다.

- **마우스**로 시점을 돌린다. 에디터에서는 Game 창을 먼저 클릭한다. **Esc**로 커서를 풀고 다시 클릭하면 시점 조작을 재개한다.
- **WASD** 이동 · **Space** 점프 · **E** 연결 또는 레버 조작 · **F** 조사 및 송신 · **T** 무전 다시 듣기 · **R** 재시도
- **F10** 창 해상도 변경 · **F11** 창과 전체 화면 전환. 두 키는 실행 파일에서 동작한다.

화면 왼쪽 위에서 목표와 조작 키를 확인한다. 무전은 화면 아래에 표시된다. 숲길 왼쪽의 공터와 시장 전망대, 상가 옆 보도와 하역장은 자유롭게 돌아볼 수 있다. 북쪽 난간 너머 행렬은 배경이다. 건물 외부 계단이나 하역장 옆 서비스 골목을 따라 같은 옥상으로 올라간다.

## 핵심 체험

녹지에서 무전을 듣고 옥상 정지선까지 이동한다. **E**를 길게 눌러 첫 드론에 연결한다. 옥상 끝을 벗어나며 몸이 아래로 크게 휘었다가 다시 올라간다. 약 1.5초에 놓고 두 번째 드론이 범위에 들어오면 **E**를 다시 눌러 갈아탄 뒤 중계 옥상 위에서 놓아 착지한다. 공구와 전력을 확보한 뒤 레버를 초록 구간에서 놓고 첫 송신을 완료한다.

기본 **Public**은 첫 송신에서 끝난다. 전체 경로는 재생 전에 Hierarchy의 **Drone Crossing → Graybox Route → Play Mode**를 **Filming**으로 바꾼다. [숲·시장 경로와 모드별 진행](FOREST_CITY.md)에서 자세한 동선을 확인할 수 있다.

## 테스트와 출처

Unity 에디터를 닫고 저장소 루트에서 실행한다. 아래 `Unity`는 설치된 Unity 에디터 실행 파일 경로로 바꾼다. 공개 경로는 `G2Smoke.RunPublic`, 촬영 경로는 `G2Smoke.Run`, 기본 이동 검사는 `G1Smoke.Run`을 사용한다.

```sh
Unity -batchmode -nographics -projectPath "./NO-AI" -executeMethod G2Smoke.RunPublic -logFile -
```

R8에서는 OpenAI Codex로 숲과 시장 동선에 오두막, 도시 원경과 조명, 옥상 설비, 캐릭터를 연결했다. 첫 연결과 공중 환승에서 양쪽 허리의 훅이 드론으로 발사돼 약 0.12초 뒤 체결된다. 무전은 Windows의 Microsoft Heami Desktop으로 로컬 합성했다. 도시 소품과 재질은 [Poly Haven CC0 출처 목록](NO-AI/Assets/Visual/UrbanCC0/Source/SOURCES.md)에 정리했다.

카메라와 비주얼 통합에는 OpenAI Codex를 사용했다. 팀의 기존 Unity 프로젝트를 바탕으로 3인칭 시점, 공중 전환 구도와 연결선 추적을 구현하고 검증했다. 외부 카메라 패키지는 추가하지 않았다. [카메라 변경 내역](CAMERA_HANDOFF.md)과 [무전 음원 제작 기록](CITY_DEMO.md)을 참고한다.
