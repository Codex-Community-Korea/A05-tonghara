using UnityEngine;

namespace Signa
{
    public sealed partial class GrayboxRoute
    {
        // Each cue is on the walkable side of the next turn. The HUD and
        // interaction tests share the exact reach checks used by the route.
        readonly struct Cue
        {
            public readonly Vector3 At;
            public readonly string Name;
            public readonly bool Optional;
            public Cue(Vector3 at, string name, bool optional = false)
                => (At, Name, Optional) = (at, name, optional);
            public Cue(float x, float y, float z, string name)
                : this(new Vector3(x, y, z), name) {}
        }

        void DrawDirection()
        {
            Cue cue = Direction();
            if (cue.Name != null) hud.DrawWaypoint(cue.At, cue.Name, cue.Optional);
        }

        bool SeekTools => !district.ToolsReady && (district.PowerReady ||
            !district.AtPower(crossing.FeetPosition) || !crossing.IsGrounded);

        Cue Direction()
        {
            if (crossing.State != DroneCrossing.LinkState.Ready) return default;
            Vector3 p = crossing.FeetPosition;
            if (CurrentStage >= Stage.Relay) p -= CityLayout.DistrictOffset;
            switch (CurrentStage)
            {
                case Stage.StartRoom:
                    return new Cue(0, .85f, 4.7f, "출구");
                case Stage.Courtyard:
                    if (p.x < -5.1f && !gladeHeard)
                        return Near(GladeRadio, 1.65f) ? default : new Cue(GladeRadio + new Vector3(-1.098f,.82f,0), "무전기", true);
                    if (p.z < 4.7f && p.x > -2f) return new Cue(0, .3f, 5.25f, "오솔길");
                    if (p.x < -5.1f || p.z < 7.7f && p.x > -2f)
                        return new Cue(-3, .35f, Mathf.Clamp(p.z+1.5f, 6.25f, 13.5f), "숲길");
                    return new Cue(-3, .6f, 18.5f, "시장");
                case Stage.Intersection:
                    if (p.x < -4.6f && !crossing.AtDrillPad && p.z < 22.5f) return new Cue(DroneCrossing.DrillPad,"환승 연습",true);
                    if (p.z > 22.5f) return new Cue(Mathf.Clamp(p.x,-9,2.7f), .35f, 19.4f, "교차로");
                    return new Cue(6, .45f, 21.55f, "철계단");
                case Stage.Approach:
                    if (p.z > 33.3f && p.y > 2.1f)
                        return p.x > 11.35f ? new Cue(11.1f,6.2f,34.4f,"옥상") : new Cue(CityLayout.TrainingStop, "출발선");
                    if (p.x > 17.7f && p.z < 26.3f) return new Cue(16, .35f, 21.7f, "골목 입구");
                    if (p.x > 14.4f && p.z < 28.9f) return new Cue(16.17f, .3f, 29.45f, "경사로");
                    if (p.x > 14.4f) return new Cue(16.17f, 3.18f, 34.4f, "계단참");
                    if (p.y < .5f && p.x > 8f && p.z > 22.3f) return new Cue(10.3f, .3f, 21.55f, "상가 앞");
                    if (p.y < .5f && p.x > 8f) return new Cue(16, .35f, 21.7f, "뒷골목");
                    if (p.z < 21.03f && p.y < .6f) return new Cue(6, .45f, 21.55f, "철계단");
                    if (p.x < 9.95f && p.z < 22.9f) return new Cue(DroneCrossing.PracticeLanding, "계단참");
                    return new Cue(10.3f, 6.15f, 28.75f, "옥상");
                case Stage.FirstCrossing:
                    if (!crossing.IsInLinkRange) return new Cue(CityLayout.TrainingStop, "출발선");
                    break;
                case Stage.Relay:
                    if (MaintenanceAccess) return ServiceDirection(p);
                    break;
                case Stage.SecondCrossing:
                    if (crossing.IsInLinkRange) break;
                    if (p.x > 29f) return p.z > 36.93f ? DistrictBend(30.2f,4.8f,36.65f,"출구") : DistrictBend(28.1f,4.8f,36.65f,"통로");
                    if (p.z < 42.5f && p.x > 26f) return DistrictBend(28.1f,4.8f,43,"지름길");
                    return DistrictBend(22,4.8f,43,"출발선");
                case Stage.DistrictRelays:
                    Vector3 terminal = MaintenanceDistrict.FilmingCheckpoints[RelaysActivated-1];
                    if (Near(terminal,1.25f)) break;
                    if (RelaysActivated == 2)
                    {
                        if (p.z < 52.45f) return DistrictBend(34.7f,3.2f,52.55f,"외부 계단");
                        if (p.z < 55.5f) return DistrictBend(34.7f,2.3f,56,"아래 골목");
                    }
                    if (RelaysActivated == 3 && p.x < 37.85f) return DistrictBend(38.1f,2.3f,56,"복귀 계단");
                    return new Cue(terminal, RelaysActivated == 1 ? "단말" : RelaysActivated == 2 ? "가로등" : "환기탑");
                case Stage.Notebook:
                    if (!Near(NotebookMarker, 2f)) return new Cue(NotebookMarker,"노트북");
                    break;
                case Stage.FinalCrossing:
                    if (!crossing.IsInLinkRange) return DistrictBend(37, 3.2f, 49, "출발선");
                    break;
            }
            return default;
        }

