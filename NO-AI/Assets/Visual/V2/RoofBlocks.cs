using System;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        const int Tar=0x23313a, Chrome=0x9caeae, Ochre=0xcf9559,
            Moss=0x477573, Slate=0x526772, Glass=0x15252f;
        // A corner includes a folded coping, drain stack and two short return rails.
        // All raised equipment stays on the long sides, clear of both launch faces.
        void Corner(V p,int sx,int sz,float w,float d,int type,int accent)
        {
            V a=p+new V(sx*w,0,sz*d);
            Box(a-Y*.24f,.23f,.41f,.23f,Joint);
            Box(a-X*(sx*.32f)-Y*.12f,.79f,.09f,.25f,accent);
            Box(a-Z*(sz*.29f)-Y*.12f,.25f,.09f,.73f,accent);
            Box(a-X*(sx*.31f)+Y*.006f-Z*(sz*.07f),.62f,.012f,.055f,Chrome);
            V stack=a-new V(sx*.095f,0,sz*.095f);
            Box(stack-Y*21,.38f,41.6f,.38f,Iron);
            Box(stack+X*(sx*.19f)-Y*21,.11f,40.9f,.13f,Zinc);
            for(int k=0;k<12;k++)
                Box(stack-Y*(1+k*3.4f),.45f,.11f,.44f,Joint);
            float length=type==0?1.37f:type==1?1.06f:1.8f;
            float height=type==0?.77f:type==1?.61f:.91f;
            V r=a-X*(sx*.06f)-Z*(sz*.34f);
            RailFooting(r,sx,sz,length,height,accent);
            Box(r-Z*(sz*length*.5f)+Y*height,.064f,.064f,length+.09f,Zinc);
            Box(r-Z*(sz*length*.5f)+Y*(height*.47f),.034f,.036f,length,Iron);
            Box(r+Y*(height-.07f),.073f,.11f,.075f,accent);
            if(type==2) Box(r-Z*(sz*length*.5f)+Y*.15f,.052f,.26f,length,Iron);
        }

        const int BeaconAmber=unchecked((int)0xfffc821e), BeaconCore=unchecked((int)0xfffec463);
        // Cast base, recessed amber glazing and folded metal cap. Keep the flight axis open.
        void ThresholdLamp(V foot)
        {
            Box(foot+Y*.036f,.34f,.072f,.34f,Tar);
            Box(foot+Y*.081f,.29f,.034f,.29f,Slate);
            Box(foot+Y*.232f,.226f,.283f,.226f,0x818888);
            Box(foot+Y*.38f,.25f,.039f,.25f,Chrome);
            Box(foot+Y*.453f,.207f,.121f,.207f,Ink);
            Box(foot+Y*.546f,.237f,.097f,.237f,BeaconAmber);
            Box(foot+Y*.55f,.24f,.027f,.24f,BeaconCore);
            Box(foot+Y*.614f,.261f,.045f,.261f,Joint);
            Box(foot+Y*.645f,.225f,.019f,.225f,0x988574);
            for(int k=-1;k<=1;k+=2)
            {
                Box(foot+new V(k*.089f,.447f,-.106f),.015f,.10f,.014f,Ochre);
                Box(foot+new V(k*.132f,.079f,-.132f),.027f,.017f,.027f,Zinc);
            }
        }

        void Coping(V p,int type,float w,float d)
        {
            // Keep the actual stop line, landing stripe and range decal above these inlays.
            int bays=type==0?3:4;
            float span=(w*2-.34f)/bays;
            for(int side=-1;side<=1;side+=2)
            {
                for(int j=0;j<bays;j++)
                {
                    V q=p+new V((j-(bays-1)*.5f)*span,-.167f,side*(d+.038f));
                    // Fade the underside of the folded sheet into the dark web.
                    // Only the existing coping receives this vertex gradient.
                    int start=points.Count;
                    Box(q,span-.018f,.286f,.13f,j%2==0?0x717d7f:0x7a8383);
                    for(int k=start;k<points.Count;k++)
                        if(points[k].y<q.y) paint[k]=new Color32(35,47,53,0);
                    Box(q+Y*.119f+Z*(side*.067f),span-.027f,.029f,.014f,Chrome);
                    Box(q-Y*.106f+Z*(side*.067f),span-.026f,.019f,.012f,Joint);
                    Box(q-Y*.138f+Z*(side*.064f),span-.042f,.022f,.076f,0x1d2c35);
                    if(j+1<bays)
                    {
                        V seam=q+X*(span*.5f)+Z*(side*.078f);
                        Box(seam,.102f,.234f,.036f,0x303e46);
                        Box(seam+Y*.057f+Z*(side*.022f),.042f,.042f,.018f,Zinc);
                    }
                    for(int t=-1;t<=1;t+=2)
                        Box(q+new V(t*(span*.5f-.11f),0,side*.069f),.038f,.038f,.014f,Iron);
                }
                float lane=type==0?1.58f:2.04f;
                int end=type==0?1:-1;
                V lamp=p+new V(side*lane,0,end*(d-.47f));
                ThresholdLamp(lamp);
                float run=type==0?3.32f:1.36f;
                Box(lamp+Y*.004f-Z*(end*run*.5f),.054f,.005f,run,0xd57a35);
                for(int j=0;j<(type==0?5:2);j++)
                    Box(lamp+new V(-side*.082f,.004f,-end*(.39f+j*.62f)),.025f,.005f,.39f,0xdec08a);
                for(int j=0;j<3;j++)
                {
                    V q=p+new V(side*(w-.44f),.003f,(j-1)*1.55f);
                    Box(q,.17f,.004f,.064f,Tar);
                    Box(q+Y*.003f,.12f,.002f,.025f,Zinc);
                }
            }
        }

        void Roof(V p,int type,bool sign)
        {
            float w=type==0?2.5f:3, d=type==2?3.5f:w;
            int accent=type==0?Ochre:type==1?Moss:Chrome;
            int skin=type==0?Slate:type==1?Zinc:Iron;
            float lip=.53f+.13f*type;
            Box(p-Y*(lip*.5f+.045f),2*w+.15f,lip,2*d+.15f,Joint);
            Box(p-Y*(lip-.04f),2*w+.22f,.068f,2*d+.22f,skin);
            Box(p-Y*(lip+.12f),2*w-.18f,.25f,2*d-.18f,Tar);
            Coping(p,type,w,d);
            // Records has no V7 deck. Broad panels with recessed joints and steel seats.
            if(type==2)
            {
                Box(p+Y*.001f,2*w,.002f,2*d,Joint);
                for(int x=-1;x<=1;x++) for(int z=0;z<4;z++)
                    Box(p+new V(x*1.9f,.003f,(z-1.5f)*1.685f),1.884f,.003f,1.67f,
                        (x+z)%2==0?0x818987:0x7c8685);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Corner(p,s,-1,w,d,type,accent);
                Corner(p,s,1,w,d,type,accent);
                Box(p+X*(s*(w-.145f))+Y*.004f,.27f,.008f,2*d,Tar);
                Box(p+X*(s*(w-.305f))+Y*.005f,.036f,.009f,2*d,accent);
                Box(p+Z*(s*(d-.072f))+Y*.004f,2*w,.008f,.136f,Tar);
                Box(p+X*(s*w)-Y*.022f,.09f,.055f,2*d,Chrome);
                Box(p+Z*(s*d)-Y*.025f,2*w,.056f,.09f,Zinc);
                for(int j=-2;j<=2;j++)
                {
                    Box(p+new V(s*(w+.084f),-lip*.48f,j*d*.36f),.032f,.095f,.56f,j==0?Pearl:Iron);
                    Box(p+new V(j*w*.36f,-lip*.56f,s*(d+.084f)),.48f,.075f,.028f,j%2==0?Pearl:Iron);
                }
                for(int j=0;j<8;j++)
                    Box(p+new V(s*(w-.138f),.009f,(j-3.5f)*.081f),.19f,.004f,.024f,Zinc);
            }
            if(type==0)
            {
                // Duct with twin louvres.
                V q=p-X*(w-.19f);
                Box(q+Y*.24f,.49f,.48f,1.27f,Iron);
                Box(q+Y*.49f,.53f,.05f,1.3f,Zinc);
                for(int j=0;j<12;j++)
                    Box(q+new V(.25f,.24f,(j-5.5f)*.095f),.049f,.29f,.044f,Tar);
            }
            else if(type==1)
            {
                // Fit the cabinet between the west stair opening and the north rail.
                V q=p-X*(w-.12f)+Z*1.03f;
                Box(q+Y*.35f,.46f,.7f,.93f,Joint);
                for(int j=-1;j<=1;j++)
                {
                    Box(q+new V(.235f,.35f,j*.29f),.026f,.55f,.241f,Moss);
                    Box(q+new V(.255f,.54f,j*.29f),.02f,.041f,.14f,Pearl);
                }
                RelayHousing(q);
            }
            else
            {
                V q=p+X*(w-.17f);
                for(int j=-1;j<=1;j++)
                {
                    V m=q+Z*(j*.51f);
                    Box(m+Y*.37f,.5f,.74f,.48f,Iron);
                    Box(m+Y*.76f,.55f,.05f,.49f,Chrome);
                    for(int k=0;k<7;k++) Box(m+new V(-.26f,.12f+k*.075f,0),.045f,.041f,.39f,Joint);
                }
            }
            // The relay louvers must move with the shifted cabinet. Keep the stair throat clear.
            if(type!=1) Plant(p,type,w);
            if(type!=0 && sign)
            {
                float x=type==1?-1.65f:1.9f;
                Box(p+new V(x,.7f,d-.38f),.08f,1.42f,.08f,Iron);
            }
            Box(p-Y*21,2*w-.65f,41,2*d-.65f,Glass);
            for(int side=0;side<4;side++)
            {
                bool across=side<2;
                V outwards=(across?Z:X)*(side%2==0?1:-1);
                V along=across?X:Z;
                float half=across?w:d;
                V face=p+outwards*(across?d:w);
                for(int floor=0;floor<12;floor++)
                {
                    V o=face-Y*(1.15f+3.4f*floor);
                    Box(o-outwards*.14f,across?2*half:.43f,1.08f,across?.43f:2*half,skin);
                    Box(o-Y*.6f,across?2*half:.47f,.11f,across?.47f:2*half,Iron);
                    for(int bay=-2;bay<=2;bay++)
                    {
                        V q=o+along*(bay*half*.36f)-Y*2.05f;
                        Box(q-outwards*.085f,across?.129f:.36f,2.8f,across?.36f:.129f,Iron);
                        if(bay==2)continue;
                        V glass=q+along*(half*.18f)-outwards*.286f;
                        if(floor<4) Sash(glass+outwards*.103f,outwards,half*.305f,1.64f,(floor+side+bay)%5==0);
                        int pane=(floor*7+bay+side*3+type)%9==1?Pearl:Glass;
                        Box(glass,across?half*.31f:.1f,1.64f,across?.1f:half*.31f,pane);
                    }
                    if(floor==0 || floor==2)
                        Vent(o+outwards*.025f+along*(half*(floor==0?.69f:-.69f))-Y*.19f,outwards,.93f,.39f);
                    Box(o-Y*2.87f,across?2*half:.51f,.13f,across?.51f:2*half,Slate);
                }
            }
        }

        void Walkway(V a,V b)
        {
            float span=b.x-a.x;
            V mid=(a+b)*.5f;
            Box(mid,span,.45f,1.95f,Joint);
            Box(mid+Y*2.32f,span,.2f,2.05f,Zinc);
            Box(mid+Y*1.2f,span,1.92f,.96f,Glass);
            for(int s=-1;s<=1;s+=2)
            {
                V edge=mid+Z*(s*.91f);
                Box(edge+Y*.6f,span,.76f,.11f,Iron);
                Box(edge+Y*2.17f,span,.09f,.13f,Pearl);
                for(int j=0;j<=9;j++)
                    Box(edge+X*(span*(j/9f-.5f))+Y*1.22f,.12f,2.16f,.16f,Slate);
            }
            for(int j=0;j<4;j++)
            {
                V prev=a-Y*.18f+Z*(.25f*j);
                for(int k=1;k<=20;k++)
                {
                    float f=k*.05f;
                    V next=a+X*(f*span)-Y*(.18f+(7+j*2)*f*(1-f))+Z*(.25f*j);
                    Slab(prev,next,next+Y*.092f,prev+Y*.092f,Z*.08f,Ink);
                    prev=next;
                }
            }
        }

        // The two roads run through the voids underneath the flight paths.
        void Street(float z,float y,float width)
        {
            V p=new V(0,y,z);
            Box(p-Y*2.92f,2*width,6.1f,7,Tar);
            for(int j=-9;j<=9;j++)
            {
                V q=p+X*(width*j*.1f);
                Box(q+Y*.145f,1.12f,.025f,.105f,Chrome);
                if(j%3!=0) continue;
                for(int s=-1;s<=1;s+=2)
                {
                    V post=q+Z*(s*3.09f);
                    Box(post+Y*1.84f,.11f,3.6f,.11f,Iron);
                    Box(post+Y*.49f,.29f,.79f,.29f,Joint);
                    Box(post+Y*3.6f-Z*(s*.45f),.155f,.14f,1.04f,Iron);
                    Box(post+Y*3.58f-Z*(s*.92f),.44f,.19f,.68f,Gold);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                Box(p+new V(0,.18f,s*2.86f),width*2,.09f,.13f,Ochre);
                Box(p+new V(0,.2f,s*3.3f),width*2,.21f,.73f,Slate);
                for(int j=-4;j<=4;j++)
                    Box(p+new V(4*s,.15f,j*.59f),1.62f,.03f,.29f,Stone);
            }
        }

        void Backdrop(int s)
        {
            // Wrap the approach and both ends of the canyon when looking back.
            for(int i=0;i<8;i++)
            {
                float x=s*(i<4?14+i*3:6+13*(i-4));
                float z=i<4? -3-i*12:-49;
                float top=R(9,45);
                V o=new V(x,top,z);
                Box(o-Y*50,10,100,11,Iron);
                Box(o+new V(-s*3, -44,4),3,94,4,Joint);
                Box(o+new V(-s*4.95f,-44,2),.55f,88,2,Zinc);
                for(int floor=0;floor<24;floor++)
                {
                    V f=o-Y*(floor*3.5f+1.2f);
                    Box(f,10.6f,.27f,11.6f,Joint);
                    Box(f+new V(-s*5.01f,-1.58f,-1.9f),.19f,1.5f,5,Ink);
                    Box(f+new V(s*.6f,-1.58f,5.51f),6.7f,1.5f,.14f,Ink);
                    if(floor%3==i%3)
                    {
                        Box(f+new V(-s*5.12f,-1.32f,-2),.09f,.23f,2,Pearl);
                        Box(f+new V(s*.6f,-1.45f,5.61f),2,.24f,.11f,Pearl);
                    }
                }
                for(int k=-2;k<=2;k++)
                    Box(o+new V(k*1.96f,-42,5.68f),.22f,86,.48f,Slate);
            }
        }

        void Undercroft()
        {
            for(int j=0;j<11;j++)
            {
                V f=new V(0,-.2f-j*3.5f,-14);
                Box(f,12.55f,.28f,10.53f,Joint);
                for(int s=-1;s<=1;s+=2)
                {
                    V end=f+new V(s*3.82f,-1.1f,5.04f);
                    Box(end,3.92f,1.33f,.14f,Glass);
                    Box(end+Y*.32f,3.39f,.11f,.19f,j%4==0?Pearl:Iron);
                    Box(f+new V(s*6,-1.1f,0),.22f,1.46f,9.36f,Ink);
                    Box(f+new V(s*1.6f,-1.1f,7.21f),.17f,1.46f,4,Iron);
                    for(int k=0;k<4;k++)
                        Box(f+new V(s*6.13f,-1.8f,k*2.7f-4),.28f,3.61f,.23f,Zinc);
                }
            }
        }

        void Bundle(V a,V b)
        {
            V normal=V.Cross(Y,b-a).normalized;
            for(int j=0;j<3;j++)
            {
                V prev=a+normal*(j*.15f);
                for(int k=1;k<=30;k++)
                {
                    float t=k/30f;
                    V q=a+(b-a)*t+normal*(j*.15f)-Y*((7+2.8f*j)*t*(1-t));
                    Slab(prev,q,q+Y*.049f,prev+Y*.049f,-normal*.053f,Ink);
                    prev=q;
                }
            }
        }

        internal void Blocks(V[] sites,Action<string,VistaGeometry> emit,bool signs=true)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Arcade(side);
                Flush(side<0?"West arcade":"East arcade",emit);
            }
            string[] labels={"TRAINING","RELAY","RECORDS"};
            for(int i=0;i<3;i++)
            {
                Roof(sites[i],i,signs);
                Flush(labels[i],emit);
            }
            for(int s=-1;s<=1;s+=2)
            {
                V lift=new V(s*20,-24,sites[2].z);
                Box(lift,5.6f,42,5.5f,Joint);
                Box(lift+new V(-s*2.8f,0,0),.32f,43,3.3f,Glass);
                for(int k=0;k<10;k++)
                {
                    V sill=lift+Y*(20-k*3.8f);
                    Box(sill,6.15f,.19f,6,Slate);
                    Box(sill+new V(-s*3,-.45f,0),.13f,.1f,2.75f,Pearl);
                }
            }
            Walkway(sites[0]+new V(2.36f,-14,0),new V(10,sites[0].y-14,sites[0].z));
            Walkway(new V(-13,sites[1].y-11,sites[1].z),sites[1]+new V(-2.76f,-11,0));
            Walkway(sites[2]+new V(2.76f,-16,0),new V(21,sites[2].y-16,sites[2].z));
            Walkway(new V(-18,-22,sites[2].z),sites[2]+new V(-2.8f,-22,0));
            Bundle(sites[0]+new V(-1.9f,-6,2.37f),sites[1]+new V(-2.12f,-6,-2.88f));
            Bundle(sites[1]+new V(2.55f,-5.32f,2.94f),sites[2]+new V(2.06f,-5.32f,-3.42f));
            Undercroft();
            Street((sites[0].z+sites[1].z)*.5f,-34,31);
            Street((sites[1].z+sites[2].z)*.5f,-37,35);
            Box(new V(0,-39.4f,5),86,.6f,95,Ink);
            Box(new V(0,-20,-14),12,43,10,Iron);
            Box(new V(0,-20,-6.75f),3.17f,43,4.5f,Joint);
            Box(new V(0,-20,-20.75f),4.35f,43,3.6f,Slate);
            Flush("Street | service bridges",emit);
            for(int s=-1;s<=1;s+=2)
            {
                Backdrop(s);
                Flush(s<0?"West return":"East return",emit);
            }
        }
    }
}
