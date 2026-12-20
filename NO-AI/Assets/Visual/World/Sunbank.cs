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
                    int n=xyz.Count;
                    byte start=(byte)(r<.045f?34:0), end=(byte)(tip<.022f?62:0);
                    Point(a+last*r,color,start); Point(a+next*r,color,start);
                    Point(b+next*tip,color,end); Point(b+last*tip,color,end);
                    faces.Add(n);faces.Add(n+1);faces.Add(n+2);
                    faces.Add(n);faces.Add(n+2);faces.Add(n+3);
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
                    V root=p+dir*R(.012f,.085f);
                    V tip=root+(Up*R(.44f,1.15f)+dir*R(.15f,.63f))*size;
                    V w=V.Cross(Up,dir)*R(.009f,.021f);
                    V mid=V.Lerp(root,tip,.55f)+Up*.11f*size;
                    Facet(root-w,root+w,mid+w*.67f,0x3c5034,0,0,65);
                    Facet(root-w,mid+w*.67f,mid-w*.67f,0x495b3c,0,65,65);
                    Facet(mid-w*.67f,mid+w*.67f,tip,i%5==0?0xb6a36a:0x879158,65,65,204);
                }
            }
            void Fern(V p,V outwards,float size)
            {
                V along=V.Cross(Up,outwards);
                for(int j=0;j<5;j++){
                    float angle=(j-2f)*.6f+R(-.15f,.15f);
                    V d=outwards*Mathf.Cos(angle)+along*Mathf.Sin(angle);
                    V cross=V.Cross(Up,d);
                    float len=size*R(.6f,1.15f);
                    V old=p;
                    for(int i=1;i<=9;i++){
                        float t=i/9f;
                        V mid=p+(d*(t*.82f)+Up*(t*(1.52f-t*1.34f)))*len;
                        byte w=(byte)(t*145);
                        Facet(old-cross*.007f,old+cross*.007f,mid+cross*.006f,0x8b9156,(byte)(w-16),(byte)(w-16),w);
                        Facet(old-cross*.007f,mid+cross*.006f,mid-cross*.006f,0x8b9156,(byte)(w-16),w,w);
                        for(int sign=-1;sign<=1;sign+=2){
                            V end=mid+(cross*(sign*(.18f-.14f*t))+d*.098f+Up*(.09f-.14f*t))*len;
                            V side=(d+Up*(1.52f-2.68f*t))*(len*.037f);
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
            void Bank(V centre,V size,V front,bool rich,bool doubleSided=false)
            {
                V along=V.Cross(Up,front);
                float depth=Mathf.Abs(V.Dot(size,front)),length=Mathf.Abs(V.Dot(size,along));
                V start=centre-along*length*.5f;
                V baseEdge=start+front*(depth*.5f-.048f)-Up*size.y*.5f;
                if(front.z>=0 || !doubleSided)Bar(start,start+along*length,depth*.84f,size.y,0x3a392e);
                int rows=Mathf.Max(3,Mathf.RoundToInt(size.y/.36f));
                float course=size.y/rows;
                // Break up the square returns at each exposed end.
                if(front.z>=0 || !doubleSided){
                    for(int k=0;k<rows;k++){
                        V off=Up*((k+.5f)*course-size.y*.5f);
                        Slab(start+off+along*.027f,front,-along,depth*.94f,course-.017f,.041f,k%3==0);
                        Slab(start+off+along*(length-.027f),front,along,depth*.94f,course-.017f,.041f,k%3==1);
                    }
                }
                for(int j=0;j<rows;j++){
                    float u=0;
                    while(u<length-.001f){
                        float next=Mathf.Min(length,u+R(.51f,1.06f));
                        if(length-next<.31f) next=length;
                        V p=baseEdge+along*((u+next)*.5f)+Up*((j+.5f)*course);
                        bool moss=j==rows-1 || R(0,1)<(rich?.52f:.31f);
                        Slab(p,along,front,next-u-.012f,course-.013f,R(.068f,.124f),moss);
                        if(rich && j>0 && j<rows-1 && (j+Mathf.RoundToInt(u*3))%4==0){
                            V cleft=p+Up*(course*.45f)+front*.105f;
                            Fern(cleft,front,R(.20f,.355f));
                            Grass(cleft,R(.11f,.25f),5);
                        }
                        if(j==rows-1){
                            V crown=p+Up*(course*.46f)-front*.067f;
                            Grass(crown,R(.17f,.51f),rich?9:5);
                            if(rich && R(0,1)<.48f) Fern(crown,front,R(.32f,.52f));
                            if(R(0,1)<(rich?.72f:.25f)) Vine(crown+front*.221f,along,front);
                        }
                        u=next;
                    }
                }
                // Eroded skirts conceal the line where masonry meets grade.
                V last=baseEdge+Up*.16f;
                for(float u=.25f;u<length+.25f;u+=.25f){
                    V p=baseEdge+along*Mathf.Min(u,length);
                    V next=p+Up*R(.115f,.24f);
                    Quad(last,next,p+front*.335f+Up*.016f,last-Up*last.y+front*.335f+Up*.016f,0x564b38);
                    last=next;
                    if(u>=length)break;
                    if(!rich && length<3)continue;
                    Grass(p+Up*.102f+front*.19f,R(.15f,.45f),rich?8:4);
                    if(rich && R(0,1)<.19f) Fern(p+Up*.127f+front*.144f,front,R(.24f,.41f));
                    if(R(0,1)<.45f)Slab(p+Up*.085f+front*.158f,along,front,R(.18f,.35f),.16f,.083f,false);
                }
            }

            // One replacement for every real trunk, including the outer forest.
            void Woodland(V basePoint,float height)
            {
                V knee=basePoint+Up*height*.63f+new V(R(-.27f,.27f),0,R(-.28f,.28f));
                Limb(basePoint,knee,.23f,.117f,Bark);
                for(int i=0;i<6;i++){
                    float a=i*2.4f;
                    V d=new V(Mathf.Sin(a),0,Mathf.Cos(a));
                    V tip=knee+Up*(height*R(.24f,.48f))+d*R(.64f,1.39f);
                    Limb(knee,tip,.088f,.017f,Bark);
                    for(int k=0;k<7;k++){
                        V q=tip+new V(R(-.36f,.36f),R(-.32f,.39f),R(-.39f,.39f));
                        V e=V.Cross(d,Up)*R(.27f,.59f);
                        Facet(q-e,q+e,q+d*.53f+Up*R(.07f,.48f),k%2==0?0x384f39:0x516347,50,60,151);
                        Facet(q-e,q+e,q-d*.44f-Up*.23f,0x2b4233,50,60,131);
                    }
                }
            }
            void StreetVerge(float sign,V corner)
            {
                V edge=corner+new V(sign*3.47f,0,3.02f);
                V a=edge-V.right*sign*.49f;
                Bar(edge-Up*.37f,edge+V.forward*6.83f-Up*.37f,1.05f,.72f,0x414541);
                for(int pier=0;pier<3;pier++){
                    V foundation=edge+V.forward*(.35f+pier*3.04f);
                    Bar(foundation-Up*.54f,foundation-Up*34,.62f,.64f,0x434b4b);
                }
                Bar(edge-Up*.056f,edge+V.forward*6.83f-Up*.056f,1.11f,.265f,0x4d4538);
                for(int i=0;i<10;i++)
                    Slab(a+V.forward*(i*.68f+.34f)+Up*.086f,V.forward,-sign*V.right,.67f,.17f,.071f,i%4==0);
                for(int j=0;j<2;j++){
                    V p=edge+V.forward*(.58f+4.56f*j+(sign>0?.63f:0));
                    Tree(p,R(4.25f,5.63f),(int)sign,true);
                    for(int k=0;k<5;k++){
                        float t=1.2566f*k;
                        Limb(p+Up*.375f,p+new V(Mathf.Sin(t)*.414f,.071f,Mathf.Cos(t)*.39f),.082f,.031f,Bark);
                    }
                }
                for(int i=0;i<57;i++){
                    V p=edge+V.forward*R(.15f,6.68f)+V.right*R(-.33f,.33f)+Up*.069f;
                    Grass(p,R(.16f,.63f),7);
                }
            }
            internal void Crossing(V p)
            {
                StreetVerge(-1,p); StreetVerge(1,p);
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
                    case "Forest canopy": return true;
                    default:return false;
                }
                bool rich=id.StartsWith("Forest") || id.StartsWith("Trail");
                Bank(position,size,front,rich);
                if(id.StartsWith("South ")){
                    // Both faces of the cross-street curb can be seen from the bend.
                    Bank(position,size,-front,false,true);
                }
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
