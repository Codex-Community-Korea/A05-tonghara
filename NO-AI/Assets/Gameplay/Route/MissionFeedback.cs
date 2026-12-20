using UnityEngine;
using UnityEngine.Rendering;

namespace Signa
{
    public sealed partial class GrayboxRoute
    {
        Material signalGlow;
        LineRenderer halo, beacon, surge;
        Light spill;
        float flashUntil;
        int litStep;
        Vector3 source;

        LineRenderer Ribbon(string label, int count, bool loop)
        {
            var node = new GameObject(label);
            node.transform.SetParent(transform, false);
            var line = node.AddComponent<LineRenderer>();
            line.positionCount = count;
            line.sharedMaterial = signalGlow;
            line.loop = loop;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            return line;
        }

        static void Ring(LineRenderer line, Vector3 centre, float radius, float width, Color color)
        {
            line.widthMultiplier = width;
            line.startColor = line.endColor = color;
            for (int i=0; i<line.positionCount; i++)
            {
                float a = i * 2 * Mathf.PI / line.positionCount;
                line.SetPosition(i, centre + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a))*radius);
            }
        }

        void ShowCurrent(int part)
        {
            bool active = part is 3 or 4 or 5 or 7 or 8 or 9 or 10;
            if (!signalGlow)
            {
                if (!active) return;
                signalGlow = new Material(Resources.Load<Shader>("MissionGlow"));
                halo = Ribbon("Active circuit", 48, true);
                beacon = Ribbon("Power pulse", 2, false);
                surge = Ribbon("Circuit closed", 48, true);
                spill = halo.gameObject.AddComponent<Light>();
                spill.type = LightType.Point;
                spill.range = 3.8f;
                spill.shadows = LightShadows.None;
            }
            if (litStep != part && litStep != 0 && part == litStep+1)
            {
                surge.transform.position = source;
                flashUntil = Time.time + 1.15f;
            }
            litStep = active ? part : 0;
            float remaining = Mathf.Clamp01((flashUntil-Time.time)/1.15f);
            bool show = !InCloseUp;
            halo.enabled = beacon.enabled = show && active;
            surge.enabled = show && remaining>0;
            spill.enabled = halo.enabled || surge.enabled;
            if (!spill.enabled) return;
            float pulse = .5f + .5f*Mathf.Sin(Time.time*4f);
            Color amber = new Color(1,.57f,.08f,1);
            Color mint = new Color(.11f,1,.65f,remaining);
            if (halo.enabled)
            {
                source = part switch
                {
                    3 => MaintenanceDistrict.PowerStation - Vector3.up*.43f,
                    4 => MaintenanceDistrict.LatchPosition - Vector3.up*.45f,
                    5 => MaintenanceDistrict.FirstRelayPosition - Vector3.up*.45f,
                    10 => NotebookMarker - Vector3.up*.45f,
                    _ => MaintenanceDistrict.FilmingCheckpoints[part-7] - Vector3.up*.08f
                };
                source += Vector3.up*.065f;
                Ring(halo, source, .83f+.09f*pulse, .16f, amber);
                beacon.SetPosition(0, source + Vector3.up*.45f);
                beacon.SetPosition(1, source + Vector3.up*(2.45f+.38f*pulse));
                beacon.startWidth = .35f;
                beacon.endWidth = .055f;
                beacon.startColor = amber;
                beacon.endColor = new Color(1,.72f,.22f,0);
            }
            if (surge.enabled)
                Ring(surge,surge.transform.position, .62f+1.46f*(1-remaining*remaining),.34f*remaining,mint);
            spill.transform.position = (surge.enabled ? surge.transform.position : source)+Vector3.up*.96f;
            spill.color = surge.enabled ? mint : amber;
            spill.intensity = surge.enabled ? remaining*6 : 1.65f+1.25f*pulse;
        }
    }
}
