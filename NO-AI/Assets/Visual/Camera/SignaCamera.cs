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
        readonly TrailView trailView = new TrailView();
        readonly CameraLook look = new CameraLook();
        readonly CameraClearance clearance = new CameraClearance();
        Camera lens;
        DroneCrossing game;
        GrayboxRoute route;
        bool linked, automatic, havePose, stairFlight, levelReturn;
        bool checkedWindow, padView, drillFlight;
        float receiveTime, leadIn, skyWeight;
        Vector3 catchAxis;
        Transform windowAnchor, refugeStage;
        float revealStart, wallPitch;
        int lastPanFrame = -1;
        float returnTime, startFov;
        Vector3 landing, previousFeet, previousIdeal, startOffset;
        Vector3 departureDirection, suspension;
        float crossingSeconds, speedLens;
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
            bool westRetry = game && (game.FeetPosition-DroneCrossing.DrillPad).sqrMagnitude<.04f;
            look.Reset(westRetry ? FlightFraming.WestYaw : 0f, westRetry ? 8f : DefaultPitch);
            clearance.Reset();
            trailView.Reset();
            wallPitch = 0f;
            if (lens) lens.nearClipPlane = .07f;
            linked = automatic = havePose = stairFlight = levelReturn = false;
            speedLens = 0f;
            departureDirection = suspension = Vector3.zero;
            crossingSeconds = 0f;
            checkedWindow = padView = drillFlight = false;
            skyWeight = receiveTime = leadIn = 0f;
            windowAnchor = refugeStage = null;
            lastPanFrame = -1;
            returnTime = 0f;
            if (lens) lens.fieldOfView = FollowFov;
        }

        public float ReadYaw()
        {
            if (!isActiveAndEnabled) return look.Yaw;
            bool takeover = automatic || padView || returnTime > 0f;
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
                if (automatic || padView) StartReturn();
                automatic = false;
                startRotation = Quaternion.Euler(look.Pitch, look.Yaw, 0f);
            }
            if (trailView.Active && lastPanFrame < 0) return angles.y;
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

        bool AtMarket => route && route.isActiveAndEnabled &&
            (route.CurrentStage == GrayboxRoute.Stage.Intersection ||
             route.CurrentStage == GrayboxRoute.Stage.Approach);

        static Quaternion LevelBlend(Quaternion from, Quaternion to, float t)
        {
            Vector3 a = from.eulerAngles, b = to.eulerAngles;
            return Quaternion.Euler(Mathf.LerpAngle(a.x,b.x,t),Mathf.LerpAngle(a.y,b.y,t),0f);
        }

        Vector3 FindLanding(Vector3 feet, Vector3 speed)
        {
            if (game.OnPracticeFlight && game.IsDrill) return DroneCrossing.DrillLanding;
            if (AtMarket) return new Vector3(10.3f,2.8f,21.72f);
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
            padView = false;
            var feet = game.FeetPosition;
            var pivot = feet + Vector3.up * PivotHeight;
            var velocity = game.Velocity;
            bool training = route && route.isActiveAndEnabled &&
                route.CurrentStage == GrayboxRoute.Stage.FirstCrossing;
            // Keep one shot across the free fall. Retain the link flag even if
            // mouse input cancelled framing, so the catch cannot take control back.
            bool drill = game.OnPracticeFlight && game.IsDrill;
            bool receiver = training && game.HasTransferred || drill && game.PracticeTransfer;
            bool coast = linked && (training || game.OnPracticeFlight) &&
                game.State == Link.Released && !game.IsGrounded;
            bool flying = game.State == Link.Linked || coast;
            float seconds = game.Progress * game.HoldSeconds;
            float dt = Time.deltaTime;
            // SkyDistrict keeps LinkState.Ready in free flight. Suppress the
            // authored ground poses without rotating the manual orbit or
            // touching the skyline controller's lens, capture or bank.
            skyWeight = Mathf.MoveTowards(skyWeight, game.Sky && game.Sky.Flying ? 1f : 0f, dt*2.5f);
            float groundPose = 1f - Mathf.SmoothStep(0f,1f,skyWeight);
            var manual = Quaternion.Euler(look.Pitch, look.Yaw, 0f);
            if (flying && !linked)
            {
                drillFlight = drill;
                stairFlight = AtMarket && !drill;
                receiveTime = leadIn = 0f;
                Vector3 travel = Vector3.ProjectOnPlane(stairFlight || drillFlight
                    ? FindLanding(feet,velocity)-feet : velocity, Vector3.up);
                // Swing starts with almost no horizontal player speed. Use the outgoing
                // drone axis for the facing test and for the entire transfer arc.
                if (training && !game.HasTransferred) travel = CityLayout.FirstVelocity;
                // The eastbound leg is 63 degrees from the default view after retry.
                // Keep the original facing check as soon as the player has looked around.
                bool defaultEastbound = lastPanFrame < 0 && route && route.isActiveAndEnabled &&
                    route.CurrentStage == GrayboxRoute.Stage.SecondCrossing;
                automatic = lastPanFrame != Time.frameCount && travel.sqrMagnitude > .01f &&
                    !(route && route.IsFinalAttempt) &&
                    (defaultEastbound || ((stairFlight || drillFlight) && lastPanFrame<0) || Vector3.Dot(manual * Vector3.forward, travel.normalized) > .53f);
                if (automatic)
                {
                    levelReturn = stairFlight || drillFlight || training;
                    speedLens = 0f;
                    returnTime = 0f;
                    departureDirection = travel;
                    suspension = Vector3.zero;
                    crossingSeconds = seconds;
                    landing = FindLanding(feet, velocity);
                    startOffset = havePose ? previousIdeal - feet :
                        Vector3.up * PivotHeight + manual * new Vector3(Shoulder, 0f, -Arm);
                    startRotation = havePose ? transform.rotation : manual;
                    startFov = lens.fieldOfView;
                    // R and E may share the first rendered frame. Never use
                    // the old shoulder or the north-facing fallback behind the bank.
                    if (drillFlight && !havePose && lastPanFrame<0)
                    {
                        startRotation=Quaternion.Euler(8f,FlightFraming.WestYaw,0f);
                        startOffset=Quaternion.Euler(0f,FlightFraming.WestYaw,0f)*new Vector3(.60f,3.13f,-5.45f);
                        startFov=66f;
                    }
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
                if (training || drillFlight || stairFlight)
                {
                    crossingSeconds = coast || receiver
                        ? crossingSeconds + dt : seconds;
                    seconds = crossingSeconds;
                    velocity = departureDirection;
                }
                // Use the live physical separation, never a timed stand-in for player motion.
                // Fade the old load on release rather than tracking the incoming receiver.
                Vector3 gap = game.State == Link.Linked && game.DroneAnchor
                    ? game.DroneAnchor.position - game.Hand.position : Vector3.zero;
                suspension = FlightFraming.FollowLoad(suspension, gap, dt);
                Vector3 eye, target;
                float shotFov;
                if (drillFlight)
                    FlightFraming.Drill(feet,departureDirection,seconds,out eye,out target,out shotFov);
                else if (stairFlight)
                    FlightFraming.StairFlight(feet,departureDirection,landing,out eye,out target,out shotFov);
                else
                    FlightFraming.Evaluate(seconds,feet,velocity,landing,out eye,out target,out shotFov,suspension,training);
                if (training || drillFlight)
                {
                    // Do not restart the orbit on release. Hold the line established at
                    // catch even while the player steers sideways or passes the marker.
                    if (receiver && receiveTime==0f)
                        catchAxis = Vector3.ProjectOnPlane(landing-feet,Vector3.up).normalized;
                    if (receiver)
                        receiveTime = coast ? receiveTime+dt : Mathf.Max(.0001f,game.Progress*game.HoldSeconds);
                    float widen = !receiver && coast && game.HandoffInRange ? 1f : 0f;
                    leadIn = Mathf.MoveTowards(leadIn,widen,dt*5f);
                    shotFov += leadIn*1.2f;
                    if (receiver)
                        FlightFraming.Receiver(feet,catchAxis,suspension,receiveTime,drillFlight,
                            ref eye,ref target,ref shotFov);
                }
                float t = Mathf.SmoothStep(0f,1f,seconds/(stairFlight || drillFlight ? .36f : .205f));
                var goal = target-eye;
                var aim = goal.sqrMagnitude>.001f ? Quaternion.LookRotation(goal,Vector3.up) : manual;
                if (training || drillFlight || stairFlight)
                {
                    float speed = havePose && dt>.0001f ? (feet-previousFeet).magnitude/dt : 0f;
                    speedLens = FlightFraming.SpeedLens(speedLens,speed,coast,dt);
                    shotFov += speedLens;
                    rotation = LevelBlend(startRotation,aim,t);
                    if (stairFlight || drillFlight)
                    {
                        // The shell climbs first. Give it room before completing
                        // the slower pan towards the landing.
                        t = Mathf.SmoothStep(0f,1f,seconds/.18f);
                        rotation = Quaternion.Euler(Mathf.LerpAngle(startRotation.eulerAngles.x,
                            aim.eulerAngles.x,t),rotation.eulerAngles.y,0f);
                    }
                    // Blend local shoulder offsets at the current yaw. Cutting
                    // across a world-space chord would zoom in during a turn.
                    var from = Quaternion.Inverse(startRotation)*startOffset;
                    var to = Quaternion.Inverse(aim)*(eye-feet);
                    var offset = Vector3.Lerp(from,to,t);
                    if (game.State == Link.Linked)
                        offset.z -= FlightFraming.LaunchKick(game.Progress*game.HoldSeconds);
                    ideal = feet + rotation*offset;
                }
                else
                {
                    ideal = Vector3.Lerp(feet + startOffset,eye,t);
                    var line = target-ideal;
                    rotation = Quaternion.Slerp(startRotation,line.sqrMagnitude>.001f
                        ? Quaternion.LookRotation(line,Vector3.up) : manual,t);
                }
                fov = Mathf.Lerp(startFov,shotFov,t);
            }
            else
            {
                float t = Mathf.SmoothStep(0f, 1f, 1f - returnTime / EaseOutSeconds);
                rotation = returnTime <= 0f ? manual : levelReturn
                    ? LevelBlend(startRotation,manual,t) : Quaternion.Slerp(startRotation,manual,t);
                var followOffset = new Vector3(Shoulder, 0f, -Arm);
                float walkingFov = FollowFov;
                if (returnTime <= 0f && route && route.isActiveAndEnabled &&
                    route.CurrentStage <= GrayboxRoute.Stage.Intersection && game.State == Link.Ready)
                {
                    var frame = ShelterWalk.Evaluate(feet - CityLayout.Spawn, look.Yaw, lens.aspect);
                    trail = frame.weight*groundPose;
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
                // The west pad's existing composition reaches 1.4 m through
                // the gate. Fade into that same pose on the forest side.
                bool gate = route && route.isActiveAndEnabled && route.CurrentStage==GrayboxRoute.Stage.Courtyard
                    && CityLayout.InHollow(feet) && feet.z>15.7f;
                if (returnTime<=0f && lastPanFrame<0 && (AtMarket || gate) && game.State==Link.Ready)
                {
                    // Leave space above the practice pad for the rising sockets.
                    // Walk past it without changing heading or taking over the mouse.
                    bool west = feet.x < -5f;
                    float gap = (feet-(west ? DroneCrossing.DrillPad : DroneCrossing.PracticePad)).magnitude;
                    float room = groundPose*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(3.35f,1.15f,gap));
                    if (west && feet.x < DroneCrossing.DrillPad.x && feet.z>15.7f && feet.x > -13.4f)
                    {
                        // Keep the boom inside the west opening all the way
                        // through the shutter, including a walk from the glen.
                        float lane = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.72f,1.38f,Mathf.Abs(feet.z-19.5f)));
                        room = Mathf.Max(room,lane*groundPose*Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-13.4f,-10.95f,feet.x)));
                    }
                    if (room>0f)
                    {
                        padView = true;
                        float padYaw = west ? FlightFraming.WestYaw : 0f;
                        rotation = LevelBlend(rotation,Quaternion.Euler(8f,padYaw,0f),room);
                        ideal = Vector3.Lerp(ideal,feet+Quaternion.Euler(0f,padYaw,0f)*new Vector3(.60f,3.13f,-5.45f),room);
                        walkingFov = Mathf.Lerp(walkingFov,66f,room);
                    }
                }
                if (returnTime > 0f)
                    ideal = Vector3.Lerp(feet + rotation * startOffset, ideal, t);
                fov = Mathf.Lerp(startFov, walkingFov, t);
                returnTime = Mathf.Max(0f, returnTime - dt);
            }
            if (route && route.isActiveAndEnabled && route.CurrentStage==GrayboxRoute.Stage.Courtyard &&
                game.State==Link.Ready && !automatic && returnTime<=0f && skyWeight<=0f)
                trailView.Frame(feet,dt,lastPanFrame>=0,ref rotation,ref ideal,ref fov,ref trail);
            else trailView.Reset();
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

    // The covered path doubles back. Z alone cannot identify the current bend.
    // The projection is only used to aim the camera. All displacement stays
    // relative to the player's actual feet, including on the inside of turns.
    internal sealed class TrailView
    {
        static readonly Vector2[] path = Centreline();
        static Vector2[] Centreline()
        {
            // Skip the small sideways jog around the first log and end on the
            // forest side of the shutter. The city uses the existing rig.
            var points = CityLayout.Hollow;
            var line = new Vector2[points.Length-1];
            line[0]=new Vector2(0,3.5f);
            line[1]=new Vector2(points[0].x,points[0].z);
            for(int i=2;i<line.Length;i++) line[i]=new Vector2(points[i].x,points[i].z);
            line[line.Length-1]=new Vector2(-10.72f,points[points.Length-2].z);
            return line;
        }
        static readonly float[] along = Lengths();
        static float[] Lengths()
        {
            var a = new float[path.Length];
            for(int i=1;i<a.Length;i++) a[i]=a[i-1]+Vector2.Distance(path[i],path[i-1]);
            return a;
        }

        public bool Active { get; private set; }
        float yaw;
        public void Reset() { Active=false; }

        static Vector2 At(float s)
        {
            for(int i=1;i<path.Length;i++)
                if(s<along[i]) return Vector2.Lerp(path[i-1],path[i],
                    Mathf.InverseLerp(along[i-1],along[i],s));
            return path[path.Length-1];
        }

        static float Distance(Vector2 p)
        {
            float closest=float.MaxValue, position=0;
            for(int i=1;i<path.Length;i++)
            {
                Vector2 segment=path[i]-path[i-1];
                float t=Mathf.Clamp01(Vector2.Dot(p-path[i-1],segment)/segment.sqrMagnitude);
                float d=(p-(path[i-1]+segment*t)).sqrMagnitude;
                if(d>=closest) continue;
                closest=d;
                position=Mathf.Lerp(along[i-1],along[i],t);
            }
            return position;
        }

        public void Frame(Vector3 feet, float dt, bool manual, ref Quaternion rotation,
            ref Vector3 eye, ref float lens, ref float trail)
        {
            Vector2 p=new Vector2(feet.x,feet.z);
            float s=Distance(p);
            float entry=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.34f,3.7f,s));
            float exit=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0,6.7f,along[along.Length-1]-s));
            float weight=entry*exit;
            if (weight<.0001f) { Reset(); return; }
            // Use a chord spanning the previous and following turns. Nearest-segment
            // switches near a hairpin cannot rotate the camera in a single frame.
            if (!manual)
            {
                Vector2 chord=At(s+3.05f)-At(s-2.7f);
                float desired=Mathf.Atan2(chord.x,chord.y)*Mathf.Rad2Deg;
                if (!Active) yaw=desired;
                float eased=Mathf.LerpAngle(yaw,desired,1f-Mathf.Exp(-13f*dt));
                yaw=Mathf.MoveTowardsAngle(yaw,eased,108f*dt);
            }
            Active=!manual;
            const float pitch=13.8f;
            Quaternion from=rotation;
            Vector3 arm=Quaternion.Inverse(from)*(eye-feet-Vector3.up*1.25f);
            Vector3 forestArm=Quaternion.Euler(-pitch,0,0)*new Vector3(.19f,1.06f,-3.54f);
            if (!manual)
            {
                Vector3 e=from.eulerAngles;
                rotation=Quaternion.Euler(Mathf.LerpAngle(e.x,pitch,weight),
                    Mathf.LerpAngle(e.y,yaw,weight),0f);
            }
            eye=feet+Vector3.up*1.25f+rotation*Vector3.Lerp(arm,forestArm,weight);
            lens=Mathf.Lerp(lens,56.5f,weight);
            trail=Mathf.Lerp(trail,1f,weight);
        }
    }
}
