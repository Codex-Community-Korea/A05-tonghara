using V = System.Numerics.Vector3;
using static System.MathF;

namespace Signa.Visual
{
    internal sealed partial class RefugeArt
    {
        const uint Bark=0x503d2c, Drift=0x897157, Lichen=0x56613d, Rust=0x83442b;
        // Hand-planed corners catch a thin band of light when the eye moves
        // across the grain. All eight edges are contained in the old timber.
        void PlanedWood(V centre,V length,V width,V depth,uint stain)
        {
            float cut=Min(.0068f,.124f*Min(width.Length(),depth.Length()));
            V u=width*.5f,v=depth*.5f;
            V a=V.Normalize(width)*cut,d=V.Normalize(depth)*cut;
            V RimPoint(int i) => (i&7) switch {
                0=>-u-v+a,1=>u-v-a,2=>u-v+d,3=>u+v-d,
                4=>u+v-a,5=>-u+v+a,6=>-u+v-d,_=>-u-v+d
            };
            V lo=centre-length*.5f,hi=centre+length*.5f;
            for(int i=0;i<8;i++){
                V x=RimPoint(i),y=RimPoint(i+1);
                float level=i switch {0=>.93f,1=>1.26f,2=>1.04f,3=>1.11f,
                    4=>.76f,5=>.70f,6=>.61f,_=>.91f};
                if(Abs(depth.Y)>.85f*depth.Length())
                    level=i switch {0=>.54f,1=>.66f,2=>.77f,3=>1.19f,
                        4=>1.02f,5=>1.32f,6=>.79f,_=>.68f};
                uint c=Shade(stain,level);
                Face(lo+x,hi+x,hi+y,lo+y,c,Shade(c,i==0?.936f:1.032f));
            }
            // Two dry, inset end-grain faces. Fan from the first bevel vertex.
            foreach(int side in sides){
                V end=centre+length*(side*.5f);
                uint c=Shade(stain,side==1?.66f:.78f);
                for(int j=1;j<7;j++)
                    Triangle(end+RimPoint(0),end+RimPoint(j),end+RimPoint(j+1),c,c,c);
            }
        }

