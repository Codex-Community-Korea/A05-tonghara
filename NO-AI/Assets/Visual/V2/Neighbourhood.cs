using System;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        const int Brick=0x875e4e, Plaster=0x998f81, Linen=0xc0bca6, Petrol=0x325158;
        const int Occupied=unchecked((int)0x99ebc58d);

        void Cistern(V foot,float r,int color)
        {
            // Steel cradle, four hoops, shallow conical roof, overflow and ladder.
            V basePoint=foot+Y*(r*1.24f);
            for(int s=-1;s<=1;s+=2)
            {
                Box(basePoint+Z*(s*r*.54f)-Y*.09f,2.1f*r,.18f,.15f,Joint);
                for(int k=-1;k<=1;k+=2)
                    Box(foot+new V(k*.62f,.61f,s*.54f)*r,.14f,1.24f*r,.14f,Iron);
            }
            Tube(basePoint,basePoint+Y*(1.86f*r),X,-Z,r,color);
            for(int j=0;j<=3;j++)
            {
                V ring=basePoint+Y*((.05f+j*.58f)*r);
                Tube(ring,ring+Y*.063f,X,-Z,r*1.038f,j==3?Chrome:Joint);
            }
            V eave=basePoint+Y*(1.855f*r);
            for(int k=0;k<12;k++)
            {
                V u=Ray(k*Turn/12),v=Ray((k+1)*Turn/12);
                V a=new V(u.x,0,-u.y)*r,b=new V(v.x,0,-v.y)*r;
                Face(eave+1.12f*a,eave+1.12f*b,eave+.16f*b+Y*.37f*r,eave+.16f*a+Y*.37f*r,Slate);
            }
            Tube(eave,eave+Y*.43f*r,X,-Z,r*.173f,Iron);
            Box(foot+new V(r*1.19f,1.31f*r,0),.13f,2.62f*r,.13f,Rust);
            Box(foot+new V(r,2.58f*r,0),r*.54f,.14f,.14f,Rust);
            for(int s=-1;s<=1;s+=2)
                Box(foot+new V(s*.21f,1.58f*r,-r*1.116f),.041f,3.16f*r,.045f,Joint);
            for(int i=1;i<11;i++)
                Box(foot+new V(0,i*.285f*r,-r*1.116f),.47f,.034f,.041f,Zinc);
        }

        void Flats(V roof,float w,float d,int wall,int variant,bool tank)
        {
            Box(roof-Y*34,w,68,d,wall);
            Box(roof-Y*.1f,w+.39f,.28f,d+.36f,Iron);
            for(int s=-1;s<=1;s+=2)
            {
                Box(roof+new V(0,.24f,s*(d*.5f-.09f)),w,.54f,.21f,wall);
                Box(roof+new V(s*(w*.5f-.09f),.24f,0),.21f,.54f,d,wall);
            }
            int sign=variant%2==0?1:-1;
            V hut=roof+new V(-sign*w*.23f,1.24f,d*.18f);
            Box(hut,w*.34f,2.5f,3.24f,wall);
            Box(hut+Y*1.25f,w*.34f+.35f,.17f,3.62f,Iron);
            Box(hut-Z*1.66f-Y*.13f,.96f,2.13f,.13f,Petrol);
            Box(hut+Y*3.12f,.083f,3.85f,.083f,Joint);
            for(int j=0;j<3;j++)Box(hut+Y*(4.16f+j*.32f),1.85f-j*.33f,.053f,.054f,Zinc);
            if(tank) Cistern(roof+new V(sign*w*.225f,.05f,-d*.21f),1.08f+.16f*(variant%3),variant%3==0?Brick:variant==4?Zinc:Petrol);
            // Concrete roof scuppers, small extractors and paired service lines.
            V plant=roof+new V(-sign*w*.29f,.43f,-d*.29f);
            Box(plant,1.56f,.81f,.86f,Zinc);
            Vent(plant-Z*.43f,-Z,1.23f,.52f);
            Box(plant+Y*.43f,1.66f,.11f,1,Stone);
            for(int k=0;k<2;k++)
                Box(plant+new V(.32f*k,-.21f,d*.21f),.11f,.12f,.44f*d,Joint);
            int floors=(int)((roof.y+38)/3.23f);
            for(int side=0;side<2;side++)
            {
                V n=side==0?-Z:(roof.x<0?X:-X);
                V u=V.Cross(Y,n);
                float width=side==0?w:d, pitch=width/4;
                V top=roof+n*((side==0?d:w)*.5f);
                Panel(top+u*(width*.442f)+n*.15f-Y*30,n,.15f,60,.19f,Joint);
                for(int i=0;i<floors;i++)
                {
                    V row=top-Y*(i*3.23f+1.61f);
                    bool gallery=(side+variant)%2==0 && i<10;
                    for(int k=0;k<4;k++)
                    {
                        V q=row+u*((k-1.5f)*pitch);
                        int pane=rng.Next(13)==0?Occupied:(rng.Next(3)==0?Petrol:Glass);
                        Panel(q+n*.049f,n,pitch*.69f,1.74f,.118f,pane);
                        if(i>=8)continue;
                        Panel(q+n*.128f,n,.059f,1.8f,.09f,Zinc);
                        Panel(q+n*.145f-Y*.88f,n,pitch*.79f,.11f,.33f,Stone);
                        if((i+k+variant)%6==0)
                        {
                            Panel(q+n*.21f+Y*.88f,n,pitch*.87f,.19f,.94f,variant%2==0?Patina:Brick);
                            Panel(q+n*.69f+Y*.74f,n,pitch*.87f,.23f,.07f,variant%2==0?Petrol:Rust);
                        }
                    }
                    if(!gallery) continue;
                    V ledge=row-Y*1.42f;
                    Panel(ledge+n*.52f,n,width-.81f,.18f,1.35f,Stone);
                    Panel(ledge+n*1.14f+Y*.96f,n,width-.95f,.065f,.079f,Joint);
                    Panel(ledge+n*1.14f+Y*.29f,n,width-.95f,.41f,.09f,Iron);
                    for(int end=-1;end<=1;end+=2)
                        Box(ledge+u*(end*(width*.5f-.49f))+n*.57f+Y*.96f,side==0?.063f:1.13f,.066f,side==0?1.13f:.063f,Joint);
                    for(int k=-4;k<=4;k++)
                        Panel(ledge+n*1.14f+Y*.53f+u*(k*(width-1)/8),n,.055f,.93f,.072f,Iron);
                    if((i+variant)%3==0)
                    {
                        V rack=ledge+n*.89f+Y*1.81f-u*.71f;
                        Panel(rack,n,2.65f,.041f,.044f,Joint);
                        for(int j=-1;j<=1;j++)
                            Panel(rack+u*(j*.71f)-Y*.44f,n,.61f,.91f,.057f,j==0?Patina:Linen);
                    }
                }
            }
        }

        void DistantBlocks()
        {
            for(int layer=0;layer<3;layer++)
            {
                for(int j=-8;j<=8;j++)
                {
                    float z=81+layer*27+R(-7,8);
                    float x=j*10.7f+R(-3,3),h=R(5,33)+layer*5;
                    if(j==0 || j==1) h=R(2,13)+layer*3;
                    if(j==-2 && layer==1)h=49;
                    float w=R(6.9f,12);
                    V p=new V(x,h,z);
                    Box(p-Y*63,w,126,11,layer==0?Iron:Joint);
                    Box(p+new V(-w*.21f,1.24f,0),w*.42f,2.48f,5,Zinc);
                    if(j%3==0) Box(p+Y*4,.21f,12,.21f,Ink);
                    for(int k=0;k<14;k++)
                        Box(p-Y*(1.55f+3*k)-Z*5.54f,w*.87f,.9f,.17f,k%7==0?Zinc:Ink);
                }
            }
        }

        void Flanks()
        {
            for(int s=-1;s<=1;s+=2)
                for(int i=0;i<11;i++)
                {
                    float x=s*R(48,74);
                    V top=new V(x,R(-3,32),-24+10*i);
                    Box(top-Y*45,15,90,9.4f,Iron);
                    Box(top-Y*13-X*(s*7.6f),1.3f,31,2.4f,Slate);
                    Box(top+Y*1.3f,5,2.6f,6,Joint);
                    for(int k=0;k<18;k++)
                    {
                        V f=top-X*(s*7.58f)-Y*(1.9f+k*3.24f);
                        Box(f,.22f,1.31f,8.6f,Joint);
                        if(k%4==0) Box(f+Z*2.8f-X*(s*.16f),.14f,.59f,1.48f,Zinc);
                    }
                }
        }

        internal void Neighbourhood(Action<string,VistaGeometry> emit)
        {
            DistantBlocks();
            Flush("Skyline",emit);
            Flats(new V(-15.1f,14,11.2f),11,12,Plaster,0,true);
            Flats(new V(20,21,13.6f),11,12,Brick,1,false);
            Flush("Courtyard apartments",emit);
            Flats(new V(-12.2f,5.4f,26),11,10,Brick,2,true);
            Flats(new V(15.6f,8,34),10,9,Plaster,3,true);
            Flush("Tenements",emit);
            Flats(new V(-20,19,42),16,13,Slate,5,false);
            Flats(new V(-5.25f,.6f,40),10.8f,11,Patina,4,true);
            Flush("Low roofs",emit);
            Flats(new V(-10,12.7f,59),12,14,Plaster,6,false);
            Flats(new V(12.2f,3.8f,53),12,13,Brick,7,true);
            Flush("Market row",emit);
            Flats(new V(28,26,56),13,14,Zinc,8,false);
            Flats(new V(-34,29,60),12,16,Brick,9,false);
            Flush("North ridge",emit);
            // A lane recedes between the two sides of the district.
            Box(new V(2.9f,-39,56),5.3f,.43f,58,Tar);
            for(int j=0;j<16;j++) Box(new V(2.9f,-38.76f,30+j*3),.11f,.052f,1.52f,Putty);
            Bundle(new V(-7.2f,4.3f,22),new V(-8.1f,8,14));
            Bundle(new V(-6.7f,2.3f,28),new V(-3.7f,.62f,35));
            Bundle(new V(10.9f,6,33),new V(8,4.38f,47));
            Flanks();
            Flush("Lane",emit);
        }
    }
}
