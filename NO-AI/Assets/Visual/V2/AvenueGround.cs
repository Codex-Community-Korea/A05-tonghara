using System;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        // All distances are relative to the north street's actual far edge.
        // The east escarpment ends before the first launch and leaves the valley open.
        const float Run=130, EastBank=7.21f, WestBank=18.25f, Apron=2.17f;
        const int Shale=0x444f51, Granite=0x616e6e, Pitch=0x253037, Paving=0x566262;

        void Land(V datum,float west,float east,float near,float far,float top,float foot,int color)
        {
            Box(datum+new V((east+west)*.5f,(top+foot)*.5f,(near+far)*.5f),
                east-west,top-foot,far-near,color);
        }

        void AvenueGround(V seam,float width,float approach,Action<string,VistaGeometry> emit)
        {
            float half=width*.5f;
            // Contiguous town, including the soil under the market and western apartment court.
            // The only playable surface is the original route on the near side of the posts.
            Land(seam,-WestBank,EastBank+Apron,-approach-6.05f,0,-.35f,-46,Shale);
            Land(seam,-WestBank,-8.1f,-approach-6.05f,0,-.07f,-.38f,Paving);
            // Most of the road sits on the western ridge. The river side of
            // the right lane and walk rest on continuous beams and splayed piers.
            Land(seam,-WestBank,EastBank,0,Run,-.117f,-1.08f,Shale);
            Land(seam,-WestBank,.85f,0,Run,-1.08f,-46,Shale);
            Land(seam,.85f,EastBank,0,5.1f,-1.08f,-46,Shale);
            Land(seam,-half,half,0,Run,0,-.133f,Asphalt);
            Land(seam,-WestBank,-half,0,Run,-.004f,-.14f,Asphalt);
            Land(seam,half,EastBank,0,Run,-.004f,-.14f,Asphalt);
            // A solid return takes the full width of the crossing at the corner.
            Land(seam,EastBank,EastBank+Apron,0,5.1f,-.004f,-46,Shale);
            for(int side=-1;side<=1;side+=2)
            {
                // At each side lane the sidewalk stops at a dropped kerb. No trees across a lane.
                float from=0;
                for(int bay=0;bay<6;bay++)
                {
                    float crossing=7.57f+bay*22.02f;
                    float to=crossing-1.65f;
                    Footway(seam,side,half,from,to,bay);
                    V branch=seam+Z*crossing;
                    float outer=side<0 ? WestBank : EastBank;
                    float span=outer-half;
                    Box(branch+X*(side*(half+span*.5f))-Y*.053f,span,.106f,3.31f,0x3b494e);
                    // Broken paving joints and a drain at the alley mouth.
                    for(int i=-1;i<=1;i++)
                        Box(branch+new V(side*(half+.69f),.008f,i*1.07f),.18f,.015f,.92f,Joint);
                    for(int k=-4;k<=4;k++)
                        Box(branch+new V(side*(half+.69f),.018f,k*.2f),.177f,.009f,.033f,Zinc);
                    from=crossing+1.65f;
                }
                Footway(seam,side,half,from,Run,6);
                for(int j=0;j<14;j++)
                {
                    float z=3.9f+j*7.34f;
                    V bed=seam+new V(side*4.18f,.116f,z);
                    Box(bed,1.61f,.019f,3.7f,j%3==0?0x37433c:0x414b40);
                    for(int s=-1;s<=1;s+=2)
                    {
                        Box(bed+X*(s*.812f),.067f,.094f,3.76f,Shale);
                        Box(bed+Z*(s*1.84f),1.61f,.073f,.087f,Iron);
                    }
                    V lamp=seam+new V(side*3.24f,.112f,z-1.57f);
                    Box(lamp+Y*.36f,.181f,.72f,.181f,Joint);
                    Box(lamp+Y*.056f,.248f,.112f,.248f,Ink);
                    Box(lamp+Y*.757f,.188f,.081f,.188f,j%5==3?Iron:j%4==0?Amber:Gold);
                    Box(lamp+Y*.864f,.199f,.136f,.199f,Iron);
                }
            }
            for(int j=0;j<38;j++)
                Box(seam+Z*(j*3.27f+2.34f)+Y*.00075f,width-.26f,.0013f,.018f,Joint);
            // Preserve V1's diagnostic object name for the same street group.
            Flush("North | deck and trestles",emit,Part.Pavement);
            Embankment(seam);
            // Close the foundation below the actual loading bay. Keep every
            // walkable square and the approach to the first roof unchanged.
            float shoulder=CityLayout.Training.x-CityLayout.TrainingSize.x*.5f-seam.x-.45f;
            Land(seam,EastBank+Apron,shoulder,-1.5f,2.14f,-.365f,-45,Shale);
            // A continuous valley floor below the old tram road and pier shoes.
            // It has no colliders, no upward step in the flight path and no glow.
            Land(seam,-97,121,-105,157,-51.03f,-57,Pitch);
            Land(seam,-19,10,0,Run,-43.54f,-52,Shale);
            Land(seam,31,59,4.5f,35,-44.35f,-52,Joint);
            Flush("North | service cut and abutments",emit,Part.Pier);
        }

        void Footway(V seam,int side,float half,float a,float b,int bay)
        {
            float length=b-a;
            if(length<.1f)return;
            float outer=side<0 ? 7.14f:6.87f;
            V mid=seam+Z*((a+b)*.5f);
            Box(mid+new V(side*(outer+half)*.5f,.047f,0),outer-half,.122f,length,Paving);
            int slabs=(int)Math.Ceiling(length/1.63f);
            for(int i=0;i<slabs;i++)
            {
                float z=a+(i+.5f)*length/slabs;
                V joint=seam+new V(side*(half+.079f),.071f,z);
                Box(joint,.158f,.146f,length/slabs-.017f,(i+bay*2)%5==1?Granite:0x727c77);
                Box(joint+X*(side*2.86f)+Y*.035f,.022f,.011f,length/slabs,Shale);
                Box(joint+X*(side*2.86f)+Z*(length*.5f/slabs)+Y*.039f,1.62f,.005f,.021f,Shale);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V corner=mid+Z*(s*(length*.5f-.047f))+X*(side*((outer+half)*.5f));
                Box(corner+Y*.065f,outer-half,.146f,.089f,Granite);
                Box(corner+Y*.069f+Z*(s*.11f),outer-half-.29f,.061f,.137f,Iron);
            }
        }

        void Embankment(V seam)
        {
            // Complete the parapet and fascia as one uninterrupted load path.
            V basePoint=seam+X*EastBank;
            const float run=Run-5.1f;
            V mid=basePoint+Z*(5.1f+run*.5f);
            Box(mid-Y*.29f,.218f,.606f,run,Joint);
            Box(mid+new V(.03f,.064f,0),.31f,.14f,run,Granite);
            Box(mid+Y*.755f,.062f,.074f,run,Iron);
            Box(mid+Y*.389f,.043f,.035f,run,Joint);
            Box(mid+new V(-.123f,-.951f,0),.472f,.374f,run,0x35434b);
            Box(mid+new V(-.792f,-1.269f,0),.95f,.422f,run,Ink);
            Box(mid+new V(-4.784f,-1.249f,0),.94f,.401f,run,Joint);
            for(int k=0;k<=80;k++)
            {
                V p=basePoint+Z*(5.14f+k*(run-.08f)/80);
                Box(p+Y*.412f,.075f,.753f,.072f,Joint);
            }
            // The underside opens onto the lower bridges. Each pier has a
            // tapered hammerhead, recessed web and a footing cast into the base.
            for(int k=0;k<14;k++)
            {
                float z=9.08f+k*9.04f;
                V q=basePoint+new V(-1.14f,-1.412f,z);
                Box(q-X*1.92f,5.87f,.585f,3.94f,Joint);
                Box(q-X*1.92f+Y*.15f,6.014f,.167f,4.25f,Granite);
                V h=q-X*.863f-Y*.238f;
                Slab(h+Z*.74f-Y*1.49f,h-Z*.74f-Y*1.49f,h-Z*1.94f,h+Z*1.94f,X*1.81f,Shale);
                Box(q-Y*22.67f,1.34f,42.59f,1.44f,0x394853);
                Box(q+X*.645f-Y*21.34f,.176f,39.51f,1.05f,Joint);
                Box(q-Y*41.59f,2.44f,2.37f,2.81f,Shale);
                Box(q-Y*1.66f,1.55f,.272f,1.678f,Iron);
                // Transverse ribs and the rear bearing meet the exposed rock.
                Box(q-X*4.894f-Y*1.488f,.793f,3.41f,1.603f,Shale);
                Box(q-X*2.477f-Y*.606f,4.28f,.71f,.947f,Recess);
            }
        }
    }
}
