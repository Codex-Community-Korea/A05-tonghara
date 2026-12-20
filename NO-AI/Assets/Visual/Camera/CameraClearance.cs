using UnityEngine;

namespace Signa.Visual
{
    internal sealed class CameraClearance
    {
        // At 65 degrees this also covers the corners of a 16:9 near plane at 8 cm.
        const float Radius = .19f;
        readonly RaycastHit[] hits = new RaycastHit[24];
        const float Minimum = 1.90f;
        float compression, shoulder, renderedLift, pitchStep, walkingFov, pitchBlend;
        Vector3 lastEye, displayed;
        public float LiftPitch { get; private set; }
        public float Relief { get; private set; }
        public float CutDepth { get; private set; }
        Vector3 lastPivot, lastBoom, lastBack;
        float rising, stillTime, previousClear;
        bool tracking;

        public void Reset()
        {
            compression = LiftPitch = Relief = CutDepth = shoulder = 0f;
            renderedLift = pitchStep = walkingFov = 0f;
            stillTime = 0f;
            tracking = false;
        }

        // Look ahead only for arm length and shoulder translation. Never filter aim.
        internal static float EaseCompression(float previous,float hard,float ahead,float dt)
        {
            float wanted = Mathf.Max(hard,ahead);
            // A 160 ms forecast gives eight samples at 50 Hz. Spread the
            // contraction over those samples, with a slower exponential release.
            float value = wanted > previous ? Mathf.MoveTowards(previous,wanted,6.4f*dt)
                : Mathf.Lerp(previous,wanted,1f-Mathf.Exp(-4.8f*dt));
            return Mathf.Max(hard,value < .0001f ? 0f : value);
        }

