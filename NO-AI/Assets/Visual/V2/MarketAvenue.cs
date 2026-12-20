using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        // Yaw the rim toward the crossing, leaving the beacon on the flight bearing.
        internal static readonly Vector4 RingBasis = new Vector4(.8660254f,.5f,1f/1.245f,1);
        internal static V ForestArc(V p)
        {
            V d=(p-focus)/RingBasis.z;
            return focus+new V(d.x*RingBasis.x+d.z*RingBasis.y,d.y,d.z*RingBasis.x-d.x*RingBasis.y);
        }

        internal readonly List<Vector4> walkCycle = new List<Vector4>();
        const int Amber=unchecked((int)0xffffd896);
        const int Bark=0x30383a, Asphalt=0x36454c;

        // Polygonal tapered limbs. Ends terminate inside adjoining branches or clothing.
        void Spar(V a,V b,float r,float tip,int tint,int sides=5)
        {
            V axis=(b-a).normalized;
            V u=V.Cross(axis,Math.Abs(axis.y)>.94f?Z:Y).normalized;
            V v=V.Cross(axis,u);
            V last=u;
            for(int k=1;k<=sides;k++)
            {
                V ray=Ray(Turn*k/sides);
                V next=ray.x*u+ray.y*v;
                Face(a+r*last,a+r*next,b+tip*next,b+tip*last,tint);
                last=next;
            }
        }

        void WinterTree(V foot,float h)
        {
            V trunk=foot;
            float angle=R(0,Turn);
            for(int i=0;i<5;i++)
            {
                V fork=trunk+new V(R(-.043f,.043f),i==0?.36f:.16f,R(-.035f,.035f))*h;
                Spar(trunk,fork,.034f*h*(5-i)/5,.028f*h*(5-i)/5,Bark,6);
                for(int k=0;k<2;k++)
                {
                    angle+=R(1.98f,2.86f);
                    V ray=Ray(angle),outward=new V(ray.x,0,ray.y);
                    V elbow=fork+(.14f*Y+outward*R(.09f,.22f))*h;
                    Spar(fork,elbow,.013f*h,.007f*h,Bark);
                    for(int j=-1;j<=1;j++)
                    {
                        V twig=elbow+(outward*R(.025f,.14f)+Y*R(.08f,.22f)+V.Cross(Y,outward)*(.105f*j))*h;
                        Spar(elbow,twig,.007f*h,.0017f*h,Bark,3);
                        Spar(V.Lerp(elbow,twig,.6f),twig+(Y*.08f-outward*.061f)*h,.0038f*h,.001f*h,Iron,3);
                    }
                }
                trunk=fork;
            }
        }

        void Pier(V top,float span)
        {
            Box(top-Y*.24f,span,.48f,1.63f,Iron);
            Box(top-Y*.68f,span*.74f,.48f,1.31f,Joint);
            for(int s=-1;s<=1;s+=2)
            {
                V post=top+s*X*(span*.233f);
                Box(post-Y*28,1.06f,55,1.18f,Plaster);
                Box(post-Y*28-Z*.6f,.53f,55,.09f,Joint);
                Spar(post-Y*3,top+X*(s*span*.45f)-Y*.39f,.37f,.46f,Iron,4);
            }
        }

        // Narrow ceramic insulators at both ends of each sagging utility span.
        void StreetWires(V seam)
        {
            for(int i=0;i<2;i++)
            {
                V a=seam+new V(-4.79f,8.24f+i*.63f,26.5f+i*24.2f);
                V b=a+new V(9.58f,-.41f,3.4f);
                V lateral=V.Cross(Y,b-a).normalized;
                for(int side=0;side<2;side++)
                {
                    V end=side==0?a:b;
                    V foot=new V(end.x,seam.y+.13f,end.z);
                    Spar(foot,end,.121f,.071f,Joint,7);
                    Box(foot+Y*.45f,.32f,.9f,.32f,Iron);
                    Box(foot+Y*.937f,.35f,.101f,.35f,Rust);
                    Box(end-Y*.112f+lateral*.15f,.53f,.099f,.93f,Iron);
                    for(int j=0;j<3;j++)
                    {
                        V contact=end+lateral*(j*.15f);
                        Box(contact-Y*.026f,.093f,.161f,.093f,Stone);
                        Box(contact+Y*.028f,.126f,.048f,.126f,Joint);
                    }
                    Box(end-Y*.72f,.28f,.34f,.28f,Pine);
                    Box(end-Y*.86f-Z*.155f,.16f,.061f,.051f,Amber);
                }
                Bundle(a,b);
            }
        }

        internal void Avenue(V seam,float width,float length,float boundary,Action<string,VistaGeometry> emit)
        {
            // The north approach has its own physical mesh. Fill only underneath it.
            Box(seam-Z*(length*.5f)-Y*.61f,width-.13f,.54f,length,Joint);
            Pier(seam-Z*(length-.9f)-Y*.8f,width);
            Pier(seam-Z*.74f-Y*.8f,width);
            V gate=new V(seam.x,seam.y,boundary);
            for(int j=-2;j<=2;j++)
            {
                V pin=gate+X*(j*(width-.2f)/4);
                Box(pin+Y*.69f,.115f,1.38f,.13f,Joint);
                Box(pin+Y*.095f,.24f,.19f,.25f,Iron);
                Box(pin+Y*1.25f,.136f,.115f,.15f,0xac7341);
                if(Math.Abs(j)==2)
                {
                    Box(pin+Y*1.44f,.14f,.19f,.14f,Amber);
                    Box(pin+Y*1.56f,.18f,.05f,.18f,Ink);
                }
            }
            for(int i=0;i<3;i++)
                Box(gate+Y*(.32f+i*.405f),width,.073f,.096f,i==2?Zinc:Iron);
            for(int s=-1;s<=1;s+=2)
            {
                V edge=seam+X*(s*(width*.5f-.08f));
                Box(edge-Z*(length*.5f)-Y*.36f,.23f,.26f,length,Iron);
                Box(edge-Z*(length*.5f)-Y*.71f,.19f,.11f,length,Zinc);
                for(int j=0;j<6;j++)
                    Box(edge-Z*(j*1.15f+.42f)-Y*.55f,.24f,.66f,.12f,Joint);
            }
            // Continuous structural deck. A raised planted verge frames the existing road width.
            const float run=106;
            V mid=seam+Z*(run*.5f);
            Box(mid-Y*.53f,10.2f,.74f,run,Joint);
            Box(mid-Y*.087f,width,.174f,run,Asphalt);
            for(int j=0;j<9;j++) Pier(seam+Z*(6+j*12)-Y*.9f,10);
            for(int s=-1;s<=1;s+=2)
            {
                V shoulder=mid+X*(s*4.05f);
                Box(shoulder,2.2f,.27f,run,0x465550);
                Box(shoulder+X*(s*1.03f)+Y*.21f,.24f,.62f,run,Iron);
                Box(shoulder+X*(s*1.03f)+Y*.88f,.09f,.08f,run,Zinc);
                Box(mid+X*(s*2.85f)+Y*.009f,.079f,.016f,run,0x909588);
                for(int j=0;j<35;j++)
                    Box(shoulder+X*(s*1.03f)+Z*(j*3-52)+Y*.64f,.09f,.54f,.09f,Joint);
                for(int j=0;j<17;j++)
                {
                    V post=seam+new V(s*3.22f,.135f,j*6.1f+1.13f);
                    Box(post+Y*.57f,.14f,1.14f,.14f,Joint);
                    Box(post+Y*1.22f,.144f,.32f,.144f,j%4==0?Amber:Gold);
                    Box(post+Y*1.4f,.19f,.05f,.19f,Iron);
                    Box(post-Y*.043f-X*(s*.159f)+Z*1.52f,.29f,.105f,5.28f,Slate);
                }
            }
            for(int j=0;j<22;j++) Box(seam+Z*(j*4.65f+1.8f)+Y*.009f,.096f,.017f,1.51f,0x93896f);
            StreetWires(seam);
            Flush("North | deck and trestles",emit);

            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<14;j++)
                {
                    V foot=seam+new V(s*R(3.96f,4.53f),.12f,3.9f+j*7.34f+R(-1.32f,1.32f));
                    WinterTree(foot,R(4.55f,7.55f));
                    for(int k=0;k<25;k++)
                    {
                        V grass=foot+new V(R(-.55f,.55f),.01f,R(-2.28f,2.28f));
                        V end=grass+new V(R(-.23f,.23f),R(.16f,.63f),R(-.19f,.19f));
                        Spar(grass,end,.052f,.007f,k%3==0?0x787452:0x59624e,3);
                    }
                }
                Flush(s<0?"North | west grove":"North | east grove",emit);
            }
            for(int s=-1;s<=1;s+=2)
                for(int i=0;i<32;i++)
                {
                    float phase=(i+.5f)*1.875f+R(-.42f,.42f);
                    Walker(seam+new V(s*R(.74f,2.18f),.012f,3.4f+phase),phase,R(.88f,1.1f));
                }
            Flush("North | procession",emit);
            walkCycle.Clear();
        }

        void Walker(V foot,float phase,float h)
        {
            int coat=rng.Next(5)==0?0x554944:rng.Next(4)==0?0x3c5057:0x253039;
            float hem=R(.49f,.84f);
            V hip=foot+Y*(.87f*h);
            V neck=foot+Y*(1.42f*h)+Z*.05f;
            Spar(foot+Y*(hem*h),hip,.214f*h,.176f*h,coat,8);
            Spar(hip,neck,.176f*h,.211f*h,coat,8);
            Spar(neck,neck+Y*(.09f*h),.211f*h,.096f*h,coat,8);
            Spar(neck+Y*(.07f*h),neck+Y*(.23f*h),.1f*h,.121f*h,Ink,8);
            Spar(neck+Y*(.23f*h),neck+Y*(.30f*h),.121f*h,.003f*h,Ink,8);
            if (phase%4.6f>3.22f)
            {
                V scarf=neck+Y*(.062f*h);
                Spar(scarf-Y*.054f,scarf+Y*.054f,.166f*h,.149f*h,0x796452,8);
                Box(scarf-new V(.093f,.203f,.183f)*h,.084f*h,.37f*h,.047f*h,0x655944);
            }
            if(rng.Next(3)==0) Box(neck-Y*(.21f*h)-Z*.19f,.284f*h,.35f*h,.166f*h,0x473f36);
            TagWalk(phase,h,0,foot.y);
            for(int s=-1;s<=1;s+=2)
            {
                V ankle=foot+new V(s*.105f,.058f,0)*h;
                V knee=ankle+new V(0,.37f,.02f)*h;
                Spar(ankle,knee+Y*.016f,.06f*h,.071f*h,Ink);
                Spar(knee,hip+X*(s*.094f*h),.074f*h,.092f*h,Ink);
                Box(ankle+Z*(.04f*h),.126f*h,.109f*h,.23f*h,Ink);
                TagWalk(phase,h,s,foot.y);
                V hand=hip+X*(s*.244f*h)-Y*.066f;
                V elbow=hand+new V(s*.009f,.28f,-.048f)*h;
                Spar(neck+X*(s*.18f*h)-Y*.052f,elbow-Y*.016f,.084f*h,.067f*h,coat);
                Spar(elbow,hand,.068f*h,.056f*h,coat);
                Spar(hand,hand-Y*(.082f*h),.054f*h,.038f*h,Ink);
                TagWalk(phase,h,s*2,foot.y);
            }
            // Low-profile pools of contact shade that travel with the feet.
            Tube(foot-Y*.006f,foot-Y*.003f,X*1.14f,-Z,.26f*h,0x2b3940);
            Tube(foot-Y*.002f,foot,X,-Z*.8f,.199f*h,0x1f2a32);
            TagWalk(phase,h,3,foot.y);
        }

        void TagWalk(float phase,float height,float bone,float ground)
        {
            Vector4 tag=new Vector4(phase,height,bone,ground);
            while(walkCycle.Count<points.Count)walkCycle.Add(tag);
        }
    }
}
