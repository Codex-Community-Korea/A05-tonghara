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
        GameObject cover, path;
        Mesh mesh, pathMesh;
        Material paint, soil;


        public void Install(Transform world)
        {
            Transform court = world.parent.Find("Graybox Courtyard");
            Transform anchor = court ? court.Find("GateAnchor") : null;
            Transform shelter = world.parent.Find("Forest and Market Street/LogShelterArtAnchor");
            Transform passage = world.Find("Refuge | set/Passage");
            Shader shader = Resources.Load<Shader>("SignaSunbank");
            if (!anchor || (!passage && !shelter)) return;
            if (shelter) InstallForestPath(world,shelter,anchor);
            if (!shader || !shader.isSupported) return;
            mesh = new Garden().Build(shelter!=null);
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

        void InstallForestPath(Transform world,Transform shelter,Transform gate)
        {
            Shader shader=Resources.Load<Shader>("AlleySoilV8");
            if(!shader || !shader.isSupported) return;
            pathMesh=new AlleyGeometry().ForestMesh(shelter.InverseTransformPoint(gate.position));
            soil=new Material(shader);
            path=new GameObject("V8 | forest footpath");
            path.transform.SetParent(world,false);
            path.transform.SetPositionAndRotation(shelter.position,shelter.rotation);
            path.AddComponent<MeshFilter>().sharedMesh=pathMesh;
            path.AddComponent<MeshRenderer>().sharedMaterial=soil;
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
            if(path) Object.Destroy(path);
            if(pathMesh) Object.Destroy(pathMesh);
            if(soil) Object.Destroy(soil);
        }

        sealed class Garden
        {
            readonly System.Random rng = new(731);
            readonly List<V> xyz=new();
            readonly List<Color32> pigment=new();
            readonly List<int> faces=new();
            float R(float low,float high)=>Mathf.Lerp(low,high,(float)rng.NextDouble());
            const int Slate=0x344548, Cap=0xb49e75, Bark=0x353837;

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
            // Tapered, wind-bent limbs. Coordinates are relative to GateAnchor.
            void Limb(V a,V b,float r,float tip,int color)
            {
                V axis=(b-a).normalized;
                V u=V.Cross(axis,Mathf.Abs(axis.y)>.95f?V.forward:V.up).normalized;
                V v=V.Cross(axis,u);
                int count=r>.08f?7:4;
                V last=u;
                for(int k=1;k<=count;k++){
                    float t=6.2831853f*k/count;
                    V next=u*Mathf.Cos(t)+v*Mathf.Sin(t);
                    Quad(a+last*r,a+next*r,b+next*tip,b+last*tip,color);
                    last=next;
                }
            }
            void Tree(V root,float h,int s,bool near)
            {
                V joint=root+new V(-s*.048f,.35f,.02f)*h;
                V fork=joint+new V(s*.054f,.29f,-.04f)*h;
                V crown=fork+new V(-s*.16f,.36f,.025f)*h;
                Limb(root,joint,h*.042f,h*.027f,Bark);
                Limb(joint,fork,h*.027f,h*.019f,Bark);
                Limb(fork,crown,h*.019f,.018f,Bark);
                for(int j=0;j<(near?13:7);j++){
                    float angle=j*2.4f+R(-.33f,.33f);
                    V origin=j<4?V.Lerp(joint,fork,R(.24f,.93f)):V.Lerp(fork,crown,R(.03f,.91f));
                    V dir=new V(Mathf.Sin(angle),R(.18f,.77f),Mathf.Cos(angle));
                    V elbow=origin+dir*h*.15f;
                    V end=elbow+(dir+new V(.33f,.43f,0))*h*.13f;
                    Limb(origin,elbow,h*.011f,h*.006f,Bark);
                    Limb(elbow,end,h*.006f,.007f,Bark);
                    for(int k=0;k<(near?5:2);k++){
                        V start=V.Lerp(elbow,end,R(.03f,.96f));
                        V twig=start+new V(R(-.1f,.13f),R(-.05f,.15f),R(-.1f,.1f))*h;
                        Limb(start,twig,.018f,.003f,0x3c403d);
                        if(near && k%2==0)for(int m=0;m<4;m++)
                            Leaf(V.Lerp(start,twig,.5f+m*.16f),new V(R(-.11f,.13f),R(-.21f,-.07f),.055f),.025f,0x62684a);
                    }
                }
            }
            void Overhang()
            {
                // Above the walking volume, upstream from the gate. Never span both banks.
                V root=new V(-3.24f,0,-4.49f);
                V knee=new V(-2.56f,2.52f,-4.23f);
                V joint=new V(-1.68f,2.71f,-4.44f);
                V tip=new V(.57f,2.73f,-4.18f);
                Limb(root,knee,.26f,.148f,Bark);
                Limb(knee,joint,.153f,.094f,Bark);
                Limb(joint,tip,.098f,.018f,Bark);
                for(int j=0;j<12;j++){
                    V fork=V.Lerp(joint,tip,j/12f);
                    V end=fork+new V(R(.19f,.84f),R(.01f,.46f),R(-.7f,.65f));
                    Limb(fork,end,.037f,.006f,Bark);
                    for(int i=0;i<4;i++){
                        V a=V.Lerp(fork,end,R(.1f,.96f));
                        V b=a+new V(R(-.2f,.4f),R(-.09f,.09f),R(-.35f,.31f));
                        Limb(a,b,.012f,.004f,Bark);
                        for(int m=0;m<7;m++)
                            Leaf(V.Lerp(a,b,m/7f),new V(R(-.18f,.23f),R(-.115f,.085f),R(-.17f,.22f)),R(.032f,.067f),m%3==0?0x626445:0x38483a);
                    }
                }
            }
            void Border(int s,bool forest)
            {
                float side=s*1.56f;
                for(int j=0;!forest && j<=4;j++){
                    float z=1.1f*j+.04f;
                    Bar(new V(side,0,z),new V(side,.79f,z),.074f,.079f,Slate);
                    if(j==0 || j==4)Bar(new V(side,.73f,z),new V(side,.775f,z),.083f,.088f,Cap);
                }
                if(!forest) foreach(float y in new[]{.34f,.79f})
                    Bar(new V(side,y,.04f),new V(side,y,4.48f),y>.7f?.069f:.02f,y>.7f?.047f:.02f,Slate);
                // One mature tree and a low broken stump, no overhead lintel.
                if(s<0){ Overhang(); Tree(new V(-2.63f,forest?0:.59f,-.63f),5.7f,s,true); }
                else Limb(new V(4.46f,forest?0:.35f,0),new V(4.23f,1.19f,.035f),.15f,.079f,Bark);
                for(int j=0;j<(s<0?110:24);j++){
                    V p=new V(s*R(2.16f,5.71f),.017f,R(-1.95f,-.21f));
                    for(int k=0;k<6;k++)
                        Leaf(p,new V(R(-.26f,.27f),R(.23f,s<0?1.17f:.48f),R(-.25f,.23f)),R(.009f,.024f),k%3==0?0x817958:0x49533e);
                }
            }
            void Walker(V p,float scale,int c)
            {
                V y=V.up*scale, x=V.right*scale;
                float stride=R(-.18f,.18f);
                foreach(int s in new[]{-1,1}){
                    V ankle=p+s*(x*.108f+V.forward*stride);
                    Limb(ankle,p+s*x*.087f+y*.82f,.056f,.097f,c);
                    Limb(p+s*x*.207f+y*1.35f,p+s*x*.277f+y*.78f-V.forward*stride*s,.076f,.045f,c);
                }
                Limb(p+y*.58f,p+y*1.32f,.263f,.222f,c);
                Limb(p+y*1.32f,p+y*1.46f,.223f,.092f,c);
                Limb(p+y*1.43f,p+y*1.63f,.102f,.133f,c);
                Limb(p+y*1.63f,p+y*1.74f,.133f,.036f,c);
            }
            void Avenue()
            {
                // A separate elevated road across the far valley. No playable surfaces.
                V a=new V(-10.5f,-.32f,35), b=new V(5.2f,.47f,73);
                V side=V.Cross(V.up,b-a).normalized;
                V far=b+(b-a)*.81f;
                V entry=a-(b-a)*.41f;
                Bar(entry-V.up*.28f,a-V.up*.28f,8.2f,.56f,0x47545b);
                V brace=V.Lerp(entry,a,.64f);
                Bar(brace-V.up*38,brace-V.up*.49f,1.42f,1.55f,0x465058);
                Bar(b-V.up*.28f,far-V.up*.28f,8.2f,.56f,0x47545b);
                for(int j=0;j<4;j++){
                    V pier=V.Lerp(b,far,.05f+j*.3f);
                    Bar(pier-V.up*40,pier-V.up*.49f,1.5f,1.9f,0x465058);
                }
                Bar(a-V.up*.28f,b-V.up*.28f,8.2f,.56f,0x47545b);
                for(int j=0;j<5;j++){
                    V foot=V.Lerp(a,b,.05f+j*.219f);
                    Bar(foot-V.up*38,foot-V.up*.5f,1.32f,1.46f,0x455059);
                }
                foreach(int s in new[]{-1,1}){
                    V curb=s*side*3.89f;
                    Bar(entry+curb,a+curb,.29f,.26f,0x78817e);
                    Bar(a+curb,far+curb,.29f,.26f,0x78817e);
                    Bar(a+curb-V.up*.44f,b+curb-V.up*.44f,.51f,.144f,0x29333c);
                    for(int j=0;j<6;j++){
                        V p=V.Lerp(a,b,.04f+j*.17f+(s<0?.037f:0))+curb;
                        Tree(p,R(3.5f,5.4f),s,false);
                        V post=p-side*s*.41f;
                        Bar(post,post+V.up*.8f,.105f,.105f,Slate);
                        Bar(post+V.up*.8f,post+V.up*.89f,.118f,.118f,0xffda9c);
                    }
                    for(int j=0;j<32;j++){
                        float t=.042f+.04f*j+R(-.006f,.006f);
                        V p=V.Lerp(a,b,t)+side*s*R(1.39f,2.31f);
                        Walker(p,R(.91f,1.09f),j%3==0?0x323c42:0x202e35);
                    }
                }
            }
            public Mesh Build(bool forest=false)
            {
                Border(-1,forest); Border(1,forest);
                if(forest){
                    // The original overhanging limb was on a higher floor and
                    // its old world-space fade is not active on this map.
                    for(int i=0;i<xyz.Count;i++){
                        V p=xyz[i];
                        if(p.z< -2.6f) xyz[i]=p+V.up*Mathf.Clamp01(p.y*.5f)*.86f;
                    }
                }
                Avenue();
                for(int j=0;!forest && j<20;j++){
                    float z=.1125f+j*.225f;
                    Bar(new V(-1.59f,-.026f,z),new V(1.59f,-.026f,z),.221f,.078f,Slate);
                }
                var result=new Mesh {name="Rain crossing"};
                if(xyz.Count>65534) result.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
                result.SetVertices(xyz);
                result.SetColors(pigment);
                result.SetTriangles(faces,0);
                return result;
            }
        }
    }
}
