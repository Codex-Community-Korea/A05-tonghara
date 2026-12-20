using System;
using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace Signa.Visual
{
    [DisallowMultipleComponent]
    public sealed class AlleyWalk : MonoBehaviour
    {
        Mesh mesh;
        Material paint;
        GameObject lane;
        void Start()
        {
            Shader shader = Resources.Load<Shader>("AlleySoilV8");
            if (!shader || !shader.isSupported) { Debug.LogWarning("Missing AlleySoilV8", this); return; }
            var g = new AlleyGeometry();
            g.Build();
            mesh = new Mesh { name = "V8 | verge and masonry" };
            mesh.SetVertices(g.points);
            mesh.SetColors(g.colors);
            mesh.SetTriangles(g.indices,0);
            mesh.RecalculateNormals();
            paint = new Material(shader);
            lane = new GameObject("V8 | footpath");
            lane.transform.SetParent(transform,false);
            lane.AddComponent<MeshFilter>().sharedMesh = mesh;
            lane.AddComponent<MeshRenderer>().sharedMaterial = paint;
        }
        void OnEnable(){ if(lane) lane.SetActive(true); }
        void OnDisable(){ if(lane) lane.SetActive(false); }
        void OnDestroy(){ if(lane) Destroy(lane); if(mesh) Destroy(mesh); if(paint) Destroy(paint); }
    }

    internal sealed class AlleyGeometry
    {
        internal readonly List<V> points = new List<V>();
        internal readonly List<Color32> colors = new List<Color32>();
        internal readonly List<int> indices = new List<int>();
        readonly System.Random seed = new System.Random(8204);
        float Rand(float a,float b) => a+(b-a)*(float)seed.NextDouble();
        static Color32 C(int c,float s=1) => new Color32((byte)Math.Min(255,(c>>16)*s),
            (byte)Math.Min(255,((c>>8)&255)*s),(byte)Math.Min(255,(c&255)*s),255);
        void Face(V a,V b,V c,Color32 col)
        {
            int i=points.Count;
            points.Add(a); points.Add(b); points.Add(c);
            colors.Add(col);colors.Add(col);colors.Add(col);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
        }
        void Quad(V a,V b,V c,V d,Color32 col)
        {
            int i=points.Count;
            points.Add(a);points.Add(b);points.Add(c);points.Add(d);
            for(int j=0;j<4;j++) colors.Add(col);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }
        internal const float StartZ=-17.765f, EndZ=-4.50f;
        static float Bend(float z)
        {
            float t=(z-StartZ)/(EndZ-StartZ);
            return .52f*(float)Math.Sin(t*6.283)*(1-t*.5f);
        }
        void Soil()
        {
            V[] prev=null;
            int[] tint={0x585839,0x606339,0x746342,0x8c704e,0x987953,0xa78860,0xaf9068,0xa3845e,0x987953,0x846843,0x73643e,0x62653a,0x585839};
            for(int j=0;j<=64;j++){
                float z=StartZ+(EndZ-StartZ)*j/64f;
                float edge=1.59f+Math.Min(1,Math.Max(0,(-z-9.24f)*2))*4.22f;
                float x=Bend(z),w=.89f+Rand(-.052f,.052f);
                var row=new V[14];
                for(int k=0;k<14;k++){
                    float u=(k-6.5f)/4.5f;
                    float px=k==0?-edge:k==13?edge:x+u*w+Rand(-.074f,.074f);
                    float pz=z+(j==0||j==64||k==0||k==13?0:Rand(-.063f,.063f));
                    row[k]=new V(px,2.026f+Rand(0,.002f),pz);
                    if(j>0 && k>0) Quad(prev[k-1],row[k-1],row[k],prev[k],C(tint[k-1],Rand(.88f,1.09f)));
                }
                prev=row;
            }
        }
        void Stone(V p,float rx,float rz,float h,int color,bool brick)
        {
            int n=brick?4:6;
            V[] baseRing=new V[n],cap=new V[n];
            for(int i=0;i<n;i++){
                double ang=i*Math.PI*2/n;
                float x=brick?(i<2?-1:1):(float)Math.Cos(ang)*Rand(.71f,1);
                float z=brick?(i==0||i==3?-1:1):-(float)Math.Sin(ang)*Rand(.7f,1);
                V r=new V(x*rx,0,z*rz);
                baseRing[i]=p+r;
                cap[i]=p+r*(brick?Rand(.88f,1):Rand(.45f,.76f))+V.up*h*Rand(.84f,1);
            }
            for(int i=0;i<n;i++){
                int k=(i+1)%n;
                Quad(baseRing[i],baseRing[k],cap[k],cap[i],C(color,Rand(.64f,.93f)));
                Face(cap[i],cap[k],p+V.up*h,C(color,Rand(.92f,1.05f)));
            }
        }
        void Tuft(V p,float h)
        {
            for(int j=0;j<6;j++){
                float a=Rand(0,6.283f);
                V dir=new V((float)Math.Cos(a),0,(float)Math.Sin(a));
                V side=V.Cross(dir,V.up)*Rand(.008f,.021f);
                V top=p+V.up*h*Rand(.5f,1.16f)+dir*Rand(.04f,.22f);
                V mid=(top+p)*.5f+V.up*h*.16f;
                int hue=j%4==0?0xb4ad59:0x738741;
                Quad(p-side,p+side,mid+side*.69f,mid-side*.69f,C(hue,Rand(.52f,.86f)));
                Face(mid-side*.69f,mid+side*.69f,top,C(hue,Rand(.9f,1.24f)));
            }
        }
        void Ruin(int s)
        {
            // Step the broken returns down toward the roof. Keep the gate opening clear.
            for(int i=0;i<8;i++){
                float x=s*(1.90f+i*.536f);
                int rows=(s<0?new[]{3,5,4,3,6,8,7,9}:new[]{3,2,2,3,4,6,7,6})[i];
                for(int j=0;j<rows;j++)
                    Stone(new V(x,1.986f+.237f*j,-9),.265f,.196f,.264f,
                        j==rows-1 && i%3!=1?0x7d8257:0x918b76,true);
            }
            for(int i=0;i<9;i++){
                float z=-8.74f+i*.492f;
                int rows=(s<0?new[]{6,5,3,2,2,1,2,1,1}:new[]{3,3,2,3,4,3,2,1,1})[i];
                for(int j=0;j<rows;j++)
                    Stone(new V(s*1.658f,1.973f+j*.217f,z),.177f,.242f,.248f,j==rows-1?0x85865e:0x979485,true);
                for(int j=0;j<3;j++)
                    Tuft(new V(s*1.724f,1.98f+rows*.217f,z+Rand(-.16f,.06f)),Rand(.09f,.24f));
            }
        }
        void ReturnWall(int s)
        {
            // Recesses behind the existing gate, never in the courtyard.
            float x=s*(s<0?3.28f:3.69f);
            float h=s<0?6.8f:5.6f;
            Stone(new V(x,-1,-8.17f),1.38f,.61f,h+3,0x535c57,true);
            for(int i=-1;i<=1;i++){
                float u=x+i*.79f;
                Stone(new V(u,1.91f,-8.84f),.365f,.07f,h,0x646e66,true);
                for(int j=0;j<3;j++){
                    float y=3.12f+j*1.54f;
                    Stone(new V(u,y,-8.937f),.28f,.04f,.92f,0x2b3939,true);
                    Stone(new V(u,y-.07f,-8.98f),.355f,.09f,.078f,0x9c9a83,true);
                    Stone(new V(u,y,-8.996f),.019f,.014f,.98f,0x767970,true);
                }
            }
            for(int j=0;j<16;j++){
                float u=x+Rand(-1.17f,1.17f);
                for(int i=0;i<Rand(3,10);i++){
                    V root=new V(u,h+1.28f-i*.15f,-9.03f);
                    float w=i%2==0?.12f:-.12f;
                    Face(root,root+new V(w,-.08f,-.07f),root+new V(w*.25f,-.25f,-.05f),C(0x62743b,Rand(.7f,1.4f)));
                }
            }
        }
        internal void Build()
        {
            Soil();
            for(int i=0;i<240;i++){
                float z=Rand(StartZ+.1f,EndZ-.1f),x=Bend(z)+Rand(-1.07f,1.07f);
                float r=Rand(.009f,.052f);
                Stone(new V(x,2.028f,z),r,r*.7f,Rand(.003f,.011f),i%3==0?0xd4b582:0x846a4b,false);
            }
            foreach(int s in new[]{-1,1}){
                Ruin(s);
                ReturnWall(s);
                for(int i=0;i<68;i++){
                    float z=Rand(StartZ+.29f,-9.41f);
                    float x=s*(1.87f+Rand(0,.29f)+(float)Math.Sin(z*1.61f)*.035f);
                    Tuft(new V(x,2.023f,z),Rand(.1f,.28f));
                }
                for(int i=0;i<205;i++){
                    float z=Rand(StartZ+.28f,-9.34f);
                    float x=s*Rand(1.88f,3.68f);
                    if(i%6==0) Stone(new V(x,2.02f,z),Rand(.08f,.22f),Rand(.07f,.21f),Rand(.05f,.21f),0x918771,false);
                    else Tuft(new V(x,2.023f,z),Rand(.16f,.62f));
                }
            }
        }
    }
}
