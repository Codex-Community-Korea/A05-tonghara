using UnityEngine;

namespace Signa
{
    [RequireComponent(typeof(DroneCrossing))]
    public sealed class GrayboxRoute : MonoBehaviour
    {
        public enum SessionMode { Public, Filming }
        public enum Stage { StartRoom, Courtyard, Approach, FirstCrossing, Relay, SecondCrossing, DistrictRelays, Notebook, FinalCrossing, Ending, PublicComplete }

        [SerializeField] SessionMode playMode;

        public static readonly Vector3 StartSpawn = new(0, 2.08f, -20.6f);
        const float CourtyardEntrance = -19f;
        const float ExitPlane = -9f;
        const float PracticeEntrance = -4.5f;
        static readonly Vector3 SecondAnchor = new(0, 1.7f, 12.5f);
        static readonly Vector3 SecondVelocity = new(3, 0, 6);
        static readonly Vector3 NotebookMarker = new(6, -1.05f, 26f);
        static readonly Vector3 FinalAnchor = new(6, .2f, 27f);
        DroneCrossing crossing;
        GameObject relayMarker;
        GameObject notebookMarker;
        GameObject firstStopLine;
        GameObject relayStopLine;
        GameObject finalStopLine;
        MaintenanceDistrict district;
        RouteRadio radio;
        MaterialPropertyBlock grayboxColor;
        GUIStyle routeLabel;
        Font routeFont;
        float practiceHold;
        string practiceResult;
        string temporaryMessage;
        float messageUntil;
        string spokenCaption;
        float captionUntil;
        bool secondFlightReleased;
        public bool RadioVisible { get; private set; } = true;
        public bool IsPublicDemo => playMode == SessionMode.Public;
        public int RelaysActivated { get; private set; }
        public bool ServiceLatchOpen => district.Unlocked;
        public bool ServiceToolsReady => district.ToolsReady;
        public bool ServicePowerReady => district.PowerReady;
        public const string DemoVersion = "CITY 0.6";

        public Stage CurrentStage { get; private set; }
        public bool CanLink => CurrentStage is Stage.FirstCrossing or Stage.SecondCrossing or Stage.FinalCrossing;
        public bool IsFinalAttempt => CurrentStage == Stage.FinalCrossing;

        void Awake()
        {
            crossing = GetComponent<DroneCrossing>();
            grayboxColor = new MaterialPropertyBlock();
            BuildCourtyard();
            BuildRooftops();
            district = new MaintenanceDistrict(this, !IsPublicDemo);
            var voice = new GameObject("Route voice");
            voice.transform.SetParent(transform, false);
            radio = voice.AddComponent<RouteRadio>();
            radio.Initialize(transform);
            Box("Distant City Landmark", new Vector3(0, 3, 42), new Vector3(3, 13, 3), false, shade: .38f);
            Box("Graybox Second Landing", new Vector3(6, -1.75f, 25), new Vector3(6, .5f, 7), true);
            relayMarker = Box("Graybox Relay", MaintenanceDistrict.FirstRelayPosition, new Vector3(.65f, .9f, .65f), false);
            notebookMarker = Box("Graybox Notebook", NotebookMarker, new Vector3(.85f, .25f, .65f), false);
            Physics.SyncTransforms();
        }

        void OnEnable()
        {
            crossing.Retried += RestartAtRelay;
            crossing.StateChanged += CaptureRelease;
        }

        void OnDisable()
        {
            crossing.Retried -= RestartAtRelay;
            crossing.StateChanged -= CaptureRelease;
        }

        void CaptureRelease(DroneCrossing.LinkState state)
        {
            if (CurrentStage != Stage.SecondCrossing) return;
            if (state == DroneCrossing.LinkState.Released)
                secondFlightReleased = true;
            else if (state == DroneCrossing.LinkState.Ready && !OnSecondLanding())
                secondFlightReleased = false;
        }
        void Start() => ReplayRadio();
        void OnDestroy()
        {
            if (routeFont) Destroy(routeFont);
        }

