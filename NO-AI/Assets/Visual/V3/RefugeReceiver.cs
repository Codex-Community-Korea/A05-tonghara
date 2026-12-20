using V = System.Numerics.Vector3;
using static System.MathF;

namespace Signa.Visual
{
    internal sealed partial class RefugeArt
    {
        // The original receiver mesh was already copied into the ending's Sunroom.
        // Keep that shot intact. The upright field unit belongs to the entry only.
        void RadioWindow()
        {
            parts.Remove("Receiver");
            Group("Sill");
            // Two sections of the same worn sill leave the walk-through opening clear.
            Timber(new(1.432f,2.766f,-19.752f),X*1.046f,Y*.104f,Z*.63f,0x725639);
            Timber(new(1.432f,2.829f,-19.752f),X*1.065f,Y*.03f,Z*.645f,0x9d7950);
            Timber(new(1.436f,2.693f,-19.956f),X*1.035f,Y*.047f,Z*.054f,0x453325);
            Timber(new(1.758f,2.375f,-19.793f),Y*.712f,X*.14f,Z*.32f,0x372d22);
            Timber(new(1.47f,2.42f,-19.874f),new(-.59f,.564f,0),new(.071f,.078f,0),Z*.087f,Bark);
            Timber(new(1.489f,3.645f,-19.465f),Y*1.64f+X*.033f,X*.073f,Z*.092f,0x443c31);
            Timber(new(1.648f,3.934f,-19.467f),X*.672f+Y*.012f,Y*.053f,Z*.068f,0x544536);
            Timber(new(.146f,4.552f,-19.426f),X*3.4f+Y*.038f,Y*.085f,Z*.116f,0x413b2c);
            // Bronze rails and pull on the surviving sash.
            foreach(float y in new[]{3.041f,3.323f}){
                Box(1.467f,y,-19.538f,.046f,.052f,.084f,0x5f6356);
            }
            Rod(new(1.467f,3.025f,-19.587f),new(1.467f,3.345f,-19.587f),.015f,0x292d27,9);
            // Paper edges and faded cloth covers.
            for(int i=0;i<3;i++){
                V mid=new(1.444f+i*.009f,2.867f+i*.044f,-19.824f+i*.023f);
                float angle=i*.113f-.18f;
                V u=new V(Cos(angle),0,Sin(angle))*.245f;
                V v=new V(-Sin(angle),0,Cos(angle))*.25f;
                uint c=i==1?0x69442bu:0x354346u;
                Block(mid,u,Y*.033f,v,0x958975);
                Block(mid+Y*.019f,u*1.04f,Y*.007f,v*1.02f,c);
                Block(mid-Y*.019f,u*1.04f,Y*.007f,v*1.02f,c);
                Block(mid-X*.504f*u.X-Z*.504f*u.Z,X*.011f,Y*.042f,v,c);
            }
            WildPot(new(1.783f,2.846f,-19.848f),.224f,.544f);
            WildPot(new(1.636f,2.846f,-19.558f),.17f,.655f);
            WildPot(new(-1.465f,2.821f,-19.701f),.223f,.511f);

            // The broken threshold stays clear. Vertical and horizontal rails continue
            // the silhouette of the original sash without joining across the floor.
            Box(-.948f,3.72f,-19.326f,.052f,1.78f,.081f,0x40362d);
            Box(1.381f,3.732f,-19.428f,.063f,1.758f,.074f,0x40362d);
            Box(1.43f,2.659f,-19.804f,1.04f,.052f,.454f,0x302b23);
            // Tarnished brass lip catches a thin band of skylight.
            Box(1.429f,2.819f,-20.078f,1.052f,.009f,.008f,0xc2985c);
            Understory();
            Group("Receiver",new(1.178f,2.849f,-19.871f));
            Box(0,.208f,0,.237f,.414f,.14f,0x162222);
            Box(0,.204f,-.072f,.214f,.39f,.018f,0x303934);
            Box(0,.212f,-.084f,.203f,.371f,.012f,0x182326);
            Box(0,.259f,-.092f,.192f,.111f,.009f,0x0b1315);
            for(int i=0;i<9;i++)
                Box(0,.055f+.016f*i,-.093f,.169f,.007f,.012f,0x43504c);
            foreach(int s in sides){
                Box(s*.114f,.19f,-.051f,.012f,.315f,.05f,0x101818);
                Disc(new(s*.085f,.037f,-.1f),.005f,.005f,Edge,7);
            }
            Rod(new(.066f,.414f,0),new(.066f,.49f,0),.024f,0x384541,9,.83f);
            Rod(new(.066f,.49f,0),new(.066f,.925f,0),.009f,0x111718,8,.64f);
            Rod(new(-.063f,.409f,0),new(-.063f,.436f,0),.026f,0x172323,9);
            Box(-.053f,.361f,-.097f,.063f,.024f,.014f,0xffce73u|(16u<<24));
            for(int i=0;i<11;i++)
                Box((i-5)*.0156f,.259f,-.101f,.0098f,.084f,.006f,0xffac41u|((uint)(5+i)<<24));
            Box(.002f,.399f,-.081f,.211f,.004f,.008f,0x67716a);
            Box(-.102f,.232f,-.089f,.003f,.325f,.005f,0x637476);
            Box(-.053f,.36f,-.094f,.083f,.043f,.007f,0x53391c);
        }

