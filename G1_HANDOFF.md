# SIG:NA G1 전달 기록

> 초기 프로토타입 개발 기록이다. 현재 CITY 0.6 조작과 진행은 [README](README.md)와 [도시 데모 안내](CITY_DEMO.md)를 따른다.

2026-12-20 · 원준 G1 · gameplay/wonjun

Unity 6000.7.1f1에서 NO-AI를 열고 Assets/Scenes/Main.unity를 재생한다.
현재 Graphics Settings는 Built-in Render Pipeline이며 기존 URP 패키지 설정은 유지한다.
WASD로 움직이고 Space로 점프한다. 시작 위치에서 E를 약 1.5초 누른 후 놓아 착지한다.
일반 연결을 2초 유지하면 회수되고 R로 재시도한다. 발판을 놓치면 자동으로 복귀한다.

## G2

Assets/Gameplay/Route 안에서 동선과 진행을 연결한다. Main의 Drone Crossing에
붙은 Signa.DroneCrossing을 참조한다. SetCheckpoint는 월드 좌표의 발 위치를 받는다. IsGrounded로 착지를 확인한다.
TrySetDronePath는 Ready에서 아래 연결점의 시작 위치와 월드 속도(m/s)를 받는다.
정지 연결은 속도 Vector3.zero로 지정한다. 재시도에도 현재 경로를 유지한다.
SetFinalArmed(true)는 다음 2초 판정을 회수에서 최종 연결로 바꾼다.
StateChanged에서 FinalLinked를 받아 엔딩을 시작할 수 있다. Retry는 입력·진행률·속도를
초기화하고 현재 체크포인트로 보낸다. 체크포인트와 최종 자격은 재시도 후 유지되므로
구간이나 스토리를 초기화할 때 경로 쪽에서 두 값을 다시 지정한다.

첫 발판 중심은 (0, 1.75, -2), 크기는 (5, .5, 5)다. 착지 발판 중심은 (0, -.25, 11),
크기는 (6, .5, 6)이다. 드론 아래 연결점은 (0, 3.7, 0)에서 +Z로 초당 6m 이동한다.
카메라는 플레이어 발 기준 높이 1.1m, 뒤로 .85m에서 +Z를 보고 아래로 8도, 시야각은 65도다.

## V1

WorldArt는 Assets/Visual/World/WorldArt.prefab에, DroneSkin은
Assets/Visual/Feedback/DroneSkin.prefab에 있다. Main의 직렬화된 참조로 재생 시
인스턴스화한다. 기체 아래 중앙의 DroneAnchor가 스킨 부모이고 Hand가 플레이어 손이다.
색 교체는 DroneSkin의 MeshRenderer 소재에서 확인할 수 있다. 스킨 자체에는 판정이 없다.

연출에서 State와 Progress(0~1)를 읽고, StateChanged로 한 번씩 상태 전환을 받는다.
Ready는 0, Linked는 진행 중, Released는 해제 순간 값을 착지까지 유지한다.
Recalled와 FinalLinked는 1이다. 경고는 Linked와 Progress ≥ .75를 함께 확인한다.

## 작업과 검증

- 요청과 출처는 SIGNA_PLAN.md이며, Codex로 Main 씬·임시 기본 도형·물리 상태·배치 테스트를 작성했다. 외부 모델·이미지·오디오는 사용하지 않았다.
- 기존 Relay 프로토타입과 README 작업본을 보존했다. 기존 Relay의 중계기별 탑승 시간 증가 대신, G1에서는 일반 연결과 최종 연결 모두 2초를 적용했다.
- 배치 테스트는 Unity 실행 인자 -batchmode -nographics -projectPath <NO-AI 절대 경로> -executeMethod G1Smoke.Run -logFile <로그 경로>로 재현한다.
- 직접 결정할 항목은 현재 75% 경고가 무음 플레이 3회에서 손을 떼기 충분히 이른지 여부다.
- Unity 6000.7.1f1 임시 프로젝트의 Play Mode 배치에서 12개 항목 통과. 씬 연결점, 2초 경계, 관성 착지, R·낙하 복귀, 체크포인트와 고정 최종 연결을 검증했다. 초기 착지 실패는 씬 생성 직후 물리 트랜스폼이 아직 동기화되지 않아 발생했고, 동기화 후 재검증했다. 키보드 실플레이, V1 색 교체, 배포 빌드는 통합 점검 항목으로 남았다.
- 원준 결정에 따라 Main의 Drone Crossing Inspector에서 Hold Seconds 하나로 일반·최종 연결의 기준 시간을 설정한다. 기본값은 2.00초이며 중계기 보너스는 제외한다. Unity 배치 테스트 19개가 통과했고 1.25초 변경 시 50% 진행률, 경계 직전 연결 유지, 경계에서 회수 및 최종 완료를 확인했다.

옥상 범위 표시에서는 2.2 m 손-앵커 거리와 서 있는 손 높이로 바닥 점선을 계산한다. Ready와 CanLink에서만 점선을 그리고 해당 지붕 상면 안에서 클립한다. G2 배치 41개에서 안전실·보호 통로·비행 숨김, 비충돌 메시 및 훈련 발판 경계를 확인했고 G1 회귀 19개가 통과했다.
