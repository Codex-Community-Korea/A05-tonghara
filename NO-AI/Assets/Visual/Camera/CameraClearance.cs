using UnityEngine;

namespace Signa.Visual
{
    internal sealed class CameraClearance
    {
        // At 65 degrees this also covers the corners of a 16:9 near plane at 8 cm.
        const float Radius = .19f;
        readonly RaycastHit[] hits = new RaycastHit[24];
        float compression;

        public void Reset() => compression = 0f;

        public Vector3 Resolve(Vector3 pivot, Vector3 ideal, Transform player, float dt)
        {
            Vector3 boom = ideal - pivot;
            float length = boom.magnitude;
            if (length < .001f) return pivot;
            Vector3 direction = boom / length;
            float clear = Limit(pivot, direction, length, player);

            // Only filter the part lost to an obstruction. Authored dolly motion
            // and mouse input remain immediate, and the eye never trails a wall.
            float obstruction = 1f - clear / length;
            compression = Mathf.Max(obstruction, compression * Mathf.Exp(-9f * Mathf.Max(dt, 0f)));
            if (compression < .0001f) compression = obstruction;
            Vector3 offset = boom * (1f - compression);
            float room = offset.magnitude;
            float shoulder = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.45f, 3.2f, room));
            shoulder *= Mathf.Clamp01(compression * 3f) * Mathf.Clamp01(room / 1.1f);
            if (shoulder <= .001f) return pivot + offset;

            // Keep the opening and the hands in view when the boom retracts.
            // Sweep again, since a doorway can block the shoulder independently.
            Vector3 right = Vector3.Cross(direction, Vector3.up);
            offset += shoulder * (.55f * right + .23f * Vector3.up);
            float adjusted = offset.magnitude;
            if (adjusted < .001f) return pivot;
            Vector3 ray = offset / adjusted;
            return pivot + ray * Limit(pivot, ray, adjusted, player);
        }

        float Limit(Vector3 pivot, Vector3 ray, float length, Transform player)
        {
            const float skin = .045f;
            float safe = length;
            int count = Physics.SphereCastNonAlloc(pivot, Radius, ray, hits,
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
