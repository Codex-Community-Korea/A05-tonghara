using UnityEngine;

namespace Signa.Visual
{
    internal sealed class CameraClearance
    {
        // At 65 degrees this also covers the corners of a 16:9 near plane at 8 cm.
        const float Radius = .19f;
        readonly RaycastHit[] hits = new RaycastHit[24];
        float compression, shoulder;
        Vector3 lastEye;
        public float LiftPitch { get; private set; }
        Vector3 lastPivot, lastBoom;
        bool tracking;

        public void Reset()
        {
            compression = LiftPitch = shoulder = 0f;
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
            float trail = 0f, bool walk = true)
        {
            Vector3 boom = ideal-pivot;
            float length = boom.magnitude;
            if (length < .001f) { Reset(); return pivot; }
            Vector3 direction = boom/length;
            float radius = Radius + .055f*trail;
            float clear = Limit(pivot,direction,length,player,radius);
            float ahead = clear;
            Vector3 step = pivot-lastPivot, turn = boom-lastBoom;
            bool continuous = tracking && dt > .0001f && dt < .15f &&
                step.sqrMagnitude < 1f && turn.sqrMagnitude < 2.25f;
            Vector3 side = Vector3.Cross(direction,Vector3.up).normalized;
            Vector3 probeOrigin = pivot, probeRay = boom;
            Vector3 travel = Vector3.zero, arc = Vector3.zero;
            if (continuous)
            {
                float horizon = .16f/dt;
                travel = Vector3.ClampMagnitude(step*horizon,.70f);
                arc = Vector3.ClampMagnitude(turn*horizon,1.15f);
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
            if (walk && continuous && ahead < 1.2f) room = Mathf.Min(room,ahead+.20f);
            Vector3 eye = direction*room;
            // Keep the same shoulder throughout the turn. The vertical portion of
            // the orbit is independent of the remaining horizontal clearance.
            if (walk && room < 2.60f && (compression > 0f || LiftPitch > .01f))
            {
                float tuck = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.60f,.25f,room));
                eye += side*((.24f+shoulder*.4f)*tuck);
                eye.y = Mathf.Lerp(eye.y,Mathf.Max(eye.y,1.98f),tuck);
            }
            if (walk && continuous && (compression > 0f || LiftPitch > .01f))
                eye = Vector3.MoveTowards(lastEye-pivot,eye,dt*18f);
            // When a corner clips the shoulder, slide toward the vertical axis.
            // Test the overhead route first so a ceiling still wins over distance.
            if (walk && (compression > 0f || LiftPitch > .01f))
            {
                float reach = eye.magnitude;
                float safe = Limit(pivot,eye.normalized,reach,player,radius);
                if (safe < reach-.0001f)
                {
                    Vector3 result = eye.normalized*safe;
                    Vector3 high = Vector3.up*Mathf.Max(eye.y,1.96f);
                    if (safe < 1.90f && Limit(pivot,Vector3.up,high.y,player,radius) >= high.y)
                    {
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
                        if (Limit(lastEye,travelEye.normalized,travelEye.magnitude,player,radius-.035f)
                            < travelEye.magnitude-.001f)
                        {
                            Vector3 under = eye;
                            under.y = lastEye.y-pivot.y;
                            Vector3 slide = pivot+under-lastEye;
                            if (Limit(lastEye,slide.normalized,slide.magnitude,player,radius-.035f) >= slide.magnitude &&
                                Limit(pivot,under.normalized,under.magnitude,player,radius) >= under.magnitude)
                                result = under;
                        }
                    }
                    eye = result;
                }
            }
            float lift = Mathf.Asin(Mathf.Clamp(eye.normalized.y,-1f,1f))
                - Mathf.Asin(Mathf.Clamp(direction.y,-1f,1f));
            LiftPitch = walk ? Mathf.MoveTowards(LiftPitch,Mathf.Max(0f,lift*Mathf.Rad2Deg*.90f),
                continuous ? 175f*dt : 180f) : 0f;
            tracking = true;
            lastPivot = pivot;
            lastBoom = boom;
            lastEye = pivot+eye;
            return lastEye;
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
