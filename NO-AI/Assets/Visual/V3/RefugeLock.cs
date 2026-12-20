using V=System.Numerics.Vector3;
using static System.MathF;

namespace Signa.Visual
{
    internal sealed partial class RefugeArt
    {
        // Stable coordinates in the two existing animated batches. The physical
        // front of the east window points along -Z before anchoring to the wall.
        const uint Steel=32u<<24, Enamel=33u<<24, Display=34u<<24,
            Phosphor=35u<<24, Stripes=36u<<24, Brass=37u<<24;

        static V Corner(V middle,float w,float h,float radius,float z,int i)
        {
            i&=7;
            float dx=(i&2)!=0 ? radius : 0;
            float dy=radius-dx;
            float x=(i>=3 && i<=6 ? 1 : -1)*(w-dx);
            float y=(i>=1 && i<=4 ? 1 : -1)*(h-dy);
            return middle+new V(x,y,z);
        }

        // Chamfered extrusion. A separate inner bevel turns into the glass
        // recess, keeping the panel legible even when the lock moves down.
        void Rim(V centre,float w,float h,float corner,float z,float dw,float dh,float dz,uint paint)
        {
            V Outer(int i)=>Corner(centre,w,h,corner,z,i);
            V Inner(int i)=>Corner(centre,w-dw,h-dh,Max(.0007f,corner-Min(dw,dh)*.54f),z+dz,i);
            for(int i=0;i<8;i++){
                float l=i==2?1.27f:i==6?.58f:i<3?.92f:.76f;
                Face(Outer(i),Outer(i+1),Inner(i+1),Inner(i),Shade(paint,l),Shade(paint,l*.83f));
            }
        }
        void Inlay(V centre,float w,float h,float corner,float z,uint color)
        {
            V centreFront=centre+Z*z;
            for(int i=0;i<8;i++)
                Face(centreFront,centreFront,Corner(centre,w,h,corner,z,i),
                    Corner(centre,w,h,corner,z,i+1),color);
        }
        void LockBolt(V p,float r,float angle)
        {
            Disc(p,r*1.28f,r*1.28f,0x0e1211|Steel,14);
            Rod(p-Z*.0004f,p-Z*.0024f,r,0x85755b|Brass,14,.82f);
            Disc(p-Z*.0025f,r*.80f,r*.80f,0x544b3c|Brass,14);
            V axis=new(Cos(angle),Sin(angle),0),across=new(-Sin(angle),Cos(angle),0);
            Block(p-Z*.0028f,axis*(1.49f*r),across*(.274f*r),Z*.0005f,0x121411|Steel);
        }
        void Lock()
        {
            Group("Clamp");
            V centre=Y*.06f;
            Rim(centre,.325f,.135f,.006f,2.223f,0,0,-.114f,0x2b302d|Steel);
            Inlay(centre,.325f,.135f,.006f,2.223f,0x252827|Steel);
            Rim(centre,.325f,.135f,.006f,2.109f,.005f,.005f,-.009f,0x635e50|Brass);
            Rim(centre,.32f,.13f,.0033f,2.1f,.007f,.007f,-.001f,0x292e2b|Steel);
            Rim(centre,.313f,.123f,.003f,2.099f,.003f,.003f,-.003f,0x766952|Brass);
            Rim(centre,.31f,.12f,.00138f,2.096f,.066f,.012f,0,0x363832|Steel);
            Rim(centre,.244f,.108f,.0007f,2.096f,.004f,.004f,.006f,0x141813|Steel);
            Inlay(centre,.24f,.104f,.0007f,2.102f,0x0e1415|Steel);
            foreach(int s in sides){
                V band=centre+X*(.279f*s);
                Inlay(band,.0188f,.103f,.0039f,2.0957f,0x120f0c|Steel);
                Rim(band,.0172f,.102f,.0034f,2.0954f,.0018f,.0018f,-.003f,0x6b3e29|Brass);
                Inlay(band,.0154f,.1002f,.00243f,2.0924f,0x813429|Enamel);
                foreach(int t in sides)
                    LockBolt(centre+new V(.298f*s,.113f*t,2.0952f),.00545f,(1.24f*s+.65f*t));
                Box(s*.497f,.06f,2.205f,.35f,.084f,.049f,0x47473b|Steel);
                Box(s*.498f,.1005f,2.18f,.349f,.0022f,.003f,0x887453|Brass);
                Box(s*.498f,.0205f,2.18f,.349f,.004f,.003f,0x161e1b|Steel);
            }
            Group("Identity");
            // The face sits just behind the lip. The emitters are inset less
            // than a millimetre below the rim so the side view reads as glass.
            Inlay(centre,.2398f,.1038f,.0007f,2.0984f,0x191c1a|Display);
            Text("H-0842",0,.093f,2.097f,.015f,0xffda92|Phosphor);
            for(int i=0;i<52;i++){
                float w=i%7<2?.0058f:i%5<2?.0034f:.0018f;
                Box((i-25.5f)*.007f,.002f,2.097f,w,.061f,.0007f,0xebc280|Stripes);
            }
        }
    }
}