        public Vector3 Resolve(Vector3 pivot, Vector3 ideal, Transform player, float dt,
            float trail = 0f, bool walk = true, Vector3 back = default)
        {
            Vector3 boom = ideal-pivot;
            float length = boom.magnitude;
            if (length < .001f) { Reset(); return pivot; }
            Vector3 direction = boom/length;
            float radius = Radius + .055f*trail;
            float clear = Limit(pivot,direction,length,player,radius);
            float ahead = clear;
            Vector3 step = pivot-lastPivot, turn = boom-lastBoom;
            // A stationary jamb can alternate between two valid shoulder
            // solutions. Once settled keep the same eye until either the
            // player, the input or the obstruction actually moves.
            bool still = walk && tracking && lastBack.sqrMagnitude>.9f && dt>0f && dt<.15f &&
                step.sqrMagnitude<1e-8f && turn.sqrMagnitude<1e-8f && Mathf.Abs(clear-previousClear)<.001f;
            stillTime = still ? stillTime+dt : 0f;
            previousClear = clear;
            if (stillTime >= .22f && clear<length-.08f && (displayed-pivot).sqrMagnitude<7.29f)
            {
                var hold = displayed-pivot;
                float depth = Mathf.Max(0f,hold.magnitude-CutDepth);
                if (Limit(pivot,hold.normalized,depth,player,radius)>=depth-.001f)
                {
                    pitchStep=0f;
                    return displayed;
                }
            }
            Vector3 forecast = turn;
            // A fast look changes the orbit basis immediately. Transport the
            // existing boom in yaw so its height doesn't reset on a large delta.
            if (walk && tracking && dt>.0001f && dt<.15f && step.sqrMagnitude<1f &&
                back.sqrMagnitude>.9f && lastBack.sqrMagnitude>.9f)
            {
                float cosine = Vector3.Dot(lastBack,back);
                if (1f-cosine > 2.2f*dt*dt)
                {
                    float sine = Vector3.Cross(lastBack,back).y;
                    Vector3 Pan(Vector3 v) => new Vector3(v.x*cosine+v.z*sine,v.y,v.z*cosine-v.x*sine);
                    lastEye = lastPivot + Pan(lastEye-lastPivot);
                    displayed = lastPivot + Pan(displayed-lastPivot);
                    turn = boom-Pan(lastBoom);
                }
            }
            lastBack = walk ? back : Vector3.zero;
            bool continuous = tracking && dt > .0001f && dt < .15f &&
                step.sqrMagnitude < 1f && turn.sqrMagnitude < 2.25f;
            Vector3 side = Vector3.Cross(direction,Vector3.up).normalized;
            Vector3 probeOrigin = pivot, probeRay = boom;
            Vector3 travel = Vector3.zero, arc = Vector3.zero;
            if (continuous)
            {
                float horizon = .16f/dt;
                travel = Vector3.ClampMagnitude(step*horizon,1.08f);
                arc = Vector3.ClampMagnitude(forecast*horizon,1.15f);
                if (travel.sqrMagnitude+arc.sqrMagnitude > .0001f)
                {
                    // A narrow jamb may be clear again at the end of the sweep.
                    for (int i=1; i<=2; i++)
                    {
                        float t = i*.5f;
                        Vector3 ray = (boom+arc*t).normalized;
                        float check = Limit(pivot+travel*t,ray,length,player,radius);
                        if (check < ahead)
                        {
                            ahead = check;
                            probeOrigin = pivot+travel*t;
                            probeRay = ray*length;
                        }
                    }
                }
            }
            float desired = 0f;
            if (walk && ahead < length-.05f)
            {
                float best = ahead+.08f;
                for (int sign=-1; sign<=1; sign+=2)
                {
                    Vector3 alt = probeRay+side*(sign*.69f);
                    float free = Limit(probeOrigin,alt.normalized,length,player,radius);
                    if (free > best)
                    {
                        best = free;
                        desired = sign*.69f;
                    }
                }
            }
            shoulder = Mathf.MoveTowards(shoulder,desired,dt*(desired==0f ? 2.6f : 5.8f));
            if (walk && Mathf.Abs(shoulder)>.001f)
            {
                Vector3 shift = side*shoulder;
                direction = (boom+shift).normalized;
                clear = Limit(pivot,direction,length,player,radius);
                float alt = Limit(pivot+travel,(boom+arc+shift).normalized,length,player,radius);
                alt = Mathf.Min(alt,Limit(pivot+.5f*travel,(boom+.5f*arc+shift).normalized,length,player,radius));
                ahead = Mathf.Min(alt,Mathf.Lerp(ahead,alt,.72f));
            }
            compression = EaseCompression(compression,1f-clear/length,1f-ahead/length,dt);
            float room = length*(1f-compression);
            Vector3 eye = direction*room;
            float lift = walk ? Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.01f,.75f,compression)) : 0f;
            if (walk && continuous && ahead < 1.45f)
            {
                // Start climbing before a fast sidestep reaches the end of the wall.
                room = Mathf.Min(room,ahead+.32f);
                lift = Mathf.Max(lift,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.45f,.4f,ahead)));
                eye = direction*room;
            }
            if (lift>0f)
            {
                float rise = Mathf.Min(3.42f,length*.93f);
                eye += side*((.38f+shoulder*.37f)*lift);
                eye.y = Mathf.Lerp(eye.y,Mathf.Max(eye.y,rise),lift);
                // Avoid passing over the head when the side arm runs out of room.
                // SweepCorner still checks this candidate against the parapet.
                float reach = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.6f,3.2f,eye.y));
                eye += back*Mathf.Max(0f,1.75f*reach-Vector3.Dot(eye,back));
            }
            if (walk && continuous && (compression > 0f || LiftPitch > .01f))
                eye = Vector3.MoveTowards(lastEye-pivot,eye,dt*18f);
            if (walk)
                eye = SweepCorner(pivot,eye,side,player,radius,continuous,dt);
            eye = FrameFromCover(pivot,eye,player,radius,walk,continuous,dt,trail);

            // Follow the actual elevation, including recovery. Keep a small dead band
            // so the correction does not chase minor changes in the surface normal.
            float angle = Mathf.Asin(Mathf.Clamp(eye.normalized.y,-1f,1f))
                - Mathf.Asin(Mathf.Clamp(direction.y,-1f,1f));
            float correction = Mathf.Max(0f,angle*Mathf.Rad2Deg*.93f);
            float next = Mathf.MoveTowards(LiftPitch,correction,continuous?dt*158f:180f);
            rising = continuous && step.sqrMagnitude>dt*dt ? Mathf.InverseLerp(45f,135f,(next-LiftPitch)/dt) : 0f;
            LiftPitch = walk ? Mathf.Clamp(next,correction-17f,correction+16f) : 0f;
            float close = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.015f,.50f,compression));
            Relief = Mathf.MoveTowards(Relief,walk?close:0f,dt*(close>Relief?2.2f:1.7f));
            pitchStep = continuous ? dt*105f : 180f;
            pitchBlend = continuous ? 1f-Mathf.Exp(-dt*14f) : 1f;
            if (!walk) renderedLift=walkingFov=0f;
            tracking = true;
            lastPivot = pivot;
            lastBoom = boom;
            return pivot+eye;
        }

        Vector3 SweepCorner(Vector3 pivot,Vector3 eye,Vector3 side,Transform player,
            float radius,bool continuous,float dt)
        {
            // When a corner clips the shoulder, slide toward the vertical axis.
            // Test the overhead route first so a ceiling still wins over distance.
            if (compression > 0f || LiftPitch > .01f)
            {
                float reach = eye.magnitude;
                float safe = Limit(pivot,eye.normalized,reach,player,radius);
                if (safe < reach-.0001f)
                {
                    Vector3 result = eye.normalized*safe;
                    Vector3 high = Vector3.up*Mathf.Max(eye.y,3.08f);
                    if (Limit(pivot,Vector3.up,high.y,player,radius) >= high.y)
                    {
                        // Clear a parapet by the smallest elevation change possible.
                        Vector3 above = new Vector3(eye.x,high.y,eye.z);
                        if (safe>2.6f && Limit(pivot,above.normalized,above.magnitude,player,radius)>=above.magnitude)
                            high=above;
                        Vector3 blocked = eye;
                        for (int i=0; i<5; ++i)
                        {
                            Vector3 test = (high+blocked)*.5f;
                            if (Limit(pivot,test.normalized,test.magnitude,player,radius) >= test.magnitude)
                                high = test;
                            else blocked = test;
                        }
                        result = high;
                    }
                    // A lintel can separate two individually clear endpoints.
                    // Exit underneath it before raising the eye on the far side.
                    if (continuous)
                    {
                        Vector3 travelEye = pivot + result - lastEye;
                        if (travelEye.magnitude > dt*18.1f ||
                            Limit(lastEye,travelEye.normalized,travelEye.magnitude,player,radius-.035f)
                                < travelEye.magnitude-.001f)
                        {
                            Vector3 under = eye;
                            under.y = lastEye.y-pivot.y;
                            Vector3 slide = pivot+under-lastEye;
                            // Keep gaining headroom while sliding out from under the eave.
                            float up = Mathf.Min(dt*4f, Mathf.Max(0f,eye.y-under.y));
                            if (up > .001f)
                            {
                                float space = Limit(pivot+under,Vector3.up,up,player,radius);
                                under.y += space;
                                slide.y += space;
                            }
                            if (Limit(lastEye,slide.normalized,slide.magnitude,player,radius-.035f) >= slide.magnitude &&
                                Limit(pivot,under.normalized,under.magnitude,player,radius) >= under.magnitude)
                                result = under;
                        }
                    }
                    eye = result;
                }
            }
            if (eye.sqrMagnitude < Minimum*Minimum && compression>0f)
            {
                // The roof can prevent climbing even though the doorway is open.
                // Restore as much distance as the same ray still admits.
                float range=Limit(pivot,eye.normalized,Minimum,player,radius);
                if (range>eye.magnitude) eye=eye.normalized*range;
            }
            // Both endpoints can clear a beam while the chord between them does not.
            if (continuous && (compression>0f || LiftPitch>0f))
            {
                Vector3 span = pivot+eye-lastEye;
                if (span.magnitude > dt*18.05f)
                {
                    Vector3 dir = span.normalized;
                    float cap = Limit(lastEye,dir,18f*dt,player,radius-.035f);
                    Vector3 stepEye = lastEye + dir*cap-pivot;
                    if (Limit(pivot,stepEye.normalized,stepEye.magnitude,player,radius)>=stepEye.magnitude)
                        eye=stepEye;
                    else
                    {
                        // Advance horizontally under the lintel instead of crossing it.
                        Vector3 along = Vector3.ProjectOnPlane(span,Vector3.up).normalized;
                        float slide = Limit(lastEye,along,18f*dt,player,radius-.035f);
                        Vector3 flat = lastEye+along*slide-pivot;
                        if (Limit(pivot,flat.normalized,flat.magnitude,player,radius)>=flat.magnitude)
                            eye=flat;
                    }
                }
            }
            if (eye.sqrMagnitude<Minimum*Minimum)
                eye = UnderCover(pivot,eye,side,player,radius,continuous);
            return eye;
        }

        Vector3 FrameFromCover(Vector3 pivot,Vector3 eye,Transform player,float radius,
            bool walk,bool continuous,float dt,float trail)
        {
            // Under a low roof, both the wall and ceiling can be within arm's
            // reach. Keep the cast endpoint inside, moving only the projection
            // back along that same ray. Clip the extension before the first hit.
            lastEye = pivot+eye;
            bool exitingCover=CutDepth>0f;
            CutDepth = 0f;
            if (walk && eye.sqrMagnitude<Minimum*Minimum)
            {
                float gap=eye.magnitude;
                Vector3 ray = gap>.001f ? eye/gap : Vector3.up;
                if (gap<.89f)
                {
                    ray=Vector3.up;
                    gap=Limit(pivot,ray,Minimum,player,radius);
                }
                CutDepth = Mathf.Max(0f,Minimum-gap)+.05f;
                eye=ray*Minimum;
            }
            if (walk && continuous && (exitingCover || CutDepth>0f || compression>0f || LiftPitch>.01f))
            {
                // Limit zoom relative to the actor. World-space speed alone allows
                // a sprint towards the eye to compound the shortening of the arm.
                Vector3 previous = displayed-lastPivot;
                // A tall open wall needs a faster upward arc than a low eave.
                float open = (1f-trail)*Mathf.InverseLerp(2.7f,3.2f,previous.magnitude);
                float speed = exitingCover ? 9f : Mathf.Lerp(12f,18f,open);
                Vector3 eased = Vector3.MoveTowards(previous,eye,dt*speed);
                float rate = Mathf.Lerp(3.8f,9.5f,Mathf.InverseLerp(2.65f,3.65f,previous.magnitude));
                eased.y = Mathf.MoveTowards(previous.y,eased.y,dt*Mathf.Lerp(rate,15f,open));
                float inward = Mathf.Lerp(5.4f,8f,Mathf.InverseLerp(3f,3.6f,previous.magnitude));
                float floor = Mathf.Max(Minimum,previous.magnitude-dt*inward);
                if (eased.sqrMagnitude<floor*floor) eased=eased.normalized*floor;
                float visible=Limit(pivot,eased.normalized,eased.magnitude,player,radius);
                if (visible>.83f && (visible>=1.51f || eased.magnitude<2.7f))
                {
                    eye=eased;
                    CutDepth=visible<eye.magnitude-.0001f?eye.magnitude-visible+.05f:0f;
                }
            }
            displayed=pivot+eye;
            return eye;
        }

        // A sloped arm may run into a ceiling just before the player clears a
        // doorway. Look for an equally high point farther back along the floor.
        Vector3 UnderCover(Vector3 pivot,Vector3 eye,Vector3 side,
            Transform player,float radius,bool continuous)
        {
            const float minimum = Minimum;
            float height = Mathf.Clamp(eye.y,0f,minimum);
            Vector3 flat = Vector3.ProjectOnPlane(eye,Vector3.up).normalized;
            float radiusXZ = Mathf.Sqrt(minimum*minimum-height*height);
            Vector3 best = eye;
            float score = float.MaxValue;
            Vector3 previous = continuous ? lastEye-pivot : eye;
            for (int k=0; k<=6; ++k)
            {
                int sign=(k%2==0 ? -1:1);
                float bias=sign*((k+1)/2)*.34f;
                Vector3 trial = (flat+side*bias).normalized*radiusXZ + Vector3.up*height;
                float cost=(trial-previous).sqrMagnitude+.12f*(trial-eye).sqrMagnitude;
                if (cost>=score || Limit(pivot,trial.normalized,minimum,player,radius)<minimum-.0001f) continue;
                Vector3 delta = trial-previous;
                if (continuous && Limit(lastEye,delta.normalized,delta.magnitude,player,radius-.035f)<delta.magnitude-.001f)
                    continue;
                best=trial;
                score=cost;
            }
            return best;
        }

        // Camera-only correction, computed in view space. A low wall may lift
        // the eye faster than the pitch filter, especially during a sprint.
        public float FitPitch(Vector3 offset, Vector3 back, float pitch, float fov)
        {
            // A nearly side-on camera can see the head and foot at opposite
            // edges. Keep the safety angles continuous across that singularity.
            float depth = Mathf.Max(.74f,Vector3.Dot(offset,back));
            float foot = Mathf.Atan2(offset.y+1.25f,depth)*Mathf.Rad2Deg;
            float head = Mathf.Atan2(offset.y-.60f,depth)*Mathf.Rad2Deg;
            float pad = .47f*fov;
            // In a gentle rise, leave more of the vertical motion to the
            // lens framing margin, keeping fine mouse input legible.
            float lead = Mathf.InverseLerp(.28f*fov,.43f*fov,foot-pitch-renderedLift);
            float climb = Mathf.InverseLerp(2.8f,3.5f,offset.magnitude) *
                rising * Mathf.InverseLerp(.9f,1.7f,offset.y);
            lead = Mathf.Max(lead,climb);
            // Leave a stable margin below the boots without forcing the
            // player to aim straight down merely because the arm rose.
            float upper = Mathf.Max(20f,foot-pad+3f-pitch);
            float wanted = Mathf.Max(0f,LiftPitch-4f*(1f-lead));
            wanted = Mathf.Lerp(wanted,Mathf.Min(wanted,upper),Mathf.InverseLerp(2.7f,3.25f,offset.magnitude));
            float correction = Mathf.Lerp(renderedLift,wanted,Mathf.Lerp(pitchBlend,1f,lead));
            if (Mathf.Abs(correction)<.01f) correction=0f;
            float target = pitch + Mathf.MoveTowards(renderedLift,correction,pitchStep*(1f+.22f*lead));
            if (Relief>0f || LiftPitch>0f || renderedLift>.01f)
            {
                target = Mathf.Max(foot-pad,target);
                target = Mathf.Min(head+pad,target);
            }
            renderedLift=Mathf.Clamp(target,-65f,78f)-pitch;
            return renderedLift;
        }

        public float FitFov(float ordinary,float dt)
        {
            float target=Mathf.Lerp(ordinary,72f,Relief);
            walkingFov = walkingFov>0f ? Mathf.MoveTowards(walkingFov,target,dt*55f) : target;
            return walkingFov;
        }

        // Many railings, branches and signs are render-only. Keep nearby scenery
        // behind the near plane, but never cut the ground at the bottom of the
        // viewport or the back of the coat. Airborne hooks use the original lens.
        internal static float Foreground(Vector3 offset, Vector3 front, float fov)
        {
            float depth = -Vector3.Dot(front,offset);
            float down = -front.y + Mathf.Sqrt(Mathf.Max(0f,1f-front.y*front.y))
                * Mathf.Tan(fov*.5f*Mathf.Deg2Rad);
            float floor = (offset.y+1.05f)/Mathf.Max(.01f,down);
            float coat = Mathf.Lerp(.93f,1.46f,Mathf.InverseLerp(2.1f,3.2f,depth));
            return Mathf.Max(.07f,Mathf.Min(2.45f,Mathf.Min(depth-coat,floor)));
        }

        float Limit(Vector3 pivot, Vector3 ray, float length, Transform player, float radius)
        {
            if (length < .00001f) return length;
            const float skin = .045f;
            float safe = length;
            int count = Physics.SphereCastNonAlloc(pivot, radius, ray, hits,
                length + .25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
            {
                Collider obstacle = hits[i].collider;
                Transform t = obstacle.transform;
                if (player && (t == player || t.IsChildOf(player))) continue;
                // The book ledge sits in front of the start room's wall collider.
                float padding = skin + (t.name == "Start Room Back Wall" ? .18f : 0f);
                safe = Mathf.Min(safe, Mathf.Max(0f, hits[i].distance - padding));
            }
            return safe;
        }
    }
}
