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
            if (!string.IsNullOrEmpty(cue.Name)) hud.DrawWaypoint(cue.At, cue.Name, cue.Optional);
        }

        Cue Direction()
        {
            if (crossing.State != DroneCrossing.LinkState.Ready) return default;
            Vector3 p = crossing.FeetPosition;
            if (CurrentStage >= Stage.Relay) p -= CityLayout.DistrictOffset;
            if (CurrentStage >= Stage.DistrictRelays) p -= CityLayout.RecordsOffset;
            switch (CurrentStage)
            {
                case Stage.StartRoom:
                    return new Cue(0, .85f, 4.7f, "출구");
                case Stage.Courtyard:
                    return ForestBend(p);
                case Stage.Intersection:
                    if (p.x < -4.6f && p.z < 22.5f) return new Cue(-3,.47f,19,string.Empty);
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
                    if (p.x < 9.95f && p.z < 22.9f) return new Cue(new Vector3(10.3f,2.88f,21.72f), "계단참");
                    return new Cue(10.3f, 6.15f, 28.75f, "옥상");
                case Stage.FirstCrossing:
                    if (!crossing.IsInLinkRange) return new Cue(CityLayout.TrainingStop, "출발선");
                    break;
                case Stage.Relay:
                    if (MaintenanceAccess) return ServiceDirection(p);
                    break;
                case Stage.SecondCrossing when IsPublicDemo:
                    return new Cue(CityLayout.Records, "기록동");
                case Stage.SecondCrossing:
                    if (crossing.IsInLinkRange) break;
                    if (p.x > 29f) return p.z > 36.93f ? DistrictBend(30.2f,4.8f,36.65f,"출구") : DistrictBend(28.1f,4.8f,36.65f,"통로");
                    if (p.z < 42.5f && p.x > 26f) return DistrictBend(28.1f,4.8f,43,"지름길");
                    return DistrictBend(22,4.8f,43,"출발선");
                case Stage.DistrictRelays:
                    if (IsPublicDemo) break;
                    Vector3 terminal = MaintenanceDistrict.FilmingCheckpoints[RelaysActivated-1];
                    if (Near(terminal,1.25f)) break;
                    if (RelaysActivated == 2)
                    {
                        if (p.z < 52.45f+CityLayout.Gallery) return RecordsBend(34.7f,3.2f,52.55f,"외부 계단");
                        if (p.z < 55.5f+CityLayout.Gallery) return RecordsBend(34.7f,2.3f,56,"아래 골목");
                    }
                    if (RelaysActivated == 3 && p.x < 37.85f) return RecordsBend(38.1f,2.3f,56,"복귀 계단");
                    return new Cue(terminal, RelaysActivated == 1 ? "단말" : RelaysActivated == 2 ? "가로등" : "환기탑");
                case Stage.Notebook:
                    if (!Near(NotebookMarker, 2f)) return new Cue(NotebookMarker,"노트북");
                    break;
                case Stage.FinalCrossing:
                    if (!crossing.IsInLinkRange) return new Cue(NotebookMarker,"출발선");
                    break;
            }
            return default;
        }

        static Cue ForestBend(Vector3 feet)
        {
            var trail=CityLayout.Hollow;
            feet.y=0;
            if (feet.z<4.8f && feet.x>-4.2f) return new Cue(0,.28f,5.05f,"오솔길");
            // Project onto the nearest walkable segment. A player returning
            // from an optional stop gets a new heading, without route locks.
            float best=float.PositiveInfinity;
            int next=1;
            for(int i=1;i<trail.Length;i++)
            {
                Vector3 d=trail[i]-trail[i-1];
                float a=Mathf.Clamp01(Vector3.Dot(feet-trail[i-1],d)/d.sqrMagnitude);
                float error=(feet-(trail[i-1]+a*d)).sqrMagnitude;
                if(error>=best)continue;
                best=error;
                next=i;
            }
            if(next<trail.Length-1 && (feet-trail[next]).sqrMagnitude < 1.15f)next++;
            string label=next<=4 ? "숲길" : next<=7 ? "빈터" : next<=10 ? "샛문" : string.Empty;
            return new Cue(trail[next]+Vector3.up*.38f,label);
        }

        static Cue DistrictBend(float x,float y,float z,string title) =>
            new(new Vector3(x,y,z) + CityLayout.DistrictOffset, title);

        static Cue RecordsBend(float x,float y,float z,string title) =>
            new(new Vector3(x,y,z+CityLayout.Gallery) + CityLayout.DistrictOffset + CityLayout.RecordsOffset,title);

        Cue ServiceDirection(Vector3 p)
        {
            // The central door remains locked until the first transmission.
            // The outer stairs go around either end of its two guards.
            bool outside = p.x > 25.7f;
            if (!district.Prepared)
            {
                if (p.z > 46.7f && p.x < 26.25f) return new Cue(MaintenanceDistrict.PowerStation,"전력함");
                if (outside || p.z < 39.2f)
                {
                    if (p.x < 27.55f && p.z < 39.2f) return DistrictBend(28.1f,4.75f,37.5f,"통로");
                    if (p.z < 53.75f) return DistrictBend(28.1f,4.75f,54.4f,"위층 계단");
                    return new Cue(MaintenanceDistrict.PowerStation,"전력함");
                }
                if (Mathf.Abs(p.x-21.6f) > .56f && p.z < 46.9f)
                    return DistrictBend(21.6f,4.75f,Mathf.Clamp(p.z,40.4f,45.6f),"계단 입구");
                return DistrictBend(21.6f,5.55f,48.4f,"위층 계단");
            }
            if (district.Unlocked && Near(MaintenanceDistrict.FirstRelayPosition,1.35f)) return default;
            if (!district.Unlocked && district.NearLatch) return default;
            if (!outside && p.z > 39.3f && p.z < 46.6f)
                return DistrictBend(21.6f,5.55f,48.4f,"위쪽 데크");
            if (p.x < 27.45f && (p.z < 40.6f || p.z > 45.4f))
                return DistrictBend(28.1f,4.75f,p.z < 40.6f ? 37.5f : Mathf.Clamp(p.z,48.4f,54.4f),"정비 통로");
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
