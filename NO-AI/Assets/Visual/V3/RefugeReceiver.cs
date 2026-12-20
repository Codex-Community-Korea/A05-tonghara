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
            WildPot(new(-1.142f,2.821f,-19.537f),.161f,.418f);
            for(int i=0;i<34;i++){
                V p=new(R(1.24f,1.93f),2.12f,R(-19.25f,-18.55f));
                Meadow(p,R(.77f,1.18f),8);
            }

            // Backlit blades separate the antenna from the leaning door.
            for(int j=0;j<52;j++){
                V root=new(R(1.025f,1.475f),2.17f,R(-19.397f,-19.273f));
                V tip=root+new V(R(-.125f,.086f),R(1.04f,1.54f),R(-.045f,.035f));
                V mid=V.Lerp(root,tip,.58f)+X*.05f;
                float w=R(.012f,.032f);
                uint green=Shade(0x82a540,R(.58f,1.21f))|Leaf;
                Face(root-X*w,root+X*w,mid+X*w,mid-X*w,0x273d22,green);
                Face(mid-X*w,mid+X*w,tip,tip,green,Shade(green,1.18f));
            }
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
                    Blade(start+stem*(j*.096f),d,.032f,Shade(0x537433,R(.58f,1.18f))|Leaf);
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
