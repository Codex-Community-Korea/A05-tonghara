using UnityEngine;
using V=UnityEngine.Vector3;

namespace Signa.Visual
{
    internal sealed partial class VistaGeometry
    {
        // Two turn decisions. Keep a quiet road between them, with no live objective marker.
        const int BrassPaint=0x04cc9936, RubbedPaint=0x04987b4e, RoadAsh=0x555a55, OldOchre=0x048f7138;

        void BentMark(V tip,float run,float spread,float width)
        {
            // Mitre the two arms. Each face is wound upwards with no shared top area.
            V inner=tip-X*width;
            for(int s=-1;s<=1;s+=2)
            {
                V a=tip-X*run+Z*(s*spread), b=a-X*width;
                if(s>0) Face(tip,inner,b,a,OldOchre);
                else Face(tip,a,b,inner,OldOchre);
                V nick=(a+b)*.5f-Z*(s*.108f)+X*(run*.108f/spread)+Y*.002f;
                Box(nick,.053f,.002f,.019f,RubbedPaint);
            }
        }

        // Painted targets, not range indicators. A 36 cm portion of the west
        // landing arc falls off the flat landing and must follow the tread.
        internal void PracticePaint(bool landing)
        {
            V c=landing?new V(10.30f,2.80f,21.72f):new V(1.65f,0,19.45f);
            float radius=landing?.55f:.82f, stroke=landing?.044f:.052f;
            const int mint=Scuffed|0x5eae91, dry=Scuffed|0x86bda8;
            V Point(float angle,float r,bool onPan)
            {
                V p=c+X*(r*Mathf.Cos(angle))+Z*(r*Mathf.Sin(angle));
                if(!onPan) return p+Y*.010f;
                // The penultimate pan of the 17-step lower flight. Leave its
                // vertical lips and the horizontal gap to the landing unpainted.
                const float run=4.3f/17, rise=2.8f/17;
                p.y=2.8f-1.5f*rise+(p.x-(10.3f-1.5f*run))*(.52f*rise/run)+.007f;
                return p;
            }
            void Arc(float first,float last,int count,bool pan=false)
            {
                for(int j=0;j<count;j++)
                {
                    float a=Mathf.Lerp(first,last,j/(float)count);
                    float b=Mathf.Lerp(first,last,(j+1f)/count);
                    if(j%11==3)a+=.021f;
                    float r=radius-(j%6==2?.007f:0);
                    Face(Point(a,r,pan),Point(a,radius-stroke,pan),
                         Point(b,radius-stroke,pan),Point(b,r,pan),j%7==1?dry:mint);
                }
            }
            if(landing)
            {
                Arc(-1.82f,-.29f,14);
                Arc(-.236f,1.82f,19);
                Arc(2.16f,2.61f,5,true);
                Arc(-2.61f,-2.16f,5,true);
            }
            else
            {
                // Gap on the south-east arc for the existing white lane dash.
                Arc(-.30f,1.41f,18);
                Arc(1.52f,3.69f,23);
                Arc(3.75f,5.66f,20);
            }
            // Two short calibration strokes. Keep the centre and edges open.
            for(int side=-1;side<=1;side+=2)
            {
                V tangent=(landing?X:Z)*(radius*.19f);
                V axis=(landing?Z:-X);
                V m=c+axis*(radius*.68f*side)+Y*.010f;
                V lip=axis*(landing?.022f:.026f);
                Face(m-tangent-lip,m-tangent+lip,m+tangent+lip,m+tangent-lip,dry);
            }
        }

        // A double arc opens towards the release point. A single open arc
        // marks touchdown. In both cases the interior stays clear of labels.
        internal void DrillPaint(bool start,float floor)
        {
            V centre=start?DroneCrossing.DrillPad:DroneCrossing.DrillLanding;
            centre.y=0;
            V release=new V(-4.2f,0,25.35f);
            V forward=(release-centre).normalized;
            V cross=V.Cross(Y,forward);
            centre.y=floor+.007f;
            const int mint=Scuffed|0x69bfa5, worn=Scuffed|0x83c4af;
            V Point(float angle,float radius) =>
                centre+radius*(forward*Mathf.Cos(angle)+cross*Mathf.Sin(angle));
            void Arc(float radius,float stroke,float opening)
            {
                const int count=68;
                for(int i=0;i<count;i++)
                {
                    if(i==16 || i==51) continue;
                    float pitch=(Mathf.PI*2-opening*2)/count;
                    float a=opening+pitch*i, b=a+pitch;
                    if(i%19==6)a+=.014f;
                    float edge=radius-(i%13==4?.007f:0);
                    Face(Point(a,radius-stroke),Point(a,edge),
                         Point(b,edge),Point(b,radius-stroke),i%9==5?worn:mint);
                }
            }
            if(start)
            {
                // Northern edge of the broken white lane is z=19.145.
                Arc(.91f,.062f,.294f);
                Arc(.739f,.043f,.37f);
                V middle=centre+forward*.29f;
                V side=cross*.464f,lip=forward*.052f;
                Face(middle-side-lip,middle-side+lip,middle+side+lip,middle+side-lip,worn);
            }
            else Arc(.842f,.079f,.246f);
        }

