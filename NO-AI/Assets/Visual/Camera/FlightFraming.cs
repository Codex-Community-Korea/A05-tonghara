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
