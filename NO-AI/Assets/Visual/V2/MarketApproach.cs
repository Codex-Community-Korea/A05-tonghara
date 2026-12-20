using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        // Two turn decisions. Keep a quiet road between them, with no live objective marker.
        const int BrassPaint=0x32dfac34, RubbedPaint=0xab8541, RoadAsh=0x555a55;

        internal void WornCrossing(V p,V size,bool zebra)
        {
            // Keep the original footprint, removing the tall white sides of the blockout.
            V along=zebra?Z:X, across=zebra?X:Z;
            float width=zebra?size.x:size.z,span=zebra?size.z:size.x;
            int count=zebra?7:3;
            int seed=(int)((p.x+12)*19);
            V origin=new V(p.x,.006f,p.z);
            for(int j=0;j<count;j++)
            {
                float phase=(j+.5f)/count-.5f;
                float wear=((seed+5*j)%11)*.009f;
                V q=origin+along*(phase*span)+across*(width*(wear-.045f)*.65f);
                float length=span/count-.001f-((seed+j)%7==1?.016f:0);
                int tint=zebra?((j+seed)%5==0?0x82847c:0x8c8d83):0x777b74;
                MarketBeam(q-along*(length*.5f),q+along*(length*.5f),across,width*(.96f-wear),.004f,tint);
                if(!zebra || (seed+j)%3!=0)continue;
                V chip=q+across*(width*((seed+j)%2==0?.442f:-.442f))+Y*.003f;
                Box(chip,.021f+wear,.003f,.016f+wear*.55f,RoadAsh);
            }
        }

        void BentMark(V tip,float run,float spread,float width)
        {
            // Mitre the two arms. Each face is wound upwards with no shared top area.
            V inner=tip-X*width;
            for(int s=-1;s<=1;s+=2)
            {
                V a=tip-X*run+Z*(s*spread), b=a-X*width;
                if(s>0) Face(tip,inner,b,a,BrassPaint);
                else Face(tip,a,b,inner,BrassPaint);
                V nick=(a+b)*.5f-Z*(s*.108f)+X*(run*.108f/spread)+Y*.002f;
                Box(nick,.053f,.002f,.019f,RubbedPaint);
            }
        }

        internal void MarketApproach(V low)
        {
            // Cross street y=0. First bend is in the clear strip z=19.16..20.06
            // between the broken white lane and the near edge of the crossing.
            V elbow=low+new V(-7.85f,.009f,-1.92f);
            Box(elbow-Z*.242f,.21f,.004f,.296f,BrassPaint);
            Box(elbow+X*.249f,.708f,.004f,.183f,BrassPaint);
            Box(elbow+X*.838f,.414f,.004f,.177f,BrassPaint);
            V tip=elbow+X*1.306f;
            BentMark(tip,.396f,.381f,.21f);
            // Worn-through points, fixed to the painted stroke.
            for(int j=0;j<6;j++)
                Box(elbow+new V(.052f+.149f*j,.003f,((j*7)%5-2)*.026f),
                    .027f+.011f*(j%3),.003f,.026f,j%3==0?RoadAsh:RubbedPaint);

            // Last chevron lies on the public road just before the raised market apron.
            V point=low+new V(-1.83f,.009f,-.245f);
            BentMark(point,.644f,.552f,.243f);

            // Galvanized nosing bed is seated on the apron at +12 mm.
            V sill=low-X*.157f+Y*.018f;
            Box(sill,.302f,.009f,1.82f,Iron);
            for(int i=-4;i<=4;i++)
                Box(sill+Z*(i*.197f)+Y*.007f,.237f,.006f,.178f,
                    i==0||i==2?0xc39335:BrassPaint);
            for(int i=0;i<9;i++)
                Box(sill+new V(.054f-(i%4)*.041f,.011f,(i-4)*.129f),
                    .036f+.01f*(i%3),.003f,.019f,RubbedPaint);
        }

        void WornFlight(V low,V pitch,float width,int steps,V n,V u)
        {
            V along=n*V.Dot(n,pitch)+Y*(pitch.y*.52f);
            for(int j=0;j<steps;j++)
            {
                V mid=low+pitch*(j+.5f);
                V nose=mid-along*.5f;
                // A bright return just above the foot of each flight, one at the crest.
                if(j==1 || j==steps-2)
                {
                    for(int k=-2;k<=2;k++)
                    {
                        V p=nose+n*.023f+u*(width*k*.19f);
                        Panel(p-Y*.024f,n,width*.183f,.063f,.047f,k==0?RubbedPaint:BrassPaint);
                    }
                }
                // Broken boot polish along the front lip. Do not raise the walking plane.
                float centre=((j*7)%9-4)*.032f;
                for(int s=-1;s<=1;s+=2)
                {
                    V q=nose+n*.023f+u*(centre+s*.173f)+Y*.004f;
                    Panel(q,n,.104f+.031f*((j+3+s)%4),.006f,.03f,j%3==0?Putty:0x919993);
                }
            }
        }

        internal void TurningEdge(V p,V size)
        {
            // East kick plate ends before the next riser. No overhead or crosswise bar.
            V rim=p+X*(size.x*.5f-.031f)+Y*(size.y*.5f)-Z*.197f;
            Box(rim+Y*.069f,.064f,.148f,1.752f,Joint);
            Box(rim+Y*.146f,.073f,.021f,1.754f,Iron);
            for(int k=-2;k<=2;k++)
            {
                V q=rim+Z*(k*.322f);
                Box(q-X*.035f+Y*.081f,.01f,.063f,.295f,k==0?RubbedPaint:BrassPaint);
                Box(q+X*.035f+Y*.069f,.024f,.152f,.063f,Slate);
            }
        }

        internal void StairGuard(V centre,V size,bool outer)
        {
            V along=outer?Z:X;
            V across=outer?X:Z;
            float length=outer?size.z:size.x;
            V root=centre-Y*(size.y*.5f);
            // Follow the solid edge, even when the director moves a landing.
            Panel(root+Y*.067f,across,length,.134f,.098f,Joint);
            Panel(root+Y*.113f,across,length-.025f,.027f,.102f,outer?BrassPaint:Slate);
            int count=outer?2:3;
            for(int i=0;i<=count;i++)
            {
                V p=root+along*((length-.104f)*((float)i/count-.5f));
                Box(p+Y*(size.y*.5f),.056f,size.y-.032f,.056f,Iron);
                Box(p+Y*.159f,.091f,.113f,.091f,Grout);
                Box(p+Y*(size.y-.088f),.064f,.081f,.064f,outer?RubbedPaint:Enamel);
            }
            Panel(root+Y*(size.y*.53f),across,length-.08f,.034f,.032f,Iron);
            Panel(root+Y*(size.y-.032f),across,length,.064f,.065f,outer?0xae752e:Slate);
        }

        // The widened upper flight runs wall to wall. Recess the grip clear of
        // downpipes and sill returns, then support its exposed end above the roofs.
        void WallGrip(V low,V pitch,int steps,V across,int sign,float width)
        {
            V outwards=across*sign;
            V near=low+outwards*(width*.5f-.33f)+Y*.786f;
            V far=near+pitch*steps;
            V a=near+pitch*.65f,b=far-pitch*.45f;
            MarketBeam(a,b,across,.058f,.063f,0xbc8436);
            for(int i=0;i<=5;i++)
            {
                V p=a+(b-a)*(i*.2f);
                Box(p,.076f,.085f,.087f,i==0?BrassPaint:Iron);
                if(p.y<5.33f)
                {
                    Box(p+outwards*.174f-Y*.061f,.362f,.045f,.05f,Joint);
                    Box(p+outwards*.318f-Y*.073f,.056f,.158f,.098f,Slate);
                    Box(p-Y*.048f,.047f,.084f,.05f,Iron);
                }
                else
                {
                    Box(p-Y*.421f,.044f,.862f,.046f,Iron);
                    Box(p-Y*.768f,.092f,.125f,.109f,Joint);
                }
            }
        }

        // New service fillers use the exact width of their G2 blocks. All slots are
        // shallow details under foot, including the narrow power-deck sill.
        void ServiceGrate(float w,float h,float d)
        {
            float top=h*.5f;
            Box(-Y*.014f,w-.004f,h-.028f,d-.004f,Joint);
            int bars=(int)System.Math.Ceiling(d/.09f);
            float pitch=(d-.07f)/bars;
            for(int i=0;i<bars;i++)
                Box(new V(0,top-.014f,(i-(bars-1)*.5f)*pitch),
                    w-.059f,.026f,pitch*.56f,i%7==2?0x816049:Iron);
            for(int s=-1;s<=1;s+=2)
            {
                Box(X*(s*(w*.5f-.019f))+Y*(top-.021f),.034f,.042f,d-.006f,Slate);
                Box(Z*(s*(d*.5f-.018f))+Y*(top-.022f),w-.073f,.042f,.031f,Iron);
            }
        }

        void StairEnamel(V foot)
        {
            // A small oblique stair symbol on the corner post. Seen both along the street
            // and when turning from the forest, outside the main walk and the east sidewalk.
            V side=new V(.68f,0,-.7332f).normalized;
            V normal=V.Cross(Y,side);
            V c=foot+Y*1.512f;
            Box(foot+Y*.067f,.242f,.134f,.243f,Grout);
            Box(foot+Y*.761f,.082f,1.405f,.082f,Iron);
            Box(foot+Y*.207f,.124f,.188f,.124f,Joint);
            void Bar(V p,float length,float h,float depth,int tint)
            {
                V end=side*(length*.5f);
                MarketBeam(p-end,p+end,Y,h,depth,tint);
            }
            Bar(c,1.048f,.639f,.106f,Joint);
            Bar(c+normal*.059f,.992f,.594f,.017f,BrassPaint);
            Bar(c+normal*.073f,.938f,.541f,.016f,ShopBlack);
            Bar(c+Y*.331f,1.083f,.047f,.177f,Slate);
            V face=c+normal*.091f;
            for(int i=0;i<4;i++)
            {
                V a=face+side*(i*.153f-.212f)+Y*(i*.096f-.191f);
                Bar(a,.155f,.048f,.016f,BrassPaint);
                Bar(a-side*.062f-Y*.046f,.038f,.103f,.016f,BrassPaint);
            }
            V head=face+Y*.17f-side*.033f;
            MarketBeam(head-side*.327f-Y*.221f,head,normal,.016f,.045f,Bone);
            Bar(head-side*.065f,.149f,.046f,.018f,Bone);
            Bar(head-Y*.056f,.044f,.148f,.018f,Bone);
        }
    }
}
