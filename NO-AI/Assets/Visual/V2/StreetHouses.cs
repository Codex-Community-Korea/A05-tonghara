using System;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        // East is a low strip of former repair shops, west is residential. Irregular lengths
        // preserve sightlines across the side lanes from both street level and the first flight.
        void StreetHouses(V seam,Action<string,VistaGeometry> emit)
        {
            ShopLot(seam,-1,.12f,5.87f,5.1f,3.42f,0);
            ShopLot(seam,-1,9.85f,17.68f,5.34f,7.24f,1);
            ShopLot(seam,-1,19.14f,27.59f,4.15f,3.18f,2);
            ShopLot(seam,-1,31.49f,41.16f,5.8f,9.75f,3);
            ShopLot(seam,-1,43.36f,49.56f,5.68f,4.25f,4);
            Flush("North | west tenement street",emit);

            ShopLot(seam,1,10.96f,16.48f,3.83f,3.05f,5);
            ShopLot(seam,1,31.6f,37.1f,3.95f,3.43f,2);
            ShopLot(seam,1,42.37f,49.16f,4.09f,6.45f,1);
            ShopLot(seam,1,53.85f,64.89f,3.84f,4.21f,0);
            ShopLot(seam,-1,54.37f,64.18f,5.74f,6.32f,3);
            Flush("North | workshops",emit);
        }

        void ShopLot(V seam,int side,float a,float b,float depth,float h,int form)
        {
            V u=Z, back=X*side;
            V foot=seam+back*(side<0 ? 7.14f : 6.87f)+u*((a+b)*.5f);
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

            // The side facing the flight path is the rear of the workshop, never a blank box.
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
            V near=middle-Z*(width*.5f);
            Box(near+Y*1.43f-Z*.043f,depth*.553f,2.13f,.12f,Recess);
            Box(near+Y*1.46f-Z*.12f,depth*.473f,1.97f,.061f,trim);
            Box(near+Y*1.93f-Z*.154f,depth*.391f,.688f,.039f,Glazing);
            Box(near+Y*2.64f-Z*.274f,depth*.681f,.122f,.635f,Iron);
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
