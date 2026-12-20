using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace Signa.Visual
{
    // A pair of local-space overlays. QuietStreet owns the pose, eyes and materials.
    public static class MarketCoat
    {
        const string Mantle = "Market | tailored layers", Hair = "Market | hair";
        static readonly Mesh[] cuts = new Mesh[6];
        static readonly Color[] dye = {
            new Color(.325f,.208f,.154f), new Color(.185f,.267f,.253f), new Color(.146f,.202f,.274f)
        };
        static readonly Color[] edge = {
            new Color(.568f,.415f,.259f), new Color(.48f,.445f,.332f), new Color(.357f,.431f,.445f)
        };

        public static void Dress(Transform person, Transform head, int index, Material cloth, Material dark)
        {
            if ((uint)index >= 3u || !person || !head || head.parent != person || !cloth || !dark) return;
            if (!person.Find(Mantle)) Append(person, index, false, cloth, dark);
            if (!head.Find(Hair)) Append(head, index, true, cloth, dark);
        }

        static void Append(Transform parent, int index, bool hair, Material cloth, Material dark)
        {
            int key = index * 2 + (hair ? 1 : 0);
            if (!cuts[key]) {
                var pattern = new Pattern(index);
                if (hair) pattern.CutHair(); else pattern.CutCoat();
                var mesh = new Mesh { name = (hair ? Hair : Mantle) + " " + index };
                mesh.SetVertices(pattern.points);
                mesh.subMeshCount = hair ? 2 : 4;
                for (int i = 0; i < mesh.subMeshCount; ++i) mesh.SetTriangles(pattern.faces[i], i, false);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                cuts[key] = mesh;
            }
            var part = new GameObject(hair ? Hair : Mantle) { layer = parent.gameObject.layer };
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = cuts[key];
            var draw = part.AddComponent<MeshRenderer>();
            draw.sharedMaterials = hair ? new[] {dark,dark} : new[] {cloth,dark,cloth,cloth};
            var block = new MaterialPropertyBlock();
            void Tint(int slot, Color color, float smoothness) {
                block.SetColor("_Color", color);
                block.SetFloat("_Glossiness", smoothness);
                draw.SetPropertyBlock(block, slot);
            }
            if (hair) {
                Tint(0, index == 0 ? new Color(.102f,.082f,.071f) :
                    index == 1 ? new Color(.125f,.141f,.144f) : new Color(.063f,.073f,.091f), .24f);
                Tint(1, index == 0 ? new Color(.148f,.115f,.089f) :
                    index == 1 ? new Color(.201f,.206f,.196f) : new Color(.104f,.123f,.144f), .29f);
            } else {
                Tint(0, cloth.color, .11f);
                Tint(1, dark.color, .19f);
                Tint(2, dye[index], .14f);
                Tint(3, edge[index], .32f);
            }
        }

        sealed class Pattern
        {
            public readonly List<V> points = new List<V>(3100);
            public readonly List<int>[] faces = { new List<int>(),new List<int>(),new List<int>(),new List<int>() };
            readonly int cut;
            const float Tau = Mathf.PI * 2;
            public Pattern(int index) { cut = index; }

            // Increasing angle runs from front to right. Share the seam on closed rings.
            void Sheet(int color, int columns, int rows, bool wrap, Func<float,float,V> point)
            {
                int start = points.Count, stride = wrap ? columns : columns + 1;
                var tris = faces[color];
                for (int j = 0; j <= rows; j++)
                    for (int i = 0; i < stride; i++)
                        points.Add(point((float)i / columns, (float)j / rows));
                for (int j = 0; j < rows; j++)
                    for (int i = 0; i < columns; i++) {
                        int a = start + j*stride + i, b = a + (i+1 == stride ? 1-stride : 1);
                        tris.Add(a); tris.Add(b); tris.Add(a+stride);
                        tris.Add(a+stride); tris.Add(b); tris.Add(b+stride);
                    }
            }

            // Piecewise fit to the 24-sided wool shell, including its eight pleats.
            static readonly V[] bands = {
                new V(.3f,.38f,.19f), new V(.275f,.44f,.18f), new V(.205f,.99f,.134f),
                new V(.23f,1.29f,.155f), new V(.255f,1.4f,.135f), new V(.122f,1.49f,.114f),
                new V(.128f,1.56f,.115f)
            };
            static V Shell(float a, float y, float extra)
            {
                int row=1;
                while (row<bands.Length-1 && bands[row].y<y) row++;
                V lo=bands[row-1],hi=bands[row];
                float f=Mathf.InverseLerp(lo.y,hi.y,y);
                float wave=.055f*Mathf.Sin(a*8);
                lo*=1+wave*Mathf.Clamp01(1.35f-lo.y);
                hi*=1+wave*Mathf.Clamp01(1.35f-hi.y);
                V r=lo+(hi-lo)*f;
                return new V((r.x+extra)*Mathf.Sin(a),y,(r.z+extra)*Mathf.Cos(a));
            }

            void Band(int color,float low,float high,float depth,float tilt=0)
            {
                Sheet(color,32,4,true,(u,v)=>{
                    float a=u*Tau;
                    float y=Mathf.Lerp(low,high,v)+tilt*Mathf.Sin(a+.6f);
                    return Shell(a,y,depth*(.74f+.26f*Mathf.Sin(v*Mathf.PI)));
                });
            }

            void Stud(V center,float radius)
            {
                Sheet(3,8,4,true,(u,v)=>{
                    float a=u*Tau,b=(v-.5f)*3.02f;
                    return center+new V(Mathf.Sin(a)*Mathf.Cos(b),Mathf.Sin(b),Mathf.Cos(a)*Mathf.Cos(b)*.61f)*radius;
                });
            }

            public void CutCoat()
            {
                float fasten = cut==0 ? .34f : cut==1 ? -.12f : 0;
                float waist = cut==0 ? 1.032f : cut==1 ? 1.092f : .969f;
                float hem = cut==1 ? .47f : .412f;
                // A weighted hem, a raised overlap and stitched folds running up the skirt.
                Band(cut==1?2:1,.382f,hem,.012f);
                Band(cut==2?3:2,hem-.014f,hem-.004f,.016f);
                for(int i=0;i<8;i++) {
                    float phase=(i+.23f)*Tau/8;
                    Sheet(0,4,10,false,(u,v)=>{
                        float w=Mathf.Sin(Mathf.PI*u);
                        float angle=phase+(u-.5f)*(.27f-.16f*v)+.088f*(1-v);
                        float y=Mathf.Lerp(hem,waist,v);
                        return Shell(angle,y,.003f+.016f*w*(1-v));
                    });
                }
                Sheet(1,4,18,false,(u,v)=>Shell(fasten+(u-.5f)*.175f+.025f*(1-v),Mathf.Lerp(hem,1.412f,v),.013f));
                Sheet(2,4,18,false,(u,v)=>Shell(fasten+(u-.5f)*.106f+.025f*(1-v),Mathf.Lerp(hem,1.412f,v),.017f));
                Band(cut==1?2:1,waist-.031f,waist+.028f,.029f);
                Band(1,waist-.034f,waist-.025f,.031f);
                for(int i=0;i<5;i++) {
                    float seam=fasten+Tau*i/5;
                    Sheet(i==0?3:0,4,4,false,(u,v)=>
                        Shell(seam+(u-.5f)*(i==0?.129f:.102f),waist-.036f+.068f*v,.033f+.004f*Mathf.Sin(v*Mathf.PI)));
                }
                for(int i=0;i<5;i++){
                    float y=.633f+i*.135f;
                    if(Mathf.Abs(y-waist)>.046f) Stud(Shell(fasten,y,.022f),.011f);
                }
                // Shoulder cape with a longer back and a rolled contrast edge.
                float baseY=cut==0?1.273f:cut==1?1.333f:1.22f;
                V Yoke(float a,float v,float extra) {
                    float back=.5f-.5f*Mathf.Cos(a);
                    float low=baseY-.075f*back+.023f*Mathf.Cos(3*a+cut);
                    float y=Mathf.Lerp(low,1.485f,v);
                    float fold=.007f*Mathf.Cos(9*a+.4f*cut)*(1-v);
                    V point=Shell(a,y,.026f+fold+extra);
                    float across=Mathf.Sin(a);
                    float drop=Mathf.Clamp01((1.493f-y)/.128f);
                    float sleeve=.173f+.186f*Mathf.Sqrt(drop*(2-drop))+.038f*Mathf.Max(0,1.37f-y);
                    float shoulder=across*across;
                    point.x=Mathf.Lerp(point.x,(sleeve+fold+extra)*across,shoulder);
                    point.z+=Mathf.Cos(a)*shoulder*(.032f+.048f*drop);
                    return point;
                }
                Sheet(cut==1?2:0,40,11,true,(u,v)=>Yoke(u*Tau,v,0));
                Sheet(cut==0?2:1,40,2,true,(u,v)=>Yoke(u*Tau,v*.084f,.005f));
                Sheet(1,40,1,true,(u,v)=>Yoke(u*Tau,0,-.016f*(1-v)));

                for(int side=-1;side<=1;side+=2){
                    // A turned lapel, broad at the throat and tucked into the waist.
                    Sheet(cut==2?1:2,6,12,false,(u,v)=>{
                        float a=fasten*(1-v)+side*v*.59f+(u-.5f)*(.08f+.53f*v);
                        float y=Mathf.Lerp(waist+.045f,1.49f,v)-.034f*v*side*(u-.5f);
                        return Shell(a,y,.026f+.052f*v+.012f*Mathf.Sin(u*Mathf.PI));
                    });
                    // Slanted, inset pocket welts.
                    Sheet(1,6,2,false,(u,v)=>Shell(side*.734f+(u-.5f)*.55f,
                        waist-.188f+side*(u-.5f)*.074f+v*.026f,.014f+.005f*Mathf.Sin(v*Mathf.PI)));
                    Sleeve(side);
                }
                // Low front opening leaves the entire red eye strip unobstructed.
                V Collar(float u,float v) {
                    float a=Tau*u;
                    float open=Mathf.Pow(Mathf.Max(0,Mathf.Cos(a)),4);
                    float y=Mathf.Lerp(1.454f,1.569f-.058f*open,v)+.008f*Mathf.Sin(a*2+cut);
                    return Shell(a,y,.031f+.012f*Mathf.Sin(v*3.14f)+.009f*v);
                }
                Sheet(2,32,6,true,Collar);
                Sheet(2,32,3,true,(u,v)=>{
                    V a=Collar(u,1);
                    V lip=new V(a.x*.74f,Mathf.Min(a.y-.006f,1.554f),a.z*.74f);
                    return V.Lerp(a,lip,v)+V.up*(.004f*Mathf.Sin(v*Mathf.PI));
                });
                Band(1,1.456f,1.477f,.046f,.009f);
            }

            void Sleeve(int side)
            {
                // Match the original fixed capsule centreline; leave the black hands exposed.
                V SleevePoint(float a,float t,float extra) {
                    float r=.078f+.011f*t+.004f*Mathf.Sin(5*a+6*t);
                    float y=.831f+t*.545f;
                    float fold=.006f*Mathf.Sin(28*t+1.7f*Mathf.Cos(a))*Mathf.Sin(t*Mathf.PI);
                    return new V(side*(.255f-(y-1.12f)*.0875f)+(r+extra+fold)*Mathf.Sin(a),
                        y,.0875f*(1.12f-y)+(r+.009f+extra+fold)*Mathf.Cos(a));
                }
                Sheet(0,14,15,true,(u,v)=>SleevePoint(Tau*u,v,0));
                Sheet(cut==1?1:2,14,3,true,(u,v)=>SleevePoint(Tau*u,v*.145f,.008f));
                Sheet(3,14,1,true,(u,v)=>SleevePoint(Tau*u,.112f+v*.018f,.011f));
                Sheet(1,14,1,true,(u,v)=>{
                    V a=SleevePoint(Tau*u,0,.008f);
                    V grip=new V(.28f*side,.827f,.034f);
                    return V.Lerp(grip,a,.26f+.74f*v);
                });
                Sheet(0,14,6,true,(u,v)=>{
                    float a=u*Tau;
                    V b=SleevePoint(a,1,0);
                    V top=new V(side*.208f,1.452f,0);
                    return V.Lerp(b,top,.94f*v)+new V(.016f*Mathf.Sin(a),.013f,.016f*Mathf.Cos(a))*Mathf.Sin(v*3.14f);
                });
            }

            public void CutHair()
            {
                // All locks are in Gaze space. Front fringe sits above the pulse envelope.
                V Scalp(float a,float v,float offset) {
                    float front=Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Cos(a)-.12f)/.64f));
                    float nape=cut==0?-.58f:cut==1?-1.14f:-.83f;
                    float fringe=.233f+.085f*Mathf.Sin(2*a+cut)+.048f*Mathf.Cos(7*a);
                    float b=Mathf.Lerp(Mathf.Lerp(nape,fringe,front),1.548f,v);
                    float shift=(cut==0?.021f:cut==1?-.012f:.006f)*v;
                    float r=.119f+offset+.003f*Mathf.Cos(11*a+v*2.1f);
                    float bob=(cut==1?.034f:cut==2?.009f:0)*(1-v)*(1-front);
                    return new V(shift+(r*Mathf.Cos(b)+bob)*Mathf.Sin(a),
                        .155f+((cut==0?.132f:.118f)+offset)*Mathf.Sin(b),
                        -.016f+((r+.009f)*Mathf.Cos(b)+bob)*Mathf.Cos(a));
                }
                Sheet(0,40,10,true,(u,v)=>Scalp(u*Tau,v,0));
                for(int j=0;j<22;j++){
                    float a=j*Tau/22;
                    float extent=.58f+.21f*Mathf.Cos(j*1.71f);
                    float sweep=cut==0?.59f:cut==1?-.22f:.29f;
                    Sheet(j%4==1?1:0,4,6,false,(u,v)=>{
                        float w=.031f+.37f*Mathf.Sin(2.62f*v);
                        float angle=a+(u-.5f)*w+sweep*v;
                        V p=Scalp(angle,v*extent,.002f+.007f*Mathf.Sin(u*Mathf.PI));
                        float rear=1-Mathf.SmoothStep(0,1,Mathf.Clamp01((Mathf.Cos(angle)-.07f)/.46f));
                        p.y-=rear*(cut==1?.083f:cut==2?.051f:.028f)*(1-v)*(1-v)*(.86f+.14f*Mathf.Sin(j*2.17f));
                        p.z-=rear*.014f*(1-v);
                        return p;
                    });
                }
            }
        }
    }
}