        internal void MarketApproach(V low)
        {
            // Cross street y=0. First bend is in the clear strip z=19.16..20.06
            // between the broken white lane and the near edge of the crossing.
            V elbow=low+new V(-7.85f,.009f,-1.92f);
            Box(elbow-Z*.203f,.149f,.004f,.257f,OldOchre);
            Box(elbow+X*.22f,.588f,.004f,.142f,OldOchre);
            Box(elbow+X*.716f,.344f,.004f,.136f,OldOchre);
            V tip=elbow+X*1.092f;
            BentMark(tip,.323f,.323f,.167f);
            // Worn-through points, fixed to the painted stroke.
            for(int j=0;j<6;j++)
                Box(elbow+new V(.042f+.122f*j,.003f,((j*7)%5-2)*.026f),
                    .027f+.011f*(j%3),.003f,.026f,j%3==0?RoadAsh:RubbedPaint);

            // Last chevron lies on the public road just before the raised market apron.
            V point=low+new V(-1.83f,.009f,-.245f);
            BentMark(point,.552f,.476f,.182f);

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

        // External stringers are parallel to the incline. Keep the last third of
        // the shop-side rail open at the turn, and put every brace below the pans.
        void EntryStringers(V low,V pitch,V u,int steps,float width)
        {
            V inset=u*(width*.5f-.07f);
            V a=low+pitch*2-inset,b=low+pitch*(steps-6)-inset;
            for(int i=0;i<3;i++)
            {
                V p=a+(b-a)*(.5f*i);
                Box(p+Y*.316f,.052f,.914f,.046f,Joint);
                Box(p+Y*.047f,.134f,.162f,.083f,Iron);
                Box(p+Y*.748f,.066f,.083f,.061f,i==0?BrassPaint:Slate);
            }
            MarketBeam(a+Y*.779f,b+Y*.779f,u,.06f,.062f,0x986632);
            MarketBeam(a+Y*.372f,b+Y*.372f,u,.029f,.029f,Iron);

            V rim=u*(width*.5f-.033f);
            V first=low+pitch*4+rim,last=low+pitch*(steps-.58f)+rim;
            MarketBeam(first-Y*.60f,last-Y*.60f,u,.112f,.081f,Joint);
            MarketBeam(first-Y*.612f,last-Y*.612f,u,.125f,.026f,Iron);
            for(int j=0;j<6;j++)
            {
                V p=first+(last-first)*(j/6f);
                V q=first+(last-first)*((j+1)/6f);
                MarketBeam(p-Y*(j%2==0?.294f:.57f),q-Y*(j%2==0?.57f:.294f),u,.079f,.066f,Iron);
                V shoe=p-Y*.214f+u*.067f;
                Box(shoe,.149f,.127f,.027f,0x465357);
                for(int t=-1;t<=1;t+=2)
                    Box(shoe+new V(t*.041f,t*.023f,-.018f),.027f,.027f,.016f,t<0?Oxide:Zinc);
            }
            // The leg is under the low part of the stair, inside its old headroom.
            V foot=first+pitch*2-u*.073f;
            float length=foot.y-low.y-.242f;
            Box(foot-Y*(.242f+length*.5f),.106f,length,.144f,Iron);
            Box(foot-Y*(foot.y-low.y-.072f),.236f,.121f,.251f,Joint);
            Box(foot-Y*.538f,.154f,.186f,.198f,Grout);
            MarketBeam(foot-Y*.853f,foot+pitch*1.41f-Y*.313f,u,.069f,.085f,Slate);
        }

        // The cantilever and its tie plates are above the cut-through. The one
        // ground anchor stays on the shop corner, clear of the route underneath.
        void TurnJoists(V centre,V size)
        {
            V rim=centre-Y*(size.y*.5f)+Z*(.075f-size.z*.5f);
            V rear=rim+Z*(size.z-.15f);
            Box(rim-Y*.087f,size.x-.012f,.174f,.093f,Joint);
            Box(rim-Y*.173f,size.x+.038f,.041f,.158f,Iron);
            Box(rim+Y*.151f-Z*.081f,size.x-.056f,.079f,.032f,Slate);
            for(int j=-1;j<=1;j++)
            {
                V offset=X*(j*(.5f*size.x-.103f));
                V beam=rim+offset+Z*(.5f*size.z-.075f);
                Box(beam-Y*.081f,.076f,.149f,size.z-.185f,Joint);
                Box(beam-Y*.168f,.128f,.039f,size.z-.153f,Grout);
                V joint=rim+offset-Z*.103f;
                Box(joint+Y*.042f,.158f,.393f,.03f,Iron);
                for(int k=-1;k<=1;k+=2)
                    Box(joint+Y*(.064f+k*.127f)-Z*.019f,.04f,.04f,.017f,j==1?Oxide:Zinc);
            }
            V leg=rear+X*(size.x*.5f-.075f);
            Box(leg-Y*(leg.y*.5f)-X*.059f,.034f,leg.y-.024f,.221f,Grout);
            Box(leg+X*.061f-Y*(leg.y*.5f),.033f,leg.y-.023f,.221f,Grout);
            Box(leg-Y*.382f,.192f,.227f,.214f,Iron);
            MarketBeam(leg-Y*.431f,leg-Y*.163f-Z*1.16f,X,.129f,.117f,Slate);
            MarketBeam(leg-Y*.402f,leg-Y*.086f-X*.974f,Z,.124f,.112f,Grout);
        }

        void WornFlight(V low,V pitch,float width,int steps,V n,V u)
        {
            V along=n*V.Dot(n,pitch)+Y*(pitch.y*.52f);
            for(int j=0;j<steps;j++)
            {
                V mid=low+pitch*(j+.5f);
                V nose=mid-along*.5f;
                // A bright return just above the foot of each flight, one at the crest.
                if(j==1 || j==steps-2 || (n.z>.9f && j==steps/2))
                {
                    for(int k=-2;k<=2;k++)
                    {
                        if(n.z>.9f && (k==-2 || (j==steps/2 && Mathf.Abs(k)>1)))continue;
                        V p=nose+n*.023f+u*(width*k*.19f);
                        Panel(p-Y*.024f,n,width*.183f,.063f,.047f,n.z>.9f?(k==0?0x04deb24a:0x04d09d39):(k==0?RubbedPaint:BrassPaint));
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
