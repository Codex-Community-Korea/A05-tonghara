using System.Collections.Generic;
using UnityEngine;

namespace Signa.Visual
{
    // Visibility follows the continuous route distance, never the camera yaw or pitch.
    public sealed class AvenueReveal : MonoBehaviour
    {
        static readonly int Unveil = Shader.PropertyToID("_Unveil");
        DroneCrossing crossing;
        Material surface, haze, contact;
        List<MeshRenderer> buildings, signal;
        float origin, previous = -1;
        int captureThrough;
        bool cityHidden, signalHidden;

        internal void Bind(Material matter, Material air, Material sole, float seamZ,
                           List<MeshRenderer> city, List<MeshRenderer> beacon)
        {
            crossing = GetComponentInParent<DroneCrossing>();
            surface = matter;
            haze = air;
            contact = sole;
            buildings = city;
            signal = beacon;
            origin = seamZ - 29.42f;
            // The junction probe captures all six faces at startup. Its view is
            // optically separate from the walking camera (see SignaVistaV2).
            captureThrough = Time.frameCount + 2;
            LateUpdate();
        }

        static void SetVisibility(List<MeshRenderer> group, bool hidden, ref bool current)
        {
            if(hidden==current)return;
            current=hidden;
            for(int i=0;i<group.Count;i++)
                if(group[i])group[i].forceRenderingOff=hidden;
        }

        void LateUpdate()
        {
            if(buildings==null)return;
            float z = crossing ? Mathf.Clamp(crossing.FeetPosition.z - origin, 0, 19) : 19;
            if(Time.frameCount>captureThrough)
            {
                // The shader has zero coverage up to 11.35 / 14.05. Every switch,
                // including on the return walk, is safely inside that interval.
                SetVisibility(buildings,z<(cityHidden?11.21f:10.96f),ref cityHidden);
                SetVisibility(signal,z<(signalHidden?13.86f:13.51f),ref signalHidden);
            }
            if (previous == z) return;
            previous = z;
            if (surface) surface.SetFloat(Unveil, z);
            if (haze) haze.SetFloat(Unveil, z);
            if (contact) contact.SetFloat(Unveil, z);
        }
    }
}