        // Advance after movement so relay and notebook checks use the current grounding result.
        public void Advance(bool interacted, bool held = false, bool replayRadio = false, float dt = 0)
        {
            if (replayRadio) ReplayRadio();
            if (CurrentStage <= Stage.FirstCrossing)
            {
                float z = crossing.FeetPosition.z;
                if (interacted || z >= CourtyardEntrance) RadioVisible = false;
                if (OnFirstLanding())
                {
                    CurrentStage = Stage.Relay;
                    ReplayRadio();
                }
                else if (z < CourtyardEntrance)
                    CurrentStage = Stage.StartRoom;
                else if (z < ExitPlane)
                    CurrentStage = Stage.Courtyard;
                else if (z < PracticeEntrance)
                    CurrentStage = Stage.Approach;
                else
                    CurrentStage = Stage.FirstCrossing;
                ReadPractice(held, dt);
                if (CurrentStage == Stage.Courtyard && interacted)
                {
                    Vector3 feet = crossing.FeetPosition;
                    if (Vector3.Distance(feet, new Vector3(4.7f, 2, -15)) < 1.6f)
                        Signal("창턱에 물을 주던 컵이 놓여 있다. 안뜰에서 지낸 흔적이 아직 남아 있다.");
                    else if (Vector3.Distance(feet, new Vector3(-4, 2, -14)) < 1.7f)
                        Signal("화분 곁에 정비 근무표가 끼워져 있다. 마지막 줄에 환풍기 점검이 적혀 있다.");
                }
            }
            else if (CurrentStage == Stage.Relay)
            {
                if (crossing.HasTransferred)
                {
                    district.ReadLatch(held, dt, crossing.FeetPosition, crossing.IsGrounded);
                    if (interacted)
                    {
                        var preparation = district.Prepare(crossing.FeetPosition, crossing.IsGrounded);
                        if (preparation == MaintenanceDistrict.Preparation.Tools)
                            Signal("점검 공구를 챙겼다. 높은 정비 데크의 전력함도 살펴보자.");
                        else if (preparation == MaintenanceDistrict.Preparation.Power)
                            Signal("수동 전력이 들어왔다. 공구가 있으면 환풍기 아래 레버를 풀 수 있다.");
                        else if (Near(MaintenanceDistrict.FirstRelayPosition, 1.35f))
                        {
                            if (district.Unlocked)
                                ActivateFirstRelay();
                            else
                                Signal("중계기가 잠겨 있다. 공구와 수동 전력을 준비하고 환풍기 아래 레버를 풀자.");
                        }
                    }
                }
                else if (interacted)
                    Signal("연습 착지에 성공했습니다. [R]로 돌아가 날아오는 두 번째 드론으로 갈아타세요.");
            }
            else if (CurrentStage == Stage.SecondCrossing && secondFlightReleased && OnSecondLanding())
                CurrentStage = Stage.DistrictRelays;
            else if (CurrentStage == Stage.DistrictRelays && interacted &&
                     district.TryActivate(RelaysActivated, crossing.FeetPosition, crossing.IsGrounded))
            {
                crossing.SetCheckpoint(MaintenanceDistrict.FilmingCheckpoints[RelaysActivated - 1]);
                RelaysActivated++;
                if (RelaysActivated == 4)
                    CurrentStage = Stage.Notebook;
                Signal(RadioLine());
            }
            else if (CurrentStage == Stage.Notebook && interacted && Near(NotebookMarker, 2f) &&
                     crossing.TrySetDronePath(FinalAnchor, Vector3.zero))
            {
                notebookMarker.transform.localScale = new Vector3(.85f, .1f, .65f);
                crossing.SetFinalArmed(true);
                CurrentStage = Stage.FinalCrossing;
                radio.PlayNotebook();
            }
            else if (IsFinalAttempt && crossing.State == DroneCrossing.LinkState.FinalLinked)
                CurrentStage = Stage.Ending;

            bool readyInRange = crossing.State == DroneCrossing.LinkState.Ready && crossing.IsInLinkRange;
            UpdateStopLine(firstStopLine, Stage.FirstCrossing, readyInRange);
            UpdateStopLine(relayStopLine, Stage.SecondCrossing, readyInRange);
            UpdateStopLine(finalStopLine, Stage.FinalCrossing, readyInRange);
        }

