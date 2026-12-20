using System;
using UnityEngine;

namespace Signa
{
    public sealed partial class DroneCrossing : MonoBehaviour
    {
        public enum LinkState { Ready, Linked, Released, Recalled, FinalLinked }
        public const float WarningProgress = .75f;
        public const float LinkReach = 2.2f;

        [SerializeField, Min(.01f)] float holdSeconds = 2f;
        [SerializeField] GameObject worldArt;
        [SerializeField] GameObject droneSkin;
        public float HoldSeconds => Mathf.Max(.01f, holdSeconds);
        public LinkState State { get; private set; }
        public float Progress { get; private set; }
        public Transform Hand { get; private set; }
        public Transform DroneAnchor { get; private set; }
        public Vector3 Velocity { get; private set; }
        public bool IsGrounded => player.isGrounded;
        public Vector3 FeetPosition => player.transform.position;
        public float LinkDistance => Vector3.Distance(DroneAnchor.position, Hand.position);
        public bool IsInLinkRange => LinkDistance <= LinkReach;
        public bool MustReleaseLinkKey => needsRelease;
        public float StandingHandHeight => Hand.localPosition.y + player.skinWidth;
        public bool HasTransferred { get; private set; }
        public bool HandoffInRange => handoff != null && handoff.IsReachable(Hand.position);
        public bool ScannerTracking => handoff?.IsTracking ?? false;
        public event Action<LinkState> StateChanged;
        public event Action Retried;

        static readonly Vector3 DefaultSpawn = CityLayout.TrainingStop;
        Vector3 checkpoint = DefaultSpawn;
        Vector3 droneStart = CityLayout.FirstAnchor;
        Vector3 droneVelocity = CityLayout.FirstVelocity;
        CharacterController player;
        SkyDistrict sky;
        public SkyDistrict Sky => sky;
        Camera view;
        Signa.Visual.SignaCamera cameraRig;
        GrayboxRoute route;
        Transform primaryAnchor;
        RooftopTransfer handoff;
        double linkedSeconds;
        float trip;
        public const float WalkSpeed = 4f, RunSpeed = 6.6f;
        float runBlend;
        bool needsRelease;
        bool finalArmed;

        Vector3 launchOffset;

        // The winch pays out after the parapet, then reels the harness back in
        // before the receiver's approach. Position and release velocity share
        // one time base, independent of render frame rate.
        Vector3 SwingOffset(float t, out Vector3 tangent)
        {
            const float lip = .405f, bottom = .765f, recover = 1.285f;
            Vector3 along = droneVelocity.normalized;
            Vector3 trail = -1.36f * along;
            if (t < lip)
            {
                // Catch up continuously from any eligible point in the launch circle.
                float u = t / lip;
                Vector3 start = new Vector3(launchOffset.x, 0, launchOffset.z);
                Vector3 delta = trail - start;
                float rise = Mathf.Min(t / .28f, 1f);
                tangent = delta * (6f*u*(1f-u)/lip) - droneVelocity * ((1f-u)*(1f-3f*u))
                    - Vector3.up * (launchOffset.y * 6f*rise*(1f-rise)/.28f);
                return start + delta*(u*u*(3f-2f*u)) - droneVelocity*(t*(1f-u)*(1f-u))
                    + Vector3.up * (launchOffset.y*(1f-rise)*(1f-rise)*(1f+2f*rise));
            }
            if (t >= recover) { tangent = Vector3.zero; return Vector3.zero; }
            // Drive past the suspension point, then settle into the handoff.
            const float apex = 1.035f;
            float span = t < apex ? apex-lip : recover-apex;
            float phase = (t - (t < apex ? lip : apex))/span;
            float startX = t < apex ? -1.36f : .55f;
            float travel = t < apex ? 1.91f : -.55f;
            float x = startX + travel*phase*phase*(3f-2f*phase);
            float vx = travel*6f*phase*(1f-phase)/span;
            float duration = t < bottom ? bottom-lip : recover-bottom;
            float a = Mathf.PI * (t < bottom ? t-lip : recover-t) / duration;
            const float halfDrop = .80f;
            float y = halfDrop*(Mathf.Cos(a)-1f);
            float vy = (t < bottom ? -1f : 1f)*halfDrop*Mathf.PI*Mathf.Sin(a)/duration;
            tangent = along*vx + Vector3.up*vy;
            return along*x + Vector3.up*y;
        }