        static Cue DistrictBend(float x,float y,float z,string title) =>
            new(new Vector3(x,y,z) + CityLayout.DistrictOffset, title);

        Cue ServiceDirection(Vector3 p)
        {
            // The central door remains locked until the first transmission.
            // The outer stairs go around either end of its two guards.
            bool outside = p.x > 25.7f;
            if (!district.Prepared)
            {
                bool tools = SeekTools;
                Vector3 target = tools ? MaintenanceDistrict.ToolStation : MaintenanceDistrict.PowerStation;
                if (Near(target,1.35f)) return default;
                bool atEnd = tools ? p.z < 39.25f : p.z > 46.7f;
                if (atEnd) return new Cue(target, tools ? "공구함" : "전력함");
                // Cross to the opposite side via the return stairs. The lip of
                // the main roof is higher than a normal step from the tool side.
                if (!outside && (tools ? p.z > 46.8f : p.z < 39.20f))
                    return DistrictBend(28.1f,4.75f,tools ? 48.4f : 37.5f,"정비 통로");
                if (outside)
                {
                    float level = tools ? 37.5f : 48.4f;
                    if (p.x < 27.55f && Mathf.Abs(p.z-level) > 1.25f)
                        return DistrictBend(28.1f,4.75f,p.z,"정비 통로");
                    return DistrictBend(28.1f,4.75f,level, tools ? "내려가는 계단" : "올라가는 계단");
                }
                if (Mathf.Abs(p.x-21.6f) > .66f && p.z>39.1f && p.z<46.9f)
                    return DistrictBend(21.6f,4.75f,Mathf.Clamp(p.z,40.4f,45.6f),"계단 입구");
                return DistrictBend(21.6f,tools ? 3.8f : 5.55f,tools ? 37.5f : 48.4f, tools ? "낮은 골목" : "위쪽 데크");
            }
            if (district.Unlocked && Near(MaintenanceDistrict.FirstRelayPosition,1.35f)) return default;
            if (!district.Unlocked && district.NearLatch) return default;
            if (!outside && p.z > 39.3f && p.z < 46.6f)
                return DistrictBend(21.6f,5.55f,48.4f,"위쪽 데크");
            if (p.x < 27.45f && (p.z < 40.6f || p.z > 45.4f))
                return DistrictBend(28.1f,4.75f,p.z < 40.6f ? 37.5f : 48.4f,"정비 통로");
            if (!district.Unlocked)
            {
                if (Mathf.Abs(p.z-43f) > .7f) return DistrictBend(28.1f,4.75f,43f,"환풍기");
                return new Cue(MaintenanceDistrict.LatchPosition,"점검 레버");
            }
            if (p.x < 27.65f) return DistrictBend(28.1f,4.75f,43,"정비 통로");
            if (p.x < 29.4f && p.z > 36.9f) return DistrictBend(28.1f,4.75f,36.65f,"차폐벽 옆");
            if (p.x < 29.6f) return DistrictBend(30.2f,4.75f,36.65f,"안쪽 통로");
            return new Cue(MaintenanceDistrict.FirstRelayPosition,"중계기");
        }
    }
}
