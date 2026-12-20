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
        void Soil(bool forest)
        {
            V[] prev=null;
            int[] tint={0x414c39,0x4e563a,0x54513d,0x605644,0x6e604f,0x756859,0x7d7060,0x796b5d,0x685e52,0x615c4c,0x535340,0x4c523c,0x414936};
            for(int j=0;j<=64;j++){
                float z=StartZ+(EndZ-StartZ)*j/64f;
                float edge=forest ? 5.81f : 1.59f+Math.Min(1,Math.Max(0,(-z-9.24f)*2))*4.22f;
                float x=Bend(z),w=.89f+Rand(-.052f,.052f);
                var row=new V[14];
                for(int k=0;k<14;k++){
                    float u=(k-6.5f)/4.5f;
                    float px=k==0?-edge:k==13?edge:x+u*w+Rand(-.074f,.074f);
                    float pz=z+(j==0||j==64||k==0||k==13?0:Rand(-.063f,.063f));
                    row[k]=new V(px,2.026f+Rand(0,.002f),pz);
                    if(j>0 && k>0) Quad(prev[k-1],row[k-1],row[k],prev[k],C(tint[k-1],Rand(.94f,1.04f)));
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
                int hue=j%4==0?0x958861:0x536249;
                Quad(p-side,p+side,mid+side*.69f,mid-side*.69f,C(hue,Rand(.52f,.86f)));
                Face(mid-side*.69f,mid+side*.69f,top,C(hue,Rand(.9f,1.24f)));
            }
        }
        void Ruin(int s)
        {
            // Step the broken returns down toward the roof. Keep the gate opening clear.
            for(int i=0;i<8;i++){
                float x=s*(1.90f+i*.536f);
                int rows=(s<0?new[]{3,5,4,6,7,9,8,10}:new[]{1,1,2,1,2,3,2,2})[i];
                for(int j=0;j<rows;j++)
                    Stone(new V(x,1.986f+.237f*j,-9),.265f,.196f,.264f,
                        j==rows-1 && i%3!=1?0x545e4c:0x666862,true);
            }
            for(int i=0;i<9;i++){
                float z=-8.74f+i*.492f;
                int rows=(s<0?new[]{5,4,3,2,1,2,1,1,1}:new[]{1,1,1,1,0,0,0,0,0})[i];
                for(int j=0;j<rows;j++)
                    Stone(new V(s*1.658f,1.973f+j*.217f,z),.177f,.242f,.248f,0x555f5c,true);
                if(rows>0)for(int j=0;j<3;j++)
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
        int roadEnd;
        internal void Build(bool forest=false)
        {
            Soil(forest);
            for(int i=0;i<240;i++){
                float z=Rand(StartZ+.1f,EndZ-.1f),x=Bend(z)+Rand(-1.07f,1.07f);
                float r=Rand(.009f,.052f);
                Stone(new V(x,2.028f,z),r,r*.7f,Rand(.003f,.011f),i%3==0?0x969282:0x4d4c46,false);
            }
            roadEnd=points.Count;
            if(forest) return; // Forest banks use the current obstacle transforms.
            foreach(int s in new[]{-1,1}){
                Ruin(s);
                if(s<0 && !forest) ReturnWall(s);
                for(int i=0;i<(s<0?65:13);i++){
                    float z=Rand(StartZ+.29f,-9.41f);
                    float x=s*(1.87f+Rand(0,.29f)+(float)Math.Sin(z*1.61f)*.035f);
                    Tuft(new V(x,2.023f,z),Rand(.1f,.28f));
                }
                for(int i=0;i<(s<0?225:58);i++){
                    float z=Rand(StartZ+.28f,-9.34f);
                    float x=s*Rand(1.88f,3.68f);
                    if(i%6==0) Stone(new V(x,2.02f,z),Rand(.08f,.22f),Rand(.07f,.21f),Rand(.05f,.21f),0x616662,false);
                    else Tuft(new V(x,2.023f,z),Rand(.13f,s<0?.82f:.32f));
                }
            }
        }

        // This is consumed by Sunbank only. The legacy AlleyWalk component stays off.
        // Metric distance to a single looping track. Corners soften where the paths meet.
        internal static float GladeDistance(float x,float z)
        {
            float trail=-7.5f+.145f*Mathf.Sin((z-8f)*1.256637f);
            float u=Mathf.Clamp01((-x-4.5f)/3f);
            float cross=Mathf.Min(Mathf.Abs(z-8f-.082f*Mathf.Sin(3.141593f*u)),
                                  Mathf.Abs(z-13f+.093f*Mathf.Sin(3.141593f*u)));
            float dz=Mathf.Max(0,Mathf.Abs(z-10.5f)-2.5f);
            float dx=Mathf.Max(0,trail-x);
            return Mathf.Min(Mathf.Sqrt((x-trail)*(x-trail)+dz*dz),Mathf.Sqrt(cross*cross+dx*dx));
        }

        internal void AddGlade(List<V> fitted,V floor,V size)
        {
            // UV1.y=-12 identifies only the new glade. Existing trail UVs stay unchanged.
            const int nx=42,nz=56;
            int first=fitted.Count;
            for(int j=0;j<=nz;j++)for(int i=0;i<=nx;i++){
                float x=floor.x+size.x*(i/(float)nx-.5f);
                float z=floor.z+size.z*(j/(float)nz-.5f);
                if(i>0 && i<nx)x+=Rand(-.032f,.032f);
                if(j>0 && j<nz)z+=Rand(-.035f,.035f);
                float d=GladeDistance(x,z)+Rand(-.093f,.093f);
                float worn=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,1.06f,d));
                int tint=d<.43f?0x927858:d<.72f?0x77654a:d<.96f?0x655e40:0x485236;
                float y=floor.y+size.y*.5f+.029f+Rand(-.0007f,.0007f);
                fitted.Add(new V(x,y,z));
                points.Add(new V(d,-12,worn));
                colors.Add(C(tint,Rand(.93f,1.06f)));
                if(i==0||j==0)continue;
                int q=first+j*(nx+1)+i;
                indices.Add(q-nx-2);indices.Add(q-1);indices.Add(q);
                indices.Add(q-nx-2);indices.Add(q);indices.Add(q-nx-1);
            }
        }
        internal Mesh ForestMesh(V gate,V floor,V size)
        {
            Build(true);
            var fitted=new List<V>(points.Count);
            for(int i=0;i<points.Count;++i) fitted.Add(ForestPoint(points[i],gate,i<roadEnd));
            if(size.x>0 && size.z>0)AddGlade(fitted,floor,size);
            var result=new Mesh { name="V8 | forest footpath" };
            result.SetVertices(fitted);
            result.SetUVs(1,points);
            result.SetColors(colors);
            result.SetTriangles(indices,0);
            result.RecalculateNormals();
            return result;
        }

        // Local to LogShelterArtAnchor. Keep the diagonal cut across the clearing
        // clear, then follow the retaining walls until the offset kerb opening.
        internal static V ForestPoint(V p,V gate,bool road)
        {
            float t=(p.z-StartZ)/(EndZ-StartZ);
            float z=Mathf.Lerp(3.88f,gate.z+.5f,t);
            float x;
            if(road){
                float bend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.78f,5.91f,z));
                float center=gate.x*bend-.45f*Mathf.InverseLerp(gate.z-.65f,gate.z+.5f,z);
                float u=p.x-Bend(p.z);
                // The outside rows spread across the turn without covering the street.
                float left=Mathf.Lerp(-3.75f,gate.x-1.61f,bend);
                // Leave the east apron under the bend until it reaches the face
                // at world z=8.495. Earlier taper exposed the proxy floor.
                float right=Mathf.Lerp(3.75f,1.86f,Mathf.InverseLerp(5.12f,5.46f,z));
                float margin=Mathf.SmoothStep(0,1,Mathf.InverseLerp(7.8f,8.56f,z));
                left=Mathf.Lerp(left,gate.x-1.614f,margin);
                right=Mathf.Lerp(right,gate.x+1.613f,Mathf.InverseLerp(8.50f,8.73f,z));
                x=Mathf.Abs(p.x)>5f ? (p.x<0 ? left : right) : Mathf.Clamp(center+u*.93f,left+.012f,right-.012f);
            } else {
                // Keep masonry and tall vegetation outside the playable bend.
                float side=p.x<0 ? -1f : 1f;
                x=gate.x+side*(1.52f+Mathf.Max(0,Mathf.Abs(p.x)-1.46f));
                float start=side<0?6.55f:8.38f;
                z=Mathf.Lerp(start,gate.z-.87f,t);
            }
            // A thin apron of tracked soil spills through the gap in the kerb.
            float apron=road ? Mathf.InverseLerp(gate.z-.25f,gate.z+.5f,z) : 0;
            return new V(x,p.y-2f-.021f*apron,z+1.94f*apron);
        }
    }
}
