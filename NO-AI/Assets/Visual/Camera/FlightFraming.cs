using UnityEngine;

namespace Signa.Visual
{
    // Shot A. The rig owns mouse handoff, collision correction and the return to walking.
    internal static class FlightFraming
    {
        public static void Evaluate(float elapsed, Vector3 feet, Vector3 velocity, Vector3 landing,
            out Vector3 eye, out Vector3 target, out float fov)
        {
            Vector3 forward = Vector3.ProjectOnPlane(velocity, Vector3.up);
            if (forward.sqrMagnitude < .0001f)
                forward = Vector3.ProjectOnPlane(landing - feet, Vector3.up);
            forward = forward.sqrMagnitude < .0001f ? Vector3.forward : forward.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);

            // Brief tension in the lines, then an arc to the right and a clear landing view.
            float pull = Ease(0f, .10f, elapsed);
            float sweep = Ease(.10f, .48f, elapsed);
            float aim = Ease(.48f, .94f, elapsed);
            float arc = (30f * sweep - 11f * aim) * Mathf.Deg2Rad;
            float distance = 4.2f - .45f * pull + 1.85f * sweep - .50f * aim;
            float height = 2.6f - .15f * pull + .85f * sweep + .90f * aim;
            eye = feet + height * Vector3.up
                + distance * (Mathf.Sin(arc) * right - Mathf.Cos(arc) * forward);
            fov = 65f + 5f * sweep - 3f * aim;

            // Keep the drone in frame if the player holds past the centre of the roof.
            // Limit downward pitch smoothly between 33 and 35 degrees.
            target = Vector3.Lerp(feet + Vector3.up * 1.40f, landing, .24f + .76f * aim);
            Vector3 flat = Vector3.ProjectOnPlane(target - eye, Vector3.up);
            float depth = Mathf.Max(.01f, flat.magnitude);
            float pitch = Mathf.Atan2(eye.y - target.y, depth) * Mathf.Rad2Deg;
            if (pitch > 33f)
            {
                float u = Mathf.Clamp01((pitch - 33f) * .25f);
                float limited = 33f + 2f * u * (2f - u);
                target.y = eye.y - depth * Mathf.Tan(limited * Mathf.Deg2Rad);
            }
        }

        static float Ease(float start, float end, float time) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));
    }
}