        // A board's long axis, width and thickness also define the direction of the splits.
        void Timber(V mid,V axis,V across,V depth,uint stain,bool torn=false)
        {
            uint tag=stain&0xff000000;
            bool dressed=tag==Cedar || tag==Honey || tag==OakPlank || tag==SideOak;
            if(dressed)PlanedWood(mid,axis,across,depth,stain);
            else Block(mid,axis,across,depth,stain);
            V normal=V.Normalize(depth);
            for(int i=0;i<6;i++){
                float u=R(-.47f,.29f),v=R(-.46f,.46f);
                float length=Min(.48f-u,R(.09f,.55f));
                if(dressed) v*=.774f;
                V grain=axis*length+across*R(-.025f,.025f);
                V width=across*R(.012f,.047f)*(dressed?.49f:1f);
                foreach(int sign in sides){
                    V p=mid+axis*u+across*v+sign*(depth*.5f+normal*.0014f);
                    Face(p,p+width,p+grain+width*.18f,p+grain,Shade(stain,
                        dressed?(i%3==0?1.091f:.745f):(i%3==0?1.27f:.59f)));
                }
            }
            if(!torn)return;
            for(int k=0;k<7;k++){
                V foot=mid+axis*.492f+across*(k/7f-.5f);
                V tip=foot+V.Normalize(axis)*R(.034f,.24f)+across*.058f;
                V edge=across*.144f;
                foreach(int sign in sides){
                    V z=depth*.499f*sign;
                    Face(foot+z,foot+edge+z,tip+z,tip+z,Shade(stain,R(.81f,1.05f)),Shade(stain,1.37f));
                }
                Face(foot-depth*.5f,foot+depth*.5f,tip+depth*.5f,tip-depth*.5f,Shade(stain,.54f));
                Face(foot+edge-depth*.5f,foot+edge+depth*.5f,tip+depth*.5f,tip-depth*.5f,Shade(stain,.72f));
            }
        }
        void DerelictCabin()
        {
            Group("Split cedar");
            // Broken shutter to the left of the passage.
            V sill=new(-1.421f,2.848f,-19.364f);
            Timber(sill,X*1.074f,Y*.074f,Z*.124f,Drift);
            Timber(sill+Y*1.388f,X*1.129f-Y*.057f,Y*.111f,Z*.136f,Bark);
            Timber(sill+new V(.474f,.692f,0),Y*1.448f-X*.038f,X*.089f,Z*.113f,Drift);
            Timber(sill+new V(.14f,.694f,0),Y*1.356f+X*.031f,X*.033f,Z*.058f,0x716046);
            Timber(sill+new V(.046f,.831f,0),X*.922f+Y*.05f,Y*.041f,Z*.074f,0x604d37);
            Timber(sill+new V(-.362f,.288f,-.085f),X*.201f+Y*.082f,Y*.08f,Z*.041f,0x463c32,true);
            Timber(sill+new V(.427f,1.207f,-.09f),-X*.143f-Y*.061f,Y*.066f,Z*.033f,0x948267,true);
            for(int k=0;k<4;k++){
                V p=sill+new V(.42f,.14f+.313f*k,-.072f);
                Disc(p,.013f,.013f,0x292620,7);
            }
            for(int i=0;i<6;i++)
                Timber(new(-1.67f,2.074f+i*.188f,-19.312f),X*.51f+Y*R(-.032f,.043f),Y*.173f,Z*.048f,Shade(Bark,R(.76f,1.22f)),i<3);
            // A single door leaf hanging from its upper hinge, set back from the walking axis.
            V hingeTop=new(1.917f,4.45f,-18.556f);
            V down=new(-.116f,-.992f,.026f),swing=V.Normalize(new V(.163f,.049f,.988f));
            V face=V.Normalize(V.Cross(down,swing));
            V Door(float u,float v,float n=0)=>hingeTop+swing*u+down*v+face*n;
            for(int k=0;k<7;k++){
                float h=k==5?1.767f:k==6?2.063f:2.39f;
                Timber(Door(.083f+.165f*k,h*.5f),down*h,swing*.157f,face*.074f,
                    Shade(k%3==0?0x54412eu:0x686044u,R(.76f,1.12f)),k>=5);
            }
            foreach(int sign in sides){
                foreach(float y in new[]{.237f,1.678f}){
                    Timber(Door(.566f,y,.067f*sign),swing*1.143f,down*.134f,face*.048f,0x604832);
                    for(int i=0;i<5;i++){
                        V p=Door(.095f+i*.23f,y,.092f*sign);
                        Rod(p,p+face*(.014f*sign),.016f,0x292b24,6);
                    }
                }
                Timber(Door(.559f,.958f,.064f*sign),swing*.92f-down*1.298f,
                    swing*.111f+down*.073f,face*.043f,0x8b6b45);
                Box(1.91f,sign<0?4.21f:2.744f,-18.595f,.175f,.173f,.069f,Rust);
                V plate=Door(.97f,1.306f,.052f*sign);
                Block(plate,swing*.118f,down*.247f,face*.028f,0x362e23);
                Rod(plate,plate+face*sign*.092f,.031f,Rust,9);
                Rod(plate+face*sign*.092f,plate+face*sign*.131f,.062f,0xb48243,12,.79f);
            }
            // Recessed rear wall and slanted boards seen on looking back.
            for(int j=0;j<15;j++){
                float y=2.102f+j*.196f;
                float length=j==7?1.12f:j==8?1.51f:j==6?1.33f:3.79f;
                Timber(new(-1.91f+length*.5f,y,-22.19f),X*length+Y*R(-.029f,.028f),Y*.182f,Z*.067f,
                    Shade(0x514535,R(.63f,1.09f)),length<3);
            }
            Timber(new(.57f,3.452f,-22.106f),new(1.724f,.67f,0),new(-.056f,.172f,0),Z*.064f,0x72563c,true);
            Timber(new(-.38f,3.726f,-22.03f),new(-1.48f,.439f,0),new(.048f,.13f,0),Z*.057f,Drift);
            // Worn surface without changing G1's floor or the spawn height.
            for(int j=0;j<16;j++){
                float x=(j-7.5f)*.25f;
                for(int i=0;i<5;i++){
                    float z=R(-22.15f,-19.26f);
                    V p=new(x+R(-.108f,.108f),2.012f,z);
                    V d=Z*R(.075f,.44f)+X*R(-.011f,.011f);
                    Face(p,p+X*R(.003f,.017f),p+d,p+d,Shade(0x574938,R(.63f,1.86f)));
                }
                foreach(float z in new[]{-19.32f,-20.79f,-21.91f})
                    Rod(new(x,2.011f,z),new(x,2.015f,z),.013f,0x302a23,6);
            }
            foreach(int s in sides){
                if(s<0)Timber(new(s*1.799f,3.62f,-20.78f),Z*3.19f,Y*.139f,X*.085f,0x52412f);
                Timber(new(s*1.87f,3.185f,-21.896f),Z*.526f+Y*.269f,Y*.118f,X*.051f,Bark,true);
                // Long overlapping shakes cover the former gray ceiling panel.
                for(int j=0;j<13;j++){
                    float x=.088f+.171f*j;
                    Block(new(s*x,5.83f-.355f*x,-20.723f),X*.175f-Y*(s*.0621f),Y*.083f,
                        Z*3.36f,Shade(0x4e3d31,R(.68f,1.06f)));
                }
                for(int j=0;j<5;j++){
                    float z=-19.56f-.53f*j;
                    Timber(new(s*1.246f,5.285f,z),X*(2.61f*s)-Y*.895f,Y*.149f,Z*.143f,Bark);
                    if(j==1 || j==4)continue;
                    Timber(new(s*1.288f,5.401f,z),X*(2.722f*s)-Y*.945f,Y*.089f,Z*.506f,0x40362c);
                }
            }
            // Close both triangles between the eaves and the pitched roof. The
            // lower edge stays above the beam so it never drops into the doorway.
            for(int j=-15;j<=15;j++){
                float x=j*.127f;
                float top=5.86f-.354f*Abs(x);
                foreach(float z in new[]{-22.24f,-19.18f}){
                    float bottom=z< -22 ? 4.95f : 4.65f;
                    Box(x,(top+bottom)*.5f,z,.128f,top-bottom,.078f,Shade(Bark,R(.59f,.94f)));
                }
            }
            Exterior();
            Steps();
        }
        void Exterior()
        {
            Group("Gable and shutters");
            foreach(int s in sides){
                for(int k=0;k<17;k++){
                    float x=1.714f+k*.252f;
                    if(s>0 && k<12){
                        // A genuine opening behind the transceiver, with splintered ends.
                        Timber(new(x,2.43f,-18.604f),Y*.844f,X*.239f,Z*.094f,Shade(Bark,R(.69f,1.17f)));
                        Timber(new(x,4.767f,-18.604f),-Y*.45f,X*.239f,Z*.094f,Drift,k==10);
                        continue;
                    }
                    float h=2.96f;
                    bool broken=k==1 || k==2 || k==9 || k==13;
                    if(broken)h=R(1.05f,2.11f);
                    Timber(new(s*x,2.008f+h*.5f,-18.604f),Y*h+X*R(-.018f,.018f),X*.235f,Z*.088f,
                        Shade(0x72604b,R(.56f,1.21f)),broken);
                    if(broken)Timber(new(s*x,4.762f,-18.604f),-Y*.442f,X*.23f,Z*.087f,Bark,true);
                }
                if(s<0)Timber(new(s*1.619f,3.42f,-18.51f),Y*2.891f-X*s*.048f,X*.154f,Z*.177f,0x48382c);
                Timber(new(s*3.671f,2.21f,-18.506f),X*4.18f,Y*.255f,Z*.111f,0x36362b);
                if(s<0)Timber(new(s*2.372f,3.24f,-18.486f),X*1.5f+Y*.43f*s,Y*.151f,Z*.076f,Drift,true);
                if(s<0)Timber(new(s*3.33f,3.46f,-18.483f),X*1.217f-Y*.566f*s,Y*.117f,Z*.074f,Bark,true);
                Timber(new(s*4.38f,4.78f,-18.499f),X*2.957f,Y*.193f,Z*.139f,Bark);
                for(int j=0;j<(s>0?3:10);j++){
                    V p=new(s*R(s<0?1.69f:4.15f,4.56f),4.976f,-18.239f);
                    int n=(int)R(2,13);
                    for(int k=0;k<n;k++){
                        V q=p+new V(R(-.052f,.052f),-.086f,0);
                        Rod(p,q,.008f,0x464727,3);
                        Blade(p,new(k%2==0?.139f:-.124f,-.143f,.047f),.062f,Shade(Lichen,R(.68f,1.49f))|Leaf);
                        p=q;
                    }
                }
            }
            Box(0,4.812f,-18.681f,3.25f,.38f,.195f,0x322a24);
            for(int i=-13;i<=13;i++){
                float h=.12f+1.246f*(1-Abs(i)/14f);
                Timber(new(i*.232f,4.634f+h*.5f,-18.525f),Y*h,X*.226f,Z*.104f,Shade(0x584332,R(.67f,1.21f)));
            }
            Timber(new(0,4.59f,-18.424f),X*6.46f,Y*.177f,Z*.193f,0x382c23);
            foreach(int s in sides){
                Timber(new(s*1.676f,5.328f,-18.356f),X*s*3.55f-Y*1.568f,Y*.196f,Z*.228f,Bark);
                for(int i=0;i<15;i++){
                    float x=.117f+.23f*i;
                    Timber(new(x*s,6.17f-.443f*x,-18.889f),Z*R(.87f,1.61f),X*.232f-Y*s*.096f,Y*.067f,
                        Shade(0x414539,R(.6f,1.18f)),i%4==0);
                }
            }
        }
        void Steps()
        {
            Group("Buried treads");
            for(int j=0;j<4;j++){
                float z=-18.95f+j*.34f;
                float y=2.019f+(3-j)*.017f;
                Timber(new(0,y-.019f,z),X*(2.48f+j*.112f),Z*.305f,Y*.038f,Shade(0x897154,R(.78f,1.14f))|StepOak);
                Box(0,y+.001f,z+.132f,2.094f,.006f,.026f,0x9a855f|StepOak);
                Box(0,y-.025f,z+.153f,2.095f,.05f,.007f,0x312820);
                foreach(int side in sides){
                    float overhang=.92f-.09f*(j%3);
                    Box(side*overhang,y+.003f,z-.06f,.175f,.006f,.127f,0x596039);
                    for(int i=0;i<4;i++){
                        V basePoint=new(side*(overhang+.031f*i),y+.003f,z-.048f*i);
                        Blade(basePoint,new V(side*.05f,.095f+.059f*Sin(i+j),-.067f),.021f,0x879b47|Leaf);
                    }
                }
                foreach(int s in sides){
                    float h=.065f+(3-j)*.075f;
                    Timber(new(s*1.419f,2+h*.5f,z),X*s*.786f,Z*.315f,Y*h,Shade(0x564738,R(.78f,1.29f)),true);
                    for(int k=0;k<12;k++){
                        V p=new(s*R(1.098f,1.908f),2+h,z+R(-.151f,.144f));
                        Meadow(p,R(.079f,.377f),7);
                    }
                    for(int k=0;k<5;k++){
                        V p=new(s*R(.974f,1.064f),y,z+R(-.15f,.15f));
                        Meadow(p,R(.062f,.175f),6);
                    }
                }
            }
            foreach(int s in sides){
                Fern(new(s*1.51f,2.017f,-17.595f),.579f);
                Timber(new(s*1.529f,2.094f,-17.359f),Z*.98f+X*s*.223f,X*.174f,Y*.102f,0x504337,true);
            }
        }
    }
}
