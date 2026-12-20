using System;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        // The director owns every floor, wall and boundary. Do not instantiate a visible
        // platform over a gap if this art is loaded in a build without the six new slabs.
        internal bool PromenadeBay(string id,V centre,V size)
        {
            V ground=centre+Y*(size.y*.5f);
            float x0=ground.x-size.x*.5f,x1=ground.x+size.x*.5f;
            float z0=ground.z-size.z*.5f,z1=ground.z+size.z*.5f;
            float y=ground.y;
            switch(id)
            {
                case "West overlook":
                    TeaCart(new V(x0+1.02f,y,z0+2.27f));
                    PackingCase(new V(x0+.8f,y,z0+4.24f),.74f,.53f,.56f,0x78543c);
                    PackingCase(new V(x0+.92f,y+.56f,z0+4.23f),.49f,.47f,.34f,Patina);
                    DirectionPlate(new V(x0+.95f,y,z0+.44f),-Z,X);
                    QuayBollard(new V(x0+.58f,y,z1-.91f));
                    break;
                case "East arcade":
                    // Leave the centre of the new sidewalk and its view to the north clear.
                    DirectionPlate(new V(x1-.49f,y,z0+.33f),-Z,X);
                    FlowerPails(new V(x1-.46f,y,z0+3.57f));
                    PackingCase(new V(x1-.472f,y,z1-.82f),.44f,.6f,.42f,0x775b3e);
                    break;
                case "Market square":
                    QuayDerrick(new V(x1-.92f,y,z0+1.02f));
                    CargoPallet(new V(x1-4.38f,y,z0+1.06f),true);
                    CargoPallet(new V(x1-6.24f,y,z0+1.05f),false);
                    DirectionPlate(new V(x1-.672f,y,z0+1.78f),-X,Z);
                    break;
                case "Loading yard":
                    // Repeat the same guide at the alley turn. Point west to the service ramp.
                    DirectionPlate(new V(x1-.58f,y,z1-2.54f),-Z,-X);
                    QuayBollard(new V(x1-.5f,y,z0+.6f));
                    QuayBollard(new V(x1-.5f,y,z1-.93f));
                    CableReel(new V(x1-.62f,y,z0+1.89f));
                    CableReel(new V(x1-.62f,y,z0+2.85f));
                    CargoPallet(new V(x0+.67f,y,z1-.89f),false);
                    break;
                case "Arcade threshold":
                case "Loading apron":
                    break;
                default: return false;
            }
            QuayBase(centre,size);
            return true;
        }

        void QuayBase(V centre,V size)
        {
            // Girder and crosshead below the slab. Never paint over V7's asphalt.
            V soffit=centre-Y*(size.y*.5f);
            Box(soffit-Y*.166f,size.x-.025f,.344f,size.z-.025f,0x394950);
            if(Math.Min(size.x,size.z)<1f)return;
            for(int side=-1;side<=1;side+=2)
            {
                V line=soffit+X*(side*(size.x*.5f-.42f));
                Box(line-Y*.54f,.28f,.49f,size.z-.08f,Joint);
                Box(line-Y*.787f,.433f,.076f,size.z-.066f,Iron);
                for(int k=-1;k<=1;k+=2)
                {
                    V p=line+Z*(k*(size.z*.5f-.62f));
                    Box(p-Y*.993f,.92f,.45f,1.03f,Lintel);
                    Box(p-Y*22,.59f,41.69f,.67f,Grout);
                    Box(p-Y*18+X*(side*.284f),.079f,33.86f,.212f,Joint);
                    MarketBeam(p-Y*2.67f,p-Y*.82f-Z*(k*1.24f),X,.215f,.215f,Iron);
                    for(int j=0;j<5;j++)
                        Box(p-Y*(1.37f+j*5.3f),.72f,.122f,.82f,Zinc);
                }
            }
        }

        void DirectionPlate(V foot,V face,V direction)
        {
            // A cream arrow cut into a dark enamel paddle. No text or screen overlay.
            Box(foot+Y*.076f,.225f,.152f,.225f,Joint);
            Box(foot+Y*.77f,.069f,1.45f,.069f,Iron);
            V q=foot+Y*1.34f;
            Panel(q,face,.566f,.314f,.083f,ShopBlack);
            Panel(q+face*.044f,face,.529f,.277f,.013f,Bottle);
            Panel(q+Y*.166f,face,.61f,.036f,.17f,Grout);
            Panel(q+Y*.138f+face*.07f,face,.32f,.023f,.042f,WarmGlass);
            V a=q+face*.058f;
            Panel(a-direction*.021f,face,.36f,.035f,.014f,Bone);
            for(int s=-1;s<=1;s+=2)
                MarketBeam(a+direction*.056f+Y*(s*.092f),a+direction*.184f,face,.018f,.037f,Bone);
            Box(foot+Y*.42f,.079f,.061f,.079f,Ochre);
        }

        void QuayBollard(V p)
        {
            Tube(p,p+Y*.13f,X,-Z,.155f,Iron);
            Tube(p+Y*.103f,p+Y*.63f,X,-Z,.094f,Joint);
            Tube(p+Y*.493f,p+Y*.552f,X,-Z,.1f,WarmGlass);
            Tube(p+Y*.621f,p+Y*.66f,X,-Z,.12f,Grout);
        }

        void TeaCart(V p)
        {
            // Spoked wheels, lifting shafts, wood slats and a striped canvas fly.
            Box(p+Y*.405f,.91f,.115f,2.3f,Joint);
            Box(p+Y*.65f,.823f,.438f,2.1f,0x604435);
            Box(p+Y*.908f,1.018f,.073f,2.34f,0x966e47);
            for(int s=-1;s<=1;s+=2)
            {
                V leg=p+Z*(s*1.016f);
                Box(leg+Y*1.472f,.066f,1.97f,.072f,0x6f5038);
                Box(leg+Y*2.141f,1.29f,.055f,.056f,Iron);
                for(int j=0;j<4;j++)
                    Box(p+X*(s*.428f)+Y*(.499f+j*.105f),.042f,.093f,2.147f,j%2==0?0x825834:0x8f7049);
                V wheel=p+X*(s*.467f)+Y*.328f-Z*.42f;
                Tube(wheel-X*.045f,wheel+X*.045f,Y,Z,.325f,ShopBlack);
                Tube(wheel-X*.05f,wheel+X*.05f,Y,Z,.276f,Iron);
                Tube(wheel-X*.07f,wheel+X*.07f,Y,Z,.058f,Ochre);
                for(int j=0;j<8;j++)
                {
                    V v=Ray(j*Turn/8);
                    V centre=wheel+X*(s*.053f);
                    MarketBeam(centre,centre+(Y*v.x+Z*v.y)*.275f,X,.022f,.026f,Joint);
                }
                Box(p+X*(s*.317f)+Z*.873f+Y*.198f,.054f,.396f,.061f,Iron);
                Box(p+X*(s*.317f)+Z*1.21f+Y*.495f,.058f,.059f,.59f,0x7d5e3c);
            }
            for(int j=0;j<13;j++)
            {
                int cloth=j%3==0?0xb29f79:0x38605b;
                V ridge=p+Y*2.46f+Z*((j-6)*.194f);
                for(int s=-1;s<=1;s+=2)
                {
                    V edge=ridge+X*(s*.688f)-Y*.294f;
                    MarketBeam(ridge,edge,Z,.195f,.025f,cloth);
                    Box(edge-Y*.072f,.026f,.154f+.011f*(j%2),.195f,cloth);
                    Box(edge-Y*.124f+X*(s*.013f),.013f,.017f,.19f,Bone);
                }
            }
            Box(p+Y*2.48f,.055f,.047f,2.57f,0x6a503a);
            for(int i=0;i<3;i++)
            {
                V lamp=p+X*.39f+Z*((i-1)*.684f)+Y*1.813f;
                Tube(lamp+Y*.12f,lamp+Y*.465f,X,-Z,.009f,Joint);
                Tube(lamp-Y*.122f,lamp+Y*.122f,X,-Z,.103f,i==1?OldGlass:WarmGlass);
                for(int j=-1;j<=1;j++)
                    Tube(lamp+Y*(j*.119f-.014f),lamp+Y*(j*.119f+.014f),X,-Z,j==0?.106f:.079f,ShopBlack);
            }
            for(int i=0;i<6;i++)
            {
                V tin=p+Y*.945f+Z*(i*.192f-.92f)+X*.14f;
                float h=.166f+.046f*(i%3);
                Tube(tin,tin+Y*h,X,-Z,.073f,i%2==0?Bone:Bottle);
                Tube(tin+Y*h,tin+Y*(h+.021f),X,-Z,.076f,Oxide);
            }
            PackingCase(p+Y*.945f+Z*.636f,.43f,.528f,.235f,Patina);
        }

        void FlowerPails(V p)
        {
            for(int i=0;i<3;i++)
            {
                V centre=p+Z*((i-1)*.31f);
                float h=.234f+i*.052f;
                Tube(centre,centre+Y*h,X,-Z,.14f,i==1?Patina:Zinc);
                Tube(centre+Y*h,centre+Y*(h+.027f),X,-Z,.151f,Joint);
                for(int j=0;j<8;j++)
                {
                    V v=Ray(j*2.4f+i);
                    V radial=X*v.x+Z*v.y;
                    V basePoint=centre+Y*h;
                    V tip=basePoint+Y*(.24f+.067f*(j%4))+radial*.175f;
                    MarketBeam(basePoint,tip,V.Cross(Y,radial),.021f,.014f,0x596342);
                    MarketBeam(basePoint+Y*.152f,basePoint+radial*.194f+Y*.259f,V.Cross(Y,radial),.056f,.01f,0x747743);
                    if(j%3==0) Box(tip,.057f,.049f,.055f,0xb38547);
                }
            }
        }

        void PackingCase(V p,float w,float d,float h,int color)
        {
            V c=p+Y*h*.5f;
            Box(c,w-.023f,h-.024f,d-.023f,color);
            for(int s=-1;s<=1;s+=2)
            {
                Box(c+Y*(s*(h*.5f-.028f)),w,.054f,d,Grout);
                for(int t=-1;t<=1;t+=2)
                    Box(c+X*(s*(w*.5f-.033f))+Z*(t*(d*.5f-.032f)),.065f,h,.063f,Iron);
                Box(c+Z*(s*(d*.5f-.009f)),w*.273f,.048f,.014f,ShopBlack);
            }
            Box(c+X*(w*.253f)+Z*(d*.5f-.006f),w*.154f,h*.214f,.008f,Bone);
        }

        void CargoPallet(V p,bool doubleStack)
        {
            for(int j=-1;j<=1;j++)
                Box(p+Y*.064f+X*(j*.561f),.115f,.128f,1.08f,0x594735);
            for(int k=0;k<7;k++)
                Box(p+Y*.151f+Z*((k-3)*.163f),1.43f,.049f,.137f,0x997552);
            float rise=doubleStack?1.12f:.56f;
            PackingCase(p+Y*.177f,1.294f,.938f,.56f,0x465e63);
            if(doubleStack)
            {
                PackingCase(p+Y*.737f-X*.31f,.624f,.887f,.56f,0x84573e);
                PackingCase(p+Y*.737f+X*.31f,.598f,.887f,.56f,0x695542);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V tie=p+X*(s*.398f);
                Box(tie+Y*(.183f+rise),.042f,.021f,.987f,0xa37d45);
                for(int k=-1;k<=1;k+=2)
                    Box(tie+Z*(k*.484f)+Y*(.115f+rise*.5f),.047f,rise+.156f,.021f,0xa37d45);
                Box(tie+Z*.498f+Y*.44f,.071f,.112f,.021f,Iron);
            }
        }

        void CableReel(V p)
        {
            V hub=p+Y*.413f;
            Tube(hub-X*.25f,hub+X*.25f,Y,Z,.271f,ShopBlack);
            for(int j=-5;j<=5;j++)
            {
                V band=hub+X*(.044f*j);
                Tube(band-X*.017f,band+X*.017f,Y,Z,.289f,Joint);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V plate=hub+X*(s*.284f);
                Tube(plate-X*.04f,plate+X*.04f,Y,Z,.412f,0x91693f);
                Tube(plate-X*.061f,plate+X*.061f,Y,Z,.117f,Iron);
                Tube(plate-X*.067f,plate+X*.067f,Y,Z,.051f,ShopBlack);
                Box(p+Z*(s*.294f)+Y*.051f,.713f,.103f,.123f,Grout);
            }
        }

        void QuayDerrick(V p)
        {
            // A small disused dock crane. The jib and hook stay directly over the cargo.
            Box(p+Y*.104f,1.16f,.208f,1.135f,Grout);
            Tube(p+Y*.207f,p+Y*.414f,X,-Z,.523f,Iron);
            Tube(p+Y*.41f,p+Y*.527f,X,-Z,.494f,ShopBlack);
            Tube(p+Y*.518f,p+Y*.643f,X,-Z,.453f,Oxide);
            V head=p+Y*4.52f;
            for(int s=-1;s<=1;s+=2)
            {
                for(int k=-1;k<=1;k+=2)
                {
                    V a=p+Y*.594f+X*(s*.268f)+Z*(k*.268f);
                    V b=head+X*(s*.146f)+Z*(k*.146f);
                    MarketBeam(a,b,X,.104f,.096f,0x8e613a);
                }
                for(int j=0;j<5;j++)
                {
                    float h=.69f+j*.731f;
                    V a=p+Y*h+Z*(s*(.267f-j*.022f));
                    float side=j%2==0?1:-1;
                    MarketBeam(a+X*(side*.233f),a+Y*.73f-X*(side*.219f)-Z*(s*.022f),Z,.057f,.059f,Iron);
                    Box(a,.601f-j*.044f,.052f,.068f,0x956836);
                }
            }
            V arm=head-X*1.812f;
            Box(arm,5.981f,.199f,.196f,0xa46e38);
            Box(arm+Y*.115f,6.013f,.043f,.338f,Iron);
            Box(arm-Y*.115f,6.013f,.043f,.338f,Joint);
            Box(head+X*.774f-Y*.341f,.758f,.543f,.767f,Grout);
            Box(head+Y*.657f,.264f,1.076f,.266f,0x865333);
            Box(head+Y*1.219f,.315f,.123f,.313f,Iron);
            Tube(head+Y*1.28f,head+Y*1.409f,X,-Z,.082f,WarmGlass);
            for(int s=-1;s<=1;s+=2)
            {
                V a=head+Y*1.14f+Z*(s*.098f);
                MarketBeam(a,head-X*4.64f+Y*.13f+Z*(s*.092f),Z,.024f,.024f,Ink);
                MarketBeam(a,head+X*1.108f+Y*.121f+Z*(s*.088f),Z,.029f,.029f,Tar);
                MarketBeam(head-Y*1.291f+Z*(s*.132f),head-X*1.62f-Y*.119f+Z*(s*.107f),Z,.078f,.094f,0x966036);
            }
            V trolley=head-X*3.428f-Y*.248f;
            Box(trolley,.61f,.232f,.386f,Patina);
            for(int s=-1;s<=1;s+=2)
            {
                V drum=trolley+Z*(s*.195f);
                Tube(drum-Z*.057f,drum+Z*.057f,X,Y,.147f,Iron);
                Tube(drum-Z*.077f,drum+Z*.077f,X,Y,.082f,Ochre);
                V line=trolley+X*(s*.131f);
                MarketBeam(line,line-Y*1.758f,X,.018f,.018f,Ink);
            }
            V block=trolley-Y*1.76f;
            Box(block,.36f,.256f,.211f,Ochre);
            for(int j=-1;j<=1;j++)
                Box(block+X*(j*.093f),.037f,.26f,.217f,Tar);
            V prev=block-Y*.101f;
            for(int j=0;j<=11;j++)
            {
                V q=block-Y*.322f+Ray((.25f-j*.069f)*Turn)*.112f;
                MarketBeam(prev,q,Z,.055f,.051f,Iron);
                prev=q;
            }
        }
    }
}
