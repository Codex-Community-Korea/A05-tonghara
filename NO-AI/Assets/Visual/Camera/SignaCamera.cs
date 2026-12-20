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
        float revealStart;
        int lastPanFrame = -1;
        float returnTime, startFov;
        Vector3 landing, previousFeet, previousIdeal, startOffset;
        Vector3 departureDirection;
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
            linked = automatic = havePose = false;
            departureDirection = Vector3.zero;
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
            bool moved = look.Read(takeover ? angles.y : look.Yaw,
                takeover ? Mathf.DeltaAngle(0f, angles.x) : look.Pitch);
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
                FlightFraming.Evaluate(seconds, feet, velocity, landing, out var eye, out var target, out var shotFov);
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
                ideal = pivot + rotation * followOffset;
                if (returnTime > 0f)
                    ideal = Vector3.Lerp(feet + rotation * startOffset, ideal, t);
                fov = Mathf.Lerp(startFov, FollowFov, t);
                returnTime = Mathf.Max(0f, returnTime - dt);
            }
            previousIdeal = ideal;
            transform.SetPositionAndRotation(clearance.Resolve(pivot, ideal, game.Hand.parent, dt), rotation);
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
}
