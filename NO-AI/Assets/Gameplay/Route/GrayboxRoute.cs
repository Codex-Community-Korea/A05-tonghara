using UnityEngine;

namespace Signa
{
    [RequireComponent(typeof(DroneCrossing))]
    public sealed class GrayboxRoute : MonoBehaviour
    {
        public enum SessionMode { Public, Filming }
        public enum Stage { StartRoom, Courtyard, Intersection, Approach, FirstCrossing, Relay, SecondCrossing, DistrictRelays, Notebook, FinalCrossing, Ending, PublicComplete }

        [SerializeField] SessionMode playMode;
        [SerializeField] internal GameObject powerCabinetArt, airconArt, streetLampArt, roadBarrierArt;
        [SerializeField] internal Material pavementArt, brickArt, cedarArt;

        public static readonly Vector3 StartSpawn = CityLayout.Spawn;
        static readonly Vector3 SecondAnchor = CityLayout.District(new Vector3(0, 1.7f, 12.5f));
        static readonly Vector3 SecondVelocity = CityLayout.DistrictDirection(new Vector3(3, 0, 6));
        static readonly Vector3 NotebookMarker = CityLayout.District(new Vector3(6, -1.05f, 26f));
        static readonly Vector3 FinalAnchor = CityLayout.District(new Vector3(6, .2f, 27f));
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
        public const string DemoVersion = "FOREST R2/R5 0.8";

        public Stage CurrentStage { get; private set; }
        public bool CanLink => CurrentStage is Stage.FirstCrossing or Stage.SecondCrossing or Stage.FinalCrossing;
        public bool IsFinalAttempt => CurrentStage == Stage.FinalCrossing;

        void Awake()
        {
            crossing = GetComponent<DroneCrossing>();
            grayboxColor = new MaterialPropertyBlock();
            new ForestCityGeometry(this);
            BuildRooftops();
            district = new MaintenanceDistrict(this, !IsPublicDemo);
            var voice = new GameObject("Route voice");
            voice.transform.SetParent(transform, false);
            radio = voice.AddComponent<RouteRadio>();
            radio.Initialize(transform);
            Box("Graybox Second Landing", CityLayout.Records - Vector3.up * .25f, CityLayout.RecordsSize, true);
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
                Vector3 feet = crossing.FeetPosition;
                if (interacted || feet.z >= 3.5f) RadioVisible = false;
                if (OnFirstLanding())
                {
                    CurrentStage = Stage.Relay;
                    ReplayRadio();
                }
                else if (CityLayout.OnRoof(feet, CityLayout.Training, CityLayout.TrainingSize) ||
                         (CurrentStage == Stage.FirstCrossing && crossing.State != DroneCrossing.LinkState.Ready))
                    CurrentStage = Stage.FirstCrossing;
                else if (feet.z < 3.5f)
                    CurrentStage = Stage.StartRoom;
                else if (feet.z < 15.7f)
                    CurrentStage = Stage.Courtyard;
                else if (feet.y < .8f && feet.x < 5.5f)
                    CurrentStage = Stage.Intersection;
                else
                    CurrentStage = Stage.Approach;
                ReadPractice(held, dt);
                if (CurrentStage == Stage.Courtyard && interacted)
                {
                    if (Vector3.Distance(feet, new Vector3(1.7f, 0, 4.5f)) < 1.6f)
                        Signal("창턱에 물을 주던 컵이 놓여 있다. 안뜰에서 지낸 흔적이 아직 남아 있다.");
                    else if (Vector3.Distance(feet, new Vector3(-2.3f, 0, 5.7f)) < 1.7f)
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

        const string Opening = "옹벽이 끝나면 길이 십자로 만나요. 셔터 있는 상가 뒤 골목과 밖에 붙은 철계단이 같은 지붕으로 올라가요.";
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
                Stage.StartRoom or Stage.Courtyard or Stage.Intersection or Stage.Approach or Stage.FirstCrossing => "Opening",
                Stage.Relay => "Maintenance",
                Stage.SecondCrossing => "Crossing",
                Stage.PublicComplete => "Confirmed",
                _ => ""
            };
            Caption(RadioLine(), key.Length > 0 ? radio.Broadcast(key) : 0);
        }

