using System;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        internal const float RingScale=.707f;
        internal static readonly Vector4 RingBasis = new Vector4(1,0,1f/RingScale,1);
        internal static V NorthBeacon(V seam) => seam + new V(0,18,65.58f);
        internal static V ForestArc(V p) => focus + (p-focus)*RingScale;

        internal readonly List<Vector4> walkCycle = new List<Vector4>();
        internal readonly List<Vector4> tracks=new List<Vector4>(64);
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

        void ServiceSpan(V start,V end,int span,int side)
        {
            for(int line=0;line<3;line++)
            {
                V a=start+X*(line*.15f),b=end+X*(line*.15f);
                V previous=a;
                float sag=1.41f+.524f*line+.19f*((span+side+line+2)%3);
                float thick=line==0?.034f:line==1?.023f:.016f;
                for(int j=1;j<=21;j++)
                {
                    float t=j/21f;
                    float drop=4*t*(1-t);
                    V next=V.Lerp(a,b,t)-Y*(drop*sag)+X*(drop*side*(line*.081f+.036f));
                    Spar(previous,next,thick,thick,WireBlack,4);
                    if(line==0 && (j==3 || j==17))
                        Spar(V.Lerp(previous,next,.42f),V.Lerp(previous,next,.71f),.062f,.062f,Iron,5);
                    previous=next;
                }
            }
        }

        // Each side has its own feeder. Keep the aperture and the lens clear of wires.
        void StreetWires(V seam)
        {
            for(int side=-1;side<=1;side+=2)
            {
                V previous=V.zero;
                for(int i=0;i<4;i++)
                {
                    V end=seam+new V(5.18f*side,7.84f+i*.62f,4.66f+14.68f*i+side*.49f);
                    V foot=new V(end.x,seam.y+.13f,end.z);
                    Spar(foot,end,.096f,.063f,0x223137,7);
                    Box(foot+Y*.33f,.216f,.66f,.216f,Iron);
                    Box(foot+Y*.69f,.24f,.079f,.24f,Rust);
                    Box(end-Y*.112f+X*.15f,.92f,.099f,.16f,Joint);
                    for(int j=0;j<3;j++)
                    {
                        V contact=end+X*(j*.15f);
                        Box(contact-Y*.026f,.093f,.161f,.093f,Stone);
                        Box(contact+Y*.028f,.126f,.048f,.126f,Ink);
                    }
                    Spar(end-Y*.59f,end-X*.241f-Y*.111f,.034f,.028f,Iron);
                    Spar(end-Y*.59f,end+X*.467f-Y*.111f,.034f,.028f,Iron);
                    if(i>0) ServiceSpan(previous,end,i,side);
                    previous=end;
                }
            }
        }

        void Closure(V centre,float width)
        {
            // Match the thin reflective stripe on the two existing lines of roadside lights.
            V prev=V.zero;
            for(int j=0;j<=3;j++)
            {
                V post=centre+X*((j/3f-.5f)*(width-.26f));
                float h=j==0||j==3?.864f:.628f;
                Box(post+Y*.052f,.19f,.104f,.19f,Ink);
                Box(post+Y*(h*.5f),.117f,h,.117f,Joint);
                Box(post+Y*(h-.087f),.13f,.048f,.13f,0x69beba98);
                Box(post+Y*(h-.235f),.129f,.076f,.129f,0x983d2a);
                Box(post+Y*h,.142f,.034f,.142f,Iron);
                Box(post+Y*.134f,.149f,.074f,.15f,Hematite);
                V eye=post+Y*(h-.16f);
                if(j>0)
                {
                    V last=prev;
                    for(int k=1;k<=12;k++)
                    {
                        float t=k/12f;
                        V next=V.Lerp(prev,eye,t)-Y*(.53f*t*(1-t));
                        Spar(last,next,.024f,.024f,k==5||k==7?Ochre:k==6?Stone:Ink,5);
                        last=next;
                    }
                }
                prev=eye;
            }
            for(int j=0;j<12;j++)
                Box(centre+X*((j-5.5f)*.48f)+Y*.009f-Z*.158f,.355f,.014f,.075f,j%4==1?0x85744d:0xb29b63);
        }

        internal void Avenue(V seam,float width,float length,float boundary,Action<string,VistaGeometry> emit)
        {
            // The gameplay street and promenade meet the boulevard at a shared world-space edge.
            tracks.Clear();
            Closure(new V(seam.x,seam.y,boundary),width);
            StreetWires(seam);
            AvenueGround(seam,width,length,emit);
            StreetHouses(seam,emit);

            for(int s=-1;s<=1;s+=2)
            {
                for(int j=0;j<14;j++)
                {
                    float station=3.9f+j*7.34f+R(-.45f,.45f);
                    V foot=seam+new V(s*R(3.95f,4.35f),.112f,station);
                    WinterTree(foot,R(4.45f,6.66f)*(j<=1?1:.79f));
                    for(int k=0;k<5;k++)
                    {
                        float a=Turn*.2f*k+j*.747f;
                        V ray=Ray(a),dir=X*ray.x+Z*ray.y;
                        Spar(foot+Y*.31f,foot+dir*(.298f+.033f*k)+Y*.005f,.088f,.019f,0x33332b,5);
                    }
                    // Irregular fallen leaves cling to the downstream lip of each planter.
                    for(int k=0;k<(j<5?23:7);k++)
                    {
                        float a=2.81f*k+.34f*j;
                        V ray=Ray(a),dir=X*ray.x+Z*ray.y;
                        V leaf=foot+new V((k%3==0?.54f:-.49f)*ray.x,.024f,ray.y*(.11f+.061f*k));
                        V along=dir*(.038f+.005f*(k%6));
                        V cross=V.Cross(Y,dir)*.028f;
                        Face(leaf-along,leaf-cross,leaf+along+Y*.023f,leaf+cross,k%4==1?0x98713c:0x6b5b37);
                    }
                    for(int k=0;k<42;k++)
                    {
                        V grass=foot+new V(R(-.41f,.41f)-s*.045f,.013f,R(-1.28f,1.28f));
                        V end=grass+new V(R(-.23f,.23f),R(.11f,.64f),R(-.19f,.19f));
                        Spar(grass,end,.024f,.001f,k%3==0?0x766f51:0x4b5546,3);
                    }
                }
                Flush(s<0?"North | west grove":"North | east grove",emit,Part.Grove);
            }
            for(int s=-1;s<=1;s+=2)
                for(int i=0;i<32;i++)
                {
                    float phase=i==0 ? .31f+.082f*s : i*1.875f+R(-.18f,.4f);
                    float lane=(i%2==0 ? 2.29f:1.42f)+R(-.123f,.123f);
                    Walker(seam+new V(s*lane,.002f,.28f+phase),phase,R(1.12f,1.254f));
                }
            Flush("North | procession",emit,Part.Crowd);
            walkCycle.Clear();
        }

        void Walker(V foot,float phase,float h)
        {
            int coat=rng.Next(5)==0?0x3b4445:rng.Next(4)==0?0x364954:0x202e37;
            float hem=R(.46f,.647f);
            V hip=foot+Y*(.87f*h);
            V neck=foot+Y*(1.42f*h)+Z*.05f;
            Spar(foot+Y*(hem*h),hip,.252f*h,.174f*h,coat,10);
            Spar(foot+Y*(hem*h),foot+Y*((hem+.028f)*h),.254f*h,.247f*h,Ink,10);
            Spar(hip-Y*.01f,hip+Y*.067f,.181f*h,.187f*h,Ink,8);
            Spar(hip,neck,.176f*h,.211f*h,coat,8);
            Spar(neck,neck+Y*(.09f*h),.211f*h,.096f*h,coat,8);
            Spar(neck+Y*(.07f*h),neck+Y*(.23f*h),.1f*h,.12f*h,Ink,8);
            Spar(neck+Y*(.22f*h),neck+Y*(.279f*h),.122f*h,.087f*h,Ink,8);
            Spar(neck+Y*(.278f*h),neck+Y*(.309f*h),.087f*h,.003f*h,Ink,8);
            if (phase%4.6f>3.22f)
            {
                V scarf=neck+Y*(.062f*h);
                Spar(scarf-Y*.054f,scarf+Y*.054f,.166f*h,.149f*h,0x796452,8);
                Box(scarf-new V(.093f,.203f,.183f)*h,.084f*h,.37f*h,.047f*h,0x655944);
            }
            if(rng.Next(5)==0)
            {
                Box(neck-Y*(.213f*h)-Z*(.187f*h),.242f*h,.285f*h,.133f*h,0x2b353a);
                Box(neck-Y*(.105f*h)-Z*(.244f*h),.255f*h,.104f*h,.041f*h,0x384246);
            }
            TagWalk(phase,h,0,foot.y);
            for(int s=-1;s<=1;s+=2)
            {
                V ankle=foot+new V(s*.105f,.058f,0)*h;
                V knee=ankle+new V(0,.37f,.02f)*h;
                Spar(ankle,knee+Y*.016f,.06f*h,.071f*h,Ink);
                Spar(knee,hip+X*(s*.094f*h),.074f*h,.092f*h,Ink);
                Box(ankle+Z*(.024f*h)+Y*(.011f*h),.119f*h,.101f*h,.209f*h,Ink);
                Box(ankle+Z*(.049f*h)-Y*(.043f*h),.132f*h,.03f*h,.249f*h,0x111b20);
                Box(ankle+Z*(.121f*h)-Y*(.012f*h),.119f*h,.057f*h,.096f*h,Ink);
                TagWalk(phase,h,s,foot.y);
                V hand=hip+X*(s*.244f*h)-Y*.066f;
                V elbow=hand+new V(s*.009f,.28f,-.048f)*h;
                Spar(neck+X*(s*.18f*h)-Y*.052f,elbow-Y*.016f,.084f*h,.067f*h,coat);
                Spar(elbow,hand,.068f*h,.056f*h,coat);
                Spar(hand,hand-Y*(.082f*h),.054f*h,.038f*h,Ink);
                TagWalk(phase,h,s*2,foot.y);
            }
            tracks.Add(new Vector4(foot.x,foot.z,phase,h));
        }

        void TagWalk(float phase,float height,float bone,float ground)
        {
            Vector4 tag=new Vector4(phase,height,bone,ground);
            while(walkCycle.Count<points.Count)walkCycle.Add(tag);
        }
    }
}
