using UnityEngine;

namespace Signa.Visual
{
    // Cut straight to the courtyard on FinalLinked. The caller owns timing and retry.
    internal static class WindowReveal
    {
        public static bool TryPose(Transform anchor, float elapsed,
            out Vector3 eye, out Quaternion rotation, out float fov)
        {
            eye = default;
            rotation = Quaternion.identity;
            fov = 65f;
            if (!anchor || !anchor.gameObject.activeInHierarchy) return false;

            // WindowAnchor faces into the room. Hold the receiver and open panes in
            // the wide shot, then move closer as the clamp drops and the ID lights.
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, 1.15f, elapsed));
            float push = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, 2.60f, elapsed));
            Vector3 normal = anchor.forward;
            eye = anchor.position + normal * Mathf.Lerp(2.14f, 1.22f, push)
                - anchor.up * (.15f * (1f - rise));
            rotation = Quaternion.LookRotation(-normal, anchor.up)
                * Quaternion.Euler(4f * (1f - rise), 0f, 0f);
            fov = Mathf.Lerp(65f, 45f, push);
            return true;
        }
    }
}