        const uint Reed=17u<<24, TwigLeaf=18u<<24, Limb=19u<<24;
        void Understory()
        {
            Group("Reed beds");
            // Keep the central strip and the whole stair tread free.
            foreach(int side in sides){
                for(int j=0;j<102;j++){
                    float t=R(0,1);
                    float z=-19.19f+t*2.62f;
                    float x=R(1.06f,1.66f)+.52f*t;
                    float height=(side>0?1.47f:1.25f)*(.98f-.5f*t)+.21f*Sin(6*t);
                    V root=new(side*x,2.025f,z);
                    for(int k=0;k<6;k++){
                        V tip=root+new V(R(-.14f,.16f),height*R(.47f,1.21f),R(-.21f,.29f));
                        V bend=V.Lerp(root,tip,.64f)+new V(.047f,.061f,.012f);
                        V w=new(R(.008f,.026f),0,R(-.018f,.018f));
                        uint hue=Shade(k%3==0?0x728046u:0x536e41u,R(.65f,1.18f));
                        Face(root-w,root+w,bend+w*.81f,bend-w*.81f,0x243428|Reed,hue|Reed);
                        Face(bend-w*.81f,bend+w*.81f,tip,tip,hue|Reed,Shade(hue,1.29f)|Reed);
                    }
                    if(j%12==0){
                        V head=root+new V(R(-.059f,.058f),height*1.095f,.075f);
                        Rod(root,head,.004f,0x586437|Reed,4,.55f);
                        for(int n=0;n<5;n++){
                            float a=1.25664f*n;
                            Blade(head,new V(Cos(a),.44f,Sin(a))*.041f,.016f,0xeeeacbu|Reed);
                        }
                    }
                }
            }
            // A wind-bent bough reaches from the left bank. The underside of its
            // crown is above the traveller. The path is visible under the leaves.
            Group("Alder");
            b.pivot=-Z*1.07f;
            V rootPoint=new(-2.38f,2.025f,-16.77f);
            V crook=new(-1.94f,4.12f,-16.58f);
            V elbow=new(-.68f,4.96f,-16.54f);
            Rod(rootPoint,crook,.135f,0x423e31|Limb,9,.67f);
            Rod(crook,elbow,.091f,0x484533|Limb,8,.59f);
            V fork=new(.79f,4.207f,-16.02f);
            V apex=new(1.77f,4.52f,-15.63f);
            Rod(elbow,fork,.054f,0x444333|Limb,7,.45f);
            Rod(fork,apex,.025f,0x444333|Limb,6,.08f);
            Rod(crook,new(-2.21f,5.48f,-16.01f),.069f,0x423e31|Limb,6,.16f);
            Rod(elbow,new(-.22f,5.76f,-16.24f),.045f,0x444333|Limb,6,.14f);
            // Two sprays of smaller leaflets break up the silhouette above the exit.
            for(int j=0;j<2;j++){
                V a=j==0?crook:elbow;
                V q=j==0?new V(.12f,4.18f,-16.35f):new V(.54f,4.39f,-16.68f);
                Rod(a,q,.032f,0x493e2b|Limb,6,.11f);
                for(int i=0;i<18;i++){
                    V from=V.Lerp(a,q,i/18f);
                    V to=from+new V(R(.09f,.29f),R(-.144f,.26f),R(-.35f,.33f));
                    Rod(from,to,.008f,0x4b4b34|Limb,4,.22f);
                    for(int k=0;k<12;k++){
                        float t=k*2.4f;
                        Blade(V.Lerp(from,to,k/12f),new V(Cos(t)*.194f,R(-.12f,.09f),Sin(t)*.165f),
                            R(.038f,.062f),Shade(0x61764a,R(.65f,1.23f))|TwigLeaf);
                    }
                }
            }
            for(int j=0;j<19;j++){
                float t=j/19f;
                V foot=t<.6f?V.Lerp(elbow,fork,t/.6f):V.Lerp(fork,apex,(t-.6f)/.4f);
                V tip=foot+new V(R(-.38f,.62f),R(-.247f,.428f),R(-.68f,.73f));
                Rod(foot,tip,.019f,0x494636|Limb,5,.19f);
                for(int n=0;n<6;n++){
                    V cluster=V.Lerp(foot,tip,.19f+n*.157f);
                    V fan=cluster+new V(R(-.17f,.19f),R(-.193f,.139f),R(-.32f,.34f));
                    Rod(cluster,fan,.006f,0x4f5138|Limb,3,.28f);
                    for(int k=0;k<8;k++){
                        float a=k*2.4f+1.1f*j;
                        V basePoint=V.Lerp(cluster,fan,.36f+.09f*k);
                        V dir=new(Cos(a)*R(.12f,.248f),R(-.203f,.082f),Sin(a)*.185f);
                        dir.Y=Max(dir.Y,3.89f-basePoint.Y);
                        uint color=Shade(basePoint.Y>4.44f?0x557355u:0x748650u,R(.68f,1.15f));
                        Blade(basePoint,dir,R(.033f,.068f),color|TwigLeaf);
                    }
                }
            }
        }

        void WildPot(V p,float h,float height)
        {
            Rod(p,p+Y*h,h*.44f,0x734d33,15,1.4f);
            Rod(p+Y*(h*.84f),p+Y*h,h*.691f,0x463a2d,16);
            Rod(p+Y*h,p+Y*(h+.006f),h*.58f,0x35291c,14);
            for(int i=0;i<5;i++){
                V start=p+Y*h+new V(R(-.054f,.054f),0,R(-.055f,.055f));
                V stem=new(R(-.125f,.156f),height*R(.535f,1.07f),R(-.093f,.094f));
                Rod(start,start+stem,.005f,0x597139,5,.42f);
                for(int j=1;j<10;j++){
                    float a=i*3.1f+j*2.39f;
                    V d=new V(Cos(a),.72f,Sin(a))*R(.065f,.149f);
                    Blade(start+stem*(j*.096f),d,.032f,Shade(0x475f3b,R(.64f,1.11f))|Leaf);
                }
                if(i%3==0){
                    for(int j=0;j<5;j++){
                        float a=j*PI*.4f;
                        Blade(start+stem,new V(Cos(a),.38f,Sin(a))*.044f,.014f,0xfff8db);
                    }
                }
            }
        }
    }
}
