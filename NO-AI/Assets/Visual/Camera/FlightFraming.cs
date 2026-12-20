using UnityEngine;

namespace Signa.Visual
{
    // A single continuous orbit. SignaCamera owns time across transfers,
    // manual takeover, collision correction and the blend back to walking.
    internal static class FlightFraming
    {
        internal static Vector3 FollowLoad(Vector3 previous, Vector3 gap, float dt)
        {
            // A short low pass removes contact jitter, independent of render rate.
            return Vector3.Lerp(previous,Vector3.ClampMagnitude(gap,2.6f),
                1f-Mathf.Exp(-18f*Mathf.Max(0f,dt)));
        }

        // A single short kick along the optical axis. Never add yaw or roll.
        internal static float LaunchKick(float age)
        {
            float pulse = Mathf.Clamp01(age/.10f);
            return .032f*4f*pulse*(1f-pulse);
        }

        internal static float SpeedLens(float previous, float speed, bool coasting, float dt)
        {
            // Speed is measured from the actual feet. Keep the receiver in the
            // outside third during the short free fall, even on an early release.
            float desired = coasting ? 2.2f : Mathf.Clamp((speed-6f)*.44f,-1.5f,2.1f);
            return Mathf.Lerp(previous,desired,1f-Mathf.Exp(-9f*Mathf.Max(dt,0f)));
        }

        // The short rising hop ends on a stair landing. Hold the takeoff axis
        // instead of chasing a changing velocity or a point behind the player.
        internal static void StairFlight(Vector3 feet, Vector3 travel, Vector3 landing,
            out Vector3 eye, out Vector3 target, out float fov)
        {
            Vector3 heading = Vector3.ProjectOnPlane(travel,Vector3.up).normalized;
            float near = Ease(6.3f,.35f,Vector3.Dot(landing-feet,heading));
            float side = Mathf.Lerp(42f,57f,near)*Mathf.Deg2Rad;
            Vector3 gaze = heading*Mathf.Cos(side) - Vector3.Cross(Vector3.up,heading)*Mathf.Sin(side);
            Vector3 right = Vector3.Cross(Vector3.up,gaze);
            eye = feet + Vector3.up*(3.13f+.12f*near) - gaze*5.45f + right*(.83f-.32f*near);
            target = eye + gaze*5.45f - Vector3.up*Mathf.Lerp(.48f,.68f,near);
            fov = 66f+1.5f*near;
        }

        // Look diagonally across both practice lines to keep the receiver on
        // the right of the first drone. The west wall is just behind the pad.
        internal const float WestYaw = 78f;
        internal static void Drill(Vector3 feet, Vector3 axis, float seconds,
            out Vector3 eye, out Vector3 target, out float fov)
        {
            float lead = Ease(.28f,1.48f,seconds);
            Vector3 ahead = Quaternion.AngleAxis(-41f+13f*lead,Vector3.up)*axis.normalized;
            Vector3 gate = Quaternion.Euler(0f,WestYaw,0f)*Vector3.forward;
            // Clear the covered bank before easing towards the second drone.
            Vector3 gaze = Vector3.Slerp(gate,ahead,Ease(.26f,1.15f,seconds));
            eye = feet - gaze*5.45f + Vector3.Cross(Vector3.up,gaze)*(.60f+.34f*lead)
                + Vector3.up*(3.13f+.23f*lead);
            target = eye + gaze*5.45f - Vector3.up*(.69f+.74f*lead);
            fov = 66f+2f*lead;
        }

        // Blend the shoulder offset and the viewing direction separately.
        // Weight the real hook-to-hand separation, leaving the rider free to
        // drop across the frame during the second swing. No artificial body motion.
        internal static void Receiver(Vector3 feet, Vector3 axis, Vector3 separation, float time,
            bool drill, ref Vector3 eye, ref Vector3 target, ref float fov)
        {
            float blend = Ease(.08f,.51f,time);
            if (blend<=0f || axis.sqrMagnitude<.5f) return;
            float rise = Ease(.61f,1.23f,time);
            float tension = Ease(.32f,1.80f,separation.y);
            float side = (drill ? 44f : 31f) - 10f*rise;
            Vector3 gaze = Quaternion.AngleAxis(-side,Vector3.up)*axis;
            float distance = 5.55f+.51f*tension-.24f*rise;
            float high = 3.19f+.69f*tension+.18f*rise;
            Vector3 follow = feet-gaze*distance+Vector3.Cross(Vector3.up,gaze)*(.86f-.40f*rise)
                +Vector3.up*high;
            Vector3 aim = gaze-Vector3.up*Mathf.Tan((15f+4.6f*rise-2.4f*tension)*Mathf.Deg2Rad);
            Vector3 view = Vector3.Slerp((target-eye).normalized,aim.normalized,blend);
            eye = Vector3.Lerp(eye,follow,blend);
            target = eye+view*distance;
            fov = Mathf.Lerp(fov,68.5f+2.4f*tension-2f*rise,blend);
        }