        void Awake()
        {
            TryGetComponent(out route);
            if (route && route.enabled)
                checkpoint = GrayboxRoute.StartSpawn;
            MakePlatform("Departure", CityLayout.Training - Vector3.up * .25f, CityLayout.TrainingSize);
            MakePlatform("Landing", CityLayout.FirstRoof - Vector3.up * .25f, CityLayout.FirstRoofSize);
            player = new GameObject("Player").AddComponent<CharacterController>();
            player.height = 1.8f;
            player.radius = .32f;
            player.center = Vector3.up * .9f;
            Hand = new GameObject("Hand").transform;
            Hand.SetParent(player.transform, false);
            Hand.localPosition = Vector3.up * 1.25f;
            DroneAnchor = new GameObject("Drone Anchor").transform;
            DroneAnchor.SetParent(transform, false);
            DroneAnchor.position = droneStart;
            primaryAnchor = DroneAnchor;
            GameObject visualWorld = Instantiate(worldArt, transform);
            foreach (var previousCity in visualWorld.GetComponentsInChildren<Signa.Visual.CityVista>(true))
                previousCity.enabled = false;
            foreach (var previousAlley in visualWorld.GetComponentsInChildren<Signa.Visual.AlleyWalk>(true))
                previousAlley.enabled = false;
            Instantiate(droneSkin, DroneAnchor, false);
            if (route && route.enabled)
            {
                handoff = new RooftopTransfer(transform, droneSkin);
            }
            view = new GameObject("Main Camera").AddComponent<Camera>();
            view.tag = "MainCamera";
            view.gameObject.AddComponent<AudioListener>();
            view.fieldOfView = 65;
            cameraRig = view.gameObject.AddComponent<Signa.Visual.SignaCamera>();
            cameraRig.Initialize(this);
            if(route && route.enabled){
                sky=gameObject.AddComponent<SkyDistrict>();
                sky.Init(this,view,droneSkin);
            }
            Light sun = new GameObject("Prototype Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(45, -35, 0);
            Retry();
            Physics.SyncTransforms();
            if (route && route.enabled)
            {
                var outline = new GameObject("Link Range Outline");
                outline.transform.SetParent(transform, false);
                outline.AddComponent<LinkRangeOutline>().Initialize(this, route);
                gameObject.AddComponent<CityDisplayControls>();
            }
        }

        void LateUpdate()
        {
            if(sky && sky.Hunting)sky.FrameCapture(Time.deltaTime);
            else
            {
                cameraRig.Follow();
                if (route && route.InCloseUp) route.FaceCamera(view);
            }
        }

        void Update()
        {
            float viewYaw = route && route.InCloseUp ? 0f : cameraRig.ReadYaw();
            Vector3 move = Quaternion.Euler(0, viewYaw, 0) *
                new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            DriveFrame(new Vector2(move.x,move.z), Input.GetKeyDown(KeyCode.Space), Input.GetKey(KeyCode.E),
                Input.GetKeyDown(KeyCode.R), Input.GetKeyDown(KeyCode.F), Input.GetKeyDown(KeyCode.T),
                Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift), Time.deltaTime);
        }

        // Shared by the live controller and recorded input runs. Mission hooks
        // take priority over the procedural side-street drones.
        public void DriveFrame(Vector2 axis, bool jump, bool held, bool retry, bool interact, bool replay, bool sprint, float dt)
        {
            bool routeActive = route && route.isActiveAndEnabled;
            if (sky) sky.RefreshPatrol();
            var watch = GetComponent<QuietStreet>();
            if (watch && watch.Pursuit)
            {
                if (retry) Retry();
                else watch.UpdatePursuit(dt);
                return;
            }
            if (routeActive && route.Reflect(dt,interact || jump,retry,replay))
            {
                Velocity=Vector3.zero;
                runBlend=0;
                needsRelease=held;
                return;
            }
            Vector3 before = FeetPosition;
            if (sky && routeActive && State == LinkState.Ready && !retry && FeetPosition.y >= -6)
            {
                Vector3 speed = Velocity;
                bool grab = held && (sky.Flying || (!needsRelease && !RoutePriority));
                if (sky.Step(player,new Vector3(axis.x,0,axis.y),grab,jump,dt,ref speed))
                {
                    Velocity = speed;
                    if (sky.ChangedDrone) HasTransferred = true;
                    if (watch) watch.AfterMotion(before,dt);
                    if (!sky.Flying)
                    {
                        needsRelease = held;
                        route.Advance(false,false,false,dt);
                    }
                    return;
                }
            }
            Tick(axis,jump,held,retry,dt,sprint);
            if (watch && !retry && before.y >= -6) watch.AfterMotion(before,dt);
            if (routeActive)
            {
                route.Advance(interact,held,replay,dt);
                if(!retry) route.Notice(watch);
            }
        }

