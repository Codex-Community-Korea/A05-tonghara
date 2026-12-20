using System;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        // The west corner is a cut-stone retail arcade with housing above. Varying lengths
        // preserve sightlines across the side lanes from both street level and the first flight.
        void StreetHouses(V seam,Action<string,VistaGeometry> emit)
        {
            CornerHouse(seam+new V(-7.14f,0,.784f));
            ShopLot(seam,9.85f,17.68f,5.34f,7.24f,1);
            ShopLot(seam,19.14f,27.59f,4.15f,3.18f,2);
            ShopLot(seam,31.49f,41.16f,5.8f,9.75f,3);
            ShopLot(seam,43.36f,49.56f,5.68f,4.25f,4);
            ShopLot(seam,54.37f,64.18f,5.74f,6.32f,3);
            Flush("North | west tenement street",emit,Part.Arcade);
        }

        // Open-sided shop arcade. Windows, supporting columns and the soffit sit on
        // distinct planes so the shadow keeps real depth as the camera turns the corner.
        void Gallery(V foot,float width,int form)
        {
            float depth=1.14f;
            V edge=foot+X*depth+Y*2.97f;
            Box(edge-X*(depth*.48f),depth+.15f,.221f,width+.11f,Iron);
            Box(edge-X*(depth*.5f)-Y*.148f,depth,.082f,width,Ink);
            Box(edge+X*.08f,.179f,.34f,width+.12f,Shale);
            Box(edge+X*.18f+Y*.14f,.075f,.071f,width+.19f,Zinc);
            Box(edge+X*.058f+Y*.89f,.066f,.061f,width,Joint);
            Box(edge+X*.058f+Y*.52f,.047f,.048f,width,Iron);
            int count=(int)Math.Ceiling(width/.65f);
            for(int j=0;j<=count;j++)
                Box(edge+X*.06f+Z*(width*(j/(float)count-.5f))+Y*.517f,.047f,.781f,.048f,Joint);
            for(int j=-1;j<=1;j++)
            {
                V post=edge+Z*(j*(width*.5f-.204f))-X*.096f;
                Box(post-Y*1.49f,.222f,2.98f,.229f,Joint);
                Box(post-Y*2.69f,.321f,.53f,.322f,Granite);
                Box(post-Y*.267f,.34f,.196f,.446f,Iron);
                Spar(post-Y*.76f,post-X*.74f-Y*.216f,.068f,.074f,Iron,5);
            }
        }

        // Convex six-point footprint, clockwise in XZ and outward facing in Unity.
        // Shared floor plates meet along the diagonal reveal, with no coplanar boxes.
        void Storey(V[] plan,float baseY,float height,int face,int crown,int soffit)
        {
            V low=Y*baseY,high=Y*(baseY+height);
            for(int k=0;k<6;k++)
            {
                V a=plan[k],b=plan[(k+1)%6];
                Face(a+low,b+low,b+high,a+high,face);
            }
            for(int k=1;k<=3;k+=2)
            {
                Face(plan[0]+high,plan[k]+high,plan[k+1]+high,plan[k+2]+high,crown);
                Face(plan[0]+low,plan[k+2]+low,plan[k+1]+low,plan[k]+low,soffit);
            }
        }

        void CornerHouse(V corner)
        {
            // The ground-floor entrance retreats beneath the angled bay. The
            // third floor sits back behind an actual shoulder, visible from above.
            V[] Plan(float cut) => new[]{
                corner+new V(-5.17f,0,cut),corner+new V(-5.17f,0,5.07f),
                corner+new V(-.23f-cut,0,5.07f),corner+new V(.91f-cut,0,4.03f),
                corner+new V(.91f-cut,0,1.52f+cut*.39f),corner+new V(-.84f-cut*.37f,0,cut)};
            V[] shelf=Plan(0);
            Storey(shelf,-.155f,.268f,Shale,Granite,Joint);
            for(int floor=0;floor<3;floor++)
            {
                float y=.113f+floor*3.38f;
                V[] wall=Plan(floor==0?1.02f:floor==1?.354f:.77f);
                Storey(wall,y,3.113f,floor==0?Pitch:0x394748,Joint,Ink);
                Storey(floor==2 ? Plan(.395f):shelf,y+3.113f,.267f,0x5b6767,0x818983,Recess);
                for(int k=1;k<6;k++)
                {
                    V a=wall[k]+Y*y,edge=wall[(k+1)%6]-wall[k];
                    float width=edge.magnitude;
                    V u=edge/width,n=V.Cross(u,Y);
                    int bays=k==5 ? 3 : k==3 || k==1 ? 2 : 1;
                    float pitch=width/bays;
                    bool publicFloor=floor==0;
                    for(int j=0;j<bays;j++)
                    {
                        V centre=a+u*((j+.5f)*pitch);
                        bool entrance=publicFloor && k==4;
                        float paneHeight=entrance?2.62f:publicFloor?2.04f:floor==1?1.95f:1.76f;
                        float bottom=entrance?.068f:publicFloor?.49f:.695f;
                        WindowBay(centre+Y*(bottom+paneHeight*.5f),n,u,pitch-.156f,
                                  paneHeight,publicFloor?.242f:.285f,Glazing,entrance||k==4||k==3);
                        if(entrance)
                        {
                            V leaf=centre+n*.118f;
                            Slab(leaf-u*.043f,leaf+u*.043f,leaf+u*.043f+Y*2.63f,
                                 leaf-u*.043f+Y*2.63f,n*.087f,Joint);
                        }
                    }
                    // A projecting reinforced spandrel ties the three elevations.
                    if(!publicFloor)
                    {
                        V l=a+Y*.534f-n*.012f,b=l+edge;
                        Slab(l,b,b+Y*.128f,l+Y*.128f,n*.418f,0x637579);
                    }
                }
            }
            // Four supports define the walk-through corner. They line up with
            // the upper floor instead of following the inset glazing.
            for(int k=2;k<6;k++)
            {
                V post=shelf[k]+new V(-.193f,0,k<4?-.178f:.183f);
                Box(post+Y*1.65f,.29f,3.2f,.32f,0x36464a);
                Box(post+Y*.31f,.383f,.48f,.412f,0x515e60);
                Box(post+Y*3.064f,.458f,.315f,.507f,Shale);
            }
            V stack=corner+new V(-3.62f,10.25f,3.48f);
            Box(stack+Y*.937f,2.75f,1.91f,2.86f,Shale);
            Box(stack+Y*1.92f,2.94f,.154f,3.01f,Iron);
        }

        void ShopLot(V seam,float a,float b,float depth,float h,int form)
        {
            V u=Z, back=-X;
            V frontage=-X*7.14f;
            V foot=seam+frontage+u*((a+b)*.5f);
            float width=b-a;
            V middle=foot+back*(depth*.5f);
            V roof=middle+Y*h;
            int wall=form==0?0x525953:form==1?0x626965:form==2?0x4c5150:form==3?0x535f62:0x525455;
            int trim=form%3==0?0x555044:form%3==1?0x344846:0x445058;

            Box(middle+Y*(h*.5f-.09f),depth,h+.18f,width,wall);
            Box(middle+Y*.144f,depth+.065f,.31f,width+.081f,Shale);
            Box(roof,depth+.28f,.19f,width+.33f,Joint);
            Box(roof+Y*.114f,depth+.2f,.11f,width+.23f,Granite);
            for(int s=-1;s<=1;s+=2)
            {
                Box(roof+back*(s*(depth*.5f-.055f))+Y*.26f,.127f,.24f,width,Iron);
                Box(roof+u*(s*(width*.5f-.055f))+Y*.26f,depth,.24f,.125f,Iron);
            }

            // Wear and repair seams sit behind the opening reveals.
            int bays=Math.Max(2,(int)Math.Round(width/2.42f));
            float pitch=(width-.24f)/bays;
            int doorIndex=form%bays;
            for(int j=0;j<bays;j++)
            {
                V origin=foot+u*((j-(bays-1)*.5f)*pitch);
                V head=origin+Y*2.68f;
                float clear=pitch-.164f;
                Box(origin+Y*1.352f-back*.031f,.096f,2.454f,clear,Pitch);
                if(j==doorIndex)
                {
                    V leaf=origin+Y*1.34f-back*.104f;
                    Box(leaf,.064f,2.405f,clear*.82f,trim);
                    Box(leaf+Y*.356f-back*.046f,.043f,1.22f,clear*.663f,Glazing);
                    Box(leaf+Y*.41f-back*.086f,.051f,.044f,clear*.691f,Joint);
                    Box(leaf-back*.092f,.06f,2.41f,.052f,Ink);
                    Box(leaf-u*.121f-back*.136f-Y*.139f,.044f,.34f,.037f,Zinc);
                    Box(origin+Y*.132f-back*.185f,.44f,.052f,clear+.035f,Granite);
                    if(form%2==1)
                    {
                        Box(head+Y*.023f-back*.48f,.98f,.105f,clear+.49f,trim);
                        Box(head-back*.95f,.056f,.157f,clear+.5f,Rust);
                    }
                }
                else if((form+j)%3==1)
                {
                    for(int k=0;k<12;k++)
                        Box(origin+Y*(.229f+.198f*k)-back*.097f,.063f,.184f,clear*.92f,k%4==0?Gunmetal:trim);
                    Box(origin+Y*.324f-back*.15f,.058f,.083f,.38f,Joint);
                }
                else
                {
                    Box(origin+Y*.487f-back*.084f,.136f,.772f,clear-.047f,trim);
                    int panes=form==2?2:3;
                    for(int k=0;k<panes;k++)
                    {
                        V sash=origin+Y*1.728f-back*.109f+u*((k-(panes-1)*.5f)*clear/panes);
                        Box(sash,.047f,1.54f,clear/panes-.044f,k==1 && form==4?Occupied:Glazing);
                    }
                    Box(origin+Y*.885f-back*.134f,.234f,.083f,clear+.035f,Granite);
                    Box(origin+Y*2.089f-back*.158f,.035f,.053f,clear,Iron);
                }
                Box(head-back*.132f,.261f,.134f,pitch-.025f,Recess);
                if(j==doorIndex && form%3!=2)
                    Box(head-back*.207f-Y*.084f,.089f,.049f,clear*.52f,Occupied);
                for(int storey=1;storey*3.03f+2.57f<h;storey++)
                {
                    V sill=origin+Y*(.787f+storey*3.02f);
                    Box(sill+Y*.842f-back*.03f,.11f,1.75f,clear*.825f,Ink);
                    for(int k=-1;k<=1;k+=2)
                    {
                        V pane=sill+Y*.868f-back*.112f+u*(k*clear*.192f);
                        Box(pane,.064f,1.531f,clear*.359f,(j+storey+k)%4==0?0x49565a:Glazing);
                    }
                    Box(sill-back*.146f,.315f,.082f,clear*.942f,Granite);
                }
            }

            // Clerestories and drains on the back facing the residential court.
            V rear=foot+back*depth;
            int lights=Math.Max(2,(int)(width/1.38f));
            for(int j=0;j<lights;j++)
            {
                V pane=rear+Y*1.91f+u*((j-(lights-1)*.5f)*width/lights);
                Box(pane+back*.036f,.075f,1.11f,width/lights-.23f,Joint);
                Box(pane+back*.082f,.024f,.944f,width/lights-.377f,(form+j)%5==2?Frosted:Glazing);
                Box(pane+back*.119f+Y*.17f,.05f,.062f,width/lights-.26f,Iron);
            }
            for(int j=0;j<2;j++)
            {
                V pipe=rear+u*(width*.5f-.17f-j*.23f)+back*.128f;
                Tube(pipe,pipe+Y*(h+.165f),X,-Z,j==0?.072f:.036f,j==0?0x644a3d:Joint);
                for(int k=0;k<3;k++)
                    Box(pipe+Y*(h*(.12f+k*.365f)),.311f,.037f,.159f,Ink);
            }
            if(form==1 || form==3)
                Gallery(foot,width,form);
            V near=middle-Z*(width*.5f);
            Box(near+Y*1.43f-Z*.043f,depth*.553f,2.13f,.12f,Recess);
            Box(near+Y*1.46f-Z*.12f,depth*.473f,1.97f,.061f,trim);
            Box(near+Y*1.93f-Z*.154f,depth*.391f,.688f,.039f,Glazing);
            Box(near+Y*2.64f-Z*.274f,depth*.681f,.122f,.635f,Iron);
            for(int j=-1;j<=1;j++)
            {
                Box(near+X*(j*depth*.107f)+Y*1.93f-Z*.182f,.053f,.737f,.064f,Joint);
                Box(near+X*(j*depth*.143f)+Y*.96f-Z*.162f,.067f,1.16f,.063f,Iron);
            }
            Box(near+Y*1.571f-Z*.198f,depth*.426f,.074f,.099f,Zinc);
            Box(near+Y*2.53f-Z*.498f,depth*.326f,.045f,.061f,form==0?Occupied:Joint);
            V drain=near+back*(depth*.5f-.29f)-Z*.12f;
            Tube(drain,drain+Y*(h+.16f),X,-Z,.072f,Rust);
            for(int floor=1;floor*3.02f+2.57f<h;floor++)
            {
                int sideLights=form==3?3:2;
                for(int k=0;k<sideLights;k++)
                {
                    V sash=near+Y*(1.58f+floor*3.02f)+X*((k-(sideLights-1)*.5f)*depth*.745f/sideLights);
                    float w=depth*.55f/sideLights;
                    Box(sash-Z*.049f,w,1.65f,.134f,Ink);
                    Box(sash-Z*.121f,w-.13f,1.54f,.045f,k==floor?0x46514a:Glazing);
                    Box(sash-Z*.146f+Y*.242f,w,.046f,.05f,Iron);
                    Box(sash-Z*.136f-Y*.858f,w+.168f,.088f,.37f,Granite);
                }
            }
            if(form==1 || form==4)
                Cistern(roof+Y*.16f+u*(width*.216f),.698f,form==4?Patina:Iron);
            else if(form==2 || form==5)
            {
                V vent=roof+Y*.57f+u*(width*.201f);
                Box(vent,1.356f,.84f,1.52f,Iron);
                Vent(vent+X*.688f,X,1.26f,.625f);
                Box(vent+Y*.45f,1.51f,.12f,1.69f,Slate);
            }
            else
            {
                V stair=roof+Y*.908f+back*.319f-u*(width*.21f);
                Box(stair,depth*.51f,1.56f,width*.264f,Shale);
                Box(stair+Y*.813f,depth*.57f,.16f,width*.308f,Iron);
                Box(stair+Y*1.398f,.092f,1.19f,.092f,Joint);
            }
        }
    }
}
