using V=System.Numerics.Vector3;
using static System.MathF;

namespace Signa.Visual
{
    internal sealed partial class RefugeArt
    {
        const uint Clay=38u<<24, SunLeaf=39u<<24, BankGrass=40u<<24,
            BankBloom=41u<<24, FloorOak=42u<<24, StepOak=43u<<24, Silt=44u<<24;

        // Two folded half blades, one lighter vein and a sharp tip. Their
        // shared edges use the same wind field as the petiole.
        void FoldedLeaf(V root,V reach,float r,uint c)
        {
            V w=V.Normalize(V.Cross(reach,new V(.12f,-.46f,1)))*r;
            V a=root+reach*.32f+Y*.018f;
            V b0=root+reach*.708f+Y*.022f;
            V tip=root+reach;
            foreach(int side in sides){
                V x=w*side;
                V outer=a+x*.83f-Y*.008f;
                V crown=b0+x*.73f-Y*.009f;
                uint low=Shade(c,side==1?.72f:.87f)|SunLeaf;
                uint high=Shade(c,side==1?1.18f:1.44f)|SunLeaf;
                Face(root,root,outer,a,Shade(low,.74f),low);
                Face(a,outer,crown,b0,low,high);
                Face(b0,crown,tip,tip,high,Shade(high,1.12f));
                Face(outer,crown,crown-x*.081f,outer-x*.077f,0xb0b955|SunLeaf,high);
            }
            V d=w*.033f;
            Face(root-d,root+d,a+d,a-d,0x798636|SunLeaf,0xb8ba63|SunLeaf);
            Face(a-d,a+d,b0+d*.3f,b0-d*.3f,0xb8ba63|SunLeaf,0x949e39|SunLeaf);
        }

        // Progressive bend and twist avoids the row of rigid triangular tips.
        void Ribbon(V root,V lean,float h,float width,float curl,uint c)
        {
            uint tag=c&0xff000000;
            V prev=root;
            V wing=X*width*.82f;
            uint start=0x1a2e18|tag;
            for(int j=1;j<=4;j++){
                float t=.25f*j;
                V p=root+lean*(t*t)+Y*(h*t*(1.49f-.49f*t))
                    +X*(t*(t-.53f)*Abs(lean.X)*.58f+h*.122f*curl*Sin(t*PI));
                V w=(X+Z*(curl+t*.52f)-Y*(lean.X*t*1.1f))*width*(1-t*t);
                uint end=Shade(c,j==1?.59f:j==2?.89f:j==3?1.07f:1.36f);
                Face(prev-wing,prev+wing,p+w,p-w,start,end);
                prev=p;
                wing=w;
                start=end;
            }
        }
        void TrampledSoil()
        {
            // A 3-D strip of fine, dry earth over the V8 clearing surface.
            // The low sides feather away before the first bend. No colliders.
            AtShelter("Sun on trail",true);
            V Shoulder(int k,int side){
                float t=k/12f;
                float centre=-.142f-.165f*t-1.052f*t*t*t;
                float half=.646f+.051f*Sin(7.31f*k);
                return new V(centre+side*half,.0318f+.00048f*Cos(k*1.164f),4.126f+1.535f*t);
            }
            for(int i=0;i<12;i++)
                Face(Shoulder(i,-1),Shoulder(i,1),Shoulder(i+1,1),Shoulder(i+1,-1),0xc5a575|Silt);
        }
        void SashGarden()
        {
            // Keep all roots beyond the east return and inside the near porch.
            // At the final close-up the light upper tips break up the rock behind.
            Anchored("Sash verge","WindowAnchor");
            for(int j=0;j<115;j++){
                float x=R(-1.8f,1.8f);
                float t=R(0,1);
                V foot=new(x,-1.449f,.49f+.71f*t);
                float high=1.354f+.198f*t+.104f*Sin(5*x+.6f)+.074f*Sin(x*11);
                for(int i=0;i<6;i++){
                    V lean=new(R(-.193f,.349f),0,R(-.15f,.185f));
                    uint c=Shade(i%2==0?0x586e36u:0x6b8334u,R(.62f,1.19f))|BankGrass;
                    Ribbon(foot,lean,high*R(.59f,1.08f),R(.009f,.026f),R(-.49f,.27f),c);
                }
            }
            foreach(float x in new[]{-1.34f,-.888f,-.659f,-.257f,.208f,.795f,1.12f,1.36f}){
                V root=new(x,-1.431f,R(.519f,.872f));
                V knot=root+Y*1.192f+X*R(-.099f,.111f);
                V head=root+new V(R(-.094f,.096f),R(1.564f,1.789f),.035f);
                Rod(root,knot,.006f,0x5c642e|BankBloom,4,.73f);
                Rod(knot,head,.0044f,0x82934a|BankBloom,4,.5f);
                for(int j=0;j<5;j++)
                    Blade(V.Lerp(knot,head,j*.177f),new V((j%2==0?.161f:-.127f),.091f,.064f)*(.95f-.083f*j),
                        .024f,Shade(0x708138,.72f+j*.126f)|BankBloom);
                Flower(head,.578f,BankBloom);
            }
        }
    }
}