        public bool RoutePriority => route && (route.AtLever || route.AtEcho ||
            (route.CanLink && IsInLinkRange) || route.CurrentStage == GrayboxRoute.Stage.Ending);
        public bool ReceivingMissed => handoff != null && handoff.Missed;

        public void SetCheckpoint(Vector3 feetPosition) => checkpoint = feetPosition;
        public void SetFinalArmed(bool armed) => finalArmed = armed;

        public bool TrySetDronePath(Vector3 anchorStart, Vector3 anchorVelocity)
        {
            if (State != LinkState.Ready) return false;
            droneStart = anchorStart;
            droneVelocity = anchorVelocity;
            DroneAnchor.position = anchorStart;
            return true;
        }

        public void Retry()
        {
            if(route)route.Reflect(0,false,true);
            if(sky)sky.ResetRide();
            player.enabled = false;
            player.transform.position = checkpoint;
            player.enabled = true;
            handoff?.Reset();
            HasTransferred = false;
            DroneAnchor = primaryAnchor;
            DroneAnchor.position = droneStart;
            Velocity = Vector3.zero;
            runBlend = 0f;
            linkedSeconds = 0;
            Progress = 0;
            trip = 0;
            needsRelease = true;
            cameraRig.ResetView();
            SetState(LinkState.Ready);
            Retried?.Invoke();
        }

        public void Tick(Vector2 move, bool jump, bool held, bool retry, float dt, bool sprint = false)
        {
            // The new outer streets sit below the records ledge. A missed
            // mission step must still return to the last serviced terminal.
            bool fellFromRecords = route && route.isActiveAndEnabled &&
                route.CurrentStage is (GrayboxRoute.Stage.DistrictRelays or GrayboxRoute.Stage.Notebook or GrayboxRoute.Stage.FinalCrossing) &&
                FeetPosition.y < CityLayout.Records.y-1.72f && FeetPosition.x > CityLayout.Records.x-6.5f &&
                FeetPosition.x < CityLayout.Records.x+10f && FeetPosition.z > CityLayout.Records.z-5f &&
                FeetPosition.z < CityLayout.Records.z+12f+CityLayout.Gallery && (!sky || !sky.Flying);
            if (retry || player.transform.position.y < -6 || fellFromRecords)
            {
                Retry();
                return;
            }

            if (State is LinkState.Recalled or LinkState.FinalLinked)
                return;

            if (!held)
                needsRelease = false;


            bool canLink = !route || !route.isActiveAndEnabled || route.CanLink;
            bool isTraining = handoff != null && route.isActiveAndEnabled &&
                route.CurrentStage == GrayboxRoute.Stage.FirstCrossing;
            if (State == LinkState.Released && isTraining && handoff.Receiving)
            {
                handoff.MoveReceiver(dt,Hand.position);
                if (held && !HandoffInRange)
                    needsRelease = true;
                if (held && !needsRelease && HandoffInRange)
                {
                    BeginSwing();
                }
            }
            if (State == LinkState.Ready && held && (!canLink || !IsInLinkRange))
                needsRelease = true;

            if (State == LinkState.Ready && canLink && held && !needsRelease && IsInLinkRange)
            {
                trip = 0;
                runBlend = 0f;
                launchOffset = Hand.position - droneStart;
                linkedSeconds = 0;
                SetState(LinkState.Linked);
            }

            if (State == LinkState.Linked && !held)
            {
                if (isTraining && !HasTransferred)
                    handoff.ReceiveFrom(primaryAnchor.position);
                handoff?.Track(false, Hand.position, dt);
                SetState(LinkState.Released);
            }

            if (State == LinkState.Linked)
            {
                linkedSeconds += dt;
                float limit = HoldSeconds;
                Progress = Mathf.Clamp01((float)(linkedSeconds / limit));
                if (linkedSeconds >= limit)
                {
                    handoff?.Track(false, Hand.position, dt);
                    SetState(finalArmed ? LinkState.FinalLinked : LinkState.Recalled);
                    return;
                }
                if (DroneAnchor != primaryAnchor)
                {
                    SwingToLanding(move, dt);
                    handoff?.Track(Progress >= WarningProgress, Hand.position, dt);
                    return;
                }

                trip += dt;
                Velocity = droneVelocity;
                DroneAnchor.position = droneStart + Velocity * trip;
                if (route && route.CurrentStage==GrayboxRoute.Stage.SecondCrossing)
                {
                    // Leave room to react to the warning. The pilot feathers the
                    // throttle just before the roof. Release inherits dP/dt.
                    float u = Mathf.Max(0,trip-1.37f);
                    const float drag = .96f;
                    DroneAnchor.position -= droneVelocity * (.5f*drag*u*u);
                    Velocity *= 1-drag*u;
                }
                if (isTraining) handoff.Preview(primaryAnchor.position, trip);
                Vector3 pull = DroneAnchor.position - Hand.position;
                if (isTraining)
                {
                    // The grapples travel for 120 ms before the harness bears the load.
                    // Keep the aircraft on its original clock. Only the rider lags, then
                    // catches up before clearing the parapet. The release uses dP/dt.
                    float take = Mathf.Clamp01(trip / .12f);
                    float reel = Mathf.Clamp01((trip - .12f) / .285f);
                    float lag = .066f * (Mathf.SmoothStep(0,1,take) - Mathf.SmoothStep(0,1,reel));
                    float rate = 1f - .396f * (take*(1f-take)/.12f - reel*(1f-reel)/.285f);
                    pull += SwingOffset(trip-lag, out Vector3 tangent) - droneVelocity*lag;
                    Velocity = (droneVelocity+tangent)*rate;
                }
                player.Move(pull);
                bool exposedCrossing = isTraining || (route && route.isActiveAndEnabled &&
                    route.CurrentStage == GrayboxRoute.Stage.SecondCrossing);
                handoff?.Track(exposedCrossing && Progress >= WarningProgress, Hand.position, dt);
                return;
            }

            bool grounded = player.isGrounded;
            Vector3 steering = new Vector3(move.x, 0, move.y);
            // Shift ramps in while moving. It never adds speed to a hook release.
            if (grounded || steering.sqrMagnitude < .001f)
                runBlend = Mathf.MoveTowards(runBlend, sprint && steering.sqrMagnitude > .001f ? 1f : 0f, dt * 6f);
            Vector3 planar = Vector3.ClampMagnitude(steering, 1) * Mathf.Lerp(WalkSpeed, RunSpeed, runBlend);
            if (State == LinkState.Released && !grounded)
                planar = new Vector3(Velocity.x, 0, Velocity.z);
            float vertical = grounded ? (jump ? 5f : -2f) : Velocity.y - 16f * dt;
            Velocity = planar + Vector3.up * vertical;
            player.Move(Velocity * dt);

            if (State == LinkState.Released && player.isGrounded)
            {
                handoff?.Reset();
                DroneAnchor = primaryAnchor;
                DroneAnchor.position = droneStart;
                Progress = 0;
                needsRelease = held;
                SetState(LinkState.Ready);
            }
        }

