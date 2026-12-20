using V = System.Numerics.Vector3;
using static System.MathF;

namespace Signa.Visual
{
    internal sealed partial class RefugeArt
    {
        const uint Moss=0x67804c, Slate=0x465758, Frame=0x273c3b, Sun=0xffcf73;
        void Anchored(string name,string anchor)
        {
            Group(name);
            b.anchor=anchor;
        }
        void Entry()
        {
            Group("Home");
            // Start room, within the solid wall faces at x = +/-2 and z = -22.3.
            for(int i=0;i<16;i++){
                float x=(i-7.5f)*.25f;
                Box(x,1.998f,-20.77f,.249f,.02f,3.52f,Shade(0x926746,R(.9f,1.1f)));
                Box(x,3.5f,-22.28f,.247f,3,.045f,Shade(0x554738,R(.8f,1.1f)));
            }
            // Ledge for the rear book row.
            Box(0,3.49f,-22.158f,3.91f,.055f,.214f,Oak);
            for(int i=0;i<4;i++){
                float x=-1.45f+i*.93f;
                if(i%2==0)Pot(new(x,3.52f,-22.16f),.245f);
                else for(int j=0;j<6;j++){
                    float h=R(.18f,.36f);
                    Box(x+j*.064f,3.52f+h*.5f,-22.15f,.061f,h,.155f,j==3?Red:Shade(Edge,R(.5f,1.1f)));
                }
            }
            foreach(int s in sides){
                Box(s*1.986f,3.5f,-20.74f,.05f,3,3.44f,Frame);
                for(int i=0;i<16;i++)
                    Box(s*1.948f,3.5f,-22.18f+i*.204f,.047f,2.88f,.199f,Shade(0x76543b,R(.83f,1.1f)));
                Box(s*1.9f,2.14f,-20.73f,.12f,.28f,3.49f,Ink);
                Box(s*1.79f,3.49f,-19.24f,.42f,3,.11f,Oak);
                Box(s*1.56f,3.48f,-19.24f,.104f,2.96f,.17f,Frame);
                Box(s*1.49f,3.48f,-19.28f,.017f,2.85f,.064f,Sun);
                Box(s*1.54f,2.77f,-19.66f,.86f,.092f,.79f,0xb57c48);
                Box(s*1.79f,2.37f,-19.68f,.24f,.73f,.59f,0x563c2d);
                Pot(new(s*1.789f,2.82f,-19.476f),.215f);
                if(s>0){
                    Pot(new(1.351f,2.82f,-19.78f),.291f);
                    Fern(new(1.7f,2.03f,-20.35f),.61f);
                }
                for(int i=0;i<7;i++){
                    V p=new(s*(1.87f-.128f*i),4.95f,-19.46f);
                    for(int j=0;j<10-i;j++){
                        V q=p+new V(R(-.04f,.04f),-.097f,.005f);
                        Rod(p,q,.007f,Moss,3);
                        Blade(p,new(j%2==0?.122f:-.131f,-.17f,-.08f),.062f,Shade(Moss,R(.61f,1.48f))|Leaf);
                        p=q;
                    }
                }
            }
            Box(0,4.79f,-19.23f,3.95f,.38f,.26f,Frame);
            Box(0,4.57f,-19.27f,3.35f,.054f,.14f,Oak);
            Box(0,2.01f,-19.006f,3.13f,.022f,.114f,0x695341);
            Radio();
            b.pivot=new(-1.366f,2.82f,-19.635f);
        }

