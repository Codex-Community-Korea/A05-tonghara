using System.Collections.Generic;
using UnityEngine;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        // The trail reaches the latitude of the market twice. On the wooded side
        // of the ridge use the final eastbound leg to uncover the street first.
        // Work in forest coordinates. DistrictOffset belongs to the distant roofs.
        internal static float Approach(Vector3 feet)
        {
            float north=Mathf.Clamp(feet.z,0,19);
            const float wooded=10.85f; // below both culling thresholds, including on return
            if(north<=wooded || feet.z>=24 || feet.x<=-32 || feet.y>=6) return north;
            Vector3[] trail=CityLayout.Hollow;
            float bend=trail[trail.Length-4].x;
            float door=trail[trail.Length-2].x;
            float east=Mathf.SmoothStep(0,1,Mathf.InverseLerp(bend,door,feet.x));
            float pastRidge=Mathf.SmoothStep(0,1,(feet.z-14.25f)/1.7f);
            // Return smoothly to the unmodified city for the outer flight grid.
            float outside=Mathf.Max((feet.z-22.6f)/1.4f,(-28-feet.x)/4);
            outside=Mathf.SmoothStep(0,1,Mathf.Max(outside,(feet.y-2)/4));
            float open=Mathf.Lerp(east*pastRidge,1,outside);
            return Mathf.Min(north,Mathf.Lerp(wooded,19,open));
        }
    }

    // Visibility follows the feet, never the camera yaw or pitch.
    public sealed class AvenueReveal : MonoBehaviour
    {
        static readonly int Unveil = Shader.PropertyToID("_Unveil");
        DroneCrossing crossing;
        Material surface, haze, contact;
        List<MeshRenderer> buildings, signal;
        Vector3 origin;
        float previous = -1;
        int captureThrough;
        bool cityHidden, signalHidden;

        internal void Bind(Material matter, Material air, Material sole, Vector3 seam,
                           List<MeshRenderer> city, List<MeshRenderer> beacon)
        {
            crossing = GetComponentInParent<DroneCrossing>();
            surface = matter;
            haze = air;
            contact = sole;
            buildings = city;
            signal = beacon;
            origin = seam - new Vector3(-3,0,29.42f);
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
            float stage = crossing ? VistaGeometry.Approach(crossing.FeetPosition - origin) : 19;
            if(Time.frameCount>captureThrough)
            {
                // The shader has zero coverage up to 11.35 / 14.05. Every switch,
                // including on the return walk, is safely inside that interval.
                SetVisibility(buildings,stage<(cityHidden?11.21f:10.96f),ref cityHidden);
                SetVisibility(signal,stage<(signalHidden?13.86f:13.51f),ref signalHidden);
            }
            if (previous == stage) return;
            previous = stage;
            if (surface) surface.SetFloat(Unveil, stage);
            if (haze) haze.SetFloat(Unveil, stage);
            if (contact) contact.SetFloat(Unveil, stage);
        }
    }
}