        void SetState(LinkState state)
        {
            if (State == state) return;
            State = state;
            StateChanged?.Invoke(state);
        }

        static void MakePlatform(string label, Vector3 position, Vector3 scale)
        {
            GameObject platform = GameObject.CreatePrimitive(PrimitiveType.Cube);
            platform.name = label;
            platform.transform.position = position;
            platform.transform.localScale = scale;
        }

        void OnGUI()
        {
            if (route && route.isActiveAndEnabled)
                return;
            string prompt = route && route.isActiveAndEnabled && route.IsFinalAttempt && State == LinkState.Linked
                ? $"Keep holding E for {HoldSeconds:F2} seconds"
                : State switch
            {
                LinkState.Linked when ScannerTracking => "SCANNER LOCKING ON   |   Release E",
                LinkState.Linked when DroneAnchor != primaryAnchor => "TRANSFER CONFIRMED   |   Release E over RELAY",
                LinkState.Linked => Progress >= WarningProgress ? "Release E now" : $"Release E before {HoldSeconds:F2} seconds",
                LinkState.Released when HandoffInRange && needsRelease => "SECOND DRONE IN RANGE   |   Release E, then press again",
                LinkState.Released when HandoffInRange => "SECOND DRONE IN RANGE   |   Hold E now",
                LinkState.Recalled => "Recalled. Press R to retry",
                LinkState.FinalLinked => "Final link complete. Press R to retry",
                LinkState.Ready when !IsInLinkRange && route && route.IsPublicDemo => "Walk to the stop line",
                LinkState.Ready when !IsInLinkRange => $"Walk to the stop line   |   Drone {LinkDistance:F1} m / {LinkReach:F1} m",
                LinkState.Ready when MustReleaseLinkKey => "Release E, then hold it again to connect",
                LinkState.Ready => "IN RANGE   |   Hold E to connect   |   R retry",
                _ => "Airborne   |   R retry"
            };
            GUI.Label(new Rect(20, 20, 440, 28), prompt);
            GUI.Label(new Rect(20, 48, 240, 28), $"{Progress * HoldSeconds:F2} / {HoldSeconds:F2} s");
        }
    }
}
