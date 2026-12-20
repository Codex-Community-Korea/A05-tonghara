using System;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        const int Rust=0x845e45, Patina=0x456362, Putty=0x988f7e;
        // All facade dimensions are in wall coordinates, with the normal facing the viewer.
        void Panel(V center,V n,float width,float height,float depth,int c)
        {
            if(n.x==0) Box(center,width,height,depth,c);
            else Box(center,depth,height,width,c);
        }

        void Sash(V q,V n,float width,float height,bool blinds)
        {
            V u=V.Cross(Y,n);
            for(int s=-1;s<=1;s+=2)
            {
                Panel(q+u*(s*width*.5f),n,.052f,height+.06f,.156f,Joint);
                Panel(q+Y*(s*height*.5f),n,width+.11f,.066f,s<0?.27f:.145f,s<0?Zinc:Iron);
            }
            Panel(q+n*.021f+Y*(height*.24f),n,width,.045f,.092f,Slate);
            Panel(q+n*.013f+u*(width*.113f),n,.038f,height,.092f,Iron);
            if(blinds)
                for(int k=0;k<5;k++)
                    Panel(q+n*.018f+Y*(height*(.15f-k*.077f)),n,width*.95f,.048f,.073f,Putty);
        }

        void Portal(V foot,V n,int trim)
        {
            V u=V.Cross(Y,n);
            Panel(foot+Y*1.31f,n,2.43f,2.62f,.36f,Joint);
            Panel(foot+Y*1.23f+n*.19f,n,2.12f,2.46f,.05f,Ink);
            for(int s=-1;s<=1;s+=2)
            {
                V door=foot+u*(s*.488f)+n*.238f;
                Panel(door+Y*1.14f,n,.94f,2.28f,.064f,trim);
                Panel(door+Y*1.53f+n*.041f,n,.73f,1.09f,.04f,Ink);
                Panel(door+Y*1.53f+n*.066f,n,.64f,.99f,.02f,0x33464b);
                Panel(door+Y*1.78f+n*.087f,n,.72f,.043f,.043f,Iron);
                Panel(door+Y*.29f+n*.052f,n,.89f,.35f,.055f,Iron);
                Panel(door+Y*1.05f-u*(s*.36f)+n*.107f,n,.039f,.53f,.05f,Chrome);
                Panel(foot+u*(1.15f*s)+Y*1.27f+n*.26f,n,.16f,2.6f,.58f,Putty);
                Panel(foot+u*(1.15f*s)+Y*.32f+n*.56f,n,.19f,.68f,.092f,Rust);
            }
            Panel(foot+n*.44f+Y*2.66f,n,3.34f,.19f,1.69f,Joint);
            Panel(foot+n*.43f+Y*2.79f,n,3.45f,.083f,1.74f,trim);
            Panel(foot+n*1.29f+Y*2.65f,n,3.39f,.12f,.07f,Rust);
            Panel(foot+n*.6f+Y*2.54f,n,1.45f,.09f,.115f,Gold);
            Panel(foot+n*.43f-Y*.065f,n,2.72f,.13f,1.15f,Zinc);
            Panel(foot+n*.52f-Y*.213f,n,2.95f,.18f,1.52f,Iron);
            Panel(foot+u*1.15f+Y*1.17f+n*.59f,n,.17f,.31f,.11f,Ink);
            Panel(foot+u*1.15f+Y*1.24f+n*.65f,n,.115f,.042f,.02f,Pearl);
        }

        void Vent(V q,V n,float w,float h)
        {
            Panel(q,n,w+.15f,h+.145f,.23f,Slate);
            Panel(q+n*.131f,n,w,h,.053f,Glass);
            V u=V.Cross(Y,n);
            for(int i=0;i<8;i++)
            {
                V a=q+n*.16f+Y*(h*(.43f-.12f*i))-u*(w*.5f);
                V b=a+u*w;
                Slab(a,b,b+Y*.029f,a+Y*.029f,n*.106f-Y*.045f,i%3==0?Iron:Zinc);
            }
            Panel(q+n*.225f,n,.042f,h,.11f,Joint);
        }

        void Fan(V center,float r)
        {
            Tube(center,center+Y*.035f,X,-Z,r,Ink);
            Tube(center,center+Y*.061f,X,-Z,r*.22f,Chrome);
            for(int k=0;k<8;k++)
            {
                V delta=Ray(k*Turn/8);
                V u=new V(delta.x,0,-delta.y),v=V.Cross(Y,u);
                V p=center+Y*.036f;
                Slab(p+u*r*.17f,p+u*r*.9f-v*r*.18f,p+u*r*.87f+v*r*.21f,p+u*r*.3f+v*r*.12f,Y*.012f,Slate);
            }
            for(int k=-4;k<=4;k++)
            {
                float half=r*(float)Math.Sqrt(1-k*k*.04f);
                Box(center+Y*.071f+Z*(k*r*.2f),2*half,.009f,.012f,Zinc);
            }
            Box(center+Y*.079f,.014f,.012f,2*r,Iron);
        }

        void Plant(V p,int type,float w)
        {
            if(type==0)
            {
                for(int j=-1;j<=1;j++)
                    Fan(p+new V(.19f-w,.515f,j*.41f),.192f);
                Vent(p+new V(w-.25f,-1.16f,.8f),X,.98f,.52f);
            }
            if(type==1)
            {
                V basePoint=p+X*(.12f-w);
                for(int j=0;j<3;j++)
                {
                    float h=.16f-j*.034f;
                    V a=basePoint+new V(.07f+j*.061f,h,.39f);
                    Tube(a,a+Z*.81f,X,Y,.023f,j==0?Rust:Zinc);
                    Tube(a+Z*.8f-Y*h,a+Z*.8f,X,-Z,.024f,Iron);
                    Box(basePoint+new V(.26f,.23f,.29f*(j-1)),.036f,.09f,.046f,Chrome);
                }
                for(int j=0;j<4;j++)
                    Box(basePoint+Y*(1.13f+j*.16f),.076f,.043f,.52f-j*.071f,Chrome);
            }
            if(type==2)
            {
                for(int j=-1;j<=1;j++)
                    Fan(p+new V(w-.17f,.785f,j*.51f),.22f);
                for(int k=0;k<2;k++)
                {
                    V a=p+new V(w-.11f-k*.09f,.12f+k*.11f,-1.23f);
                    Tube(a,a+Z*.58f,X,Y,.042f,k==0?Rust:Iron);
                    Tube(a-Y*.3f,a,X,-Z,.042f,Iron);
                }
            }
        }

        void Arcade(int s)
        {
            V n=-s*X,u=V.Cross(Y,n);
            V p=new V(s<0?-16.8f:20.5f,s<0?-1.9f:-16.8f,s<0?12.8f:14.4f);
            int trim=s<0?Patina:Rust;
            Panel(p-n*2.5f-Y*14,n,9.2f,47,5,0x3f5058);
            Panel(p+n*.29f-Y*.38f,n,9.45f,.29f,2.71f,Joint);
            Panel(p+n*1.64f-Y*.32f,n,9.49f,.15f,.13f,Putty);
            Portal(p-u*1.32f,n,trim);
            for(int k=0;k<3;k++)
            {
                V g=p+u*(.76f+1.07f*k)+Y*1.26f+n*.085f;
                Panel(g,n,1.06f,2.32f,.145f,k==1?0x455957:Glass);
                Sash(g+n*.117f,n,1.02f,2.21f,k==2);
            }
            Vent(p-u*3.43f+n*.1f+Y*1.43f,n,1.07f,.83f);
            for(int row=-6;row<=2;row++)
            {
                if(row==0) continue;
                V a=p+Y*(row*3.16f);
                Panel(a,n,9.43f,.27f,.77f,Joint);
                Panel(a+n*.4f+Y*.11f,n,9.44f,.084f,.19f,Putty);
                for(int j=-3;j<=3;j++)
                {
                    V g=a+u*(j*1.21f)+Y*1.52f+n*.064f;
                    Panel(g,n,1.04f,1.81f,.14f,(row+j)%6==0?0x41605e:Glass);
                    Sash(g+n*.115f,n,1.01f,1.8f,(j+row)%3==0);
                }
            }
            for(int k=0;k<3;k++)
            {
                V pipe=p+u*(3.72f+k*.238f)+n*.41f;
                Panel(pipe-Y*5,n,.119f,28,.147f,k==1?Rust:Iron);
                for(int j=-4;j<=3;j++)
                    Panel(pipe+Y*(2.6f*j),n,.165f,.079f,.2f,Zinc);
            }
            for(int j=0;j<19;j++)
            {
                V stain=p+u*R(-4.2f,4.2f)+Y*2.99f+n*.016f;
                float h=R(.13f,1.16f);
                Panel(stain-Y*(h*.5f),n,R(.019f,.102f),h,.04f,0x474944);
            }
            // Return wall facing the approach.
            V end=p-Z*4.6f-n*2.5f;
            for(int j=-4;j<=2;j++)
            {
                V row=end+Y*(j*3.16f);
                Panel(row,-Z,5.09f,.29f,.54f,Joint);
                for(int k=-1;k<=1;k++)
                {
                    V q=row+X*(1.39f*k)+Y*1.52f-Z*.09f;
                    if(k==0 && j==0) { Vent(q,-Z,1.03f,1.42f); continue; }
                    Panel(q,-Z,1.19f,1.89f,.22f,Glass);
                    Sash(q-Z*.16f,-Z,1.14f,1.78f,k==1);
                }
            }
            Bundle(p+n*.44f+Y*5.9f-u*4.37f,p+n*.57f+Y*4.08f+u*4.03f);
            // Keep the west service corridor attached to the relocated shop.
            if(s<0)
            {
                Box(new V(-14.6f,-11.15f,11),4.7f,.74f,3.05f,Joint);
                Box(new V(-14.6f,-8.72f,11),4.7f,.32f,3.05f,Slate);
                for(int j=0;j<3;j++)
                    Box(new V(-15.87f+j*1.58f,-9.96f,9.56f),.16f,2.46f,.16f,Iron);
            }
            if(s<0) Cistern(p-n*1.94f+Y*9.5f-u*2.2f,1.03f,Patina);
        }

        void Tube(V a,V b,V u,V v,float r,int tint)
        {
            const int sides=12;
            for(int k=0;k<sides;k++)
            {
                V ang=Ray(k*Turn/sides),next=Ray((k+1)*Turn/sides);
                V l=r*(ang.x*u+ang.y*v),h=r*(next.x*u+next.y*v);
                Face(a+l,a+h,b+h,b+l,tint);
                if((k&1)==0)
                {
                    V last=Ray((k+2)*Turn/sides);
                    V e=r*(last.x*u+last.y*v);
                    Face(a,a+e,a+h,a+l,tint);
                    Face(b,b+l,b+h,b+e,tint);
                }
            }
        }
    }
}