        string RadioLine() => CurrentStage switch
        {
            Stage.StartRoom or Stage.Courtyard or Stage.Intersection or Stage.Approach or Stage.FirstCrossing => Opening,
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

        bool OnFirstLanding() => crossing.IsGrounded &&
            CityLayout.OnRoof(crossing.FeetPosition, CityLayout.FirstRoof, CityLayout.FirstRoofSize);

        bool OnSecondLanding() => crossing.IsGrounded &&
            CityLayout.OnRoof(crossing.FeetPosition, CityLayout.Records, CityLayout.RecordsSize);

        bool Near(Vector3 marker, float radius) =>
            crossing.IsGrounded && Vector3.Distance(crossing.FeetPosition, marker) <= radius;

        void BuildRooftops()
        {
            Transform root = new GameObject("Graybox Rooftops").transform;
            root.SetParent(transform, false);
            Box("Street Below", new Vector3(23, -11.15f, 41), new Vector3(52, .3f, 39), false, root, .28f);
            for (int i = 0; i < 6; i++)
                Box("Alley Stripe", new Vector3(10 + i * 6, -10.98f, 39), new Vector3(.14f, .03f, 1.5f), false, root, .52f);

            Rooftop(root, "Training", CityLayout.Training, new Vector2(6, 6), .50f);
            Rooftop(root, "Relay", CityLayout.FirstRoof, new Vector2(7, 7), .64f);
            Rooftop(root, "Records", CityLayout.Records, new Vector2(7, 6), .55f);
            firstStopLine = Box("Training Link Stop Line", new Vector3(13, 6.014f, 32),
                new Vector3(2.4f, .025f, .16f), false, root, .7f);
            relayStopLine = Box("Relay Link Stop Line", CityLayout.District(new Vector3(0, .014f, 11f)),
                new Vector3(.16f, .025f, 2.4f), false, root, .7f);
            finalStopLine = Box("Records Link Stop Line", CityLayout.District(new Vector3(6, -1.486f, 26f)),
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

        internal static void AddReference(Transform parent, string label, Vector3 position, Quaternion rotation)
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

        internal void SetTint(GameObject box, Color color)
        {
            grayboxColor.SetColor("_Color", color);
            box.GetComponent<Renderer>().SetPropertyBlock(grayboxColor);
        }

        internal void MakeSign(string text, Vector3 position, Transform parent, float yaw = 0)
        {
            var sign = new GameObject(text).AddComponent<TextMesh>();
            sign.transform.SetParent(parent, false);
            sign.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            sign.anchor = TextAnchor.MiddleCenter;
            sign.fontSize = 46;
            sign.characterSize = .075f;
            sign.color = Color.white;
            sign.text = text;
        }

        internal bool PlaceUrbanProp(GameObject prefab, string label, Vector3 ground, float yaw, float height, Transform parent)
        {
            if (!prefab) return false;
            Transform pivot = new GameObject(label).transform;
            pivot.SetParent(parent, false);
            pivot.SetPositionAndRotation(ground, Quaternion.Euler(0, yaw, 0));
            GameObject instance = Instantiate(prefab, pivot, false);
            foreach (Collider collider in instance.GetComponentsInChildren<Collider>())
                collider.enabled = false;
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return false;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            if (bounds.size.y < .001f) return false;
            pivot.localScale = Vector3.one * (height / bounds.size.y);
            bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers)
                bounds.Encapsulate(renderer.bounds);
            pivot.position += ground - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            return true;
        }

        internal static void ApplyUrbanSurface(GameObject target, Material material, float across, float depth)
        {
            if (!material) return;
            var renderer = target.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            var tiling = new MaterialPropertyBlock();
            tiling.SetVector("_MainTex_ST", new Vector4(across, depth, 0, 0));
            tiling.SetVector("_BumpMap_ST", new Vector4(across, depth, 0, 0));
            renderer.SetPropertyBlock(tiling);
        }

        void OnGUI()
        {
            string message = CurrentStage switch
            {
                Stage.StartRoom => RadioVisible
                    ? "숲 구조 쉼터 · 무전을 들으며 이동하세요.   화면 [F10 / F11]"
                    : "숲 구조 쉼터 · 옹벽을 따라 나갈 길을 살펴보세요.",
                Stage.Courtyard => "숲길 · 통나무와 장작 살피기 [F]  /  시점 [클릭 후 마우스 이동]  /  해제 [Esc]",
                Stage.Intersection => "시장 교차로 · 짐 싣는 골목과 외벽 계단이 같은 지붕으로 이어집니다.",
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
                GUI.Box(new Rect(18, 18, width, 54), $"SIG:NA  |  {mode}  |  {DemoVersion}\n숲 구조 쉼터", routeLabel);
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
