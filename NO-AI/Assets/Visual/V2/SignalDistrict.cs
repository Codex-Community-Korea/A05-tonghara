using System;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        const int WireBlack=0x11181b, Recess=0x24343b, Glazing=0x01344e58, Gunmetal=0x3a484d;
        const int Frosted=unchecked((int)0x758ab4bc);

        internal const string RelayTowers="North | exchange towers";

        internal static V RelayBackdrop => CityLayout.FirstRoof+new V(4.15f,34.7f,11.52f);

        // Two symmetric anchors carry the gate. Right-bank towers step up beyond the first landing.
        internal void SignalDistrict(V ring,Action<string,VistaGeometry> emit)
        {
            V datum=ring-Y*18;
            // The vehicle now lands beside the boundary at z=63. Keep each
            // tower inside the non-streamed parcels. The cable eyes follow it.
            V origin=datum-new V(-3,0,95);
            V relay=origin+RelayBackdrop;
            V eastern=origin+CityLayout.Records+new V(14.45f,20.6f,2.82f);
            V western=origin+new V(-21.46f,28.3f,57.78f);
            V spine=datum+new V(0,4.62f,-9.75f);
            Box(spine+X*3,58,1.21f,2.6f,Joint);
            Box(spine+X*3+Y*.61f,58.25f,.18f,2.81f,Iron);
            Box(spine+X*3-Y*.69f,58,.23f,2.07f,Recess);
            Box(spine+X*3+Y*.91f-Z*1.24f,57.8f,.067f,.086f,Iron);
            for(int j=-5;j<=5;j++)
            {
                V a=spine+X*(j*5.2f+3);
                Box(a-Z*1.313f,5.06f,.402f,.046f,WireBlack);
                Box(a-Z*1.354f+Y*.012f,4.96f,.062f,.048f,j%4==0?Frosted:Pearl);
                Box(a-Y*.73f,.156f,.37f,2.3f,Iron);
                for(int s=-1;s<=1;s+=2)
                    Box(a+X*(s*1.72f)+Y*.813f-Z*1.24f,.043f,.406f,.048f,Iron);
            }
            for(int side=-1;side<=1;side+=2)
            {
                V bearing=ring+new V(side*14.22f,-9.95f,.57f);
                Box(bearing-Y*28,2.51f,56,3.2f,Joint);
                Box(bearing-Y*28-Z*1.6f,1.42f,56,.33f,Recess);
                Box(bearing-Y*.3f,3.3f,1.16f,4,Iron);
                for(int j=0;j<5;j++)
                    Box(bearing-Y*(1.6f+j*2.43f)-Z*1.69f,2.75f,.195f,.47f,Zinc);
                for(int j=0;j<3;j++)
                {
                    V pier=spine+X*(side*(8.2f+j*8.2f));
                    Box(pier-Y*26,.91f,51.1f,1.7f,Iron);
                    Box(pier-Y*25-Z*.83f,.48f,48.2f,.18f,Joint);
                    Box(pier-Y*.87f,2.15f,.48f,2.12f,Iron);
                    Box(pier-Y*1.24f,1.41f,.29f,1.58f,Joint);
                }
                // The stays meet the actual outer band, clear of the beacon and both flight axes.
                V terminal=spine+X*(side*23f)+Y*1.36f;
                Box(terminal-Y*.34f,.46f,1.82f,.51f,Ink);
                for(int j=0;j<4;j++)
                {
                    V hook=ring+new V(side*(16.02f-.22f*j),-5.14f-.51f*j,-.41f);
                    Spar(terminal+X*(side*.062f*j),hook,.041f,.041f,WireBlack,4);
                }
                // Backlit cable runs terminate at a cross arm instead of dangling in the mist.
                V start=spine+X*(side*7.35f)+Y*.71f;
                V end=ring+new V(side*8.06f,-.46f,.46f);
                for(int j=0;j<3;j++)
                    Spar(start+X*(side*.175f*j),end+X*(side*.15f*j),.024f,.027f,WireBlack,4);
                Box(end+X*(side*.16f),.64f,.105f,.3f,Joint);
                // Upper cables terminate in a steel lug on the rim and a service winch on the wall.
                V lug=ring+new V(side*14.22f,7.48f,-.58f);
                V winch=side<0 ? western+new V(4.62f,-1.19f,0)
                               : relay+new V(-3.53f,-14.6f,0);
                Box(lug,.71f,.45f,.93f,Joint);
                Box(winch,1.56f,.87f,1.61f,Ink);
                Box(winch+Y*.47f,1.76f,.09f,1.81f,Zinc);
                Bundle(lug,winch);
            }
            Flush("North | gate foundations",emit,Part.Pier);

            // Their overlap is deliberately asymmetric when looking past the moving drone.
            Exchange(relay,7.06f,4.23f,0);
            Exchange(eastern,10.1f,8.04f,1);
            Flush(RelayTowers,emit,Part.Exchange);
            Exchange(western,9.24f,9.21f,3);
            Flush("North | threshold towers",emit,Part.Exchange);
        }

        // Recessed glass, a metal return on all four sides and a projecting
        // drip edge. The mullions stay behind the reveals on an oblique approach.
        void WindowBay(V center,V n,V u,float width,float height,float depth,int tint,bool split)
        {
            V glass=center+n*.028f;
            V a=glass-u*(width*.5f)-Y*(height*.5f),b=a+u*width;
            V c=b+Y*height,d=a+Y*height;
            V outer=n*depth,margin=u*.068f,lip=Y*.091f;
            V e=a+outer-margin-lip,f=b+outer+margin-lip;
            V g=c+outer+margin+lip,h=d+outer-margin+lip;
            Face(a,b,c,d,tint);
            Face(e,f,b,a,Zinc);
            Face(f,g,c,b,Joint);
            Face(g,h,d,c,Ink);
            Face(h,e,a,d,Recess);
            V back=n*(depth+.034f);
            Face(e,e-back,f-back,f,Ink);
            Face(f,f-back,g-back,g,Iron);
            Face(g,g-back,h-back,h,Slate);
            Face(h,h-back,e-back,e,Joint);
            V rail=Y*(height*.67f)+n*.071f;
            Face(a+rail,b+rail,b+rail+Y*.069f,a+rail+Y*.069f,Joint);
            if(split)
            {
                V l=a+u*(width*.46f)+n*.101f,r=l+u*.053f;
                Face(l,r,r+Y*height,l+Y*height,Iron);
            }
        }

        void Exchange(V roof,float width,float depth,int form)
        {
            int side=roof.x<0 ? 1:-1;
            int skin=form==0?0x39464a:form==1?0x5a615d:form==3?0x444e4b:0x58696d;
            // Both corners of the occupied elevation turn into faceted bays.
            // Floor plates continue around the cut stone rather than crossing it.
            float bevel=form==0?1.18f:form==1?1.51f:form==2?.65f:1.04f;
            float off=form==0?.26f:.45f;
            float left=side<0?bevel:off, right=side<0?off:bevel;
            float w=width*.5f,d=depth*.5f;
            V[] Outline(float outwards) => new[]{
                roof+new V(-w-outwards,0,-d+left-outwards*.414f),
                roof+new V(-w-outwards,0,d+outwards),
                roof+new V(w+outwards,0,d+outwards),
                roof+new V(w+outwards,0,-d+right-outwards*.414f),
                roof+new V(w-right+outwards*.414f,0,-d-outwards),
                roof+new V(-w+left-outwards*.414f,0,-d-outwards)};
            var outline=Outline(0);
            Storey(outline,-84,83.61f,skin,Joint,Ink);
            Storey(Outline(.249f),-.39f,.39f,Joint,Slate,Recess);
            Storey(Outline(.113f),0,.17f,Plaster,Stone,Iron);
            int first=side<0?5:3;
            V turn=outline[first],across=outline[(first+1)%6]-turn;
            float spanTurn=across.magnitude;
            V along=across/spanTurn,normal=V.Cross(along,Y);
            V shoulder=turn+across*.5f;
            for(int j=0;j<14;j++)
            {
                V centre=shoulder-Y*(1.87f+j*3.71f);
                bool blind=(j+form)%5==2;
                if(!blind)
                    WindowBay(centre,normal,along,spanTurn*.72f,2.53f,.253f,Glazing,form==1);
                V a=turn-Y*(3.503f+j*3.71f),b=a+across;
                Slab(a,b,b+Y*.222f,a+Y*.222f,normal*.778f,0x697577);
                if((j+form)%4==0)
                {
                    // A deeper corner corbel carries the rare service balcony.
                    V inner=a+normal*.62f-Y*.024f,outer=inner+across;
                    Slab(inner,outer,outer+Y*.258f,inner+Y*.258f,normal*.546f,Joint);
                }
            }
            V shaft=roof+X*(width*side*.21f)+Z*(depth*.136f);
            Box(shaft+Y*1.47f,width*.43f,3.18f,depth*.45f,Iron);
            Box(shaft+Y*3.09f,width*.47f,.22f,depth*.51f,Joint);
            Box(shaft+Y*3.84f,width*.29f,1.34f,depth*.32f,Plaster);
            for(int j=0;j<4;j++)
            {
                V stack=shaft+new V(j*.62f-1.02f,4.13f,-.38f);
                float tall=2.7f+.99f*((j+form)%4);
                Box(stack+Y*(tall*.5f),.18f,tall,.18f,Joint);
                Box(stack+Y*tall,.196f,.204f,.196f,j==form?Frosted:Iron);
            }
            if(form==1 || form==3) Cistern(roof-X*(width*.27f*side)-Z*(depth*.28f),1.15f,Patina);
            for(int wall=0;wall<2;wall++)
            {
                V n=wall==0?-Z:X*side,u=V.Cross(Y,n);
                float span=wall==0?width-left-right:depth-bevel;
                V top=roof+n*(wall==0?d:w)+(wall==0?X*(.5f*(left-right)):Z*(bevel*.5f));
                float pitch=span/5;
                if(form==0 && wall==0)
                {
                    // Two drain stacks against a stepped service bay break the long glass return.
                    V service=top-u*(span*.423f)+n*.42f;
                    Panel(service-Y*24,n,span*.15f,46,.86f,Shale);
                    for(int j=0;j<3;j++)
                    {
                        V line=service+n*.92f+u*(j*.27f-.31f);
                        Box(line-Y*24,.142f,46,.189f,j==1?Ink:Iron);
                    }
                    for(int j=0;j<10;j++)
                    {
                        V q=service-Y*(1.21f+j*4.76f);
                        Panel(q+n*.18f,n,span*.164f,.16f,1.26f,Iron);
                        Panel(q+n*.464f+u*.546f-Y*1.54f,n,.28f,1.54f,.12f,Recess);
                    }
                    Panel(service-Y*.96f,n,span*.18f,.31f,1.02f,Slate);
                }
                for(int k=0;k<5;k++)
                {
                    V rib=top+u*((k-2.41f)*pitch);
                    float push=k==form?.608f:k==4?.309f:.159f;
                    Panel(rib+n*push*.49f-Y*31,n,.33f,62,push+.1f,Joint);
                    Panel(rib+n*push-Y*28,n,.072f,55,.162f,Zinc);
                    if(k==form)
                    {
                        Panel(rib+n*.27f-Y*31,n,.54f,62,.76f,Ink);
                        Panel(rib+n*.63f-Y*30,n,.116f,60,.176f,Iron);
                    }
                }
                for(int i=0;i<15;i++)
                {
                    V row=top-Y*(1.87f+i*3.71f);
                    bool mechanical=form==0 ? i==2 || i==12 : (i+form*2)%6==4;
                    if(mechanical)
                    {
                        Panel(row+n*.39f,n,span+.11f,3.35f,.78f,Recess);
                        for(int grille=0;grille<5;grille++)
                            Panel(row+n*.88f+Y*(grille*.285f-.27f),n,span*.87f,.126f,.49f,Iron);
                        Panel(row+n*.91f-Y*1.31f,n,span+.67f,.351f,1.08f,Slate);
                        for(int j=-1;j<=1;j++)
                            Panel(row+n*1.055f+u*(span*.303f*j),n,.13f,3.42f,.27f,Joint);
                        continue;
                    }
                    for(int k=0;k<5;k++)
                    {
                        if(form==0 && wall==0 && k==0)continue;
                        if(k==form && i%3==1 && form!=0)continue;
                        V pane=row+u*((k-1.91f)*pitch);
                        bool lit=(i*7+k*5+form)%23==1 && (form!=0 || wall!=0 || i<6);
                        bool panelled=form==0 ? wall==1 && k==2 : (k+form*2+wall)%4==1;
                        bool patched=(i+k*3+form)%9==2 && (form!=0 || i<6 || i>10);
                        float inset=panelled?.32f:wall==0?.254f:.211f;
                        WindowBay(pane+Y*(patched?.42f:.048f),n,u,pitch*(panelled?.57f:.768f),
                            patched?1.66f:2.56f,inset,lit?Frosted:(k+i)%5==0?0x24333c:Glazing,(k&1)==0 || form==0);
                        if(patched)
                            Panel(pane+n*.205f-Y*.995f,n,pitch*.72f,.69f,.24f,Iron);
                        if(panelled)
                        {
                            Panel(pane+n*.28f+u*(pitch*.277f),n,pitch*.211f,3.71f,.39f,Iron);
                            Panel(pane+n*.49f+u*(pitch*.22f),n,.059f,3.71f,.074f,Slate);
                        }
                    }
                    V ledge=row-Y*1.52f+n*.32f;
                    Panel(ledge,n,span+.08f,.221f,.81f,0x60737b);
                    if((i+form+wall)%4==0)
                    {
                        Panel(ledge+n*.46f,n,span+.59f,.27f,1.12f,Joint);
                        Panel(ledge+n*.99f+Y*.097f,n,span+.6f,.084f,.1f,Stone);
                        Panel(ledge+n*.94f+Y*.81f,n,span+.22f,.049f,.055f,Ink);
                        for(int k=-4;k<=4;k++)
                            Panel(ledge+n*.94f+Y*.47f+u*(k*span*.123f),n,.056f,.78f,.061f,Iron);
                        Panel(ledge-n*.06f+Y*.75f+u*(span*.29f),n,1.53f,1.36f,.92f,Slate);
                    }
                }
            }
        }
    }
}
