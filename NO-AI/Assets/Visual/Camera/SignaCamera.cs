using UnityEngine;
using Link = Signa.DroneCrossing.LinkState;

namespace Signa.Visual
{
    // DroneCrossing owns the update loop. This component never moves the player.
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class SignaCamera : MonoBehaviour
    {
        const float FollowFov = 65f;
        const float Shoulder = .50f;
        const float PivotHeight = 1.25f;
        const float EaseOutSeconds = .40f;
        static readonly float DefaultPitch = Mathf.Atan2(2.60f - PivotHeight, 4.2f) * Mathf.Rad2Deg;
        static readonly float Arm = new Vector2(4.2f, 2.60f - PivotHeight).magnitude;
        readonly CameraLook look = new CameraLook();
        readonly CameraClearance clearance = new CameraClearance();
        Camera lens;
        DroneCrossing game;
        GrayboxRoute route;
        bool linked, automatic, havePose;
        bool checkedWindow;
        Transform windowAnchor, refugeStage;
        float revealStart, wallPitch;
        int lastPanFrame = -1;
        float returnTime, startFov;
        Vector3 landing, previousFeet, previousIdeal, startOffset;
        Vector3 departureDirection, suspension;
        float crossingSeconds;
        Quaternion startRotation;

        public void Initialize(DroneCrossing source)
        {
            game = source;
            route = source.GetComponent<GrayboxRoute>();
            lens = GetComponent<Camera>();
            lens.nearClipPlane = .07f;
            ResetView();
        }

        public void ResetView()
        {
            look.Reset(0f, DefaultPitch);
            clearance.Reset();
            wallPitch = 0f;
            if (lens) lens.nearClipPlane = .07f;
            linked = automatic = havePose = false;
            departureDirection = suspension = Vector3.zero;
            crossingSeconds = 0f;
            checkedWindow = false;
            windowAnchor = refugeStage = null;
            lastPanFrame = -1;
            returnTime = 0f;
            if (lens) lens.fieldOfView = FollowFov;
        }

        public float ReadYaw()
        {
            if (!isActiveAndEnabled) return look.Yaw;
            bool takeover = automatic || returnTime > 0f;
            Vector3 angles = transform.eulerAngles;
            // Inherit the visible shot only on the first actual mouse delta.
            // Until then W keeps the straight path through the cabin doorway.
            bool framedWalk = lastPanFrame < 0 && havePose && route && route.isActiveAndEnabled &&
                route.CurrentStage <= GrayboxRoute.Stage.Intersection;
            bool moved = look.Read(takeover || framedWalk ? angles.y : look.Yaw,
                takeover || framedWalk ? Mathf.DeltaAngle(0f, angles.x) - wallPitch : look.Pitch);
            if (moved) lastPanFrame = Time.frameCount;
            if (moved && takeover)
            {
                // Preserve the rendered shoulder offset in camera space. Mouse deltas
                // rotate it immediately, even on the first frame of manual control.
                if (automatic) StartReturn();
                automatic = false;
                startRotation = Quaternion.Euler(look.Pitch, look.Yaw, 0f);
            }
            return look.Yaw;
        }

        void StartReturn()
        {
            if (!havePose) return;
            startRotation = transform.rotation;
            // Store the uncompressed boom. Collision correction is applied once per frame.
            startOffset = Quaternion.Inverse(startRotation) * (previousIdeal - previousFeet);
            startFov = lens.fieldOfView;
            returnTime = EaseOutSeconds;
        }

        Vector3 FindLanding(Vector3 feet, Vector3 speed)
        {
            // A missing marker must still resolve to the current district's roof.
            if (route && route.isActiveAndEnabled)
            {
                bool second = route.CurrentStage == GrayboxRoute.Stage.SecondCrossing;
                bool first = route.CurrentStage == GrayboxRoute.Stage.FirstCrossing;
                if (first || second)
                {
                    var marker = route.transform.Find(second
                        ? "Graybox Rooftops/Records Building/RecordsRoofArtAnchor"
                        : "Graybox Rooftops/Relay Building/RelayRoofArtAnchor");
                    if (marker) return marker.position;
                    return second ? CityLayout.Records : CityLayout.FirstRoof;
                }
            }
            return feet + speed * 1.85f - Vector3.up * 2.45f;
        }

        bool ShowWindow()
        {
            if (!route || !route.isActiveAndEnabled) return false;
            if (!checkedWindow)
            {
                // Resolve even a missing set only once per attempt. The graybox has
                // the same anchor, but lacks the animated glass and registration ID.
                checkedWindow = true;
                var refuge = route.GetComponentInChildren<RefugeSet>();
                if (refuge && refuge.isActiveAndEnabled)
                {
                    refugeStage = refuge.transform.Find("Refuge | set");
                    windowAnchor = route.transform.Find("Graybox Courtyard/WindowAnchor");
                }
                revealStart = Time.time;
            }
            if (!refugeStage || !refugeStage.gameObject.activeInHierarchy ||
                !WindowReveal.TryPose(windowAnchor, Time.time - revealStart,
                    out var eye, out var rotation, out var fov))
                return false;

            // This shot is back at the refuge, far from the player's collision boom.
            lens.nearClipPlane = .07f;
            transform.SetPositionAndRotation(eye, rotation);
            lens.fieldOfView = fov;
            return true;
        }

        public void Follow()
        {
            if (!isActiveAndEnabled || !game || !game.Hand || !lens) return;
            if (game.State == Link.FinalLinked && ShowWindow()) return;
            var feet = game.FeetPosition;
            var pivot = feet + Vector3.up * PivotHeight;
            var velocity = game.Velocity;
            bool training = route && route.isActiveAndEnabled &&
                route.CurrentStage == GrayboxRoute.Stage.FirstCrossing;
            // Keep one shot across the free fall. Retain the link flag even if
            // mouse input cancelled framing, so the catch cannot take control back.
            bool betweenDrones = linked && training && !game.HasTransferred &&
                game.State == Link.Released && !game.IsGrounded;
            bool flying = game.State == Link.Linked || betweenDrones;
            float seconds = game.Progress * game.HoldSeconds;
            float dt = Time.deltaTime;
            var manual = Quaternion.Euler(look.Pitch, look.Yaw, 0f);
            if (flying && !linked)
            {
                Vector3 travel = Vector3.ProjectOnPlane(velocity, Vector3.up);
                // Swing starts with almost no horizontal player speed. Use the outgoing
                // drone axis for the facing test and for the entire transfer arc.
                if (training && !game.HasTransferred) travel = CityLayout.FirstVelocity;
                // The eastbound leg is 63 degrees from the default view after retry.
                // Keep the original facing check as soon as the player has looked around.
                bool defaultEastbound = lastPanFrame < 0 && route && route.isActiveAndEnabled &&
                    route.CurrentStage == GrayboxRoute.Stage.SecondCrossing;
                automatic = lastPanFrame != Time.frameCount && travel.sqrMagnitude > .01f &&
                    !(route && route.IsFinalAttempt) &&
                    (defaultEastbound || Vector3.Dot(manual * Vector3.forward, travel.normalized) > .53f);
                if (automatic)
                {
                    returnTime = 0f;
                    departureDirection = travel;
                    suspension = Vector3.zero;
                    crossingSeconds = seconds;
                    landing = FindLanding(feet, velocity);
                    startOffset = havePose ? previousIdeal - feet :
                        Vector3.up * PivotHeight + manual * new Vector3(Shoulder, 0f, -Arm);
                    startRotation = havePose ? transform.rotation : manual;
                    startFov = lens.fieldOfView;
                }
            }
            if (!flying && automatic)
            {
                StartReturn();
                automatic = false;
            }
            linked = flying;

            Vector3 ideal;
            Quaternion rotation;
            float fov;
            float trail = 0f;
            if (automatic)
            {
                // The receiver resets progress, turns across the roof, then stops.
                // Preserve the outbound axis and timeline through all three changes.
                if (training)
                {
                    crossingSeconds = betweenDrones || game.HasTransferred
                        ? crossingSeconds + dt : seconds;
                    seconds = crossingSeconds;
                    velocity = departureDirection;
                }
                // Use the live physical separation, never a timed stand-in for player motion.
                // Fade the old load on release rather than tracking the incoming receiver.
                Vector3 gap = game.State == Link.Linked && !game.HasTransferred && game.DroneAnchor
                    ? game.DroneAnchor.position - game.Hand.position : Vector3.zero;
                suspension = FlightFraming.FollowLoad(suspension, gap, dt);
                FlightFraming.Evaluate(seconds, feet, velocity, landing, out var eye, out var target, out var shotFov, suspension, training);
                float t = Mathf.SmoothStep(0f, 1f, seconds / .205f);
                ideal = Vector3.Lerp(feet + startOffset, eye, t);
                fov = Mathf.Lerp(startFov, shotFov, t);
                var line = target - ideal;
                rotation = Quaternion.Slerp(startRotation, line.sqrMagnitude > .001f
                    ? Quaternion.LookRotation(line, Vector3.up) : manual, t);
            }
            else
            {
                float t = Mathf.SmoothStep(0f, 1f, 1f - returnTime / EaseOutSeconds);
                rotation = returnTime > 0f ? Quaternion.Slerp(startRotation, manual, t) : manual;
                var followOffset = new Vector3(Shoulder, 0f, -Arm);
                float walkingFov = FollowFov;
                if (returnTime <= 0f && route && route.isActiveAndEnabled &&
                    route.CurrentStage <= GrayboxRoute.Stage.Intersection && game.State == Link.Ready)
                {
                    var frame = ShelterWalk.Evaluate(feet - CityLayout.Spawn, look.Yaw, lens.aspect);
                    trail = frame.weight;
                    if (trail > 0f)
                    {
                        float pitch = Mathf.Lerp(DefaultPitch, frame.pitch, trail);
                        if (lastPanFrame < 0)
                            rotation = Quaternion.Euler(pitch, look.Yaw + frame.yaw*trail, 0f);
                        // Express the low eye in orbit space, retaining full manual pitch and yaw.
                        var low = new Vector3(frame.shoulder, frame.height - PivotHeight, -frame.distance);
                        var local = Quaternion.Inverse(Quaternion.Euler(frame.pitch, frame.yaw, 0f)) * low;
                        followOffset = Vector3.Lerp(followOffset, local, trail);
                        walkingFov = Mathf.Lerp(FollowFov, frame.fov, trail);
                    }
                }
                ideal = pivot + rotation * followOffset;
                if (returnTime > 0f)
                    ideal = Vector3.Lerp(feet + rotation * startOffset, ideal, t);
                fov = Mathf.Lerp(startFov, walkingFov, t);
                returnTime = Mathf.Max(0f, returnTime - dt);
            }
            previousIdeal = ideal;
            bool walk = !flying && returnTime <= 0f && game.State == Link.Ready;
            Vector3 back = Vector3.ProjectOnPlane(rotation*Vector3.back,Vector3.up).normalized;
            var position = clearance.Resolve(pivot,ideal,game.Hand.parent,dt,trail,walk,back);
            wallPitch = 0f;
            if (walk)
            {
                fov = clearance.FitFov(fov,dt);
                wallPitch = clearance.FitPitch(position-pivot,back,Mathf.DeltaAngle(0f,rotation.eulerAngles.x),fov);
                rotation *= Quaternion.Euler(wallPitch,0f,0f);
                float clip = CameraClearance.Foreground(position-pivot,rotation*Vector3.forward,fov);
                lens.nearClipPlane = Mathf.Max(clearance.CutDepth,Mathf.Min(clip,lens.nearClipPlane+dt*8f));
            }
            else lens.nearClipPlane = .07f;
            transform.SetPositionAndRotation(position, rotation);
            lens.fieldOfView = fov;
            havePose = true;
            previousFeet = feet;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) look.Release();
        }

