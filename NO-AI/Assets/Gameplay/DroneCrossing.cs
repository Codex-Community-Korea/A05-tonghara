using System;
using UnityEngine;

namespace Signa
{
    public sealed class DroneCrossing : MonoBehaviour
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
        Camera view;
        GrayboxRoute route;
        Transform primaryAnchor;
        RooftopTransfer handoff;
        double linkedSeconds;
        float trip;
        bool needsRelease;
        bool finalArmed;
        float viewYaw;
        float viewPitch = 8f;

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
            Instantiate(droneSkin, DroneAnchor, false);
            if (route && route.enabled)
                handoff = new RooftopTransfer(transform, droneSkin);
            view = new GameObject("Main Camera").AddComponent<Camera>();
            view.tag = "MainCamera";
            view.gameObject.AddComponent<AudioListener>();
            view.fieldOfView = 65;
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
            Vector3 eye = player.transform.position + Vector3.up * 1.1f;
            Vector3 behind = Quaternion.Euler(0, viewYaw, 0) * Vector3.back;
            const float followDistance = .85f;
            float distance = Physics.Raycast(eye, behind, out RaycastHit wall, followDistance)
                ? Mathf.Max(0, wall.distance - .06f)
                : followDistance;
            view.transform.SetPositionAndRotation(
                eye + behind * distance, Quaternion.Euler(viewPitch, viewYaw, 0));
        }

        void Update()
        {
            if (Input.GetMouseButton(1))
            {
                viewYaw = Mathf.Repeat(viewYaw + Input.GetAxisRaw("Mouse X") * 3f, 360f);
                viewPitch = Mathf.Clamp(viewPitch - Input.GetAxisRaw("Mouse Y") * 3f, -60f, 65f);
            }
            Vector3 move = Quaternion.Euler(0, viewYaw, 0) *
                new Vector3(Input.GetAxisRaw("Horizontal"), 0, Input.GetAxisRaw("Vertical"));
            bool routeActive = route && route.isActiveAndEnabled;
            bool held = Input.GetKey(KeyCode.E);
            float dt = Time.deltaTime;
            Tick(
                new Vector2(move.x, move.z),
                Input.GetKeyDown(KeyCode.Space), held,
                Input.GetKeyDown(KeyCode.R), dt);
            if (routeActive)
                route.Advance(Input.GetKeyDown(KeyCode.F), held, Input.GetKeyDown(KeyCode.T), dt);
        }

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
            player.enabled = false;
            player.transform.position = checkpoint;
            player.enabled = true;
            handoff?.Reset();
            HasTransferred = false;
            DroneAnchor = primaryAnchor;
            DroneAnchor.position = droneStart;
            Velocity = Vector3.zero;
            linkedSeconds = 0;
            Progress = 0;
            trip = 0;
            needsRelease = true;
            viewYaw = 0;
            viewPitch = 8f;
            SetState(LinkState.Ready);
            Retried?.Invoke();
        }

        public void Tick(Vector2 move, bool jump, bool held, bool retry, float dt)
        {
            if (retry || player.transform.position.y < -6)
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
                handoff.MoveReceiver(dt);
                if (held && !HandoffInRange)
                    needsRelease = true;
                if (held && !needsRelease && HandoffInRange)
                {
                    handoff.Catch();
                    HasTransferred = true;
                    DroneAnchor = handoff.Anchor;
                    linkedSeconds = 0;
                    Progress = 0;
                    SetState(LinkState.Linked);
                }
            }
            if (State == LinkState.Ready && held && (!canLink || !IsInLinkRange))
                needsRelease = true;

            if (State == LinkState.Ready && canLink && held && !needsRelease && IsInLinkRange)
            {
                trip = 0;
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
                    Velocity = handoff.MoveTowardRoof(dt);
                else
                {
                    trip += dt;
                    Velocity = droneVelocity;
                    DroneAnchor.position = droneStart + Velocity * trip;
                    if (isTraining) handoff.Preview(primaryAnchor.position);
                }
                Vector3 pull = DroneAnchor.position - Hand.position;
                player.Move(DroneAnchor == primaryAnchor ? pull : Vector3.ClampMagnitude(pull, 14f * dt));
                bool exposedCrossing = isTraining || (route && route.isActiveAndEnabled &&
                    route.CurrentStage == GrayboxRoute.Stage.SecondCrossing);
                handoff?.Track(exposedCrossing && Progress >= WarningProgress, Hand.position, dt);
                return;
            }

            bool grounded = player.isGrounded;
            Vector3 steering = new Vector3(move.x, 0, move.y);
            Vector3 planar = Vector3.ClampMagnitude(steering, 1) * 4f;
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
            if (route && route.isActiveAndEnabled && !route.CanLink && State == LinkState.Ready)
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