        void ActivateFirstRelay()
        {
            if (!IsPublicDemo && !crossing.TrySetDronePath(SecondAnchor, SecondVelocity)) return;
            RelaysActivated = 1;
            crossing.SetCheckpoint(MaintenanceDistrict.FirstRelayCheckpoint);
            relayMarker.transform.localScale = new Vector3(.65f, .35f, .65f);
            if (!IsPublicDemo) district.OpenShortcut();
            CurrentStage = IsPublicDemo ? Stage.PublicComplete : Stage.SecondCrossing;
            Caption(Confirmation, radio.Broadcast("Confirmed"));
        }

        void ReadPractice(bool held, float dt)
        {
            if (CurrentStage != Stage.Approach)
            {
                practiceHold = 0;
                practiceResult = null;
                return;
            }
            if (held)
            {
                practiceHold += dt;
                practiceResult = null;
            }
            else if (practiceHold > 0)
            {
                practiceResult = practiceHold >= crossing.HoldSeconds
                    ? "연습 회수. 위험 신호가 켜지면 더 일찍 놓아 보세요."
                    : practiceHold >= crossing.HoldSeconds * DroneCrossing.WarningProgress
                        ? "연습 해제 성공. 실제 옥상에서 놓은 뒤 두 번째 드론에 새로 연결하세요."
                        : "연습 해제. 다음에는 위험 신호가 켜질 때 놓아 보세요.";
                practiceHold = 0;
            }
        }

        const string Opening = "안뜰 밖 높은 곳에서 큰 고리가 보일 거예요. 그쪽 오래된 정비 구역에 아직 응답하는 장비가 하나 있어요.";
        const string Maintenance = "도착했어요? 낮은 골목의 공구함과 높은 데크의 전력함을 살펴봐요. 멈춘 환풍기 아래에 점검 레버가 있어요.";
        const string Confirmation = "들려요. 방금 신호, 잡혔어요. 잠깐만요. 다시 연락할게요.";

        void Signal(string message)
        {
            temporaryMessage = message;
            messageUntil = Time.unscaledTime + 8f;
        }

        void Caption(string message, float duration)
        {
            if (duration <= 0)
            {
                Signal(message);
                return;
            }
            spokenCaption = "무전 · " + message;
            captionUntil = Time.unscaledTime + duration;
        }

        void ReplayRadio()
        {
            string key = CurrentStage switch
            {
                Stage.StartRoom or Stage.Courtyard or Stage.Approach or Stage.FirstCrossing => "Opening",
                Stage.Relay => "Maintenance",
                Stage.SecondCrossing => "Crossing",
                Stage.PublicComplete => "Confirmed",
                _ => ""
            };
            Caption(RadioLine(), key.Length > 0 ? radio.Broadcast(key) : 0);
        }

        string RadioLine() => CurrentStage switch
        {
            Stage.StartRoom or Stage.Courtyard or Stage.Approach or Stage.FirstCrossing => Opening,
            Stage.Relay => Maintenance,
            Stage.SecondCrossing => "지붕이 한 층 낮은 쪽으로 비스듬히 건너요. 착지하면 왼쪽 설비부터 살펴봐요.",
            Stage.DistrictRelays when RelaysActivated == 1 => "기록동 왼쪽 설비에 단말이 남아 있어요.",
            Stage.DistrictRelays when RelaysActivated == 2 => "기록동 바깥 계단을 내려가요. 골목이 꺾이는 곳 가로등 아래예요.",
            Stage.DistrictRelays => "골목 끝 계단이나 가까운 벽 옆 계단으로 올라가면 환기탑이 보여요.",
            Stage.Notebook or Stage.FinalCrossing => "이제 기록실에서 아까 들었던 숨소리를 찾아봐요.",
            Stage.PublicComplete => Confirmation,
            _ => ""
        };