        void Tree(V root,float height,int s)
        {
            V fork=root+new V(-s*.22f,height*.56f,.11f);
            Rod(root,fork,.16f,0x524033,8,.63f);
            for(int limb=0;limb<9;limb++){
                V tip=fork+new V(R(-1.23f,1.23f),R(.17f,.53f)*height,R(-1.26f,1.26f));
                Rod(fork,tip,.067f,0x504133,6,.1f);
                for(int k=0;k<52;k++){
                    V p=tip+new V(R(-.55f,.55f),R(-.34f,.42f),R(-.59f,.59f));
                    Blade(p,new(R(-.36f,.36f),R(.11f,.42f),R(-.31f,.31f)),R(.059f,.16f),
                        Shade(p.Y>tip.Y?0x96b54bu:0x416849u,R(.6f,1.2f))|Leaf);
                }
            }
        }
        void Meadow(V p,float h,int count)
        {
            for(int j=0;j<count;j++){
                float a=R(0,6.283f);
                V dir=new(Cos(a),0,Sin(a));
                V tip=p+dir*R(.025f,.29f)+Y*h*R(.45f,1.19f);
                V bend=V.Lerp(p,tip,.58f)+Y*.048f;
                V width=V.Cross(Y,dir)*R(.008f,.029f);
                uint c=Shade(j%4==0?0x9fb94bu:0x568041u,R(.72f,1.17f));
                Face(p-width,p+width,bend+width,bend-width,Shade(c,.39f),c|Leaf);
                Face(bend-width,bend+width,tip,tip,c|Leaf,Shade(c,1.23f)|Leaf);
            }
        }
        void Grove()
        {
            Group("Court");
            Box(0,1.999f,-14,11.8f,.009f,9.99f,0x5e5d4c);
            for(int i=0;i<12;i++){
                float x=i-5.5f;
                for(int j=0;j<10;j++){
                    float z=-18.5f+j;
                    Box(x,1.998f,z,.987f,.018f,.987f,Shade(Abs(x)<1.1f?0xaaa68bu:0x6b795bu,R(.9f,1.06f)));
                }
            }
            foreach(int s in sides){
                Group(s<0?"West wall":"East wall");
                Box(s*3.75f,3.5f,-18.77f,4.31f,3,.08f,Frame);
                Box(s*3.75f,3.5f,-19.23f,4.31f,3,.08f,Frame);
                for(int k=0;k<13;k++){
                    float x=1.75f+k*.323f;
                    Box(s*x,3.5f,-18.699f,.312f,2.96f,.084f,k%3==0?0x4d4939u:0x5e5240u);
                    if(k%3==0)Box(s*x,3.52f,-18.63f,.052f,3,.071f,Frame);
                }
                Box(s*3.7f,4.94f,-18.64f,4.25f,.14f,.22f,Ink);
                Box(s*3.7f,2.24f,-18.64f,4.25f,.46f,.21f,Frame);
                Box(s*5.781f,3.5f,-14,.056f,3,9.68f,0x506059);
                for(int i=0;i<11;i++){
                    float z=-18.74f+i*.95f;
                    if(s<0 || z>-13.35f || z<-16.65f) Box(s*5.725f,3.51f,z,.087f,3,.074f,Frame);
                    if(s<0 || z>-13 || z<-17){
                        for(int j=0;j<5;j++){
                            V p=new(s*5.63f,4.94f,z+j*.15f);
                            int leaves=(int)R(3,17);
                            for(int k=0;k<leaves;k++){
                                V q=p+new V(.004f,-.107f,R(-.071f,.071f));
                                Rod(p,q,.007f,0x4a5f33,3);
                                Blade(p,new(-s*.092f,-.21f,k%2==0?.19f:-.19f),.092f,Shade(Moss,R(.71f,1.33f))|Leaf);
                                p=q;
                            }
                        }
                    }
                }
                Box(s*5.73f,4.979f,-14,.21f,.138f,9.82f,Frame);
                Box(s*1.06f,2.009f,-14,.052f,.01f,9.6f,0xc8bc86);
                Group(s<0?"West bank":"East bank");
                for(int i=0;i<440;i++){
                    float z=R(-18.73f,-9.29f), t=Clamp01((-z-9)/5);
                    float x=R(1.48f+.31f*Sin(z*1.41f),5.64f);
                    float h=R(.32f,.62f)*(.32f+.68f*t);
                    V p=new(s*x,2.009f,z);
                    Meadow(p,h,9);
                    if(i%7==0)Plant(p,h*1.27f,7);
                    if(i%13==0 && t>.45f){
                        V q=p+Y*(h+.15f);
                        Rod(p,q,.006f,Moss,3);
                        for(int j=0;j<6;j++)
                            Blade(q,new V(Cos(j*1.047f),Sin(j*1.047f),-.1f)*.073f,.023f,Ivory);
                        Disc(q-Z*.012f,.018f,.018f,Gold,6);
                    }
                }
                for(int j=0;j<50;j++) Disc(new(s*R(1.2f,4.5f),R(2.3f,4.9f),R(-18.7f,-12.2f)),.009f,.009f,Ivory|Dust,5);
            }
        }
        static float Clamp01(float a)=>Min(1,Max(0,a));
        void Planter(string anchor,int s)
        {
            Anchored(s<0?"West pear":"East pear",anchor);
            Box(0,.245f,0,1.43f,.51f,2.23f,0x4d5244);
            for(int i=0;i<4;i++) Box(0,.061f+i*.117f,0,1.47f,.107f,2.27f,Shade(0x786047,R(.75f,1.13f)));
            Box(0,.511f,0,1.53f,.067f,2.33f,Frame);
            Box(0,.555f,0,1.39f,.023f,2.19f,0x372f25);
            Tree(new(0,.56f,0),s<0?3.95f:3.43f,s);
            for(int j=0;j<41;j++)Plant(new(R(-.61f,.61f),.56f,R(-.94f,.94f)),R(.24f,.74f),9);
            Fern(new(-.61f*s,.56f,-.6f),.75f);
        }
        void Threshold()
        {
            Anchored("Passage","GateAnchor");
            foreach(int s in sides){
                Box(s*3.8f,1.5f,0,4.39f,3.02f,.423f,Slate);
                for(int i=0;i<8;i++){
                    float x=s*(1.94f+i*.515f);
                    Box(x,1.5f,-.227f,.501f,2.96f,.035f,Shade(0x526465,R(.84f,1.14f)));
                    Box(x,.26f,-.253f,.5f,.47f,.04f,Frame);
                }
                Box(s*1.619f,1.24f,0,.137f,2.48f,.54f,Ink);
                Box(s*1.599f,1.26f,-.28f,.025f,2.31f,.022f,0xffd487|Lamp);
                Box(s*1.46f,1.5f,2.25f,.035f,3.02f,4.63f,0x42575f);
                Box(s*1.417f,.32f,2.25f,.07f,.094f,4.58f,0x91abae);
                for(int j=0;j<9;j++){
                    Box(s*1.434f,1.5f,.25f+j*.5f,.031f,2.99f,.025f,Ink);
                    Box(s*1.395f,.22f,.25f+j*.5f,.038f,.031f,.31f,0xb1dbdc);
                }
                for(int j=0;j<3;j++){
                    float z=-.78f-j*.28f;
                    Block(new(s*.246f,.021f,z),new(.49f*s,0,-.22f),Y*.005f,Z*.063f,0xffdd8b);
                }
            }
            Box(0,-.005f,2.25f,2.94f,.013f,4.5f,Ink);
            Box(0,2.7f,0,3.25f,.604f,.418f,Ink);
            Box(0,2.397f,-.236f,3.16f,.038f,.082f,0xc1efed);
            for(int j=0;j<9;j++){
                Box(0,0,.25f+j*.5f,2.94f,.023f,.496f,Shade(0x697d85,1-j*.031f));
                foreach(int s in sides)
                    Box(s*1.15f,.015f,.25f+j*.5f,.046f,.009f,.472f,Edge);
            }
        }
        void Window()
        {
            const string key="WindowAnchor";
            Anchored("Sunroom",key);
            // Looking into the recess, local +Z runs into the east wall.
            Box(0,0,.002f,3.23f,1.67f,.02f,Ink);
            Face(new(-1.53f,-.74f,-.013f),new(1.53f,-.74f,-.013f),
                 new(1.53f,.76f,-.013f),new(-1.53f,.76f,-.013f),0xfff2bf,0x90bed0);
            Disc(new(-.61f,.31f,-.016f),.302f,.302f,0xfff8d2,48);
            for(int j=0;j<3;j++){
                for(int i=0;i<23;i++){
                    float x=R(-1.29f,1.29f);
                    Disc(new(x,R(-.38f,.012f)-j*.13f,-.021f-.006f*j),.224f,R(.21f,.41f),
                        Shade(j==0?0x8aac8bu:j==1?0x659066u:0x38634eu,R(.9f,1.12f)));
                }
            }
            foreach(int s in sides){
                Box(s*1.56f,0,-.071f,.102f,1.66f,.141f,Frame);
                Box(0,s*.78f,-.071f,3.19f,.092f,.133f,Frame);
                Box(s*1.49f,0,-.11f,.018f,1.47f,.051f,Sun);
            }
            Box(0,-.797f,-.266f,3.34f,.138f,.846f,Oak);
            Box(0,-.732f,-.266f,3.36f,.028f,.86f,0xd09a5d);
            for(int k=0;k<3;k++){
                float x=.69f+k*.217f;
                V p=new(x,.834f,-.198f);
                for(int j=0;j<3+k*2;j++){
                    V next=p+new V(.028f*Sin(j*1.6f),-.081f,0);
                    Rod(p,next,.006f,Moss,3);
                    Blade(p,new(j%2==0?.118f:-.108f,-.129f,-.023f),.051f,Shade(Moss,.85f+.15f*k)|Leaf);
                    p=next;
                }
            }
            Pot(new(1.19f,-.718f,-.415f),.318f);
            Pot(new(-1.32f,-.718f,-.369f),.233f);
            for(int i=0;i<61;i++)Meadow(new(R(-1.51f,1.51f),-.72f,-.056f),R(.245f,.471f),6);
            for(int j=0;j<3;j++) Box(.857f,-.69f+.059f*j,-.39f,.326f,.055f,.24f,j==1?Oak:Slate);
            // A second receiver repeats the start room's signature.
            var receiver=parts["Receiver"];
            for(int i=0;i<receiver.vertices.Count;i++){
                b.vertices.Add(receiver.vertices[i]+new V(-.69f,-.718f,-.426f));
                b.colors.Add(receiver.colors[i]);
            }
            int start=b.vertices.Count-receiver.vertices.Count;
            foreach(int index in receiver.indices)b.indices.Add(start+index);
            foreach(int s in sides){
                Anchored(s<0?"West":"East",key);
                Box(s*.041f,0,-.14f,.074f,1.51f,.08f,Ink);
                Box(s*.407f,.325f,-.14f,.807f,.038f,.062f,Iron);
                Box(s*.798f,0,-.14f,.051f,1.51f,.08f,Frame);
                Box(s*.09f,.018f,-.202f,.039f,.2f,.058f,Gold);
            }
            Lock();
            foreach(string name in new[]{"Clamp","Identity"}){
                var part=parts[name];
                part.anchor=key;
                for(int i=0;i<part.vertices.Count;i++)part.vertices[i]-=new V(0,.06f,2.476f);
            }
        }
    }
}
