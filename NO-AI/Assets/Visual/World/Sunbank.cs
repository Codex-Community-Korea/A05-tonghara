using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace Signa.Visual
{
    // Visual cover only. Keep the route's entire physics hierarchy and camera queries intact.
    internal sealed class Sunbank
    {
        static readonly string[] Proxies = {
            "Start Room Back Wall","Start Room West Wall","Start Room East Wall",
            "Courtyard South West Wall","Courtyard South East Wall","West Wall","Window Wall",
            "West Exit Wall","East Exit Wall","Exit Header","Practice Exit Sign",
            "Approach West Rail","Approach East Rail"
        };
        readonly List<Renderer> masked = new();
        GameObject cover;
        Mesh mesh;
        Material paint;


        public void Install(Transform world)
        {
            Transform court = world.parent.Find("Graybox Courtyard");
            Transform anchor = court ? court.Find("GateAnchor") : null;
            Transform passage = world.Find("Refuge | set/Passage");
            Shader shader = Resources.Load<Shader>("SignaSunbank");
            if (!anchor || !passage || !shader || !shader.isSupported) return;
            mesh = new Garden().Build();
            paint = new Material(shader);
            cover = new GameObject("Sunlit crossing");
            cover.transform.SetParent(world,false);
            cover.transform.SetPositionAndRotation(anchor.position,anchor.rotation);
            cover.AddComponent<MeshFilter>().sharedMesh=mesh;
            var surface = cover.AddComponent<MeshRenderer>();
            surface.sharedMaterial=paint;
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Mask(passage);
            foreach (string name in Proxies) Mask(court.Find(name));
        }

        void Mask(Transform part)
        {
            if (!part || !part.TryGetComponent(out Renderer r) || r.forceRenderingOff) return;
            masked.Add(r);
            r.forceRenderingOff=true;
        }

        public void Dispose()
        {
            foreach (var part in masked) if(part) part.forceRenderingOff=false;
            masked.Clear();
            if(cover) Object.Destroy(cover);
            if(mesh) Object.Destroy(mesh);
            if(paint) Object.Destroy(paint);
        }

        sealed class Garden
        {
            readonly System.Random rng = new(731);
            readonly List<V> xyz=new();
            readonly List<Color32> pigment=new();
            readonly List<int> faces=new();
            float R(float low,float high)=>Mathf.Lerp(low,high,(float)rng.NextDouble());
            const int Slate=0x344548, Oak=0x956746, Cap=0xc7ad81, Fern=0x759c45;

            void Point(V p,int c,byte flutter=0)
            {
                xyz.Add(p);
                pigment.Add(new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,flutter));
            }
            void Quad(V a,V b,V c,V d,int color)
            {
                int n=xyz.Count;
                Point(a,color); Point(b,color); Point(c,color); Point(d,color);
                faces.Add(n); faces.Add(n+1); faces.Add(n+2);
                faces.Add(n); faces.Add(n+2); faces.Add(n+3);
            }
            void Bar(V p,V q,float w,float h,int color)
            {
                V dir=(q-p).normalized;
                V u=V.Cross(dir,Mathf.Abs(dir.y)>.98f?V.forward:V.up).normalized*w*.5f;
                V v=V.Cross(dir,u).normalized*h*.5f;
                Quad(p-u-v,p-u+v,p+u+v,p+u-v,color);
                Quad(q-u-v,q-u+v,q+u+v,q+u-v,color);
                Quad(p-u-v,p-u+v,q-u+v,q-u-v,color);
                Quad(p+u-v,p+u+v,q+u+v,q+u-v,color);
                Quad(p-u+v,p+u+v,q+u+v,q-u+v,color);
                Quad(p-u-v,p+u-v,q+u-v,q-u-v,color);
            }
            void Leaf(V root,V span,float width,int color)
            {
                V half=V.Cross(span,V.up).normalized*width;
                V mid=root+.46f*span+V.up*(.13f*span.magnitude);
                int n=xyz.Count;
                Point(root,color); Point(mid-half,color,80);
                Point(root+span,color,255); Point(mid+half,color,80);
                Point(mid+V.up*width*.47f,color,80);
                for(int i=0;i<4;i++){faces.Add(n+i);faces.Add(n+((i+1)%4));faces.Add(n+4);}
            }
            void Tuft(V center,float size,bool bright)
            {
                for(int k=0;k<13;k++){
                    float a=2.4f*k+R(-.22f,.22f);
                    float l=size*R(.48f,1);
                    var delta=new V(Mathf.Cos(a),R(-.42f,1.12f),Mathf.Sin(a));
                    int color=k%4==0?(bright?0xc3ca59:0x639250):
                        k%3==0?0x356640:bright?Fern:0x305638;
                    Leaf(center,delta*l,l*R(.13f,.25f),color);
                }
            }
            void Sprig(V p)
            {
                V tip=p+new V(R(-.09f,.09f),R(.23f,.48f),R(-.09f,.09f));
                Bar(p,tip,.008f,.008f,0x668342);
                int c=R(0,1)<.75f?0xfff2c1:0xffbc44;
                for(int k=0;k<5;k++)
                    Leaf(tip,new V(Mathf.Cos(k*1.257f),.48f,Mathf.Sin(k*1.257f))*.055f,.023f,c);
            }

            void Border(int s)
            {
                // Low stone beds follow the old wall footprint; the middle stays clear.
                for(int row=0;row<4;row++){
                    float x=1.60f;
                    while(x<5.99f){
                        float end=Mathf.Min(6,x+R(.54f,1.1f));
                        float y=.115f+row*.222f;
                        Bar(new V(s*x,y,0),new V(s*(end-.006f),y,0),R(.44f,.49f),.219f,
                            row==3?0x807c61:R(0,1)<.45f?0x505744:0x61634f);
                        x=end;
                    }
                }
                for(int i=0;i<42;i++){
                    var p=new V(s*R(1.82f,5.85f),.87f,R(-.18f,.15f));
                    Tuft(p,R(.22f,.45f),i%3!=0);
                    if(i%2==0)Sprig(p);
                }
                // Sparse tree canopy marks the height limit without a rectangular lintel.
                V foot=new(s*R(2.21f,2.41f),.8f,.04f);
                V fork=new(s*1.84f,2.17f,.06f);
                Bar(foot,fork,.25f,.21f,0x584536);
                V tip=new(-s*.08f,2.56f,.03f);
                V bend=new(s*1.28f,2.5f,.07f);
                Bar(fork,bend,.18f,.16f,0x614831);
                Bar(bend,tip,.102f,.103f,Oak);
                for(int i=0;i<9;i++){
                    V branch=new(s*R(2.08f,5.36f),R(2.48f,3.82f),R(-.42f,.36f));
                    V crotch=V.Lerp(foot,fork,R(.3f,1));
                    Bar(crotch,branch,.07f,.064f,0x503d2c);
                    for(int j=0;j<10;j++)
                        Tuft(branch+new V(R(-.34f,.34f),R(-.25f,.25f),R(-.28f,.28f)),R(.28f,.56f),j%2==0);
                }
                for(int i=0;i<22;i++){
                    float x=R(.06f,1.67f);
                    V sprout=new(s*x,R(2.59f,2.86f),R(-.18f,.17f));
                    V start=x<1.28f ? V.Lerp(tip,bend,(x+.08f)/1.36f) : V.Lerp(bend,fork,(x-1.28f)/.56f);
                    Bar(start,sprout,.032f,.032f,0x624531);
                    Tuft(sprout,R(.19f,.38f),i%3==0);
                }
                for(int k=0;k<11;k++){
                    float x=s*R(1.89f,5.71f);
                    float h=R(.42f,1.49f);
                    V p=new(x,2.9f,-.15f);
                    for(int i=0;i<11;i++){
                        V q=p+new V(R(-.052f,.052f),-h/11,R(-.045f,.045f));
                        Bar(p,q,.012f,.012f,0x3b512d);
                        Leaf(p,new V((i%2==0?1:-1)*R(.08f,.19f),-.106f,-.063f),.063f,i%3==0?Fern:0x396637);
                        p=q;
                    }
                }
                // Edge cables replace the opaque approach panels.
                float side=s*1.54f;
                for(int j=0;j<=4;j++){
                    float z=1.125f*j;
                    Bar(new V(side,0,z),new V(side,.97f,z),.103f,.099f,Slate);
                    Bar(new V(side,.82f,z),new V(side,.875f,z),.11f,.107f,Cap);
                }
                foreach(float y in new[]{.16f,.43f,.67f,.97f})
                    Bar(new V(side,y,0),new V(side,y,4.55f),y>.9f?.135f:.025f,y>.9f?.075f:.025f,y>.9f?Oak:Slate);
                for(int i=0;i<28;i++)Tuft(new V(s*1.69f,.053f,R(.1f,4.41f)),R(.17f,.41f),i%3==0);
            }

            public Mesh Build()
            {
                Border(-1); Border(1);
                for(int j=0;j<20;j++){
                    float z=.1125f+j*.225f;
                    Bar(new V(-1.59f,-.026f,z),new V(1.59f,-.026f,z),.221f,.078f,
                        j%3==0?0x84735b:0x918268);
                }
                var result=new Mesh {name="Garden crossing"};
                if(xyz.Count>65534) result.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                result.SetVertices(xyz);
                result.SetColors(pigment);
                result.SetTriangles(faces,0);
                return result;
            }
        }
    }
}
