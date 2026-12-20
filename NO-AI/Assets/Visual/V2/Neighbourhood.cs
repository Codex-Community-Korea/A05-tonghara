using System;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        const int Brick=0x414c52, Plaster=0x526570, Linen=0xc0bca6, Petrol=0x325158;
        const int Occupied=unchecked((int)0x4e9eb5bb);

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

        // A folded bay turns one column of windows towards the open sky.
        // Six vertical edges follow the perimeter of the wall, including the
        // two chamfers. The windows on each plane have their own reflection.
        void ProjectingBay(V start,V n,V u,float span,int first,int end,int tint)
        {
            V top=start-Y*(3.23f*first);
            float height=(end-first)*3.23f;
            V[] plan={top+u*(span*.5f)-n*.05f,top+u*(span*.5f)+n*.81f,
                      top+u*(span*.282f)+n*1.46f,top-u*(span*.282f)+n*1.46f,
                      top-u*(span*.5f)+n*.81f,top-u*(span*.5f)-n*.05f};
            // The face loop travels from -u to +u on the outermost surface.
            Array.Reverse(plan);
            Storey(plan,-height,height,tint,Granite,Joint);
            for(int row=0;row<end-first;row++)
            {
                for(int side=1;side<=3;side++)
                {
                    V a=plan[side],b=plan[side+1];
                    V axis=(b-a).normalized;
                    V mid=(a+b)*.5f-Y*(1.61f+row*3.23f);
                    WindowBay(mid,V.Cross(axis,Y),axis,(b-a).magnitude-.169f,1.992f,
                              side==2?.227f:.169f,Glazing,side==2);
                }
            }
        }

        internal Action<V,V> lotCollider;

        void Flats(V roof,float w,float d,int wall,int variant,bool tank)
        {
            Box(roof-Y*34,w,68,d,wall);
            lotCollider?.Invoke(roof-Y*34,new V(w,68,d));
            Box(roof-Y*.1f,w+.39f,.28f,d+.36f,Iron);
            for(int s=-1;s<=1;s+=2)
            {
                Box(roof+new V(0,.24f,s*(d*.5f-.09f)),w,.54f,.21f,wall);
                Box(roof+new V(s*(w*.5f-.09f),.24f,0),.21f,.54f,d,wall);
            }
            int sign=variant%2==0?1:-1;
            V hut=roof+new V(-sign*w*.23f,1.24f,d*.18f);
            Box(hut,w*.34f,2.5f,3.24f,wall);
            lotCollider?.Invoke(hut,new V(w*.34f,2.5f,3.24f));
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
                if(variant==8 || variant==5)
                {
                    V service=top+u*(width*.231f);
                    Panel(service+n*.38f-Y*24,n,.748f,51,.96f,Joint);
                    Panel(service+n*.93f-Y*24,n,.19f,51,.23f,Iron);
                    for(int j=0;j<8;j++)
                    {
                        V brace=service-Y*(6.46f*j);
                        Panel(brace+n*.88f,n,1.04f,.174f,1.22f,Zinc);
                        if(j%3!=1)
                            Panel(top-Y*(j*6.46f+.19f)+n*.36f,n,width+.38f,.356f,.9f,Iron);
                    }
                }
                bool folded=(variant==8 && side==1) || (variant==5 && side==0) ||
                            (variant==3 && side==1) || (variant==0 && side==1);
                int first=variant==8?3:variant==5?2:1;
                int lastBay=Math.Min(floors,first+(variant==8?12:variant==3?6:9));
                if(folded) ProjectingBay(top-u*(pitch*1.5f),n,u,pitch*.925f,first,lastBay,wall);
                for(int i=0;i<floors;i++)
                {
                    V row=top-Y*(i*3.23f+1.61f);
                    bool gallery=(side+variant)%2==0 && i<10 && !folded;
                    for(int k=0;k<4;k++)
                    {
                        V q=row+u*((k-1.5f)*pitch);
                        int pane=rng.Next(13)==0?Occupied:(rng.Next(3)==0?Petrol:Glass);
                        if(folded && k==0 && i>=first && i<lastBay)continue;
                        float paneWidth=variant==8 && k==2?.38f:((i+2*variant)%5==2?.55f:.69f);
                        bool closed=(i*5+variant*3+k)%13==4;
                        if(pane!=Occupied && (i+2*k+variant)%5!=2)pane=Glazing;
                        float aperture=pitch*paneWidth;
                        // Deep punched windows on nearby concrete elevations. Far
                        // floors use single glazing faces instead of six-sided boxes.
                        bool reveal=i<(variant==8 || variant==5?15:10) && !closed && (variant==0 || variant==5 || variant==8 || variant==3);
                        if(reveal)
                            WindowBay(q,n,u,aperture,1.73f,.224f,pane,(i+k)%3!=1);
                        else
                        {
                            V a=q+n*.064f-u*(aperture*.5f)-Y*(closed?.305f:.87f);
                            V b=a+u*aperture,jamb=Y*(closed?.61f:1.74f);
                            Face(a,b,b+jamb,a+jamb,closed?Joint:pane);
                        }
                        if((i+k*5+variant)%7==1)
                            Panel(q+n*.137f+Y*.227f,n,pitch*paneWidth,.075f,.087f,Zinc);
                        if(variant==8 && (i+k)%4==2)
                            Panel(q+n*.146f+Y*.61f,n,pitch*.714f,.623f,.35f,Iron);
                        if(i>=8)continue;
                        if(!reveal)
                        {
                            V a=q+n*.087f-Y*.87f,b=a+u*.059f;
                            Face(a,b,b+Y*1.74f,a+Y*1.74f,Zinc);
                        }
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

        void DistantBlocks(bool forest)
        {
            for(int layer=0;layer<3;layer++)
            {
                for(int j=-11;j<=11;j++)
                {
                    float z=107+layer*21+R(-7,8);
                    float x=j*10.7f+R(-3,3),h=R(5,33)+layer*5;
                    if(j==0 || j==1) h=R(-10,5)+layer*3;
                    if(j==-2 && layer==1)h=49;
                    // Reuse two existing lots behind the aperture. The central
                    // antenna stays in open air between their staggered rooflines.
                    if(forest && layer==0 && j==-1) { x=-9.44f; h=21.3f; z=97.6f; }
                    if(forest && layer==0 && j==1) { x=11.61f; h=17.8f; z=101.9f; }
                    float w=R(6.9f,12);
                    V p=new V(x,h,z);
                    if(forest && (j+layer)%3!=0 && Math.Abs(j)>1)
                    {
                        // Split a distant block at its roofline while preserving the
                        // wall plane, edges and deterministic spacing of the lower panes.
                        float step=4.68f+1.63f*((j+15+layer)%4);
                        float inset=w*.325f;
                        float sign=j%2==0?-1:1;
                        // The upper mechanical core follows the setback.
                        Box(p-Y*(63+step*.5f),w,126-step,11,layer==0?Iron:Joint);
                        Box(p-Y*(step+.09f),w+.304f,.211f,11.42f,Slate);
                        p+=X*(sign*inset*.5f);
                        w-=inset;
                        Box(p-Y*(step*.5f),w,step,11,Slate);
                    }
                    else Box(p-Y*63,w,126,11,layer==0?Iron:Joint);
                    Box(p+new V(-w*.21f,1.24f,0),w*.42f,2.48f,5,Zinc);
                    if(j%3==0) Box(p+Y*4,.21f,12,.21f,Ink);
                    // Distinct service cores, cooling hoods and staggered night-shift windows.
                    if(forest && layer<2)
                    {
                        int form=Math.Abs(j+layer*7)%4;
                        float side=(j%2==0?-1:1);
                        V lift=p+new V(w*.32f*side,-20,-5.78f);
                        Box(lift,w*(form==2?.24f:.13f),42,1.24f,form==1?Zinc:Joint);
                        Box(lift-Z*.66f,.21f,41.6f,.12f,Iron);
                        Box(p+Y*.126f,w+.36f,.31f,11.32f,Slate);
                        if(form==0 || form==3)
                        {
                            V room=p+new V(w*.21f*side,1.52f,-1.14f);
                            Box(room,w*.39f,3.1f,5.1f,Plaster);
                            Box(room+Y*1.56f,w*.39f+.28f,.21f,5.55f,Joint);
                            for(int k=-1;k<=1;k++)
                                Box(room+new V(.68f*k,2.06f,-1.15f),.39f,1.26f,.52f,Iron);
                        }
                        if(form==1)
                        {
                            Box(p+Y*2.74f,2.9f,.25f,3.14f,Joint);
                            Tube(p+Y*2.79f,p+Y*5.22f,X,-Z,1.31f,Petrol);
                            Box(p+Y*5.26f,2.64f,.14f,2.67f,Iron);
                        }
                        for(int k=0;k<7;k++)
                        {
                            V row=p-Y*(2.48f+k*6)-Z*5.72f;
                            Box(row,w-.1f,.108f,.54f,Slate);
                            if((j+k)%3==0)
                                Box(row+new V(-w*.16f*side,.91f,-.01f),w*.19f,.69f,.114f,Occupied);
                        }
                    }
                    if(forest) DistantWindows(p,w,layer,j);
                    else for(int k=0;k<14;k++)
                        Box(p-Y*(1.55f+3*k)-Z*5.54f,w*.87f,.9f,.17f,k%7==0?Zinc:Ink);
                }
            }
        }

        // At skyline distance one face is sufficient. Vary the span, parapet and number
        // of lights by building, keeping the bright interval behind the north beacon.
        void DistantWindows(V roof,float width,int layer,int lot)
        {
            int form=(lot+24+3*layer)%5;
            float rise=2.96f+form*.195f;
            int bays=form==1?1:form==4?4:form==3?2:3;
            float pitch=width*.87f/bays;
            float sill=form==1?.84f:form==2?1.94f:1.27f;
            if(layer==0 && form==3)
            {
                V cap=roof+new V(.14f*width,2.5f,.11f);
                Box(cap,width*.63f,5,8,Iron);
                Box(cap+Y*2.53f,width*.68f,.23f,8.36f,Slate);
                Box(cap+Y*4.4f,.18f,4.15f,.21f,Joint);
            }
            for(int floor=0;floor<13;floor++)
            {
                if(floor==5 && form==4)continue;
                V row=roof-Y*(1.88f+rise*floor)-Z*5.54f;
                bool service=(floor+form)%6==3;
                for(int k=0;k<bays;k++)
                {
                    if(service && k==form%bays && bays>1)continue;
                    V centre=row+X*(pitch*(k-.5f*(bays-1)));
                    V half=X*(pitch*(service?.32f:form==3?.388f:.415f));
                    V top=Y*(sill*(service?.25f:.5f));
                    int tint=(k+lot*2+floor*5)%29==8?Occupied:service?Joint:form==4?Recess:Glazing;
                    Face(centre-half-top,centre-half+top,centre+half+top,centre+half-top,tint);
                }
            }
        }

        // The original lots consumed their window samples before the avenue was
        // planted. Skip their draws without constructing any of the old buildings.
        void SkipLot(float height)
        {
            int windows=8*(int)((height+38)/3.23f);
            for(int i=0;i<windows;i++)if(rng.Next(13)!=0)rng.Next(3);
        }

        internal void Neighbourhood(Action<string,VistaGeometry> emit,bool forest)
        {
            DistantBlocks(forest);
            Flush("Skyline",emit,Part.Flats);
            // The west courtyard is now woodland. Keep the original window draws
            // so the northern canopy, procession and the other facades stay put.
            if(forest) SkipLot(24);
            else Flats(new V(-28,24,9),11,12,Plaster,0,true);
            Flats(new V(36,-2,8),11,12,Brick,1,false);
            Flush("Courtyard apartments",emit,Part.Flats);
            // The visible bank ends at 22, but the new soil continues to 23.4.
            // Recess the galleries as well as the walls behind the whole bank.
            Flats(new V(forest?-34.75f:-32,3.7f,forest?26:25),11,10,Brick,2,true);
            Flats(new V(40,7,31),10,9,Plaster,3,true);
            Flush("Tenements",emit,Part.Flats);
            // The western court ends inside the old district boundary (x=-27).
            Flats(new V(forest?-33.6f:-34,31,42),forest?10.1f:16,13,Slate,5,false);
            Flats(new V(-18,-15,49),10.8f,11,Patina,4,true);
            Flush("Low roofs",emit,Part.Flats);
            if(forest)
            {
                // The street blocks outside the 5 x 5 central cells are real buildings.
                // Keep one tall return inside the east boundary, clear of Records.
                SkipLot(13); SkipLot(-3);
                Flats(new V(RecordLot.x+14.45f,38,RecordLot.z-8.65f),10.75f,10.78f,Zinc,8,false);
                SkipLot(29);
                Flush("North ridge",emit,Part.Flats);
            }
            else
            {
                Flats(new V(-37,13,64),12,14,Plaster,6,false);
                Flats(new V(37,-3,50),12,13,Brick,7,true);
                Flush("Market row",emit,Part.Flats);
                Flats(new V(54,38,59),13,14,Zinc,8,false);
                Flats(new V(-55,29,60),12,16,Brick,9,false);
                Flush("North ridge",emit,Part.Flats);
                Core(new V(-24,14,31),10,12,3);
                Core(new V(-42,48,55),12,15,1);
                Core(new V(-26,21,76),13,17,2);
                Core(new V(48,23,43),14,12,0);
                Core(new V(44,46,72),12,17,1);
                Core(new V(30,6,63),10,12,3);
                Flush("Elevator banks",emit,Part.Flats);
            }
            // Preserve the previous random stream for the trees and procession.
            // The removed 22 lots each consumed two samples.
            for(int i=0;i<44;i++)rng.NextDouble();
            if(!forest)
            {
                Bundle(new V(-17.2f,5,16),new V(-24,11,27));
                Bundle(new V(-29,9,38),new V(-19,-15,45));
                Bundle(new V(35,4,32),new V(23,-7.6f,18));
                Bundle(new V(42,11,38),new V(33,1,63));
            }
            Boulevard(forest);
            Flush("Lower avenue",emit,Part.Pier);
        }

        void Core(V p,float w,float d,int type)
        {
            Box(p-Y*58,w,116,d,Joint);
            // Stepped mechanical wings break the repeated window grid in silhouette.
            V wing=p+new V(p.x<0?-w*.36f:w*.36f,-6-type*2,-d*.54f);
            Box(wing-Y*34,w*.46f,68,d*.44f,Iron);
            Box(wing,w*.5f,.56f,d*.48f,Joint);
            for(int j=0;j<4;j++)
            {
                V riser=wing+X*((j-1.5f)*w*.092f)-Z*d*.225f;
                Box(riser-Y*28,.39f,58,.4f,Joint);
                Box(riser+Y*1.6f,.23f,3.3f,.22f,Iron);
            }
            for(int j=0;j<10;j++)
            {
                V sill=wing-Y*(j*5.45f+1.93f)-Z*d*.228f;
                Box(sill,w*.43f,.84f,.24f,Ink);
                if(j%4==1)Box(sill+Y*.5f-Z*.12f,w*.18f,.12f,.18f,Pearl);
            }
            Box(p-Y*.32f,w+.7f,.65f,d+.58f,Slate);
            Box(p+Y*1.1f,w*.6f,2.2f,d*.5f,Iron);
            for(int j=0;j<3;j++)
            {
                float h=4+j*1.7f;
                Box(p+new V(j-1,h*.5f,0),.42f,h,.52f,Joint);
            }
            for(int i=0;i<2;i++)
            {
                V n=i==0?-Z:(p.x<0?X:-X),u=V.Cross(Y,n);
                float span=i==0?w:d;
                V face=p+n*(i==0?d:w)*.5f;
                for(int k=-3;k<=3;k++)
                {
                    V spine=face+u*(span*k*.145f);
                    float rise=(k+3+type)%3;
                    Panel(spine-Y*(49-rise),n,k%2==0?.65f:.29f,96,1.16f,Iron);
                    Panel(spine+n*.6f-Y*(49-rise),n,.082f,95,.1f,Zinc);
                }
                for(int floor=0;floor<14;floor++)
                {
                    V f=face-Y*(3.55f+floor*5.5f);
                    Panel(f+n*.06f,n,span*.92f,1.46f,.16f,Ink);
                    Panel(f-Y*.87f+n*.24f,n,span*.95f,.19f,.47f,Iron);
                    if((floor+type)%3==0)
                    {
                        Panel(f+n*.7f,n,span+.65f,.76f,1.1f,Joint);
                        Panel(f+n*1.28f+u*(span*.18f),n,span*.15f,.12f,.11f,Pearl);
                    }
                }
            }
        }

        void Boulevard(bool forest)
        {
            // Starts at z=2, well below the first gap. The west/east cross streets belong to the roofs.
            V start=new V(forest?LowerStreetX:12,-35.7f,2);
            Box(start+Z*56-Y*1.9f,10,3.8f,112,Tar);
            for(int s=-1;s<=1;s+=2)
            {
                V shoulder=start+s*X*4.6f;
                Box(shoulder+Z*56,.8f,.43f,112,Slate);
                Box(shoulder+Z*56-s*X*.58f+Y*.035f,.095f,.05f,112,Stone);
                for(int j=0;j<13;j++)
                {
                    V light=shoulder+Z*(2+8.5f*j);
                    Box(light+Y*2.8f,.16f,5.6f,.16f,Iron);
                    Box(light+Y*5.54f-X*s*.55f,1.35f,.15f,.22f,Joint);
                    Box(light+Y*5.45f-X*s*1.05f,.61f,.12f,.32f,Pearl);
                }
            }
            for(int j=0;j<26;j++)
                Box(start+Z*(2+j*4.2f)+Y*.032f,.14f,.055f,1.96f,Zinc);
        }
    }
}
