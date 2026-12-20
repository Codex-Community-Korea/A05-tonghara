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
            Land(seam,-WestBank,EastBank,0,Run,-.117f,-46,Shale);
            Land(seam,-half,half,0,Run,0,-.133f,Asphalt);
            Land(seam,-WestBank,-half,0,Run,-.004f,-.14f,Asphalt);
            Land(seam,half,EastBank,0,Run,-.004f,-.14f,Asphalt);
            // The lower bank is a maintenance lane. The viaducts below enter its abutments.
            // The top of the promenade continues past the corner. Beyond it, the shops
            // face the lower service deck. Nothing stands on the two upper walking lanes.
            Land(seam,EastBank,EastBank+Apron,0,5.1f,-.004f,-46,Shale);
            Land(seam,EastBank,EastBank+Apron,5.1f,Run,-4.83f,-5.17f,Iron);
            Land(seam,EastBank,EastBank+Apron+.018f,5.1f,Run,-5.17f,-5.34f,Joint);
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
            Land(seam,EastBank+Apron,12.07f,-1.5f,2.14f,-.365f,-45,Shale);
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
            // Deep concrete retaining structure on the valley face. Service doors at the foot,
            // one open parapet and a single continuous conduit tie its changes of level together.
            V basePoint=seam+X*EastBank;
            float run=Run-5.2f;
            V mid=basePoint+Z*(5.2f+run*.5f);
            Box(mid-Y*.23f,.26f,.47f,run,Joint);
            Box(mid+new V(.03f,.064f,0),.31f,.14f,run,Granite);
            Box(mid+Y*.755f,.062f,.074f,run,Iron);
            Box(mid+Y*.389f,.043f,.035f,run,Joint);
            Box(mid+new V(Apron,-4.86f,0),.24f,.28f,run,Zinc);
            Box(mid+new V(Apron,-4.04f,0),.058f,.067f,run,Iron);
            Box(mid+new V(Apron,-4.51f,0),.045f,.039f,run,Joint);
            Box(mid+new V(Apron-.26f,-5.49f,0),.51f,.56f,run,Shale);
            // A continuous supporting beam and cap keep the deep view between piers open.
            Box(mid+new V(Apron,-5.28f,0),.22f,.48f,run,Iron);
            for(int j=0;j<2;j++)
            {
                V u=basePoint+new V(.35f,-.99f-j*.37f,5.21f);
                Tube(u,u+Z*(run-.06f),X,Y,j==0?.114f:.064f,j==0?0x623f33:Joint);
            }
            for(int k=0;k<41;k++)
            {
                V p=basePoint+Z*(5.3f+k*3.04f);
                Box(p+Y*.41f,.071f,.765f,.082f,Joint);
                Box(p+new V(.26f,-1.048f,0),.58f,.88f,.09f,Iron);
                Box(p+new V(Apron,-4.44f,0),.066f,.814f,.062f,Joint);
                if(k%2==0)
                {
                    Box(p+new V(.063f,-2.65f,0),.22f,4.69f,.51f,Iron);
                    Box(p+new V(.225f,-.575f,0),.52f,.34f,.74f,Granite);
                    // Each pair of concrete haunches takes the lower deck down into the mist.
                    V cap=p+new V(Apron-.38f,-5.87f,0);
                    Box(cap-Y*18.93f,.87f,37.96f,1.03f,Joint);
                    Box(cap+X*.326f-Y*14,.301f,28,.64f,Shale);
                    Box(cap,1.22f,.65f,2.45f,Iron);
                    Box(cap+Y*.226f,1.41f,.244f,3.13f,Granite);
                    for(int side=-1;side<=1;side+=2)
                    {
                        V a=cap-X*.486f-Y*.19f+Z*(side*.25f);
                        V c=a+Z*(side*1.1f);
                        V tip=a-Y*1.53f;
                        if(side<0) Slab(a,c,tip-Z*.11f,tip,X*.976f,Shale);
                        else Slab(c,a,tip,tip+Z*.11f,X*.976f,Shale);
                    }
                    Box(cap-Y*.12f-X*.79f,2.42f,.94f,.71f,Joint);
                }
                else
                {
                    V door=p+new V(.031f,-3.36f,0);
                    Box(door,.124f,2.94f,4.73f,Recess);
                    // Old service bays open directly into the retaining wall.
                    // No free-standing sheds obscure the bridge from the swing.
                    if(k==3 || k==9 || k==13 || k==17)
                    {
                        Box(door+new V(.29f,1.41f,0),.68f,.134f,4.82f,Iron);
                        Box(door+new V(.59f,1.338f,-.67f),.064f,.047f,.94f,Frosted);
                        for(int side=-1;side<=1;side+=2)
                            Box(door+new V(.158f,-.12f,side*2.198f),.245f,2.65f,.141f,Joint);
                    }
                    if(k%6==1 || k==3 || k==9)
                    {
                        Box(door+X*.08f,.083f,2.8f,3.3f,Pitch);
                        for(int j=0;j<9;j++)
                            Box(door+new V(.136f,j*.265f-1.27f,0),.078f,.241f,3.19f,Iron);
                        Box(door+new V(.18f,1.38f,0),.175f,.081f,1.04f,Occupied);
                    }
                    else
                    {
                        Box(door+X*.08f,.121f,2.62f,4.31f,Shale);
                        for(int j=-1;j<=1;j++)
                            Box(door+new V(.163f,.443f,j*1.21f),.086f,.72f,1.04f,Joint);
                    }
                }
            }
            // At the cross-city viaducts the beam disappears into a paired load-bearing head.
            foreach(float z in new[]{43f,66f,79f,98f})
            {
                float y=z==43?-3.85f:z==66?-9.6f:z==79?-23.5f:-14.8f;
                V joint=new V(basePoint.x+Apron-.11f,y,z);
                Box(joint,.81f,2.69f,4.19f,Iron);
                Box(joint+Y*.83f,.95f,.21f,4.48f,Granite);
                for(int s=-1;s<=1;s+=2)
                    Box(joint+Z*(s*1.52f)-Y*16,.82f,32,.68f,Joint);
            }
        }
    }
}
