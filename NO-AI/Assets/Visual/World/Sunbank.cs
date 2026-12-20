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
                    var swap=previous;previous=row;row=swap;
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
            void StreetVerge(float sign,V corner)
            {
                V edge=corner+new V(sign*3.38f,0,3.05f);
                V inward=-sign*V.right;
                // Two broken beds with a flush opening into the new side walks.
                for(int j=0;j<2;j++){
                    V start=edge+V.forward*(j==0?.12f:4.86f);
                    float length=j==0?2.33f:1.82f;
                    V p=start+V.forward*(j==0?.89f:1.07f)-inward*.09f;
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

            // Loose crowns, built on the ends of the branches. A dark underside and
            // separate sprays of leaves keep the silhouette legible against the sky.
            void Crown(V pivot,float radius,float lift,bool close,int hue)
            {
                int count=close?10:7;
                V high=pivot+Up*lift, low=pivot-Up*lift*.57f;
                V first=V.zero,prev=V.zero;
                float phase=R(0,6.28f);
                for(int i=0;i<=count;i++){
                    float a=phase+i*6.2831853f/count;
                    V d=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                    V rim=i==count?first:pivot+d*(radius*R(.74f,1.15f))+Up*(lift*R(-.29f,.36f));
                    if(i==0){first=prev=rim;continue;}
                    Facet(high,prev,rim,i%3==0?0x738451:hue,74,116,116);
                    Facet(low,rim,prev,i%2==0?0x334937:0x435638,52,116,116);
                    if(close){
                        V twig=V.Lerp(prev,rim,.52f);
                        V span=(d*.26f-Up*R(.12f,.34f))*radius;
                        V tip=twig+span;
                        Facet(twig-V.right*.014f,twig+V.right*.014f,tip,0x514834,116,116,162);
                        for(int k=0;k<3;k++){
                            V stem=V.Lerp(twig,tip,.3f*k+.24f);
                            V axis=(d*R(.04f,.23f)+V.Cross(d,Up)*((k%2==0?1:-1)*.17f)-Up*R(.05f,.24f))*radius;
                            V w=V.Cross(axis,Up).normalized*R(.04f,.087f);
                            V mid=stem+axis*.5f+Up*.032f;
                            Facet(stem,mid-w,stem+axis,k==1?0x80934c:0x617841,135,163,203);
                            Facet(stem,stem+axis,mid+w,k==1?0x9ba95c:0x405d36,135,203,163);
                        }
                    }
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
                    for(int k=0;k<(close?3:1);k++){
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
                for(int i=0;i<6;i++){
                    V p=V.Lerp(elbow,end,i*.2f);
                    V q=p+new V(R(-.28f,.26f),R(.07f,.38f),(i%2==0?1:-1)*R(.32f,.74f));
                    Limb(p,q,.035f,.008f,Bark);
                    Crown(q,size*R(.6f,1.09f),size*R(.34f,.72f),true,i%2==0?0x526c3c:0x788846);
                }
            }

            internal void ForestDepth()
            {
                // Dispersed copses beyond the cabin; no continuous boundary mesh.
                for(int i=0;i<28;i++){
                    float z=R(-9.65f,13.18f);
                    float x=i%2==0?R(-16.82f,-10.78f):R(7.75f,11.91f);
                    GroveTree(new V(x,-.18f,z),R(5.6f,10.1f),R(.19f,.39f),false);
                }
                for(int i=0;i<11;i++)
                    GroveTree(new V(R(-10.5f,7.9f),-.2f,R(-9.94f,-5.41f)),R(5,8.5f),R(.17f,.36f),false);
                Knoll(-12.8f,8.4f,2.97f,4.61f,2.71f);
                Knoll(-8.2f,2.8f,3.26f,3.28f,2.16f);
                Knoll(7.43f,1.52f,3.17f,5.7f,2.91f);
                Knoll(7.81f,10.38f,4.84f,5.21f,3.42f);
                Knoll(3.81f,9.73f,2.34f,3.94f,3.14f);
                Knoll(.43f,10.64f,1.85f,2.49f,3.17f);
                Knoll(.14f,13.57f,1.59f,2.17f,2.44f);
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
