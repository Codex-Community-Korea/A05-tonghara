using UnityEngine;

namespace Signa.Visual
{
    // The camera can swing around the hero. Use feet for a stable entrance in both directions.
    public sealed class AvenueReveal : MonoBehaviour
    {
        static readonly int Unveil = Shader.PropertyToID("_Unveil");
        DroneCrossing crossing;
        Material surface, haze, contact;
        float origin, previous = -1;

        internal void Bind(Material matter, Material air, Material sole, float seamZ)
        {
            crossing = GetComponentInParent<DroneCrossing>();
            surface = matter;
            haze = air;
            contact = sole;
            origin = seamZ - 29.42f;
            LateUpdate();
        }

        void LateUpdate()
        {
            float z = crossing ? Mathf.Clamp(crossing.FeetPosition.z - origin, 0, 19) : 19;
            if (previous == z) return;
            previous = z;
            if (surface) surface.SetFloat(Unveil, z);
            if (haze) haze.SetFloat(Unveil, z);
            if (contact) contact.SetFloat(Unveil, z);
        }
    }
}
