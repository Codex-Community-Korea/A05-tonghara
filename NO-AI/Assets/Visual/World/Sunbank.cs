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
            Transform glade=shelter ? shelter.parent.Find("Forest glade west") : null;
            if (shelter) InstallForestPath(world,shelter,anchor,glade);
            if (!shader || !shader.isSupported) return;
            var garden=new Garden();
            var replaced=new List<Transform>();
            Transform street=shelter ? shelter.parent : null;
            if (street){
                if(glade)garden.SetGlade(glade.localPosition,glade.localScale);
                foreach(Transform item in street){
                    if(garden.Dress(item.name,item.localPosition,item.localScale)) replaced.Add(item);
                }
                var corner=street.Find("CrossroadsArtAnchor");
                if(corner) garden.Crossing(corner.localPosition);
                garden.Understory();
                if(glade)garden.GladeDetail();
                garden.ForestDepth();
                if(glade){garden.TrailDetail();garden.GladeSignal();garden.PathFringe();}
                mesh=garden.Finish();
            } else mesh=garden.Build();
            paint = new Material(shader);
            cover = new GameObject("Sunlit crossing");
            cover.transform.SetParent(world,false);
            var origin=street ? street : anchor;
            cover.transform.SetPositionAndRotation(origin.position,origin.rotation);
            cover.AddComponent<MeshFilter>().sharedMesh=mesh;
            var surface = cover.AddComponent<MeshRenderer>();
            surface.sharedMaterial=paint;
            surface.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            foreach(var item in replaced) Mask(item);
            Mask(passage);
            foreach (string name in Proxies) Mask(court.Find(name));
        }

        void InstallForestPath(Transform world,Transform shelter,Transform gate,Transform glade)
        {
            Shader shader=Resources.Load<Shader>("AlleySoilV8");
            if(!shader || !shader.isSupported) return;
            pathMesh=new AlleyGeometry().ForestMesh(shelter.InverseTransformPoint(gate.position),
                glade ? shelter.InverseTransformPoint(glade.position) : V.zero,
                glade ? glade.localScale : V.zero);
            soil=new Material(shader);
            soil.SetFloat("_WestGlade",glade ? 1f : 0f);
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
                if(width>.038f && root.z>6 && root.z<16){
                    // Rounded shoulders fold down around a raised leaf axis.
                    int first=xyz.Count;
                    float lean=.16f*Mathf.Sin(root.x*11+root.y*8);
                    V shoulder=root+span*.31f+Up*width*.31f;
                    V edge=root+span*.69f+Up*width*.16f+half*lean;
                    Point(root,color);
                    Point(shoulder-half*.76f,color,42);
                    Point(edge-half*.54f,color,113);
                    Point(root+span+half*(lean*1.6f),color,166);
                    Point(edge+half*.43f,color,113);
                    Point(shoulder+half*.72f,color,42);
                    Point(root+span*.44f+Up*width*.59f,color,66);
                    for(int k=0;k<6;k++){faces.Add(first+k);faces.Add(first+(k+1)%6);faces.Add(first+6);}
                    return;
                }
                V mid=root+.46f*span+V.up*(.13f*span.magnitude);
                int n=xyz.Count;
                Point(root,color); Point(mid-half,color,80);
                Point(root+span,color,255); Point(mid+half,color,80);
                Point(mid+V.up*width*.47f,color,80);
                for(int i=0;i<4;i++){faces.Add(n+i);faces.Add(n+((i+1)%4));faces.Add(n+4);}
            }
            // Tapered, wind-bent limbs. Coordinates are relative to GateAnchor.
            void Limb(V a,V b,float r,float tip,int color,bool anchored=false)
            {
                V axis=(b-a).normalized;
                V u=V.Cross(axis,Mathf.Abs(axis.y)>.95f?V.forward:V.up).normalized;
                V v=V.Cross(axis,u);
                int count=r>.08f?7:4;
                V last=u;
                for(int k=1;k<=count;k++){
                    float t=6.2831853f*k/count;
                    V next=u*Mathf.Cos(t)+v*Mathf.Sin(t);
                    int n=xyz.Count;
                    byte start=(byte)(!anchored && r<.045f?34:0), end=(byte)(!anchored && tip<.022f?62:0);
                    Point(a+last*r,color,start); Point(a+next*r,color,start);
                    Point(b+next*tip,color,end); Point(b+last*tip,color,end);
                    faces.Add(n);faces.Add(n+1);faces.Add(n+2);
                    faces.Add(n);faces.Add(n+2);faces.Add(n+3);
                    last=next;
                }
            }
            void Tree(V root,float h,int s,bool near)
            {
                float phase=root.z*1.37f+root.x*.79f;
                float bow=Mathf.Sin(phase), turn=Mathf.Cos(phase*1.83f);
                V joint=root+new V(-s*(.039f+.026f*bow),.35f+.057f*turn,.041f*turn)*h;
                V fork=joint+new V(s*(.048f+.039f*turn),.29f-.036f*bow,-.035f+.034f*bow)*h;
                V crown=fork+new V(-s*(.14f+.068f*turn),.36f,.067f*bow)*h;
                bool avenue=near && root.z>21;
                int wood=avenue?0x292a28:Bark;
                V ankle=V.Lerp(root,joint,.38f)+new V(.072f*turn,0,.087f*bow);
                Limb(root,ankle,h*(.043f+.005f*bow),h*.035f,wood);
                Limb(ankle,joint,h*.035f,h*.027f,wood);
                Limb(joint,fork,h*.027f,h*.019f,wood);
                Limb(fork,crown,h*.019f,.018f,wood);
                for(int j=0;j<(near?13:7);j++){
                    float angle=phase+j*2.4f+R(-.33f,.33f);
                    V origin=j<4?V.Lerp(joint,fork,R(.24f,.93f)):V.Lerp(fork,crown,R(.03f,.91f));
                    V dir=new V(Mathf.Sin(angle),R(.18f,.77f),Mathf.Cos(angle));
                    V elbow=origin+dir*h*.15f;
                    V end=elbow+(dir+new V(.33f,.43f,0))*h*.13f;
                    if(avenue){
                        // Keep every foremost fork outside the central light cone.
                        elbow.x=-3+s*Mathf.Max(1.92f,s*(elbow.x+3));
                        end.x=-3+s*Mathf.Max(1.69f,s*(end.x+3));
                    }
                    float baseRadius=avenue && j<5?.017f:.011f;
                    Limb(origin,elbow,h*baseRadius,h*.006f,wood);
                    Limb(elbow,end,h*.006f,.007f,wood);
                    for(int k=0;k<(near?5:2);k++){
                        V start=V.Lerp(elbow,end,R(.03f,.96f));
                        V twig=start+new V(R(-.1f,.13f),R(-.05f,.15f),R(-.1f,.1f))*h;
                        if(avenue){
                            twig.x=-3+s*Mathf.Max(1.54f,s*(twig.x+3));
                            V split=V.Lerp(start,twig,.59f);
                            V fine=split+new V(.11f*s,.13f+.037f*k,.072f*(k-2));
                            Limb(split,fine,.009f,.0018f,wood);
                        }
                        Limb(start,twig,avenue?.013f:.018f,.003f,wood);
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
            // The forest builder works in the Forest and Market Street root's space.
            // Keep wall limits and the crossing corner attached to the live proxies.
            static readonly V Up=V.up;
            void Facet(V a,V b,V c,int tint,byte wa=0,byte wb=0,byte wc=0)
            {
                int i=xyz.Count;
                Point(a,tint,wa);Point(b,tint,wb);Point(c,tint,wc);
                faces.Add(i);faces.Add(i+1);faces.Add(i+2);
            }

            // The lip, arris and core have different albedos. Staggered joints let
            // soil show through, and caps are interrupted by occasional fallen stones.
            void Slab(V centre,V along,V front,float width,float height,float depth,bool green)
            {
                V u=along*width*.5f, v=Up*height*.5f;
                V a=centre-u-v, b=centre+u-v, c=centre+u+v, d=centre-u+v;
                V A=centre-u*R(.73f,.96f)-v*R(.62f,.9f)+front*depth;
                V B=centre+u*R(.76f,.98f)-v*R(.63f,.94f)+front*depth;
                V C=centre+u*R(.7f,.95f)+v*R(.65f,.92f)+front*depth*R(.81f,1.12f);
                V D=centre-u*R(.66f,.97f)+v*R(.62f,.93f)+front*depth;
                int face=green?0x616747:R(0,1)<.45f?0x65655b:0x73736a;
                Quad(a,b,B,A,0x353637);Quad(b,c,C,B,0x454842);
                Quad(c,d,D,C,green?0x829053:0x77796c);Quad(d,a,A,D,0x494d49);
                Quad(A,B,C,D,face);
                if(green){
                    V e=V.Lerp(A,D,R(.22f,.7f)),f=V.Lerp(B,C,R(.5f,.87f));
                    Quad(e+front*.006f,f+front*.006f,C+front*.006f,D+front*.006f,0x606e40);
                    Facet(e+front*.007f,V.Lerp(e,f,.51f)+front*.007f,
                        V.Lerp(A,B,.27f)+front*.008f,0x52603c);
                }
            }
            void Grass(V p,float size,int count)
            {
                for(int i=0;i<count;i++){
                    float a=i*2.4f+R(-.28f,.28f);
                    V dir=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                    V root=p+dir*R(.012f,.085f)-Up*.025f;
                    float h=R(.44f,1.15f)*size, bend=R(.15f,.63f)*size;
                    float width=R(.009f,.021f);
                    // Keep the random stream stable when thinning the distant verge.
                    if((p.x>4 || p.x< -9.8f || p.z<3) && i%3==1)continue;
                    V side=V.Cross(Up,dir);
                    float curl=Mathf.Sin(p.z*3.7f+a);
                    V tip=root+Up*h+dir*bend;
                    V w=side*(Mathf.Min(.014f,width)*(.72f+.15f*curl));
                    V knee=root+Up*(h*.53f)+dir*(bend*.14f);
                    V arc=root+Up*(h*(.88f+.14f*curl))+dir*(bend*.49f)+side*(.025f*curl);
                    V twist=w*.48f+dir*(.004f*curl);
                    int n=xyz.Count;
                    int stem=i%3==1?0x485833:0x39492c;
                    int light=i%5==0?0x988750:i%2==0?0x7e8b4d:0x60763f;
                    Point(root-w,0x292f1d); Point(root+w,0x292f1d);
                    Point(knee-w*.87f,stem,35); Point(knee+w*.87f,stem,35);
                    Point(arc-twist,light,102); Point(arc+twist,light,102);
                    Point(tip,light,190);
                    for(int k=0;k<5;k++){
                        faces.Add(n+k);faces.Add(n+k+1+k%2);faces.Add(n+k+2-k%2);
                    }
                }
            }
            void Fern(V p,V outwards,float size)
            {
                V along=V.Cross(Up,outwards);
                for(int j=0;j<5;j++){
                    float angle=(j-2f)*.57f+.16f*Mathf.Sin(p.x*3.1f+p.z)+R(-.15f,.15f);
                    V d=outwards*Mathf.Cos(angle)+along*Mathf.Sin(angle);
                    V cross=V.Cross(Up,d);
                    float len=size*R(.6f,1.15f);
                    V old=p;
                    for(int i=1;i<=9;i++){
                        float t=i/9f;
                        float curl=.16f*Mathf.Sin(p.z*2.8f+j*2.27f);
                        V mid=p+(d*(t*.82f)+cross*(curl*t*t)+Up*(t*(1.52f-t*(1.34f+curl))))*len;
                        byte w=(byte)(t*145);
                        Facet(old-cross*.007f,old+cross*.007f,mid+cross*.006f,0x8b9156,(byte)(w-16),(byte)(w-16),w);
                        Facet(old-cross*.007f,mid+cross*.006f,mid-cross*.006f,0x8b9156,(byte)(w-16),w,w);
                        for(int sign=-1;sign<=1;sign+=2){
                            V end=mid+(cross*(sign*(.17f-.13f*t))+d*(.086f+.017f*sign)+Up*(.069f-.14f*t))*len;
                            V side=(d+Up*(1.52f-2.68f*t))*(len*.027f);
                            Facet(mid-side,mid+side,end,j%3==0?0x829853:0x55753e,w,w,(byte)(w+14));
                        }
                        old=mid;
                    }
                }
            }
            void Vine(V p,V along,V face)
            {
                int count=(int)R(5,14);
                for(int i=0;i<count;i++){
                    V next=p-Up*.098f+along*R(-.039f,.033f);
                    Quad(p-along*.006f,p+along*.006f,next+along*.006f,next-along*.006f,0x544733);
                    Leaf(p,along*(i%2==0?.126f:-.132f)-Up*.153f+face*.043f,.053f,i%3==0?0x7f8a49:0x435b37);
                    p=next;
                }
            }
            void Scree(V p,V along,V face,float width,float h,float depth)
            {
                V peak=p+Up*h-along*(width*.11f);
                V Base(float a)=>p+along*(Mathf.Cos(a)*width*.5f)+face*(Mathf.Sin(a)*depth);
                V Shoulder(float a)=>V.Lerp(Base(a),peak,.38f+.17f*Mathf.Sin(3*a+.32f))+face*.023f;
                for(int j=0;j<6;j++){
                    float a=j*1.04719755f,b=(j+1)*1.04719755f;
                    Quad(Base(a),Base(b),Shoulder(b),Shoulder(a),j%2==0?0x595447:0x666056);
                    Facet(Shoulder(a),Shoulder(b),peak,j%3==0?0x766f5e:0x6a685b);
                }
            }
            // A continuous cut bank. Both faces share the same weathered crest.
            void Bank(V centre,V size,V front,bool rich)
            {
                V along=V.Cross(Up,front);
                float depth=Mathf.Abs(V.Dot(size,front)),length=Mathf.Abs(V.Dot(size,along));
                V start=centre-along*length*.5f-Up*size.y*.5f;
                float phase=R(0,6.28f);
                int count=Mathf.Max(4,Mathf.CeilToInt(length/.39f));
                V[] previous=new V[10], row=new V[10];
                for(int i=0;i<=count;i++){
                    float u=length*(i==0||i==count?i:i+R(-.29f,.29f))/count;
                    V foot=start+along*u;
                    if(centre.z<5 && centre.x<0)foot-=front*.169f;
                    float wave=Mathf.Sin(phase+u*1.57f);
                    float h=size.y*(.807f+.094f*wave+R(-.056f,.058f));
                    if(front.z>0 && centre.z>15){
                        float gap=Mathf.Abs(foot.x+3.5f);
                        h*=Mathf.Lerp(.39f,.81f,Mathf.InverseLerp(1.2f,3.5f,gap));
                    }
                    if(centre.x< -1.3f && centre.x> -1.4f)
                        h*=Mathf.Lerp(1f,.36f,Mathf.SmoothStep(0,1,Mathf.InverseLerp(13.13f,15.5f,foot.z)));
                    float lip=depth*.5f;
                    for(int k=0;k<2;k++){
                        V f=k==0?front:-front;
                        int j=k*5;
                        row[j]=foot+f*(lip+R(.14f,.275f))-Up*.023f;
                        row[j+1]=foot+f*(lip+R(.025f,.158f))+Up*h*R(.14f,.32f);
                        row[j+2]=foot+f*(lip+R(-.02f,.115f))+Up*h*(.54f+.073f*wave+R(-.095f,.095f));
                        row[j+3]=foot+f*(lip+R(.012f,.087f))+Up*h*R(.78f,.94f);
                        row[j+4]=foot+f*lip*R(.39f,.91f)+Up*(h+R(-.034f,.04f));
                        if(i>0)for(int t=j;t<j+4;t++){
                            int c=t==j?0x554839:t==j+3?0x68654f:R(0,1)<.4f?0x615e53:0x575651;
                            Quad(previous[t],row[t],row[t+1],previous[t+1],c);
                        }
                    }
                    if(i==0||i==count)for(int j=0;j<4;j++)Quad(row[j],row[j+1],row[j+6],row[j+5],0x585344);
                    if(i>0)Quad(previous[4],row[4],row[9],previous[9],0x71694e);
                    V top=foot+Up*(h-.067f);
                    Grass(top,R(.17f,.46f),rich?9:6);
                    if(i>0 && i<count){
                        if(R(0,1)<.38f)Vine(row[4]+front*.131f,along,front);
                        if(rich && i%3==1)Fern(row[2],front,R(.19f,.31f));
                        Grass(V.Lerp(row[0],row[1],.32f),R(.17f,.49f),8);
                        if(i%3!=0)Scree(row[0]-front*.076f,along,front,R(.29f,.75f),R(.19f,.47f),R(.103f,.176f));
                        if(front.z>0 && centre.z>15)Grass(row[6],R(.24f,.57f),9);
                    }
                    if(centre.x< -1.3f && centre.x> -1.4f) eastFace.Add((V[])row.Clone());
                    if(front==V.back && centre.z>14 && centre.z<15) northFace.Add((V[])row.Clone());
                    var swap=previous;previous=row;row=swap;
                }
            }

            // One replacement for every real trunk, including the outer forest.
            void Woodland(V basePoint,float height)
            {
                V knee=basePoint+Up*height*.63f+new V(R(-.27f,.27f),0,R(-.28f,.28f));
                Limb(basePoint,knee,.23f,.117f,Bark);
                for(int i=0;i<6;i++){
                    float a=i*2.4f+basePoint.z*.63f;
                    V d=new V(Mathf.Sin(a),0,Mathf.Cos(a));
                    V tip=knee+Up*(height*R(.24f,.48f))+d*R(.64f,1.39f);
                    Limb(knee,tip,.088f,.017f,Bark);
                    for(int k=0;k<7;k++){
                        V q=tip+new V(R(-.36f,.36f),R(-.32f,.39f),R(-.39f,.39f));
                        V e=V.Cross(d,Up)*R(.27f,.59f);
                        float rise=R(.07f,.48f);
                        if(k<5) Spray(tip,(q-tip)+d*(k%2==0?.53f:-.44f)+Up*rise,e*.79f+Up*.118f,k%2==0?0x384f39:0x516347);
                    }
                }
            }
            // Wind-combed seed heads, leaning towards the carriageway.
            void Rush(V p,V inward,float height)
            {
                for(int i=0;i<11;i++){
                    float h=height*R(.37f,1.14f);
                    V lean=inward*R(-.32f,.57f)+V.forward*R(-.52f,.66f);
                    V a=p+lean*.19f;
                    V b=a+(Up*.62f+lean*.34f)*h;
                    V c=a+(Up+lean)*h;
                    V w=(V.right+V.forward*R(-1,1))*R(.006f,.017f);
                    int straw=i%3==0?0xb9a97f:i%2==0?0x837855:0x66674f;
                    Facet(a-w,a+w,b+w*.58f,0x504c39,0,0,65);
                    Facet(a-w,b+w*.58f,b-w*.58f,0x625e46,0,65,65);
                    Facet(b-w*.58f,b+w*.58f,c,straw,65,65,184);
                    if(i==0 || i==6){
                        V plume=(c-b)*.31f;
                        Facet(c-w*.6f,c+w*.6f,c+plume,0xb8a680,184,184,210);
                    }
                }
            }
            void Scatter(V p,float scale,int i)
            {
                float angle=R(0,6.28f);
                V u=new V(Mathf.Cos(angle)*scale,0,Mathf.Sin(angle)*scale);
                V v=V.Cross(u,Up)*R(.32f,.66f);
                if(i%3==0){
                    V tip=p+Up*scale*.47f+u*.17f;
                    Facet(p-u,p+v,tip,0x686460);Facet(p+v,p+u,tip,0x8e887a);
                    Facet(p+u,p-v,tip,0x565553);Facet(p-v,p-u,tip,0x767268);
                }else{
                    V rib=p+Up*.009f;
                    int tint=i%4==0?0xa28550:i%2==0?0x846739:0x605237;
                    Quad(p-u,p+v,p+u,rib,tint);
                    Quad(p+u,p-v,p-u,rib,0x716044);
                }
            }
            // Keep both existing beds on the north rail. Compress depth only:
            // the walk and the two ropes must share an unobstructed foreground.
            void RailBed(int first,V foot)
            {
                for(int i=first;i<xyz.Count;i++){
                    V v=xyz[i];
                    float d=v.z-foot.z;
                    v.z=foot.z+.74f*d/(1+.51f*Mathf.Abs(d));
                    // The receiving drone travels north-west before it is caught.
                    // Let the exposed outer twigs curve away from that approach.
                    float dx=v.x-foot.x;
                    v.x=foot.x+dx/(1+.42f*Mathf.Abs(dx));
                    xyz[i]=v;
                }
            }
            void StreetVerge(float sign,V corner)
            {
                V edge=corner+new V(sign*3.38f,0,3.05f);
                V inward=-sign*V.right;
                // Two broken beds with a flush opening into the new side walks.
                for(int j=0;j<2;j++){
                    int first=xyz.Count;
                    V start=edge+V.forward*(j==0?5.36f:4.86f);
                    if(j==0)start-=inward*(sign<0?2.26f:2.25f);
                    else start+=V.forward*.39f-inward*(sign<0?.33f:1.03f);
                    float length=j==0?2.33f:1.82f;
                    V p=start+V.forward*(j==0?.89f:1.07f)-inward*.09f;
                    streetTrees.Add(p);
                    Tree(p,R(4.32f,5.48f),(int)sign,true);
                    for(int k=0;k<5;k++){
                        float t=1.2566f*k;
                        Limb(p+Up*.375f,p+new V(Mathf.Sin(t)*.414f,.039f,Mathf.Cos(t)*.39f),.082f,.031f,Bark);
                    }
                    for(float u=0;u<length-.14f;){
                        float w=Mathf.Min(length-u,R(.23f,.65f));
                        V at=start+V.forward*(u+.5f*w);
                        Bar(at-V.forward*w*.501f,at+V.forward*w*.501f,R(.74f,.89f),.124f,0x514636);
                        if(R(0,1)<.82f){
                            V lip=at+inward*R(.33f,.43f);
                            float h=R(.105f,.22f),d=R(.085f,.163f);
                            if(u>.36f && u<1.05f)Scree(lip+inward*.11f,V.forward,inward,w,h,d);
                            else Slab(lip+Up*.046f,V.forward+inward*(.16f*Mathf.Cos(u*5)),inward,w*.94f,h,d,false);
                        }
                        u+=w;
                    }
                    // Fan broken stones and stems out across the cut end of each bed.
                    for(int k=0;k<6;k++){
                        float a=k*.63f;
                        V toe=start+inward*(.43f*Mathf.Cos(a))-V.forward*(.24f*Mathf.Sin(a));
                        Scree(toe,inward,-V.forward,.23f+.11f*Mathf.Sin(a*4),.095f+.05f*Mathf.Cos(a*3),.13f);
                        Leaf(toe+Up*.075f,inward*(.23f*Mathf.Cos(a))-V.forward*.19f+Up*(.22f+.16f*Mathf.Sin(a*3)),.011f,0x94865f);
                    }
                    for(int i=0;i<30;i++){
                        V foot=start+V.forward*R(.08f,length-.08f)+inward*R(-.36f,.34f)+Up*.044f;
                        Rush(foot,inward,R(.41f,1.14f));
                        if(i%6!=0)continue;
                        V b=foot+Up*R(.26f,.5f)+inward*.15f;
                        V c=b+V.forward*R(-.37f,.41f)+inward*R(-.3f,.28f)+Up*R(.18f,.43f);
                        Limb(foot,b,.021f,.014f,Bark);Limb(b,c,.014f,.004f,Bark);
                        for(int k=0;k<4;k++){
                            V fork=V.Lerp(b,c,k*.21f);
                            V end=fork+new V(R(-.22f,.22f),R(.07f,.29f),R(-.18f,.21f));
                            Limb(fork,end,.008f,.002f,0x534633);
                            if(k==2)Leaf(end,new V(.04f,-.11f,.06f),.023f,0x947947);
                        }
                    }
                    for(int i=0;i<55;i++){
                        V dust=start+V.forward*R(-.17f,length+.19f)+inward*(.49f+Mathf.Pow(R(0,1),3)*.94f);
                        Scatter(dust+Up*R(.004f,.01f),R(.018f,.077f),i);
                        if(i%6==0)Rush(start+V.forward*R(.05f,length)+inward*R(.54f,.87f),inward,R(.16f,.43f));
                    }
                    RailBed(first,p);
                }
            }
            internal void Crossing(V p)
            {
                StreetVerge(-1,p); StreetVerge(1,p);
                for(int i=0;i<152;i++){
                    float z=R(14.4f,18.76f);
                    float x=-3.45f+(i%2==0?1:-1)*R(.46f,1.29f);
                    float apron=Mathf.Clamp01((z-15.18f)/2.69f);
                    float floor=z<16.1f?.030f-.021f*apron:.005f;
                    Scatter(new V(x,floor+R(0,.004f),z),R(.014f,.031f),i);
                }
            }
            // In the expanded layout the old tree proxies are inside the new walk.
            // Work in Forest and Market Street coordinates, with the floor top as the datum.
            internal bool expanded;
            float gladeY;

            internal void SetGlade(V floor,V size)
            {
                expanded=true;
                gladeY=floor.y+size.y*.5f;
            }

            void CutFace(V at,V axis,float radius)
            {
                V u=V.Cross(axis,Up).normalized, v=V.Cross(axis,u).normalized;
                for(int k=0;k<12;k++){
                    float a=k*6.2831853f/12,b=(k+1)*6.2831853f/12;
                    V s=(u*Mathf.Cos(a)+v*Mathf.Sin(a))*radius;
                    V t=(u*Mathf.Cos(b)+v*Mathf.Sin(b))*radius;
                    Quad(at+s,at+t,at+t*.84f,at+s*.84f,0x44372b);
                    Quad(at+s*.84f,at+t*.84f,at+t*.69f,at+s*.69f,0xc69b60);
                    Quad(at+s*.69f,at+t*.69f,at+t*.62f,at+s*.62f,0x87603e);
                    Facet(at+s*.62f,at+t*.62f,at,k%4==0?0x926b42:0xab8050);
                }
            }
            void Windfall()
            {
                V a=new V(-5.75f,gladeY+.305f,9.32f);
                V b=new V(-5.19f,gladeY+.235f,11.63f);
                V axis=(b-a).normalized;
                Limb(a,b,.276f,.195f,0x493e31);
                CutFace(a-axis*.002f,-axis,.277f);
                CutFace(b+axis*.002f,axis,.197f);
                for(int k=0;k<18;k++){
                    float t=k*6.2831853f/18;
                    V radial=V.right*Mathf.Cos(t)+Up*Mathf.Sin(t);
                    radial=(radial-axis*V.Dot(axis,radial)).normalized;
                    float u=R(.02f,.34f),v=R(.52f,.98f);
                    V p=V.Lerp(a,b,u)+radial*Mathf.Lerp(.262f,.184f,u);
                    V q=V.Lerp(a,b,v)+radial*Mathf.Lerp(.262f,.184f,v);
                    Limb(p,q,R(.017f,.036f),.012f,radial.y>.58f?0x65753a:0x352d23);
                }
                for(int j=0;j<7;j++){
                    V p=V.Lerp(a,b,R(.08f,.93f));
                    V q=p+new V(R(-.41f,.34f),R(.27f,.56f),R(-.16f,.15f));
                    Limb(p,q,.056f,.026f,0x534636);
                    CutFace(q,(q-p).normalized,.026f);
                }
                // Bracket fungi on the shaded, trail-facing flank.
                for(int j=0;j<11;j++){
                    float t=R(.26f,.79f);
                    V q=V.Lerp(a,b,t)-V.right*Mathf.Lerp(.224f,.154f,t)+Up*R(-.039f,.113f);
                    float radius=R(.045f,.116f);
                    for(int k=0;k<6;k++){
                        float x=k*.5235988f;
                        V edge=q+radius*(V.left*Mathf.Sin(x)+V.forward*Mathf.Cos(x));
                        V next=q+radius*(V.left*Mathf.Sin(x+.5235988f)+V.forward*Mathf.Cos(x+.5235988f));
                        Facet(q+Up*.027f,edge,next,0xae7041);
                        Quad(edge,next,next-Up*.012f,edge-Up*.012f,0xe0bf86);
                    }
                }
            }

            internal void GladeDetail()
            {
                Windfall();
                // A small island between the two crossings: leave the return sightline open.
                for(int k=0;k<47;k++){
                    float z=R(9.32f,11.64f);
                    V p=new V(-5.45f+.21f*(z-10.5f)+R(-.45f,.46f),gladeY+.026f,z);
                    if(k%6==0) Slab(p+Up*.098f,V.forward,V.left,.32f,.196f,.17f,true);
                    if(k%4==0) Fern(p,V.left,R(.23f,.39f));
                    else Grass(p,R(.19f,.44f),8);
                }
                // An uneven fringe at the base of the outer tree line.
                for(int j=0;j<40;j++){
                    V p=new V(R(-9.48f,-8.99f),gladeY+.023f,R(7.11f,14.06f));
                    Grass(p,R(.27f,.68f),9);
                    if(j%5==0)Fern(p,V.right,R(.32f,.46f));
                }
                // Roots and outcrops follow the west wall, away from both turns.
                for(int i=3;i<9;i++){
                    float z=2.3f+i*1.43f;
                    V root=new V(-9.28f+.14f*Mathf.Cos(z*1.7f),gladeY,z);
                    for(int k=0;k<5;k++){
                        float theta=k*.68f-1.36f;
                        V outward=new V(Mathf.Cos(theta),0,Mathf.Sin(theta));
                        V knee=root+outward*.36f+Up*.11f;
                        Limb(root+Up*.54f,knee,.095f,.055f,0x423b2b);
                        Limb(knee,root+outward*R(.44f,.65f)+Up*.024f,.055f,.018f,0x4b4930);
                    }
                }
                for(int j=0;j<20;j++){
                    float z=R(7.19f,13.91f);
                    V p=new V(-9.07f+R(-.13f,.17f),gladeY+.071f,z);
                    Slab(p,V.forward,V.right,R(.25f,.71f),R(.16f,.48f),R(.12f,.31f),true);
                }
                // Wind-blown leaves carry their own per-leaf phase in alpha.
                // Markers 222..243 are distinct from rooted frond and blade weights.
                for(int j=0;j<22;j++){
                    V p=new V(R(-9f,-5.06f),gladeY+.07f,R(7.15f,13.87f));
                    V span=new V(R(.052f,.126f),.017f,.034f);
                    V mid=p+span*.53f;
                    V side=new V(-.009f,.012f,.028f);
                    byte marker=(byte)(222+j);
                    Facet(p,mid+side,p+span,0xa48b45,marker,marker,marker);
                    Facet(p+span,mid-side,p,0x907746,marker,marker,marker);
                }
                // Wind-swept leaf litter lies flush against the path.
                for(int j=0;j<175;j++){
                    float z=R(6.93f,14.21f);
                    float x=R(-9.45f,-4.68f);
                    V p=new V(x,gladeY+R(.033f,.037f),z);
                    float a=R(-.73f,.74f)+.28f*Mathf.Sin(z*2.8f);
                    V d=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                    V r=V.Cross(Up,d)*R(.014f,.037f);
                    V q=p+d*R(.06f,.155f);
                    V half=V.Lerp(p,q,.46f);
                    int c=j%4==0?0xa98044:j%3==0?0x8b7f43:0x635234;
                    Facet(p,half+r,q,c);
                    Facet(q,half-r,p,c);
                }
            }
            internal bool Dress(string id,V position,V size)
            {
                V front;
                switch(id){
                    case "Forest retaining wall west":
                    case "Trail bend west edge":
                    case "Clearing west brush edge": front=V.right;break;
                    case "Forest retaining wall east":
                    case "Forest bend boundary":
                    case "Clearing east brush edge": front=V.left;break;
                    case "Glade south":front=V.forward;break;
                    case "Glade north":front=V.back;break;
                    case "Trail face at bend":
                    case "Clearing north brush edge":front=V.back;break;
                    case "South street retaining wall":
                    case "South west curb wall":front=V.forward;break;
                    case "Forest trunk":
                        if(expanded && position.x< -4.5f && position.x> -9.8f && position.z>5.9f && position.z<15.1f)
                            position.x=-9.28f+.14f*Mathf.Cos(position.z*1.7f);
                        Woodland(new V(position.x,-.04f,position.z),expanded && position.x< -8.9f ? Mathf.Max(4.58f,size.y/.9f) : size.y/.9f);return true;
                    // The porch art already contains the cut-log stack.
                    case "Stacked firewood":
                    case "Forest canopy": return true;
                    default:return false;
                }
                bool rich=id.StartsWith("Forest") || id.StartsWith("Trail");
                Bank(position,size,front,rich);
                return true;
            }
            internal void Understory()
            {
                // Extend the earth down into the valley under the outlying trunks.
                Bar(new V(-7.2f,-2.44f,-.6f),new V(-7.2f,-2.44f,15.91f),5.12f,4.8f,0x3a392e);
                Bar(new V(6.08f,-2.44f,-.7f),new V(6.08f,-2.44f,15.93f),9.08f,4.8f,0x3a392e);
                Bar(new V(.16f,-2.44f,8.39f),new V(.16f,-2.44f,15.93f),3.03f,4.8f,0x3a392e);
                for(int j=0;j<82;j++){
                    float z=R(8.64f,15.33f);
                    float x=j%2==0?R(-6.82f,-4.98f):R(-.98f,3.81f);
                    if(expanded && x<0 && z<14.63f)continue;
                    Grass(new V(x,-.048f,z),R(.23f,.73f),8);
                }
            }

            // A spray is anchored to one branch and can face any direction.
            // Alpha 244..247 encodes four local coordinates; each leaf is cut
            // independently in the shader and shares the motion of the stalk.
            void Spray(V basePoint,V axis,V cross,int hue)
            {
                int j=xyz.Count;
                // Turn the hanging tips upwards over the shoulder of the walk.
                if(basePoint.y>2.23f && basePoint.z>6.38f && basePoint.x<1.8f){
                    float free=Mathf.Max(0,basePoint.y-2.38f);
                    cross.y=Mathf.Clamp(cross.y,-free*.64f,free*.64f);
                    axis.y=Mathf.Max(axis.y,Mathf.Abs(cross.y)-free);
                }
                Point(basePoint-cross,hue,244);
                Point(basePoint+cross,hue,245);
                Point(basePoint+axis-cross,hue,246);
                Point(basePoint+axis+cross,hue,247);
                faces.Add(j);faces.Add(j+1);faces.Add(j+3);
                faces.Add(j);faces.Add(j+3);faces.Add(j+2);
            }

            void Lace(V pivot,float radius,float lift,float phase)
            {
                bool screen=pivot.z>6.7f && pivot.z<10.8f && pivot.x> -1.74f && pivot.x<5.62f && pivot.y>2.57f;
                int n=screen?14:radius>.67f?10:7;
                for(int i=0;i<n;i++){
                    float a=phase+i*2.399963f+.23f*Mathf.Sin(phase+i*1.33f);
                    V d=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                    V side=V.Cross(Up,d);
                    float r=radius*(.77f+.256f*Mathf.Cos(i*1.82f+phase));
                    float tilt=Mathf.Sin(a*2.13f);
                    V tip=d*r+Up*(lift*(.74f*tilt-.16f));
                    V wide=(side*.68f+Up*(.66f*Mathf.Cos(a*3.37f)))*r*(screen?.59f:.446f);
                    Spray(pivot,tip,wide,i%3==0?0x68743f:i%2==0?0x4b6039:0x384d34);
                    if(i%3==0){
                        V fork=pivot+tip*.41f;
                        Spray(fork,tip*.45f+side*r*.52f,(d*.71f+Up*.61f)*r*.26f,0x647443);
                    }
                }
            }

            // Keep just a low-cost distant silhouette outside the playable banks.
            void Crown(V pivot,float radius,float lift,bool close,int hue)
            {
                float phase=R(0,6.28f);
                if(close && pivot.z>5.84f && pivot.x<6.6f && pivot.x> -9.5f){
                    Lace(pivot,radius,lift,phase);
                    return;
                }
                V high=pivot+Up*lift,low=pivot-Up*lift*.56f;
                V first=V.zero,prev=V.zero;
                int count=close?7:5;
                for(int i=0;i<=count;i++){
                    float a=phase+i*6.2831853f/count;
                    V d=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                    V rim=i==count?first:pivot+d*(radius*R(.74f,1.15f))+Up*(lift*R(-.29f,.36f));
                    if(i==0){first=prev=rim;continue;}
                    Facet(high,prev,rim,hue,74,116,116);
                    Facet(low,rim,prev,i%2==0?0x334937:0x435638,52,116,116);
                    prev=rim;
                }
            }

            void GroveTree(V root,float h,float girth,bool close)
            {
                float phase=R(0,6.28f);
                V lean=new V(Mathf.Sin(phase),0,Mathf.Cos(phase));
                V joint=root+Up*(h*.48f)+lean*(h*.047f);
                V fork=joint+Up*(h*.31f)-lean*(h*.063f);
                Limb(root,joint,girth,girth*.7f,0x413c34);
                Limb(joint,fork,girth*.7f,girth*.39f,0x494237);
                if(close)for(int i=0;i<6;i++){
                    float a=phase+1.0472f*i;
                    V d=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                    Limb(root+Up*(girth*2.55f),root+d*(girth*2.34f)-Up*.025f,girth*.53f,.037f,0x4a4030);
                }
                int n=close?7:5;
                for(int j=0;j<n;j++){
                    float angle=phase+j*2.4f+R(-.25f,.25f);
                    V d=new V(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    V v=V.Cross(d,Up);
                    V a=V.Lerp(joint,fork,j/(n-1f));
                    V b=a+(d*R(.067f,.136f)+Up*R(.057f,.15f))*h;
                    V c=b+(d*.117f+Up*R(.05f,.17f)+v*R(-.088f,.088f))*h;
                    Limb(a,b,girth*.44f,girth*.18f,0x433e33);
                    Limb(b,c,girth*.18f,.016f,0x4d473a);
                    for(int k=0;k<(close?2:0);k++){
                        V p=V.Lerp(b,c,.29f*k+.15f);
                        V q=p+(v*(k%2==0?.11f:-.12f)+Up*R(.03f,.11f)+d*.05f)*h;
                        Limb(p,q,.029f,.005f,0x443e31);
                        if(close){
                            V end=q+d*.27f+Up*.16f;
                            Limb(q,end,.009f,.002f,Bark);
                            Leaf(end,d*.17f-Up*.116f,.051f,0x8b994f);
                        }
                    }
                    Crown(c,R(.154f,.236f)*h,h*R(.089f,.147f),close,j%2==0?0x5e7644:0x4e6740);
                }
            }

            // Each mound is an asymmetric fan with its own footprint. The ground
            // underneath belongs to Gameplay, so the apron sinks below grade.
            void Knoll(float x,float z,float rx,float rz,float h)
            {
                V centre=new V(x,-.11f,z);
                V summit=centre+new V(rx*.126f,h,rz*.086f);
                V first=V.zero,firstLip=V.zero,last=V.zero,lip=V.zero;
                float phase=R(0,6.28f);
                for(int i=0;i<=17;i++){
                    float a=phase+i*6.2831853f/17;
                    V ray=new V(Mathf.Cos(a)*rx,0,Mathf.Sin(a)*rz);
                    V foot=i==17?first:centre+ray*R(.9f,1.04f);
                    V mid=i==17?firstLip:centre+ray*R(.54f,.79f)+Up*(h*R(.56f,.79f));
                    if(i==0){first=last=foot;firstLip=lip=mid;continue;}
                    Quad(last,foot,mid,lip,i%3==0?0x574f3d:0x4c4937);
                    Facet(lip,mid,summit,i%3==0?0x66703d:0x535c36);
                    Grass(mid,R(.18f,.47f),5);
                    if(i%3==1)Grass(V.Lerp(mid,summit,.62f),R(.29f,.55f),6);
                    last=foot;lip=mid;
                }
            }

            // The lowest branches over the walk clear the player and camera boom.
            void Bough(V start,V end,float size)
            {
                V elbow=V.Lerp(start,end,.48f)+Up*.21f;
                Limb(start,elbow,.113f,.065f,0x473d32);
                Limb(elbow,end,.066f,.021f,0x453f33);
                for(int i=0;i<4;i++){
                    V p=V.Lerp(elbow,end,i/3f);
                    V q=p+new V(R(-.28f,.26f),R(.07f,.38f),(i%2==0?1:-1)*R(.32f,.74f));
                    Limb(p,q,.035f,.008f,Bark);
                    Crown(q,size*R(.6f,1.09f),size*R(.34f,.72f),true,i%2==0?0x526c3c:0x788846);
                }
            }

            internal void ForestDepth()
            {
                // Dispersed copses beyond the cabin; no continuous boundary mesh.
                for(int i=0;i<22;i++){
                    float z=R(-9.65f,13.18f);
                    float x=i%2==0?R(-16.82f,-10.78f):R(7.75f,11.91f);
                    GroveTree(new V(x,-.18f,z),R(5.6f,10.1f),R(.19f,.39f),false);
                }
                for(int i=0;i<8;i++)
                    GroveTree(new V(R(-10.5f,7.9f),-.2f,R(-9.94f,-5.41f)),R(5,8.5f),R(.17f,.36f),false);
                Knoll(-12.8f,8.4f,2.97f,4.61f,2.71f);
                Knoll(-8.2f,2.8f,3.26f,3.28f,2.16f);
                Knoll(7.43f,1.52f,3.17f,5.7f,2.91f);
                Knoll(7.81f,10.38f,4.84f,5.21f,3.42f);
                Knoll(3.81f,9.73f,2.34f,3.94f,3.14f);
                Knoll(.43f,10.64f,1.85f,2.49f,3.17f);
                Knoll(.31f,13.26f,1.59f,2.29f,1.91f);
                Knoll(-6.98f,15.16f,2.28f,.78f,2.12f);
                GroveTree(new V(-11.07f,-.1f,10.37f),8.53f,.43f,true);
                GroveTree(new V(-6.08f,-.1f,4.96f),6.64f,.32f,true);
                GroveTree(new V(5.37f,-.08f,4.7f),7.82f,.42f,true);
                GroveTree(new V(2.51f,-.12f,7.18f),6.42f,.32f,true);
                GroveTree(new V(4.74f,-.13f,12.39f),7.6f,.4f,true);
                GroveTree(new V(-.67f,-.11f,9.31f),6.91f,.39f,true);
                GroveTree(new V(-.48f,-.12f,12.47f),6.27f,.31f,true);
                GroveTree(new V(-5.82f,-.14f,15.12f),5.8f,.3f,true);
                Bough(new V(-.67f,2.45f,9.31f),new V(-3.14f,3.38f,8.87f),.87f);
                Bough(new V(2.51f,2.28f,7.18f),new V(.34f,3.16f,8.04f),.87f);
                Bough(new V(2.51f,2.51f,7.18f),new V(5.28f,2.99f,7.42f),1.05f);
                Bough(new V(-.48f,2.77f,12.47f),new V(-2.57f,3.65f,11.35f),.73f);
                Bough(new V(-5.82f,2.23f,15.12f),new V(-4.68f,3.27f,13.41f),.72f);
                // Low hazels mask the retail signs through the two openings.
                Knoll(-8.15f,15.16f,2.31f,.77f,3.47f);
                GroveTree(new V(-8.71f,-.06f,15.06f),6.04f,.24f,false);
                Bough(new V(-8.71f,2.23f,15.06f),new V(-6.42f,2.78f,14.91f),.91f);
                Bough(new V(-.67f,2.31f,9.31f),new V(1.35f,2.54f,9.19f),1.09f);
                Bough(new V(-.67f,2.43f,9.31f),new V(-1.97f,2.69f,9.88f),.69f);
                Bough(new V(2.51f,1.92f,7.18f),new V(4.39f,2.12f,7.35f),.94f);
                Bough(new V(5.37f,1.41f,4.7f),new V(5.04f,2.19f,6.98f),.86f);
                Bough(new V(-5.82f,2.48f,15.12f),new V(-3.23f,3.33f,12.84f),.94f);
                Bough(new V(-.48f,2.77f,12.47f),new V(-2.51f,3.17f,13.16f),.72f);
                // A gap in the crown is sky above the shop roof, not a view
                // straight through the undergrowth to the road.
                Knoll(2.72f,9.12f,1.83f,1.78f,3.46f);
                Bough(new V(-.67f,3.32f,9.31f),new V(1.08f,4.04f,9.53f),1.24f);
                Bough(new V(-.67f,3.53f,9.31f),new V(-1.48f,4.12f,9.66f),1.16f);
                Bough(new V(2.51f,3.05f,7.18f),new V(3.76f,3.52f,8.33f),1.12f);
                Bough(new V(2.51f,2.91f,7.18f),new V(1.53f,3.65f,8.09f),1.03f);
                Bough(new V(4.74f,2.46f,12.39f),new V(6.22f,3.42f,11.22f),1.14f);
                for(int i=0;i<5;i++){
                    V tip=new V(-1.58f,.91f+i*.29f,8.39f+i*.032f);
                    Limb(new V(-1.21f,.46f,8.98f),tip,.032f,.011f,0x473d32);
                    Crown(tip,.345f,.32f,true,0x576e3a);
                }
                Bough(new V(-.67f,2.38f,9.31f),new V(-1.26f,2.04f,9.38f),.69f);
                Bough(new V(2.51f,2.34f,7.18f),new V(1.58f,2.48f,8.68f),.94f);
                Bough(new V(4.74f,3.05f,12.39f),new V(3.34f,3.42f,10.32f),1.23f);
                Bough(new V(-.67f,4.17f,9.31f),new V(.57f,4.82f,9.69f),1.21f);
                Bough(new V(-5.82f,2.84f,15.12f),new V(-4.09f,3.83f,13.47f),1.13f);
                // Feather the join between the trail face and the live understory.
                for(int i=0;i<17;i++){
                    V root=new V(R(-.91f,1.19f),R(1.12f,1.47f),8.54f);
                    Grass(root,R(.4f,.87f),8);
                    if(i%2==0)Fern(root,V.back,R(.28f,.47f));
                }
                for(int j=0;j<14;j++){
                    V root=new V(-1.51f,.25f+R(0,.27f),R(9.07f,14.3f));
                    Grass(root,R(.21f,.49f),7);
                    if(j%3==0)Fern(root,V.left,.31f);
                }
                Limb(new V(-1.27f,.51f,8.55f),new V(-1.69f,1.45f,8.31f),.028f,.01f,Bark);
                Limb(new V(-.67f,3.18f,9.31f),new V(.17f,3.51f,9.12f),.048f,.012f,Bark);
                Limb(new V(5.95f,2.03f,9.48f),new V(6.46f,4.27f,9.03f),.071f,.014f,Bark);
                Limb(new V(1.84f,1.8f,8.87f),new V(1.41f,2.38f,9.03f),.034f,.011f,Bark);
                Crown(new V(-1.69f,1.45f,8.31f),.283f,.49f,true,0x587242);
                Crown(new V(-.64f,2.31f,8.91f),.62f,.56f,true,0x6c7c45);
                Crown(new V(.17f,3.51f,9.12f),.61f,.52f,true,0x69803e);
                Crown(new V(6.46f,4.27f,9.03f),.87f,.61f,true,0x5f7544);
                Crown(new V(1.41f,2.38f,9.03f),.51f,.58f,true,0x5c713e);
            }

            // Keep the original random sequence intact. Sample the finished bank
            // and grow roots down it only after generating the R10 forest.
            readonly List<V[]> eastFace=new(), northFace=new();

            V Surface(List<V[]> rows,float u,float t)
            {
                u=Mathf.Clamp(u,0,rows.Count-1.001f);
                t=Mathf.Clamp(t,0,3.999f);
                int i=(int)u,j=(int)t;
                float s=u-i,r=t-j;
                V a=rows[i][j], b=rows[i+1][j], c=rows[i+1][j+1], d=rows[i][j+1];
                return s>=r ? a+(b-a)*s+(c-b)*r : a+(d-a)*r+(c-d)*s;
            }

            void Tendril(List<V[]> bank,V normal,float u,float drift,float radius,float start,float span)
            {
                float phase=R(0,6.28f);
                V old=Surface(bank,u,start)-normal*.018f;
                float prev=radius;
                for(int i=1;i<=12;i++){
                    float k=i/12f;
                    float s=u+drift*k+.22f*Mathf.Sin(phase+9*k);
                    float r=radius*(1-.91f*k);
                    V tip=Surface(bank,s,start-span*k)+normal*(i==12?-.012f:r*.62f+.008f);
                    Limb(old,tip,prev,r,i%4==0?0x564331:0x43362b);
                    if(i==4||i==7){
                        float turn=i==4?.76f:-.73f;
                        V knee=Surface(bank,s+turn*.45f,start-span*k-.27f)+normal*.032f;
                        V end=Surface(bank,s+turn,start-span*k-.69f);
                        Limb(tip,knee,r*.63f,.017f,0x4e3d2c);
                        Limb(knee,end,.017f,.004f,Bark);
                    }
                    old=tip;prev=r;
                }
            }

            void Outcrop(List<V[]> rows,V normal)
            {
                V side=V.Cross(Up,normal);
                for(int i=1;i<rows.Count-1;i++){
                    if(i%4==1)Tendril(rows,normal,i,i%3==0?-1.7f:1.48f,R(.047f,.083f),3.99f,R(2.48f,3.77f));
                    if(i%3==1)Tendril(rows,normal,i+.25f,-.63f,.032f,3.92f,1.68f);
                    V toe=Surface(rows,i,.12f);
                    if(i%3!=1)Fern(toe+normal*.025f,normal,R(.18f,.31f));
                    if(i%4==0)Fern(Surface(rows,i,1.84f),normal,R(.32f,.45f));
                    if(i%3==0)Fern(Surface(rows,i,3.88f),normal,R(.25f,.39f));
                    for(int k=0;k<3;k++){
                        float v=R(.31f,3.34f);
                        V rock=Surface(rows,i+R(-.42f,.32f),v)-normal*.046f;
                        float h=R(.11f,.34f);
                        Scree(rock-Up*h*.46f,side,normal,R(.24f,.63f),h,R(.097f,.175f));
                    }
                    if(i%5==0 || i%5==1)continue;
                    float u=i+R(-.29f,.35f);
                    int n=(int)R(5,13);
                    V prev=Surface(rows,u,3.98f);
                    for(int k=1;k<=n;k++){
                        float t=3.99f-k*.193f;
                        u+=R(-.088f,.087f);
                        V node=Surface(rows,u,t)+normal*.065f;
                        Limb(prev,node,.007f,.006f,0x514836);
                        Leaf(node,side*((k%2==0?1:-1)*R(.062f,.137f))+normal*.065f-Up*R(.081f,.165f),R(.044f,.078f),k%3==0?0x74843c:0x506535);
                        prev=node;
                    }
                }
            }

            readonly List<V> streetTrees=new();

            void FallenRush(V start,V sweep)
            {
                V cross=V.Cross(Up,sweep).normalized;
                for(int i=0;i<12;i++){
                    V p=start+cross*R(-.076f,.076f);
                    V run=sweep*R(.64f,1.24f)+cross*R(-.17f,.17f);
                    float h=R(.103f,.328f);
                    V old=p;
                    float width=R(.008f,.017f);
                    for(int j=1;j<=4;j++){
                        float t=j*.25f;
                        V tip=p+run*(t*t)+Up*h*(2.34f*t-2.19f*t*t);
                        V a=cross*width*(1.25f-t),b=cross*width*(1-t);
                        byte f=(byte)(j*43);
                        int shade=j<3?0x4c4836:i%3==0?0x978259:0x786f4e;
                        Facet(old-a,old+a,tip-b,shade,(byte)(f-43),(byte)(f-43),f);
                        if(j<4)Facet(old+a,tip+b,tip-b,shade,(byte)(f-43),f,f);
                        old=tip;
                    }
                }
            }
            void StreetLitter()
            {
                for(int i=0;i<streetTrees.Count;i++){
                    int first=xyz.Count;
                    V p=streetTrees[i];
                    float s=p.x< -3?1:-1;
                    V inward=V.right*s;
                    float drift=(i==0||i==3)?-.31f:.29f;
                    for(int j=0;j<7;j++){
                        V start=p+inward*R(.07f,.49f)+V.forward*R(-.46f,.34f)+Up*.068f;
                        FallenRush(start,inward*R(.17f,.38f)+V.forward*drift);
                    }
                    for(int j=0;j<26;j++){
                        float f=R(-.41f,.43f);
                        V at=p+inward*(.82f+R(-.16f,.25f)-.41f*f)+V.forward*(drift+f)+Up*R(.005f,.012f);
                        Scatter(at,R(.026f,.064f),j%2==0?4:5);
                    }
                    RailBed(first,p);
                }
            }

            void CrookedAsh(V foot,float sign)
            {
                float drift=sign<0?.82f:1.12f;
                V elbow=foot+new V(sign*.31f*drift,1.77f*drift,-.14f*sign);
                V fork=elbow+new V(-sign*.22f*drift,.68f,.18f*sign);
                V shoulder=fork+new V(sign*.42f,.76f,-.22f);
                V crown=shoulder+new V(sign*.31f,.78f,-.16f);
                Limb(foot,elbow,.203f,.138f,0x38342a);
                Limb(elbow,fork,.141f,.113f,0x37332b);
                Limb(fork,shoulder,.114f,.081f,0x383429);
                Limb(shoulder,crown,.081f,.032f,Bark);
                for(int j=0;j<7;j++){
                    V a=V.Lerp(fork,crown,j/6f);
                    float lean=(j%2==0?1:-1)*sign;
                    V b=a+new V(lean*R(.29f,.61f),R(.14f,.43f),R(-.4f,.33f));
                    V tip=b+new V(lean*.29f,R(.24f,.61f),-.22f);
                    Limb(a,b,.061f,.033f,Bark);
                    Limb(b,tip,.034f,.007f,Bark);
                    for(int m=0;m<4;m++){
                        V p=V.Lerp(b,tip,m*.25f);
                        V q=p+new V(R(-.23f,.31f),R(.12f,.36f),R(-.27f,.18f));
                        Limb(p,q,.011f,.002f,0x37332a);
                        Leaf(q,new V(.14f*lean,-.043f,-.073f),.043f,0x778241);
                    }
                    if(j>1)Crown(tip,.57f,.36f,true,j%2==0?0x748b47:0x435d3d);
                }
            }

            // Roots follow the real crest, crossing the top before dividing on
            // the face. Shoots grow down from these same knots.
            void RootMat(List<V[]> rows,V normal)
            {
                V across=V.Cross(Up,normal);
                for(int j=2;j<rows.Count-2;j+=4){
                    V seat=rows[j][9]-Up*.032f;
                    V ridge=rows[j][4]+Up*.023f;
                    V joint=Surface(rows,j+.44f,3.49f)+normal*.029f;
                    Limb(seat,ridge,.074f,.051f,0x493d2a);
                    Limb(ridge,joint,.052f,.034f,0x403522);
                    Tendril(rows,normal,j+.44f,-1.39f,.039f,3.49f,1.85f);
                    Tendril(rows,normal,j+.44f,1.64f,.029f,3.49f,1.17f);
                    for(int k=-1;k<=1;k++){
                        V end=Surface(rows,j+.45f+k*.37f,2.51f)+normal*.065f;
                        Spray(joint,end-joint,across*.164f+normal*.031f,0x526137);
                        Spray(end,across*(.125f*k)-Up*.264f+normal*.048f,across*.114f,0x66773d);
                    }
                }
            }

            // Root short, staggered tufts below the path surface. Neither
            // approach to the west clearing crosses the planted bands.
            internal void PathFringe()
            {
                for(int i=0;i<63;i++){
                    float sign=i%2==0?1:-1;
                    float z=R(8.92f,14.18f);
                    if(sign<0 && z>11.97f)continue;
                    float x=-3+sign*(1.33f+.09f*Mathf.Sin(4.6f*z)+R(-.055f,.091f));
                    float h=R(.08f,.226f)*(.82f+.21f*Mathf.Sin(z*3.0f));
                    Grass(new V(x,.027f,z),h,5);
                }
            }

            internal void TrailDetail()
            {
                if(eastFace.Count>2)Outcrop(eastFace,V.left);
                if(northFace.Count>2)Outcrop(northFace,V.back);
                for(int i=0;i<240;i++){
                    float z=R(8.11f,15.5f);
                    float side=i%2==0?1:-1;
                    float x=-3+side*(1.31f-Mathf.Pow(R(0,1),3)*1.16f)-.23f*Mathf.InverseLerp(14.7f,15.5f,z);
                    Scatter(new V(x,R(.0295f,.034f),z),R(.016f,i%3==0?.031f:.059f),i);
                }
                // Crooked limbs span the sightline, with an open understory below.
                V trunk=new V(-.48f,2.61f,12.47f);
                V bend=new V(-1.53f,2.93f,11.56f);
                V span=new V(-2.93f,2.84f,11.03f);
                Limb(trunk,bend,.172f,.115f,Bark);
                Limb(bend,span,.115f,.068f,Bark);
                Limb(span,new V(-4.13f,3.62f,10.7f),.068f,.019f,Bark);
                for(int i=0;i<11;i++){
                    V fork=V.Lerp(bend,span,i*.1f);
                    V tip=fork+new V(R(-.79f,-.18f),R(-.035f,.51f),i%2==0?-.46f:.59f);
                    Limb(fork,tip,.033f,.009f,0x483c2d);
                    Crown(tip,R(.52f,.79f),R(.32f,.56f),true,i%3==0?0x6e8049:0x496238);
                }
                Bough(new V(-5.82f,2.73f,15.12f),new V(-4.41f,3.22f,11.63f),.88f);
                for(int k=0;k<4;k++){
                    V bud=new V(-3.37f+.36f*k,2.65f+.028f*Mathf.Sin(k*3),10.98f+.13f*Mathf.Cos(k));
                    Limb(span,bud,.021f,.006f,Bark);
                    Crown(bud,.42f,.326f,true,0x536b42);
                }
                Limb(span,new V(-2.9f,3.57f,11.16f),.035f,.011f,Bark);
                Crown(new V(-2.9f,3.57f,11.16f),.83f,.53f,true,0x5e7343);
                // Stagger the outer leaves in depth to reveal the ring by parallax.
                V crotch=new V(-2.01f,3.04f,12.85f);
                Limb(trunk,crotch,.081f,.042f,Bark);
                for(int k=0;k<5;k++){
                    V point=new V(-2.17f-.195f*k,2.765f+.062f*k,13.48f-.29f*k);
                    Limb(crotch,point,.021f,.006f,Bark);
                    Crown(point,.325f,.242f,true,0x475635);
                }
                // The reverse side of this fork is seen as the camera passes under it.
                V baseFork=new V(-.84f,1.71f,14.15f);
                V bridge=new V(-1.76f,2.43f,13.86f);
                V join=new V(-2.32f,2.77f,13.31f);
                Limb(baseFork,bridge,.089f,.063f,0x342f27);
                Limb(bridge,join,.064f,.032f,0x342f27);
                Limb(join,crotch,.039f,.016f,0x342f27);
                for(int j=0;j<5;j++){
                    V st=V.Lerp(bridge,join,.19f*j);
                    V pt=st+new V(-.12f-.023f*j,.11f+.053f*j,-.11f);
                    Limb(st,pt,.018f,.004f,0x403625);
                    Leaf(pt,new V(-.11f,-.079f,-.082f),.048f,0x566635);
                    Leaf(V.Lerp(st,pt,.62f),new V(.12f,-.11f,-.04f),.043f,0x748545);
                }
                StreetLitter();
                for(int k=0;k<3;k++){
                    V bud=new V(-3.2f+.325f*k,2.543f,11.52f-.08f*k);
                    Limb(span,bud,.014f,.006f,Bark);
                    Crown(bud,.315f,.228f,true,0x5b7341);
                }
                CrookedAsh(new V(-5.12f,-.09f,14.98f),-1);
                CrookedAsh(new V(-1.15f,-.09f,14.29f),1);
                // A pair of descending forks breaks up the flanks without
                // putting rigid timber in the central walking corridor.
                V leftFork=new V(-4.39f,2.37f,14.31f);
                V rightFork=new V(-2.01f,2.34f,13.46f);
                Limb(new V(-5.43f,1.68f,14.84f),leftFork,.071f,.028f,0x3d392c);
                Limb(new V(-.84f,1.68f,14.15f),rightFork,.067f,.027f,0x3d392c);
                for(int i=0;i<5;i++){
                    float t=i*.23f;
                    V a=leftFork+new V(.34f*t,.07f+.13f*t,-.51f*t);
                    V b=rightFork+new V(-.35f*t,.055f+.23f*t,-.72f*t);
                    Limb(leftFork-Up*.018f,a,.023f,.004f,Bark);
                    Limb(rightFork-Up*.018f,b,.023f,.004f,Bark);
                    Spray(a,new V(.23f,.12f+.046f*i,-.26f),new V(.11f,.085f,.122f),0x62783c);
                    Spray(b,new V(-.24f,.18f+.033f*i,.21f),new V(.138f,.075f,.09f),0x506333);
                }
                // A short bole with oblique splits hides the gap at the turn.
                V heel=new V(-1.58f,.09f,8.11f);
                V split=new V(-1.79f,1.62f,8.18f);
                Limb(heel,split,.142f,.106f,0x3b392e);
                Limb(split,new V(-1.31f,3.09f,8.87f),.109f,.061f,0x39342a);
                V lowJoint=new V(-1.53f,2.14f,8.24f);
                Limb(split,lowJoint,.043f,.026f,Bark);
                Limb(lowJoint,new V(-1.88f,2.79f,8.64f),.027f,.011f,Bark);
                Lace(new V(-1.91f,2.79f,8.64f),.53f,.37f,1.27f);
                // Windward shoots on the outer face, behind the window foliage.
                Lace(new V(-.98f,3.34f,9.28f),.89f,.65f,.41f);
                Lace(new V(.63f,3.54f,9.21f),.93f,.58f,3.24f);
                Lace(new V(2.29f,3.04f,9.11f),.96f,.54f,5.41f);
                // A light fringe over the far shoulders. Keep the approach
                // at grade clear when looking down either side of the street.
                for(int side=-1;side<=1;side+=2){
                    V origin=side<0?new V(-5.37f,1.64f,14.86f):baseFork;
                    V knee=side<0?new V(-4.71f,2.38f,15.24f):new V(-1.87f,2.38f,14.92f);
                    V outer=side<0?new V(-3.83f,2.72f,15.37f):new V(-2.09f,2.62f,15.54f);
                    Limb(origin,knee,.043f,.024f,0x403b30);
                    Limb(knee,outer,.025f,.007f,0x43412e);
                    for(int k=0;k<5;k++){
                        V a=V.Lerp(knee,outer,.19f*k);
                        V b=a+new V(-side*(.07f+.026f*k),.13f+.07f*(k%3),.16f*Mathf.Cos(k*3));
                        Limb(a,b,.011f,.003f,0x514b37);
                        Spray(b,new V(-side*.24f,.06f+.04f*k,-.173f),new V(.063f,.12f,side*.094f),0x57643a);
                    }
                }
                // The second trunk turns across the diagonal sightline to the
                // shop sign. It stays behind the east bank, clear of the trail.
                V crook=new V(-.92f,2.37f,11.49f);
                Limb(new V(-.48f,1.71f,12.37f),crook,.166f,.137f,0x423d30);
                Limb(crook,new V(-.68f,3.38f,11.27f),.141f,.069f,0x3b392e);
                Limb(crook,new V(-1.27f,2.69f,11.75f),.087f,.033f,0x463f33);
                Lace(new V(-1.27f,2.69f,11.75f),.52f,.39f,.35f);
                RootMat(eastFace,V.left);
                RootMat(northFace,V.back);
                // Soil and shade plants climb the irregular return of the cut bank.
                for(int i=0;eastFace.Count>2 && i<7;i++){
                    float along=(.644f+.046f*i)*(eastFace.Count-1);
                    V ledge=Surface(eastFace,along,3.54f);
                    Scree(ledge-Up*.21f,V.forward,V.left,.52f,.39f,.16f);
                    Fern(ledge+V.left*.058f,V.left,R(.28f,.42f));
                    Grass(ledge,R(.22f,.36f),6);
                }
            }

            // F is sampled at the player's feet on the existing walk. Place the
            // equipment to the west of that standing point, facing the south fork.
            internal static readonly V ListenSpot=new V(-7.5f,0,10.7f);
            static readonly V RadioFace=new V(.8944272f,0,-.4472136f);
            static readonly V RadioRight=V.Cross(RadioFace,Up);
            V RadioPoint(float x,float y,float depth) =>
                ListenSpot+new V(-1.098f,gladeY+y,0)+RadioRight*x+RadioFace*depth;
            void RadioPanel(V a,V b,V c,V d,int tint,byte tag=249)
            {
                int n=xyz.Count;
                Point(a,tint,tag);Point(b,tint,tag);Point(c,tint,tag);Point(d,tint,tag);
                faces.Add(n);faces.Add(n+1);faces.Add(n+2);
                faces.Add(n);faces.Add(n+2);faces.Add(n+3);
            }
            void RadioPart(float x,float y,float z,float width,float height,float depth,int tint)
            {
                V o=RadioPoint(x,y,z),u=RadioRight*(width*.5f),v=Up*(height*.5f),w=RadioFace*(depth*.5f);
                RadioPanel(o-u-v+w,o+u-v+w,o+u+v+w,o-u+v+w,tint);
                RadioPanel(o-u-v-w,o+u-v-w,o+u+v-w,o-u+v-w,tint);
                RadioPanel(o-u+v+w,o+u+v+w,o+u+v-w,o-u+v-w,tint);
                RadioPanel(o-u-v+w,o+u-v+w,o+u-v-w,o-u-v-w,tint);
                RadioPanel(o-u-v+w,o-u-v-w,o-u+v-w,o-u+v+w,tint);
                RadioPanel(o+u-v+w,o+u-v-w,o+u+v-w,o+u+v+w,tint);
            }
            void Pin(V start,V end,float radius,int tint,byte tag=249)
            {
                V along=(end-start).normalized;
                V u=V.Cross(along,Mathf.Abs(along.y)>.9f?V.forward:Up).normalized*radius;
                V v=V.Cross(along,u);
                for(int i=0;i<12;i++){
                    float a=i*.52359878f,b=(i+1)*.52359878f;
                    V e=u*Mathf.Cos(a)+v*Mathf.Sin(a), f=u*Mathf.Cos(b)+v*Mathf.Sin(b);
                    RadioPanel(start+e,end+e,end+f,start+f,tint,tag);
                    Facet(end,end+e,end+f,tint,tag,tag,tag);
                }
            }
            void FieldSet()
            {
                V o=RadioPoint(0,0,0);
                V top=o+Up*.514f;
                // Irregular root flare, bark ridges and weathered growth rings.
                V Edge(int i){
                    float a=i*.34906585f;
                    return new V(Mathf.Cos(a),0,Mathf.Sin(a))*(.196f+.014f*Mathf.Sin(5*a)+.011f*Mathf.Cos(3*a));
                }
                for(int i=0;i<18;i++){
                    V a=Edge(i),b=Edge(i+1);
                    V foot=o+a*(i%3==0?1.32f:1.12f),next=o+b*((i+1)%3==0?1.32f:1.12f);
                    int tint=i%4==0?0x382d26:i%2==0?0x5b412e:0x48372c;
                    Quad(foot,next,top+b,top+a,tint);
                    Quad(top+a,top+b,top+b*.85f,top+a*.85f,0x604735);
                    Quad(top+a*.85f,top+b*.85f,top+b*.72f,top+a*.72f,0xb4895f);
                    Quad(top+a*.72f,top+b*.72f,top+b*.68f,top+a*.68f,0x825937);
                    Facet(top+a*.68f,top+b*.68f,top,0xad7952);
                    if(i%3==0)Limb(o+a*.91f+Up*.28f,o+a*1.21f+Up*.034f,.043f,.016f,0x503a28,true);
                }
                const int rubber=0x292b29,brass=0xae8752,iron=0x4e5149;
                RadioPart(0,.629f,0,.254f,.215f,.123f,0x3c483e);
                RadioPart(0,.532f,0,.268f,.037f,.134f,rubber);
                RadioPart(0,.73f,0,.268f,.022f,.129f,rubber);
                RadioPart(0,.632f,.064f,.237f,.158f,.009f,0x192122);
                for(int k=-1;k<=1;k+=2){
                    RadioPart(k*.122f,.635f,.002f,.014f,.189f,.134f,iron);
                    RadioPart(k*.091f,.757f,-.033f,.017f,.055f,.019f,0x514632);
                    RadioPart(k*.096f,.729f,.067f,.047f,.005f,.004f,brass);
                }
                RadioPart(0,.783f,-.033f,.201f,.019f,.022f,0x755236);
                // Metal grille, chipped enamel, and ivory tuning scale.
                for(int i=0;i<8;i++)
                    RadioPart(-.037f,.568f+.0102f*i,.072f,.138f,.0041f,.007f,i%3==0?0x716a54:iron);
                RadioPart(-.037f,.679f,.071f,.141f,.029f,.007f,0xc4ae77);
                for(int i=0;i<12;i++)
                    RadioPart(-.097f+.011f*i,.684f,.075f,.0022f,i%3==0?.017f:.01f,.0016f,0x493c2a);
                RadioPart(-.026f,.679f,.077f,.003f,.028f,.002f,0xbd5024);
                Pin(RadioPoint(.075f,.603f,.068f),RadioPoint(.075f,.603f,.085f),.032f,brass);
                Pin(RadioPoint(.075f,.603f,.085f),RadioPoint(.075f,.603f,.101f),.026f,rubber);
                RadioPart(.075f,.617f,.102f,.004f,.019f,.002f,0xd5c892);
                Pin(RadioPoint(-.104f,.735f,.022f),RadioPoint(-.125f,.823f,.022f),.006f,0x777970);
                Pin(RadioPoint(.075f,.677f,.069f),RadioPoint(.075f,.677f,.076f),.022f,0x774421);
                Pin(RadioPoint(.075f,.677f,.076f),RadioPoint(.075f,.677f,.085f),.015f,0xff8528,248);
            }

            void Footprint(V centre,V direction,int index)
            {
                V side=V.Cross(Up,direction);
                V p=centre+side*(index%2==0?.079f:-.077f);
                int tint=index%3==0?0x544834:0x4a3d2c;
                for(int k=0;k<5;k++){
                    float width=k==4?.032f:k<2?.036f:.048f;
                    V u=side*width,v=direction*.012f;
                    V basePoint=p+direction*((k-2)*.034f+(k<2?-.041f:0));
                    Quad(basePoint-u-v,basePoint+u-v,basePoint+u+v,basePoint-u+v,tint);
                }
            }

            internal void GladeSignal()
            {
                FieldSet();
                for(int i=0;i<=12;i++){
                    float s=i*.532f;
                    V p=s<3.17f?new V(-3.57f-s,0,8.045f):new V(-6.74f,0,8.045f);
                    V d=V.left;
                    if(s>=3.17f){
                        float theta=Mathf.Min(1.5707963f,(s-3.17f)/.75f);
                        d=new V(-Mathf.Cos(theta),0,Mathf.Sin(theta));
                        p+=new V(-.75f*Mathf.Sin(theta),0,.75f*(1-Mathf.Cos(theta))+Mathf.Max(0,s-4.3481f));
                    }
                    Footprint(p+Up*(gladeY+.0348f),d,i);
                }
            }

            public Mesh Build()
            {
                Border(-1,false); Border(1,false);
                Avenue();
                for(int j=0;j<20;j++){
                    float z=.1125f+j*.225f;
                    Bar(new V(-1.59f,-.026f,z),new V(1.59f,-.026f,z),.221f,.078f,Slate);
                }
                return Finish();
            }
            public Mesh Finish()
            {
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