        void UpdateStopLine(GameObject line, Stage stage, bool readyInRange)
        {
            bool active = CurrentStage == stage;
            line.SetActive(active);
            if (!active) return;
            var color = readyInRange && !crossing.MustReleaseLinkKey
                ? new Color(.24f, .85f, .68f)
                : new Color(.95f, .63f, .2f);
            grayboxColor.SetColor("_Color", color);
            line.GetComponent<Renderer>().SetPropertyBlock(grayboxColor);
        }

        void RestartAtRelay()
        {
            district.ResetInput();
            radio.SilenceNotebook();
            secondFlightReleased = false;
            if (CurrentStage == Stage.PublicComplete) return;
            if (RelaysActivated == 0)
            {
                CurrentStage = Stage.StartRoom;
                return;
            }
            crossing.SetFinalArmed(false);
            crossing.TrySetDronePath(SecondAnchor, SecondVelocity);
            notebookMarker.transform.localScale = new Vector3(.85f, .25f, .65f);
            CurrentStage = RelaysActivated switch
            {
                1 => Stage.SecondCrossing,
                4 => Stage.Notebook,
                _ => Stage.DistrictRelays
            };
        }

        bool OnFirstLanding()
        {
            Vector3 feet = crossing.FeetPosition;
            return crossing.IsGrounded && Mathf.Abs(feet.y) < .3f &&
                Mathf.Abs(feet.x) < 3.3f && feet.z >= 7.7f && feet.z <= 14.3f;
        }

        bool OnSecondLanding()
        {
            Vector3 feet = crossing.FeetPosition;
            return crossing.IsGrounded && Mathf.Abs(feet.y + 1.5f) < .3f &&
                Mathf.Abs(feet.x - 6) < 3.3f && feet.z >= 21.2f && feet.z <= 28.8f;
        }

        bool Near(Vector3 marker, float radius) =>
            crossing.IsGrounded && Vector3.Distance(crossing.FeetPosition, marker) <= radius;

