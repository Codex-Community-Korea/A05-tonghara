using UnityEngine;

namespace Signa.Visual
{
    internal sealed class CameraClearance
    {
        // At 65 degrees this also covers the corners of a 16:9 near plane at 8 cm.
        const float Radius = .19f;
        readonly RaycastHit[] hits = new RaycastHit[24];
        float compression, shoulder;
        Vector3 lastPivot, lastBoom;
        bool tracking;

        public void Reset()
        {
            compression = shoulder = 0f;
            tracking = false;
        }

        // Look ahead only for arm length and shoulder translation. Never filter aim.
        internal static float EaseCompression(float previous,float hard,float ahead,float dt)
        {
            float wanted = Mathf.Lerp(hard,Mathf.Max(hard,ahead),.90f);
            float speed = wanted > previous ? 21f : 4.8f;
            float value = Mathf.Lerp(previous,wanted,1f-Mathf.Exp(-speed*dt));
            return Mathf.Max(hard,value < .0001f ? 0f : value);
        }

        public Vector3 Resolve(Vector3 pivot, Vector3 ideal, Transform player, float dt, float trail = 0f)
        {
            Vector3 boom = ideal-pivot;
            float length = boom.magnitude;
            if (length < .001f) { Reset(); return pivot; }
            Vector3 direction = boom/length;
            float radius = Radius + .055f*trail;
            float clear = Limit(pivot,direction,length,player,radius);
            Vector3 futurePivot = pivot, futureBoom = boom;
            float ahead = clear;
            bool predict = tracking && dt > .0001f && dt < .15f &&
                (pivot-lastPivot).sqrMagnitude < 1f && (boom-lastBoom).sqrMagnitude < 2.25f;
            if (predict)
            {
                float horizon = .16f/dt;
                futurePivot += Vector3.ClampMagnitude((pivot-lastPivot)*horizon,.67f);
                futureBoom += Vector3.ClampMagnitude((boom-lastBoom)*horizon,1.08f);
                if ((futurePivot-pivot).sqrMagnitude+(futureBoom-boom).sqrMagnitude > .0001f)
                    ahead = Limit(futurePivot,futureBoom.normalized,length,player,radius);
            }
            tracking = true;
            lastPivot = pivot;
            lastBoom = boom;

            // Compare two legal shoulder positions before shortening the boom.
            // Hysteresis keeps left/right selection steady at a narrow opening.
            Vector3 right = Vector3.Cross(direction,Vector3.up).normalized;
            float desired = 0f;
            if (Mathf.Min(clear,ahead) < length-.12f)
            {
                bool useFuture = ahead < clear-.12f;
                Vector3 origin = useFuture ? futurePivot : pivot;
                Vector3 probe = useFuture ? futureBoom.normalized*length : boom;
                float center = useFuture ? ahead : clear;
                float best = center+.09f;
                for (int sign=-1; sign<=1; sign+=2)
                {
                    Vector3 offset = probe + right*(sign*.68f);
                    float room = Limit(origin,offset.normalized,offset.magnitude,player,radius);
                    float score = room*length/offset.magnitude + sign*shoulder*.13f;
                    if (score > best)
                    {
                        desired = sign*.68f;
                        best = score;
                    }
                }
                // If there is no way around a broad wall, keep the head off axis.
                if (desired == 0 && center < 1.78f)
                    desired = (shoulder < -.1f ? -.42f : .42f)*Mathf.Clamp01((1.78f-center)/.95f);
            }
            shoulder = Mathf.MoveTowards(shoulder,desired,dt*(desired==0f?2.65f:5.5f));
            float fraction = 1f-clear/length;
            float predicted = 1f-ahead/length;
            if (Mathf.Abs(shoulder) > .001f)
            {
                // Sweep the adjusted eye too. Never interpolate through a corner.
                float weight = Mathf.Clamp01(clear/1.35f);
                Vector3 shift = right*(shoulder*weight);
                Vector3 adjusted = boom+shift;
                float room = Limit(pivot,adjusted.normalized,adjusted.magnitude,player,radius);
                if (room >= clear-.025f)
                {
                    boom = adjusted;
                    fraction = 1f-room/adjusted.magnitude;
                    predicted = Mathf.Max(fraction,.52f*predicted);
                }
            }
            // A lip can clear the centre ray but catch the translated shoulder.
            // Probe that exact ray in advance as well, including when centre is clear.
            if (predict && Mathf.Abs(shoulder) > .001f)
            {
                Vector3 next = futureBoom + boom - (ideal-pivot);
                float range = next.magnitude;
                if (range > .01f)
                    predicted = Mathf.Max(predicted,1f-Limit(futurePivot,next/range,range,player,radius)/range);
            }
            compression = EaseCompression(compression,fraction,predicted,dt);
            Vector3 eye = boom*(1f-compression);
            // The forest walls leave only ~1.25 m when facing sideways. A swept
            // offset along the wall keeps the coat in view without moving the pivot.
            float roomLeft = eye.magnitude;
            float tuck = trail * Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(2.14f,1.22f,roomLeft))
                * Mathf.Clamp01((roomLeft-.30f)/.75f);
            if (tuck > .001f)
            {
                Vector3 side = right * Mathf.Clamp(1f + shoulder*3f,-1f,1f);
                Vector3 higher = eye + tuck*(side*.49f + Vector3.up*.57f);
                float safe = Limit(pivot,higher.normalized,higher.magnitude,player,radius);
                if (safe > roomLeft) eye = higher.normalized*safe;
            }
            return pivot+eye;
        }

        float Limit(Vector3 pivot, Vector3 ray, float length, Transform player, float radius)
        {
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
