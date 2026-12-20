using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Signa
{
    public sealed partial class GrayboxRoute
    {
        // One active maintenance stripe. Fixed world-space runs stop before
        // risers and resume on the next tread. No colliders or light sources.
        Mesh roadMark;
        MeshRenderer roadInk;
        Material ochre;
        int stretch = -1;
        readonly List<Vector3> lineVertices = new(260);
        readonly List<int> lineIndices = new(390);

        void LateUpdate()
        {
            if (!crossing || district==null) return;
            int part = CurrentStage switch
            {
                Stage.Courtyard or Stage.Intersection or Stage.Approach => 1,
                Stage.FirstCrossing => 2,
                Stage.Relay when MaintenanceAccess => district.Unlocked ? 5 : district.Prepared ? 4 : 3,
                Stage.SecondCrossing => IsPublicDemo ? 0 : 6,
                Stage.DistrictRelays when IsPublicDemo => 0,
                Stage.DistrictRelays => 6 + RelaysActivated,
                Stage.Notebook => 10,
                _ => 0
            };
            if (crossing.State!=DroneCrossing.LinkState.Ready || (crossing.Sky && crossing.Sky.Flying)) part=0;
            ShowCurrent(part);
            if (part==stretch) return;
            stretch=part;
            if (part==0)
            {
                if (roadInk) roadInk.enabled=false;
                return;
            }
            if (!roadInk)
            {
                var node=new GameObject("Ocher service route");
                node.transform.SetParent(transform,true);
                roadMark=new Mesh {name="Worn pavement stencils"};
                roadMark.MarkDynamic();
                node.AddComponent<MeshFilter>().sharedMesh=roadMark;
                roadInk=node.AddComponent<MeshRenderer>();
                roadInk.shadowCastingMode=ShadowCastingMode.Off;
                ochre=new Material(Shader.Find("Standard")) {color=new Color(.97f,.66f,.24f)};
                ochre.SetFloat("_Glossiness",.17f);
                ochre.EnableKeyword("_EMISSION");
                ochre.SetColor("_EmissionColor",new Color(.245f,.137f,.046f));
                roadInk.sharedMaterial=ochre;
            }
            lineVertices.Clear();
            lineIndices.Clear();
            Vector3 R(float x,float z,float h=0) => CityLayout.FirstRoof+new Vector3(x,h,z);
            Vector3 D(float x,float z,float h=0) => CityLayout.Records+new Vector3(x,h,z);
            float ext=CityLayout.Gallery;
            switch(part)
            {
                case 1:
                    Trace(new(-10.5f,0,19),new(-3,0,19));
                    Trace(new(-3,0,19),new(4.65f,0,21.55f));
                    Trace(new(4.65f,0,21.55f),new(5.96f,0,21.55f));
                    Trace(new(10.31f,2.8f,21.25f),new(10.31f,2.8f,22.73f));
                    Trace(new(10.1f,6,27.38f), CityLayout.TrainingStop-Vector3.up*.08f);
                    break;
                case 2: Trace(new(10.1f,6,27.38f),CityLayout.TrainingStop-Vector3.up*.08f);break;
                case 3:
                    Trace(R(-.4f,-.6f),R(-.4f,3));
                    Trace(R(-.4f,4.4f,.8f),R(-.4f,10.64f,.8f));Trace(R(-.4f,10.64f,.8f),R(1.7f,11.5f,.8f));break;
                case 4:
                    Trace(R(1.7f,11.5f,.8f),R(3.7f,11.5f,.8f));
                    Trace(R(5.3f,11.5f),R(6.1f,11.3f));
                    Trace(R(6.1f,11.3f),R(6.1f,0));Trace(R(6.1f,0),R(4.95f,0));break;
                case 5:
                    Trace(R(6.1f,0),R(6.1f,-6.32f));Trace(R(6.1f,-6.32f),R(8.27f,-6.32f));
                    Trace(R(8.27f,-6.32f),R(8.27f,-5.14f));break;
                case 6:
                    Trace(R(8.27f,-6.32f),R(6.1f,-6.32f));Trace(R(6.1f,-6.32f),R(6.1f,0));
                    Trace(R(6.1f,0),R(.15f,0));break;
                case 7: Trace(D(-1.2f,-1.3f),D(-1.2f,2.61f));break;
                case 8:
                    Trace(D(-1.24f,3.25f),D(-1.24f,ext+3.93f));
                    Trace(D(-1.24f,ext+5.9f,-1),D(0,ext+7,-1));break;
                case 9:
                    Trace(D(0,ext+7,-1),D(2.1f,ext+7,-1));Trace(D(2.1f,ext+7,-1),D(2.1f,ext+5.95f,-1));break;
                case 10: Trace(D(2.08f,ext+3.65f),D(1,.48f));break;
            }
            roadMark.Clear();
            roadMark.SetVertices(lineVertices);
            roadMark.SetTriangles(lineIndices,0);
            roadMark.RecalculateNormals();
            roadInk.enabled=true;
        }

        void Trace(Vector3 from,Vector3 to)
        {
            Vector3 delta=to-from;
            float length=delta.magnitude;
            Vector3 f=delta/length, right=Vector3.Cross(Vector3.up,f);
            int strokes=Mathf.Max(1,Mathf.RoundToInt(length/1.38f));
            float run=length/strokes;
            for(int i=0;i<strokes;i++)
            {
                Vector3 p=from+f*(i*run);
                Stroke(p+.07f*f,p+f*(run-.56f),.098f);
                if(i<strokes-1 && i%3!=1)
                    Stroke(p+f*(run-.51f),p+f*(run-.065f),.098f);
                else
                {
                    Vector3 tip=p+f*(run-.08f);
                    Stroke(tip-f*.33f-right*.24f,tip,.095f);
                    Stroke(tip,tip-f*.33f+right*.24f,.095f);
                }
            }
        }

        void Stroke(Vector3 a,Vector3 b,float width)
        {
            Vector3 side=Vector3.Cross(Vector3.up,(b-a).normalized)*(.5f*width);
            a.y+=.052f; b.y+=.052f;
            int i=lineVertices.Count;
            lineVertices.Add(a-side);lineVertices.Add(b-side);lineVertices.Add(b+side);lineVertices.Add(a+side);
            lineIndices.Add(i);lineIndices.Add(i+1);lineIndices.Add(i+2);
            lineIndices.Add(i);lineIndices.Add(i+2);lineIndices.Add(i+3);
        }
    }
}