        void BuildCourtyard()
        {
            Transform root = new GameObject("Graybox Courtyard").transform;
            root.SetParent(transform, false);
            Box("Start Room Floor", new Vector3(0, 1.75f, -20.75f), new Vector3(4.4f, .5f, 3.6f), true, root, .38f);
            Box("Start Room Back Wall", new Vector3(0, 3.5f, -22.5f), new Vector3(4.4f, 3, .4f), true, root);
            Box("Start Room West Wall", new Vector3(-2.2f, 3.5f, -20.75f), new Vector3(.4f, 3, 3.5f), true, root);
            Box("Start Room East Wall", new Vector3(2.2f, 3.5f, -20.75f), new Vector3(.4f, 3, 3.5f), true, root);
            var courtyardFloor = Box("Courtyard Floor", new Vector3(0, 1.75f, -14), new Vector3(12, .5f, 10), true, root, .5f);
            SetTint(courtyardFloor, new Color(.39f, .53f, .38f));
            Box("Courtyard South West Wall", new Vector3(-3.8f, 3.5f, CourtyardEntrance), new Vector3(4.4f, 3, .4f), true, root);
            Box("Courtyard South East Wall", new Vector3(3.8f, 3.5f, CourtyardEntrance), new Vector3(4.4f, 3, .4f), true, root);
            Box("West Wall", new Vector3(-6, 3.5f, -14), new Vector3(.4f, 3, 10), true, root);
            Box("Window Wall", new Vector3(6, 3.5f, -14), new Vector3(.4f, 3, 10), true, root);
            Box("Window Recess Marker", new Vector3(5.76f, 3.8f, -15), new Vector3(.09f, 1.5f, 3), false, root, .25f);
            Box("Window Ledge", new Vector3(5.45f, 3f, -15), new Vector3(.8f, .12f, 3.2f), false, root);
            Box("West Planter Marker", new Vector3(-4, 2.25f, -14), new Vector3(1.4f, .5f, 2.2f), false, root, .32f);
            Box("East Planter Marker", new Vector3(4, 2.25f, -12), new Vector3(1.4f, .5f, 2.2f), false, root, .32f);
            var bench = Box("Log Bench Proxy", new Vector3(3.8f, 2.22f, -16.8f), new Vector3(2.1f, .44f, .45f), false, root);
            SetTint(bench, new Color(.44f, .3f, .19f));
            Box("West Exit Wall", new Vector3(-3.8f, 3.5f, ExitPlane), new Vector3(4.4f, 3, .4f), true, root);
            Box("East Exit Wall", new Vector3(3.8f, 3.5f, ExitPlane), new Vector3(4.4f, 3, .4f), true, root);
            Box("Exit Header", new Vector3(0, 4.7f, ExitPlane), new Vector3(3.2f, .6f, .4f), true, root, .28f);
            Box("Protected Approach Floor", new Vector3(0, 1.75f, -6.75f), new Vector3(3.2f, .5f, 4.6f), true, root, .44f);
            Box("Approach West Rail", new Vector3(-1.6f, 3.5f, -6.75f), new Vector3(.25f, 3, 4.6f), true, root);
            Box("Approach East Rail", new Vector3(1.6f, 3.5f, -6.75f), new Vector3(.25f, 3, 4.6f), true, root);
            AddReference(root, "WindowAnchor", new Vector3(5.7f, 3.8f, -15), Quaternion.Euler(0, -90, 0));
            AddReference(root, "WestPlanterAnchor", new Vector3(-4, 2, -14), Quaternion.identity);
            AddReference(root, "EastPlanterAnchor", new Vector3(4, 2, -12), Quaternion.identity);
            AddReference(root, "GateAnchor", new Vector3(0, 2, ExitPlane), Quaternion.identity);
            AddReference(root, "LogBenchAnchor", new Vector3(3.8f, 2, -16.8f), Quaternion.identity);

            var sign = new GameObject("Practice Exit Sign").AddComponent<TextMesh>();
            sign.transform.SetParent(root, false);
            sign.transform.position = new Vector3(0, 4.68f, -9.23f);
            sign.anchor = TextAnchor.MiddleCenter;
            sign.fontSize = 48;
            sign.characterSize = .08f;
            sign.color = Color.white;
            sign.text = "EXIT  /  TRAINING";
        }

        void BuildRooftops()
        {
            Transform root = new GameObject("Graybox Rooftops").transform;
            root.SetParent(transform, false);
            Box("Street Below", new Vector3(2, -10.15f, 11), new Vector3(30, .3f, 41), false, root, .28f);
            for (int i = 0; i < 6; i++)
                Box("Alley Stripe", new Vector3(0, -9.98f, 2 + i * 5), new Vector3(.14f, .03f, 1.5f), false, root, .52f);

            Rooftop(root, "Training", new Vector3(0, 2, -2), new Vector2(5, 5), .50f);
            Rooftop(root, "Relay", new Vector3(0, 0, 11), new Vector2(6, 6), .64f);
            Rooftop(root, "Records", new Vector3(6, -1.5f, 25), new Vector2(6, 7), .55f);
            firstStopLine = Box("Training Link Stop Line", new Vector3(0, 2.014f, -1.7f),
                new Vector3(2.4f, .025f, .16f), false, root, .7f);
            relayStopLine = Box("Relay Link Stop Line", new Vector3(0, .014f, 11f),
                new Vector3(2.4f, .025f, .16f), false, root, .7f);
            finalStopLine = Box("Records Link Stop Line", new Vector3(6, -1.486f, 26f),
                new Vector3(2.4f, .025f, .16f), false, root, .7f);
            firstStopLine.SetActive(false);
            relayStopLine.SetActive(false);
            finalStopLine.SetActive(false);
        }

