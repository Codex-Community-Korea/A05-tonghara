using UnityEngine;

namespace Signa
{
    [RequireComponent(typeof(DroneCrossing))]
    public sealed partial class GrayboxRoute : MonoBehaviour
    {
        public enum SessionMode { Public, Filming }
        public enum Stage { StartRoom, Courtyard, Intersection, Approach, FirstCrossing, Relay, SecondCrossing, DistrictRelays, Notebook, FinalCrossing, Ending, PublicComplete }

        [SerializeField] SessionMode playMode;
        [SerializeField] internal GameObject powerCabinetArt, airconArt, streetLampArt, roadBarrierArt;
        [SerializeField] internal Material pavementArt, brickArt, cedarArt;

        public static readonly Vector3 StartSpawn = CityLayout.Spawn;
        static readonly Vector3 SecondAnchor = CityLayout.District(new Vector3(0, 1.7f, 12.5f));
        static readonly Vector3 SecondVelocity = Vector3.ProjectOnPlane(CityLayout.Records - SecondAnchor,Vector3.up) / 1.94f;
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
        readonly Signa.Visual.RouteHud hud = new Signa.Visual.RouteHud();
        bool gladeHeard;
        static readonly Vector3 GladeRadio = new(-7.38f, .35f, 13.435f);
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
        public const string DemoVersion = "SIGNAL R16";

        enum SafePoint { Cabin, Trail, Glen, Passage, Junction, Roof, Maintenance, Records }
        SafePoint safePoint;
        bool helpPinned, helpDismissed;
        float helpOpacity = 1f;
        bool MaintenanceAccess => crossing.HasTransferred || safePoint == SafePoint.Maintenance;