        void OnDisable() => look.Release();
    }

    // All dimensions relative to the forest spawn. Reversible on foot and independent
    // of the opening transmission, so standing still never triggers a timed camera move.
    internal struct ShelterWalk
    {
        internal float weight, shoulder, height, distance, yaw, pitch, fov;

        static float Ease(float a, float b, float v) =>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(a,b,v));

        internal static ShelterWalk Evaluate(Vector3 path, float yaw, float aspect)
        {
            float z = path.z;
            float open = Ease(.08f,4.75f,z);
            float bend = Ease(5.3f,10.2f,z);
            float street = Ease(12.4f,18.6f,z);
            float face = 1f - Ease(14f,65f,Mathf.Abs(Mathf.DeltaAngle(0f,yaw)));
            float close = (1f-open)*(1f-Ease(.35f,2.4f,Mathf.Abs(path.x)));
            // Before reaching the jamb the eye stays below the eaves. Moving left
            // round the log end shortens the boom before the wall can cut across it.
            float corner = Ease(.65f,2.3f,-path.x)*(1f-Ease(5.7f,8.5f,z))*Ease(3.4f,5.4f,z);
            float left = Ease(2f,4.85f,z)*(1f-Ease(5.1f,7.5f,z))*face;
            float narrow = 1f - Ease(1.27f,1.66f,aspect);
            // The avenue is framed only on its approach. A turn into the market
            // or a step onto the side road opens the view back to the normal rig.
            float lane = (1f-Ease(20f,25.2f,z))
                * (1f-Ease(.45f,4.8f,Mathf.Abs(path.x+3f)))*face;
            // Blend between the two authored shots once. The default orbit
            // should only enter when leaving the lane or looking away.
            float avenue = Ease(11.8f,18.4f,z)*lane;
            float weight = Mathf.Lerp(1f-street,1f,lane);
            float mix = weight > .0001f ? avenue/weight : 0f;
            // Keep the boom in the slit between the retaining walls at z=16.
            float streetSide = .610f - .20f*Ease(17.85f,20.55f,z);
            return new ShelterWalk
            {
                weight = weight,
                shoulder = Mathf.Lerp(.17f - .03f*close - .53f*left + .36f*corner, streetSide,mix),
                distance = Mathf.Lerp(2.96f - .71f*close + .29f*bend - .92f*corner,4.36f,mix),
                height = Mathf.Lerp(1.84f + .46f*bend - .13f*corner - .27f*close,1.47f,mix),
                yaw = Mathf.Lerp(11.37f*close,1.15f,mix),
                pitch = Mathf.Lerp(16.5f - 10.65f*close - 1.8f*bend,-.4f,mix),
                fov = Mathf.Lerp(55f - (23f-4f*narrow)*close + 7f*bend + 4f*corner,42.5f+3f*narrow,mix)
            };
        }
    }
}