        void Rooftop(Transform root, string name, Vector3 roof, Vector2 size, float shade)
        {
            Transform building = new GameObject($"{name} Building").transform;
            building.SetParent(root, false);
            building.position = roof;
            float height = roof.y + 10f;
            Box($"{name} Body", roof - Vector3.up * (height * .5f + .24f),
                new Vector3(size.x - .1f, height - .48f, size.y - .1f), false, building, shade);
            Box($"{name} Roof Edge", roof - Vector3.up * .24f,
                new Vector3(size.x + .04f, .42f, size.y + .04f), false, building, .28f);
            if (name == "Records")
                Box($"{name} Roof Deck", roof + Vector3.up * .006f,
                    new Vector3(size.x - .04f, .012f, size.y - .04f), false, building, .53f);
            if (name != "Training")
                Box($"{name} Landing Stripe", roof + new Vector3(0, .018f, -.5f * size.y + .28f),
                    new Vector3(size.x * .9f, .012f, .16f), false, building, .95f);
            for (int i = 1; i <= 3; i++)
            {
                float floor = roof.y - i * 1.65f;
                Box("Facade Window Band", new Vector3(roof.x, floor, roof.z - size.y * .5f),
                    new Vector3(size.x * .72f, .44f, .035f), false, building, .22f);
                Box("Side Window Band", new Vector3(roof.x - size.x * .5f, floor, roof.z),
                    new Vector3(.035f, .44f, size.y * .72f), false, building, .22f);
            }
            AddReference(building, $"{name}RoofArtAnchor", roof, Quaternion.identity);
            if (name == "Training") return;
            float signSide = name == "Relay" ? -1.65f : 1.9f;
            Vector3 signPosition = roof + new Vector3(signSide, 1.65f, size.y * .5f - .38f);
            Box($"{name} Sign Back", signPosition, new Vector3(2.55f, .57f, .15f), false, building, .22f);
            var label = new GameObject($"{name} Roof Label").AddComponent<TextMesh>();
            label.transform.SetParent(building, false);
            label.transform.position = signPosition - Vector3.forward * .09f;
            label.anchor = TextAnchor.MiddleCenter;
            label.fontSize = 46;
            label.characterSize = .065f;
            label.text = name == "Relay" ? "MAINTENANCE" : name.ToUpperInvariant();
            label.color = Color.white;
        }

        static void AddReference(Transform parent, string label, Vector3 position, Quaternion rotation)
        {
            Transform marker = new GameObject(label).transform;
            marker.SetParent(parent, false);
            marker.SetPositionAndRotation(position, rotation);
        }

        internal GameObject Box(string label, Vector3 position, Vector3 scale, bool solid, Transform parent = null,
            float shade = .67f)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label;
            box.transform.SetParent(parent ? parent : transform);
            box.transform.SetPositionAndRotation(position, Quaternion.identity);
            box.transform.localScale = scale;
            box.GetComponent<Collider>().enabled = solid;
            SetTint(box, new Color(shade, shade, shade));
            return box;
        }

        void SetTint(GameObject box, Color color)
        {
            grayboxColor.SetColor("_Color", color);
            box.GetComponent<Renderer>().SetPropertyBlock(grayboxColor);
        }

        internal void MakeSign(string text, Vector3 position, Transform parent)
        {
            var sign = new GameObject(text).AddComponent<TextMesh>();
            sign.transform.SetParent(parent, false);
            sign.transform.position = position;
            sign.anchor = TextAnchor.MiddleCenter;
            sign.fontSize = 46;
            sign.characterSize = .075f;
            sign.color = Color.white;
            sign.text = text;
        }