        void Update()
        {
            if ((crossing.FeetPosition - StartSpawn).sqrMagnitude > .42f) helpDismissed = true;
            bool opening = !helpDismissed && CurrentStage == Stage.StartRoom && Time.timeSinceLevelLoad < 7f;
            if (Input.GetKeyDown(KeyCode.H))
            {
                helpPinned = !(helpPinned || opening);
                helpDismissed = true;
                opening = false;
            }
            helpOpacity = Mathf.MoveTowards(helpOpacity, helpPinned || opening ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        }

        void Save(SafePoint next, Vector3 feet, string place)
        {
            if (next <= safePoint || !crossing.IsGrounded) return;
            safePoint = next;
            crossing.SetCheckpoint(feet);
            temporaryMessage = "경유지 저장  ·  " + place;
            messageUntil = Time.unscaledTime + 1.65f;
        }

        public Stage CurrentStage { get; private set; }
        public bool AtLever => CurrentStage==Stage.Relay && district!=null && district.NearLatch;
        public bool PatrolLeg => IsPublicDemo && CurrentStage==Stage.SecondCrossing;
        public bool CanLink => !PatrolLeg && CurrentStage is (Stage.FirstCrossing or Stage.SecondCrossing or Stage.FinalCrossing);
        public bool IsFinalAttempt => CurrentStage == Stage.FinalCrossing;

        void Awake()
        {
            crossing = GetComponent<DroneCrossing>();
            grayboxColor = new MaterialPropertyBlock();
            new ForestCityGeometry(this);
            BuildRooftops();
            gameObject.AddComponent<Signa.Visual.HollowTrail>();
            gameObject.AddComponent<Signa.Visual.HiddenWicket>();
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
        static readonly string[] introKeys = { "Opening", "Identity", "MarketCall", "FindUs", "Eyes" };
        static readonly string[] introLines = { Opening, "저는 아이리스 마이아예요.", "시장에 사람들이 갇혀 있어요.",
            "중계기를 켜면 우릴 찾을 수 있어요.", "AI가 사람들의 눈으로 보고 있어요." };
        int introIndex;
        float introWait;
        void Start() => ReplayRadio();

        void PlayIntro(int index)
        {
            introIndex = index;
            float length = radio.Broadcast(introKeys[index]);
            introWait = length + .22f;
            Caption(introLines[index], introWait);
        }
        void OnDestroy()
        {
            hud.Dispose();
            if (signalGlow) Destroy(signalGlow);
            if (roadMark) Destroy(roadMark);
            if (ochre) Destroy(ochre);
        }

        // Advance after movement so relay and notebook checks use the current grounding result.
        public void Advance(bool interacted, bool held = false, bool replayRadio = false, float dt = 0)
        {
            if (!replayRadio && CurrentStage == Stage.PublicComplete && radio.CurrentClip && radio.CurrentClip.name == "EchoOK" && !radio.IsVoicePlaying) ReplayRadio();
            if (!replayRadio && CurrentStage <= Stage.Courtyard && introIndex + 1 < introKeys.Length &&
                (introWait -= dt) <= 0) PlayIntro(introIndex + 1);
            if (replayRadio && AtEcho && echoArmed) radio.Broadcast("EchoScan");
            else if (replayRadio) ReplayRadio();
            if (CurrentStage <= Stage.FirstCrossing)
            {
                Vector3 feet = crossing.FeetPosition;
                if (interacted || feet.z >= 3.5f) RadioVisible = false;
                if (OnFirstLanding())
                {
                    CurrentStage = Stage.Relay;
                    // A practice landing must still retry from the launch line.
                    if (crossing.HasTransferred)
                        Save(SafePoint.Maintenance, CityLayout.FirstRoof + Vector3.up * .08f, "정비 구역");
                }
                else if (CityLayout.OnRoof(feet, CityLayout.Training, CityLayout.TrainingSize) ||
                         (CurrentStage == Stage.FirstCrossing && crossing.State != DroneCrossing.LinkState.Ready))
                    CurrentStage = Stage.FirstCrossing;
                else if (feet.z < 3.5f && feet.x > -6f)
                    CurrentStage = Stage.StartRoom;
                else if (feet.z < 15.7f || CityLayout.InHollow(feet))
                    CurrentStage = Stage.Courtyard;
                else if (feet.y < .8f && feet.x < 5.5f)
                    CurrentStage = Stage.Intersection;
                else
                    CurrentStage = Stage.Approach;
                if (CurrentStage == Stage.FirstCrossing && crossing.State == DroneCrossing.LinkState.Ready &&
                    CityLayout.OnRoof(feet, CityLayout.Training, CityLayout.TrainingSize))
                    Save(SafePoint.Roof, CityLayout.TrainingStop, "시장 옥상");
                else if (CurrentStage == Stage.Courtyard && feet.x < -10.72f && feet.x > -17 && feet.z > 17f)
                    Save(SafePoint.Passage, new Vector3(-14, .08f, 19.08f), "시장 샛문");
                else if (CurrentStage == Stage.Courtyard && feet.x < -20f && feet.z >= 11f)
                    Save(SafePoint.Glen, new Vector3(-24, .08f, 12.8f), "숲속 빈터");
                else if (feet.x > -5.5f && feet.z >= 17f && feet.y < .4f && CurrentStage == Stage.Intersection)
                    Save(SafePoint.Junction, new Vector3(-3, .08f, 19), "시장 입구");
                else if (feet.z >= 8f && CurrentStage == Stage.Courtyard)
                    Save(SafePoint.Trail, new Vector3(-3, .08f, 8), "숲길");
                if (CurrentStage == Stage.Courtyard && interacted)
                {
                    if (Near(GladeRadio, 1.65f))
                    {
                        gladeHeard = true;
                        Signal("남겨진 녹음  ·  “경고가 뜨면 손을 떼. 푸른 불이 가까워지면 다시 잡아.”");
                    }
                    else if (Vector3.Distance(feet, new Vector3(1.7f, 0, 4.5f)) < 1.6f)
                        Signal("창턱에 물을 주던 컵이 놓여 있다. 안뜰에서 지낸 흔적이 아직 남아 있다.");
                    else if (Vector3.Distance(feet, new Vector3(-2.3f, 0, 5.7f)) < 1.7f)
                        Signal("화분 곁에 정비 근무표가 끼워져 있다. 마지막 줄에 환풍기 점검이 적혀 있다.");
                }
            }
            else if (CurrentStage == Stage.Relay)
            {
                if (MaintenanceAccess)
                {
                    district.ReadLatch(held, dt, crossing.FeetPosition, crossing.IsGrounded);
                    var preparation = district.Prepare(crossing.FeetPosition, crossing.IsGrounded);
                    if (preparation == MaintenanceDistrict.Preparation.Power)
                        Signal("전력 연결  ·  환풍기 레버로 이동");
                    if (interacted && Near(MaintenanceDistrict.FirstRelayPosition, 1.35f))
                    {
                        if (district.Unlocked) ActivateFirstRelay();
                        else Signal(district.Prepared ? "무전 · 환풍기 아래 레버를 먼저 풀어 주세요." : "무전 · 위층 전력함에 가까이 가세요.");
                    }
                }
                else if (interacted)
                    Signal("무전 · 두 번째 드론까지 갈아타세요. R로 다시 시도할 수 있어요.");
            }
            else if (CurrentStage == Stage.SecondCrossing && (PatrolLeg ? OnRecordsDeck() : secondFlightReleased && OnSecondLanding()))
            {
                CurrentStage = Stage.DistrictRelays;
                Save(SafePoint.Records, CityLayout.Records + Vector3.up * .08f, "기록동");
                if(IsPublicDemo)ReplayRadio();
            }
            else if (CurrentStage == Stage.DistrictRelays && IsPublicDemo)
                ReadEcho(interacted, held, dt);
            else if (CurrentStage == Stage.DistrictRelays && (RelaysActivated < 3 || interacted) &&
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

            crossing.PreviewTransfer(CurrentStage == Stage.FirstCrossing);
            bool readyInRange = crossing.State == DroneCrossing.LinkState.Ready && crossing.IsInLinkRange;
            UpdateStopLine(firstStopLine, Stage.FirstCrossing, readyInRange);
            UpdateStopLine(relayStopLine, Stage.SecondCrossing, readyInRange);
            UpdateStopLine(finalStopLine, Stage.FinalCrossing, readyInRange);
        }

        static readonly Vector3 EchoPoint = CityLayout.District(new Vector3(9.85f,-1.42f,31.5f));
        internal bool AtEcho => IsPublicDemo && CurrentStage == Stage.DistrictRelays && Near(EchoPoint, .88f) && crossing.FeetPosition.x>EchoPoint.x-.52f;
        bool echoArmed, echoWait;
        int echoCount;
        float echoTime;

        void ResetEcho()
        {
            echoArmed = echoWait = false;
            echoCount = 0;
            echoTime = 0;
        }

        void ReadEcho(bool scan, bool held, float dt)
        {
            if (!AtEcho) { ResetEcho(); return; }
            if (!echoArmed)
            {
                if (!scan) return;
                echoArmed = true;
                echoWait = held;
                captionUntil = 0;
                radio.Broadcast("EchoScan");
                Signal("수신 패턴   ·   짧게, 짧게, 길게. 같은 리듬으로 응답하세요.");
                return;
            }
            if (echoWait) { echoWait = held; return; }
            if (held) { echoTime += dt; return; }
            if (echoTime <= 0) return;
            bool matched = echoCount < 2 ? echoTime <= .45f : echoTime >= .65f;
            echoTime = 0;
            if (!matched)
            {
                echoCount = 0;
                radio.Broadcast("EchoMiss");
                Signal("주파수 불일치   ·   짧게 두 번부터 다시 시작");
                return;
            }
            if (++echoCount < 3)
            {
                Signal(echoCount == 1 ? "첫 박자 일치   ·   한 번 더 짧게" : "두 박자 일치   ·   마지막은 길게");
                return;
            }
            radio.Broadcast("EchoOK");
            crossing.SetCheckpoint(EchoPoint);
            RelaysActivated = 2;
            CurrentStage = Stage.PublicComplete;
            Signal(RadioLine());
        }

        void ActivateFirstRelay()
        {
            if (!IsPublicDemo && !crossing.TrySetDronePath(SecondAnchor, SecondVelocity)) return;
            RelaysActivated = 1;
            crossing.SetCheckpoint(MaintenanceDistrict.FirstRelayCheckpoint);
            relayMarker.transform.localScale = new Vector3(.65f, .35f, .65f);
            district.OpenShortcut();
            CurrentStage = Stage.SecondCrossing;
            WakeMarket();
        }

        const string Opening = "여보세요? 제 목소리 들려요?";
        const string Confirmation = "감시망 차단   /   10초";

        void Signal(string message)
        {
            temporaryMessage = message;
            messageUntil = Time.unscaledTime + 3.5f;
        }

        void Caption(string message, float duration)
        {
            if (duration <= 0)
            {
                Signal(message);
                return;
            }
            spokenCaption = "IRIS MAIA · " + message;
            captionUntil = Time.unscaledTime + duration;
        }

        void ReplayRadio()
        {
            if (CurrentStage <= Stage.Courtyard) { PlayIntro(0); return; }
            string key = CurrentStage switch
            {
                Stage.Intersection or Stage.Approach => "Crowd",
                Stage.FirstCrossing => "Handoff",
                Stage.Relay => district.Unlocked ? "Signal" : district.Prepared ? "Release" : "Power",
                Stage.SecondCrossing => IsPublicDemo ? "Crossing" : "FilmCrossing",
                Stage.DistrictRelays when IsPublicDemo => "TowerHint",
                Stage.PublicComplete => "Finished",
                _ => ""
            };
            Caption(RadioLine(), key.Length > 0 ? radio.Broadcast(key) : 0);
        }

        string RadioLine() => CurrentStage switch
        {
            Stage.StartRoom or Stage.Courtyard => Opening,
            Stage.Intersection or Stage.Approach => "다들 멈추면 같이 멈춰요. 안 그러면 들켜요.",
            Stage.FirstCrossing => "경고가 뜨면 줄을 놓으세요. 다음 드론이 닿으면 다시 잡아요.",
            Stage.Relay => district.Unlocked ? "차폐벽 뒤에 중계기가 있어요. 거기서 신호를 보내 주세요." : district.Prepared ? "환풍기 아래 레버를 당겨요. 초록불이 켜지면 놓으세요." : "위층에 빛나는 전력함이 보여요? 가까이 가세요.",
            Stage.SecondCrossing when !IsPublicDemo => "지붕이 한 층 낮은 쪽으로 비스듬히 건너요. 착지하면 왼쪽 설비부터 살펴봐요.",
            Stage.SecondCrossing => "두 번째 신호는 기록동 옥상 부근이에요. 순찰 드론에 줄을 거세요.",
            Stage.DistrictRelays when IsPublicDemo => "신호가 가까워요. 옥상 부근을 살펴보세요.",
            Stage.DistrictRelays when RelaysActivated == 1 => "왼쪽 단말을 지나면 신호가 잡혀요.",
            Stage.DistrictRelays when RelaysActivated == 2 => "기록동 바깥 계단을 내려가요. 골목이 꺾이는 곳 가로등 아래예요.",
            Stage.DistrictRelays => "골목 끝 계단이나 가까운 벽 옆 계단으로 올라가면 환기탑이 보여요.",
            Stage.Notebook or Stage.FinalCrossing => "이제 기록실에서 아까 들었던 숨소리를 찾아봐요.",
            Stage.PublicComplete => "제발, 여기서 꺼내 주세요.",
            _ => ""
        };

        void UpdateStopLine(GameObject line, Stage stage, bool readyInRange)
        {
            bool active = CurrentStage == stage && !PatrolLeg;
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
            messageUntil = 0;
            district.ResetInput();
            ResetEcho();
            radio.SilenceNotebook();
            secondFlightReleased = false;
            if (CurrentStage == Stage.PublicComplete) return;
            if (RelaysActivated == 0)
            {
                CurrentStage = safePoint switch
                {
                    SafePoint.Maintenance => Stage.Relay,
                    SafePoint.Roof => Stage.FirstCrossing,
                    SafePoint.Junction => Stage.Intersection,
                    SafePoint.Trail or SafePoint.Glen or SafePoint.Passage => Stage.Courtyard,
                    _ => Stage.StartRoom
                };
                return;
            }
            crossing.SetFinalArmed(false);
            if(!IsPublicDemo) crossing.TrySetDronePath(SecondAnchor, SecondVelocity);
            notebookMarker.transform.localScale = new Vector3(.85f, .25f, .65f);
            CurrentStage = RelaysActivated switch
            {
                1 when safePoint == SafePoint.Records => Stage.DistrictRelays,
                1 => Stage.SecondCrossing,
                4 => Stage.Notebook,
                _ => Stage.DistrictRelays
            };
        }

        bool OnFirstLanding() => crossing.IsGrounded &&
            CityLayout.OnRoof(crossing.FeetPosition, CityLayout.FirstRoof, CityLayout.FirstRoofSize);

        bool OnRecordsDeck()
        {
            if (!crossing.IsGrounded) return false;
            Vector3 d=crossing.FeetPosition-CityLayout.Records;
            // Accept the gallery and the tower landing as well as the main roof.
            return Mathf.Abs(d.y)<.38f && ((Mathf.Abs(d.x)<3.85f && d.z>=-3.35f && d.z<=3.35f+CityLayout.Gallery)
                || (d.x>=1.4f && d.x<=7.3f && d.z>=2.5f+CityLayout.Gallery && d.z<=4.8f+CityLayout.Gallery));
        }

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
                new Vector3(size.x, height - .48f, size.y), true, building, shade);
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

        // One objective, one input and one radio caption. Gameplay owns all timing.
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !crossing) return;
            if(InCloseUp){hud.DrawThought(thought,gesture);return;}
            if (crossing.TryGetComponent<QuietStreet>(out var crowd) && crowd.Pursuit) return;
            if (crossing.TryGetComponent<SkyDistrict>(out var sky) && sky.Flying) return;
            string area = "", goal = "", key = "", action = "";
            float progress = -1f;
            bool danger = false, latch = false;
            string caption = captionUntil > Time.unscaledTime ? spokenCaption : null;
            string notice = messageUntil > Time.unscaledTime ? temporaryMessage : null;
            void Hint(string title, string input = "", string verb = "")
            {
                goal = title;
                key = input;
                action = verb;
            }
            void ReceiverHint()
            {
                progress = Mathf.Clamp01(crossing.Progress * crossing.HoldSeconds / 1.03f);
                danger = crossing.CanDismount;
                Hint("중계동 착지", "E",
                    danger ? "지금 놓기" : "올라갈 때까지 잡기");
            }
            void GrabHint()
            {
                if (crossing.ReceivingMissed) Hint("두 번째 드론이 지나갔어요", "R", "다시 시도");
                else if (crossing.HandoffInRange)
                    Hint("두 번째 드론 잡기", "E", crossing.MustReleaseLinkKey ? "놓고 즉시 다시 누르기" : "지금 다시 누르기");
                else Hint("두 번째 드론 접근 중");
            }
            switch (CurrentStage)
            {
                case Stage.StartRoom:
                    area = IsPublicDemo ? "SIG:NA   /   숲속 쉼터" : "SIG:NA   /   촬영 모드";
                    Hint("오두막 밖으로 나가기", "WASD", "이동");
                    break;
                case Stage.Courtyard:
                    area = "숲길";
                    if (Near(GladeRadio, 1.65f))
                        Hint("버려진 무전기", "F", gladeHeard ? "다시 듣기" : "녹음 듣기");
                    else if (crossing.FeetPosition.x < -10.72f && crossing.FeetPosition.z > 16.5f)
                        Hint("담장 틈으로 시장에 들어가기");
                    else if (crossing.FeetPosition.x < -17.2f)
                        Hint("숲 너머 돌담의 샛문 찾기");
                    else if (crossing.FeetPosition.x < -4.5f)
                        Hint("흙길을 따라 빈터로 가기");
                    else if (Vector3.Distance(crossing.FeetPosition, new Vector3(1.7f, 0, 4.5f)) < 1.6f ||
                             Vector3.Distance(crossing.FeetPosition, new Vector3(-2.3f, 0, 5.7f)) < 1.7f)
                        Hint("숲길로 나가기", "F", "주변 살펴보기");
                    else Hint("왼쪽으로 굽은 숲길 따라가기", "Shift", "누른 채 달리기");
                    break;
                case Stage.Intersection:
                    area = "시장 교차로";
                    if (crossing.FeetPosition.x < -4.6f) Hint("금빛 길을 따라 철계단으로");
                    else if (crossing.FeetPosition.x < -.65f && crossing.FeetPosition.z < 21f)
                        Hint("사람들 너머 철계단으로 가기");
                    else Hint("시장 철계단으로 가기");
                    break;
                case Stage.Approach:
                    area = "시장 상가";
                    if (crossing.FeetPosition.x > 14.4f || crossing.FeetPosition.x > 8f && crossing.FeetPosition.y < .5f) Hint("뒷골목 경사로로 올라가기");
                    else Hint("철계단을 따라 옥상으로 가기");
                    break;
                case Stage.SecondCrossing when IsPublicDemo:
                    area="두 번째 신호   /   기록동 옥상 부근";
                    Hint("순찰 드론을 조준하세요", "E", "길게 눌러 매달리기  ·  WASD 방향  ·  Space 도약");
                    break;
                case Stage.FirstCrossing:
                case Stage.SecondCrossing:
                case Stage.FinalCrossing:
                    bool first = CurrentStage == Stage.FirstCrossing;
                    area = first ? "시장 옥상" : IsFinalAttempt ? "기록실   /   H-0841" : "중계동";
                    if (crossing.State != DroneCrossing.LinkState.Ready) notice = null;
                    string target = first ? "첫 드론에 연결하기" : IsFinalAttempt ? "마지막 신호 보내기" : "기록동으로 건너가기";
                    switch (crossing.State)
                    {
                        case DroneCrossing.LinkState.Recalled:
                            danger = true;
                            Hint("드론에 회수됐어요", "R", "다시 시도");
                            break;
                        case DroneCrossing.LinkState.Linked:
                            progress = crossing.Progress;
                            danger = !IsFinalAttempt && progress >= DroneCrossing.WarningProgress;
                            if (IsFinalAttempt) Hint(target, "E", "끝까지 누르기");
                            else if (first && crossing.HasTransferred) ReceiverHint();
                            else if (first) Hint("두 번째 드론으로 갈아타기", "E", danger ? "지금 놓기" : "경고가 뜨면 놓기");
                            else Hint(target, "E", danger ? "지금 놓기" : "낮은 지붕 위에서 놓기");
                            break;
                        case DroneCrossing.LinkState.Released:
                            if (first && !crossing.HasTransferred) GrabHint();
                            else Hint(IsFinalAttempt ? "다시 연결하기" : "착지 중");
                            break;
                        default:
                            if (!crossing.IsInLinkRange) Hint(target, "WASD", "드론 아래 원 안으로 이동");
                            else Hint(target, "E", crossing.MustReleaseLinkKey ? "놓고 다시 누르기" : "길게 누르기");
                            break;
                    }
                    break;
                case Stage.Relay:
                    area = !MaintenanceAccess ? "중계동" : district.Unlocked ? "중계동   /   3 · 3" :
                        district.Prepared ? "중계동   /   2 · 3" : "중계동   /   1 · 3";
                    if (!MaintenanceAccess) Hint("두 번째 드론으로 갈아타야 해요", "R", "다시 시도");
                    else if (district.Unlocked)
                    {
                        if (Near(MaintenanceDistrict.FirstRelayPosition, 1.35f)) Hint("중계기 복구하기", "F", "신호 보내기");
                        else Hint("차폐벽 옆을 돌아 중계기로 가기");
                    }
                    else if (district.Prepared && district.NearLatch)
                    {
                        progress = district.LatchProgress;
                        latch = true;
                        danger = progress > .84f;
                        Hint("점검 레버 풀기", "E", district.LatchWindow ? "지금 놓기" : danger ? "놓고 다시 시도" : "누르다가 초록 구간에서 놓기");
                        notice = district.MissedLatch ? "타이밍을 놓쳤어요. 다시 시도할 수 있어요." : null;
                    }
                    else if (district.Prepared) Hint("환풍기 아래 레버로 가기");
                    else Hint("위층 전력함 옆을 지나가기");
                    break;
                case Stage.DistrictRelays when IsPublicDemo:
                    area = "기록동   /   숨은 주파수";
                    if (!AtEcho) Hint("옥상 부근에서 신호 찾기", "T", "무전 다시 듣기");
                    else if (!echoArmed) Hint("숨은 수신기 조사하기", "F", "주파수 확인");
                    else
                    {
                        Hint($"짧게 · 짧게 · 길게    {echoCount}/3", "E",
                            echoCount < 2 ? "0.45초 안에 놓기" : echoTime >= .65f ? "지금 놓기" : "0.65초 이상 누르기");
                        progress = Mathf.Clamp01(echoTime / (echoCount < 2 ? .45f : .65f));
                        danger = echoCount < 2 && echoTime > .45f;
                    }
                    break;
                case Stage.DistrictRelays:
                    area = $"기록동   /   {RelaysActivated + 1} · 4";
                    if (RelaysActivated == 1) Hint("왼쪽 단말에 가까이 가기");
                    else if (RelaysActivated == 2) Hint("통로 끝 계단을 내려가 가로등 지나기");
                    else if (Near(MaintenanceDistrict.FilmingCheckpoints[2], 1.25f)) Hint("환기탑 복구하기", "F", "신호 보내기");
                    else Hint("계단 위 환기탑으로 가기");
                    break;
                case Stage.Notebook:
                    area = "기록동   /   4 · 4";
                    if (Near(NotebookMarker, 2f)) Hint("노트북 확인하기", "F", "기록 열기");
                    else Hint("기록실로 돌아가기");
                    break;
                case Stage.Ending:
                    area = "H-0842";
                    Hint("신호 역류   ·   창문 잠김", "R", "다시 시도");
                    notice = caption = null;
                    break;
                case Stage.PublicComplete:
                    area = "SIG:NA   /   공개 데모 완료";
                    Hint("두 번째 중계기 가동   /   구조 요청 수신", "T", "응답 다시 듣기");
                    notice = null;
                    break;
            }
            if (crowd && crowd.MarketActive)
            {
                caption = null;
                if (crowd.Frozen || crowd.StopCue > .08f || crowd.Alarm > .15f)
                {
                    notice = null;
                    danger = true;
                    progress = crowd.Frozen ? -1f : Mathf.Max(crowd.StopCue,crowd.Alarm);
                    if (crowd.Frozen) Hint(crowd.Staring ? "모두가 돌아봤어요" : "다시 걸을 때까지 멈추기","WASD","손 떼기");
                    else if (crowd.StopCue > .08f) Hint("발소리가 끊기기 전에 멈추기","WASD","손 떼기");
                    else Hint(crowd.DroneSeen ? "드론 아래 빈 원으로 피하기" : "시선 밖으로 걷기","Shift","손 떼기");
                }
                else if (notice == null) notice = "군중과 함께 걷고 멈추세요";
            }
            hud.Draw(area,goal,key,action,caption,notice,progress,danger,latch);
            if (helpOpacity > .001f) hud.DrawControls(helpOpacity);
            else DrawDirection();
        }
    }
}