        public static void Evaluate(float elapsed, Vector3 feet, Vector3 velocity, Vector3 landing,
            out Vector3 eye, out Vector3 target, out float fov, Vector3 suspension = default, bool first = false)
        {
            Vector3 forward = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (forward.sqrMagnitude < .0001f)
                forward = Vector3.ProjectOnPlane(landing - feet, Vector3.up);
            forward = forward.sqrMagnitude < .0001f ? Vector3.forward : forward.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            // Keep the low horizon reveal long enough to read the city below the deck.
            // Ease round the right shoulder with no roll or camera shake.
            float sweep = Ease(.025f,.53f,elapsed);
            float approach = Ease(.48f,1.36f,elapsed);
            Vector3 delta = Vector3.ProjectOnPlane(landing-feet, Vector3.up);
            float remaining = Vector3.Dot(delta,forward);
            float near = Ease(6.8f, .3f, remaining);
            // Keep a fraction of the drone's height in the composition. The feet
            // stay free to drop across the screen and to pass the hook on the upswing.
            float drop = Mathf.Clamp(suspension.y,0f,1.85f);
            float lag = Mathf.Clamp(Vector3.Dot(suspension,forward),-1.6f,1.6f);
            float load = Ease(.04f,1.52f,drop);
            // Only the low part of the first swing needs a little more foreground.
            // Unwind before the handoff. The landmark stays fixed in the city.
            float valley = first ? load*sweep*(1f-Ease(.78f,1.27f,elapsed)) : 0f;
            float arc = (6.8f + 36.2f*sweep - 10f*approach - 5f*near + 4f*load*sweep - 4.2f*valley)*Mathf.Deg2Rad;
            // Match the initial shoulder on the rooftop. The original orbit
            // starts along the diagonal and immediately swings back across it.
            if (first) arc = Mathf.Lerp(43.6f*Mathf.Deg2Rad,arc,Ease(.15f,.56f,elapsed));
            float radius = 4.23f + 1.04f*sweep + .16f*approach + .34f*load - .30f*valley;
            float height = 2.6f - .23f*sweep + .63f*approach + .28f*near + .37f*drop;
            Vector3 inward = forward*Mathf.Cos(arc) - right*Mathf.Sin(arc);
            Vector3 across = Vector3.Cross(Vector3.up, inward);
            eye = feet + height*Vector3.up - radius*inward + .31f*lag*forward;
            fov = 65f + 1.5f*sweep + 1.5f*approach + 2.25f*load;

            // Keep lead room on the travel side. Bound the aim so passing the marker
            // or catching a stationary receiver cannot swing us around to look back.
            float side = Vector3.Dot(delta,across);
            float depth = Mathf.Max(1f,radius + Vector3.Dot(delta,inward));
            float bearing = Mathf.Atan2(side,depth);
            float lead = Mathf.Lerp(.115f,.214f,sweep);
            float track = .56f*approach + .20f*near;
            float yaw = Mathf.Lerp(lead,Mathf.Clamp(.65f*bearing,-.10f,.23f),track);
            Vector3 gaze = inward*Mathf.Cos(yaw) + across*Mathf.Sin(yaw);

            // Reveal the landing lip before release without pitching down onto the roof.
            float run = Mathf.Max(1f,Vector3.Dot(landing-eye,gaze));
            float roofAngle = Mathf.Atan2(eye.y-landing.y,run)*Mathf.Rad2Deg;
            float pitch = Mathf.Lerp(17.8f,4.2f,sweep);
            float tilt = Mathf.Clamp(roofAngle-12f,11f,23f);
            pitch = Mathf.Lerp(pitch,tilt,Ease(.41f,1.16f,elapsed)) + 1.55f*load - 3f*valley;
            target = eye + radius*(gaze - Vector3.up*Mathf.Tan(pitch*Mathf.Deg2Rad));
        }

        static float Ease(float start,float end,float value) =>
            Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(start,end,value));
    }
}