        void OnGUI()
        {
            string message = CurrentStage switch
            {
                Stage.StartRoom => RadioVisible
                    ? "녹지 구조실 · 무전을 들으며 이동하세요.   화면 [F10 / F11]"
                    : "녹지 구조실 · 안뜰에서 나갈 길을 살펴보세요.",
                Stage.Courtyard => "안뜰 · 창가와 화분 살피기 [F]  /  둘러보기 [클릭 후 마우스 이동] · 해제 [Esc]",
                Stage.Approach => practiceResult ?? "안전 통로 · [E]를 누르고 놓아 경고 시점을 연습할 수 있습니다.",
                Stage.FirstCrossing when crossing.HasTransferred => "갈아타기 성공. 중계기 옥상 위에서 [E]를 놓으세요.",
                Stage.FirstCrossing when crossing.State == DroneCrossing.LinkState.Released =>
                    "관성으로 이동 중. 두 번째 드론이 범위에 들어오면 [E]를 새로 누르세요.",
                Stage.FirstCrossing => "정지선에서 [E]로 연결하고 놓은 뒤, 옆에서 오는 드론으로 갈아타세요.",
                Stage.Relay when !crossing.HasTransferred => "연습 착지 완료. [R]로 돌아가 두 번째 드론으로 갈아타세요.",
                Stage.Relay when district.Unlocked => "잠금 해제. 차폐벽 뒤 중계기에서 [F]로 송신하세요.",
                Stage.Relay when district.NearLatch && !district.Prepared =>
                    "레버에 공구와 전력이 필요합니다. 공구함과 전력함을 찾아 [F]로 준비하세요.",
                Stage.Relay when district.NearLatch => district.MissedLatch
                    ? "놓는 시점을 놓쳤습니다. [E]로 곧바로 다시 시도하세요."
                    : "점검 레버 · [E]를 누르고 초록 구간에서 놓으세요.",
                Stage.Relay => "오래된 정비 구역 · 멈춘 환풍기를 찾으세요.",
                Stage.SecondCrossing => RadioLine(),
                Stage.DistrictRelays => $"촬영 · 중계기 {RelaysActivated}/4   {RadioLine()}  [F]",
                Stage.Notebook => "네 신호가 모였다. 기록실 노트북을 확인하세요.  [F]",
                Stage.FinalCrossing => "H-0841 확인. 정지 드론에 가까이 가서 [E]를 끝까지 누르세요.",
                Stage.Ending => "신호 역류  |  H-0842  |  녹지 창문 잠김",
                Stage.PublicComplete => "첫 전송 확인  |  공개 데모 완료",
                _ => ""
            };
            routeLabel ??= new GUIStyle(GUI.skin.box)
            {
                fontSize = 14,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter
            };
            if (!routeFont)
                routeFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, 16);
            if (routeFont) routeLabel.font = routeFont;
            float width = Mathf.Min(640, Screen.width - 36);
            if (CurrentStage == Stage.StartRoom)
            {
                string mode = IsPublicDemo ? "공개 도시 데모" : "촬영 모드";
                GUI.Box(new Rect(18, 18, width, 54), $"SIG:NA  |  {mode}  |  {DemoVersion}\n녹지 구조실", routeLabel);
            }
            GUI.Box(new Rect(18, 80, width, 46), message, routeLabel);
            bool captionVisible = captionUntil > Time.unscaledTime;
            if (captionVisible)
                GUI.Box(new Rect(18, 130, width, 46), spokenCaption, routeLabel);
            else if (messageUntil > Time.unscaledTime)
                GUI.Box(new Rect(18, 130, width, 46), temporaryMessage, routeLabel);
            if (CurrentStage != Stage.Ending)
                GUI.Box(new Rect(18, captionVisible || messageUntil > Time.unscaledTime ? 204 : 130, 170, 28),
                    "무전 다시 듣기 [T]", routeLabel);
            if (captionVisible && messageUntil > Time.unscaledTime)
                GUI.Box(new Rect(18, 238, width, 46), temporaryMessage, routeLabel);

            if (CurrentStage == Stage.Relay && district.NearLatch && !district.Unlocked)
                DrawTimingBar(district.LatchProgress, .65f / 1.25f, 1.05f / 1.25f);
            else if (CurrentStage == Stage.Approach && practiceHold > 0)
                DrawTimingBar(Mathf.Clamp01(practiceHold / crossing.HoldSeconds), DroneCrossing.WarningProgress, 1);
        }

        static void DrawTimingBar(float progress, float greenStart, float greenEnd)
        {
            const float width = 220;
            Color previous = GUI.color;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(18, 184, width, 14), Texture2D.whiteTexture);
            GUI.color = new Color(.25f, .8f, .55f);
            GUI.DrawTexture(new Rect(18 + width * greenStart, 184, width * (greenEnd - greenStart), 14), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(18 + width * progress, 182, 3, 18), Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
