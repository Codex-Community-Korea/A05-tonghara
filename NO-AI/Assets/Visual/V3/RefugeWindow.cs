using V = System.Numerics.Vector3;
using static System.MathF;

namespace Signa.Visual
{
    internal sealed partial class RefugeArt
    {
        internal const string Shelter = "LogShelterArtAnchor";
        const uint Cedar = 21u<<24, Honey = 22u<<24, StillLife = 23u<<24,
            BladeTip = 24u<<24, Petal = 25u<<24, Crown = 26u<<24, Bough = 27u<<24;
        const float ShelfY=.718f;
        static readonly V BaseOffset = -Z*.2f;
        static readonly string[] Slider = {"Moving sash","Moving glass"};

        void AtShelter(string name,bool glass=false)
        {
            Anchored(name,Shelter);
            b.pivot=BaseOffset;
            b.glass=glass;
        }
        void TintBare(uint kind)
        {
            for(int i=0;i<b.colors.Count;i++)
                if(b.colors[i]>>24==0)b.colors[i]|=kind<<24;
        }

        // The suspended sash runs behind the fixed worktop. Its track is above
        // the traveller. Complete the opening well before the nearest sill edge.
        internal void Slide(float x,float z,bool opening)
        {
            float run=opening ? Ease(Max((z-.035f)/1.42f,(Abs(x)-.09f)/1.35f)) : 1;
            V offset=BaseOffset+X*(2.084f*run);
            foreach(string id in Slider) parts[id].pivot=offset;
            parts["West pocket door"].pivot=BaseOffset-X*(1.247f*run);
        }

        // Oxidised pins with an actual socket and a broken, off-centre slot.
        // These belong to the wood they pass through, including the moving rail.
        void Peg(V p,float r,float angle)
        {
            V dir=new(Cos(angle),Sin(angle),0);
            V cross=new(-dir.Y,dir.X,0);
            Disc(p,r*1.29f,r*1.2f,0x251b16|Cedar,10);
            Rod(p-Z*.0007f,p-Z*.0033f,r,0x776855|Cedar,9,.83f);
            Disc(p-Z*.0038f,r*.841f,r*.841f,0x5b5244|Cedar,10);
            Block(p-Z*.0043f,dir*r*1.32f,cross*r*.246f,Z*.0007f,0x211e1a|Cedar);
        }

        void UpperReturn()
        {
            // Individual short tongue-and-groove boards behind the header.
            // The rail, not a new sheet, hides their lower ends.
            for(int k=0;k<26;k++){
                float x=-1.45f+.195f*k;
                V c=new(x,2.729f,2.975f+.005f*Sin(k*2.31f));
                uint tint=Shade(0x3e3529,.895f+.117f*Cos(4.11f*k))|OakPlank;
                PlanedWood(c,Y*.453f+X*(.003f*Sin(k)),X*.191f,Z*.079f,tint);
                Box(x-.096f,2.727f,3.011f,.016f,.452f,.033f,0x29251e|Cedar);
            }
            PlanedWood(new(.997f,2.555f,2.918f),X*5.095f,Y*.031f,Z*.093f,0x4f3c2b|Cedar);
            // A few torn fibres across the warm lip of the lintel.
            for(int j=0;j<21;j++){
                float x=-1.387f+.228f*j;
                V p=new(x,2.455f+.027f*(.5f+.5f*Sin(j*3.72f)),2.8588f);
                V d=X*(.051f+.042f*Cos(4.74f*j))+Y*(.002f*Sin(j));
                Triangle(p,p+Y*.0028f,p+d,0x856543|Cedar,0x634937|Cedar,0x5a422e|Cedar);
            }
            // A short vine above the fixed right stile. It stays clear of
            // both running leaves, of the camera path and of the open sky.
            V from=new(2.889f,2.917f,2.803f);
            for(int k=0;k<9;k++){
                V to=from+new V(-.064f,-.042f+.014f*Sin(k),-.028f*Cos(k*2.47f));
                Rod(from,to,.0031f,0x473e25|Bough,4,.89f);
                V dir=new((k%2==0?.061f:-.107f),-.073f-.029f*Sin(1.287f*k),-.024f);
                FoldedLeaf(to,dir,.029f,Shade(0x2d4621,.75f+.18f*Cos(k)));
                from=to;
            }
        }

        void FrontWindow()
        {
            AtShelter("Sill");
            // Worn cabinet and three boards, set back from the 3.04 m door.
            Timber(new(2.541f,.347f,2.849f),X*2.012f,Y*.671f,Z*.101f,0x362c23|Cedar);
            foreach(float x in new[]{1.605f,3.428f}){
                Timber(new(x,.331f,2.235f),Y*.662f,X*.122f,Z*.126f,0x584030|Cedar);
                Timber(new(x,.475f,2.541f),Z*.636f-Y*.261f,Y*.099f,X*.083f,0x473427|Cedar);
                Disc(new(x,.638f,2.046f),.011f,.012f,0x938160|Cedar,8);
            }
            Timber(new(2.538f,.631f,2.114f),X*2.016f,Y*.106f,Z*.131f,0x65452e|Cedar);
            for(int j=0;j<3;j++)
                Timber(new(2.538f,.695f,2.19f+j*.286f),X*2.018f,Z*.283f,Y*.046f,
                    Shade(0xa77d49,R(.93f,1.06f))|Honey);
            Box(2.54f,.685f,2.046f,2.013f,.009f,.006f,0xd7af73|Honey);
            Box(2.54f,.584f,2.073f,1.96f,.011f,.044f,0x241f1a|Cedar);
            Face(new(1.531f,.694f,2.047f),new(1.534f,.708f,2.047f),
                new(1.769f,.704f,2.047f),new(1.72f,.701f,2.047f),0x503923|Honey);

            // Mortise shoulders underneath the apron and short tenons in
            // the table legs give the sunlit edge a visible setback.
            foreach(float x in new[]{1.605f,3.428f}){
                PlanedWood(new(x,.549f,2.235f),X*.158f,Y*.051f,Z*.162f,0x473627|Cedar);
                PlanedWood(new(x,.495f,2.246f),Y*.061f,Z*.338f,X*.109f,0x60462f|Cedar);
                Peg(new(x,.631f,2.0476f),.0128f,x*3.8f);
                Peg(new(x,.418f,2.1707f),.0066f,x*.829f);
            }
            // The only visible saw checks terminate within the existing lip.
            for(int k=0;k<11;k++){
                V a=new(1.71f+k*.151f,.661f-.048f*(.5f+.5f*Sin(k*2.04f)),2.0479f);
                V d=X*(.097f+.035f*Sin(1.28f*k))+Y*(.002f*Cos(k*1.51f));
                Triangle(a,a+Y*.0033f,a+d,0x3d2a1b|Cedar,0x291f1a|Cedar,0x483624|Cedar);
            }
            AtShelter("Sill objects");
            // Thread-bound notebooks with rubbed corners and separate page edges.
            for(int i=0;i<3;i++){
                V mid=new(2.042f-.009f*i,ShelfY+.028f+i*.055f,2.393f+i*.026f);
                float a=.195f+.095f*i;
                V along=new(Cos(a),0,-Sin(a)),across=new(Sin(a),0,Cos(a));
                V u=along*(.396f-.014f*i),v=across*.285f;
                uint cover=(i==1?0x6a4732u:i==0?0x384347u:0x556367u)|StillLife;
                Block(mid,u,Y*.045f,v,0xb1a48a|StillLife);
                foreach(int s in sides)Block(mid+Y*(.024f*s),u*1.035f,Y*.006f,v*1.045f,cover);
                Block(mid-v*.503f,u*1.028f,Y*.052f,across*.012f,cover);
                for(int k=0;k<2;k++)
                    Block(mid-v*.528f-u*(.365f-.05f*k),along*.006f,Y*.036f,across*.002f,0xba9660|StillLife);
            }
            Pottery(new(2.462f,ShelfY,2.37f),.342f,.61f,0x815234);
            Pottery(new(2.913f,ShelfY,2.635f),.423f,.793f,0x603e2e);

            AtShelter("Window rail");
            UpperReturn();
            // Dark heartwood and a thin amber rebate on the illuminated edges.
            Timber(new(1.006f,2.494f,2.94f),X*5.112f,Y*.105f,Z*.16f,0x3d3129|Cedar);
            Box(1.02f,2.437f,3.109f,5.286f,.045f,.269f,0x393127|Cedar);
            Box(1.012f,2.405f,3.105f,5.253f,.029f,.063f,0x856337|Cedar);
            Timber(new(2.435f,.791f,2.976f),X*1.814f,Y*.152f,Z*.089f,0x644a32|Cedar);
            for(int i=0;i<4;i++)
                Timber(new(3.136f+i*.134f,1.418f,2.997f),Y*2.85f,X*.131f,Z*.11f,
                    Shade(0x433c2f,R(.74f,1.12f))|Cedar);
            Stile(3.061f,2.98f,.135f);
            Stile(2.144f,2.978f,.064f);
            Timber(new(2.306f,2.198f,2.977f),X*1.55f,Y*.073f,Z*.065f,0x46392e|Cedar);
            Box(2.306f,2.159f,2.94f,1.55f,.005f,.008f,0xba9257|Cedar);
            AtShelter("Fixed glass",true);
            Pane(1.529f,3.067f,2.991f);

            AtShelter("Moving sash");
            // Only the framed leaf, its hardware and the glass travel on this track.
            Timber(new(.532f,.636f,3.097f),X*1.971f,Y*.131f,Z*.214f,0x573e2a|Cedar);
            Timber(new(.531f,.699f,3.072f),X*1.97f,Z*.306f,Y*.038f,0xa47f4d|Honey);
            Box(.531f,.683f,2.918f,1.969f,.008f,.007f,0xe1b26e|Honey);
            // A deep lower rebate that holds the pane. Its front slopes
            // into the sill and travels behind the fixed work surface.
            Box(.533f,.757f,3.107f,1.893f,.086f,.065f,0x604730|Cedar);
            Box(.533f,.799f,3.104f,1.894f,.006f,.078f,0xb18a55|Honey);
            Face(new(-.414f,.718f,3.019f),new(1.48f,.718f,3.019f),
                 new(1.48f,.792f,3.075f),new(-.414f,.792f,3.075f),0x5c452e|Cedar,0x906f45|Cedar);
            foreach(float x in new[]{-.327f,.268f,.862f,1.412f})
                Disc(new(x,.759f,3.048f),.0068f,.0068f,0x39372b|Cedar,7);
            for(int i=0;i<11;i++)
                Timber(new(-.367f+.179f*i,.338f,3.141f),Y*.598f,X*.178f,Z*.076f,
                    Shade(0x443228,R(.76f,1.13f))|Cedar);
            Timber(new(.536f,.123f,3.067f),X*1.955f,Y*.101f,Z*.086f,0x352b23|Cedar);
            PlanedWood(new(.554f,.186f,3.096f),X*1.91f,Y*.026f,Z*.035f,0x513927|Cedar);
            foreach(float x in new[]{-.33f,.217f,.834f,1.38f})
                Peg(new(x,.124f,3.022f),.0075f,x*3);
            Stile(-.395f,3.106f,.105f);
            Stile(.187f,3.1f,.058f);
            Stile(1.486f,3.097f,.047f);
            Timber(new(.537f,2.208f,3.115f),X*1.898f,Y*.073f,Z*.071f,0x514433|Cedar);
            Box(.532f,2.169f,3.074f,1.893f,.005f,.009f,0xb89964|Cedar);
            Timber(new(.533f,2.372f,3.108f),X*1.944f,Y*.074f,Z*.082f,0x453a2d|Cedar);
            foreach(float x in new[]{-.313f,1.382f}){
                Disc(new(x,2.38f,3.039f),.046f,.046f,0x251f1e|Cedar,14);
                Disc(new(x,2.38f,3.034f),.019f,.019f,0xb88e55|Cedar,12);
                Peg(new(x,2.38f,3.031f),.011f,x);
            }
            // A metal pull on the jamb, out of the path of the desk.
            foreach(float y in new[]{1.104f,1.414f})
                Box(-.401f,y,3.029f,.048f,.052f,.092f,0x8c7955|Cedar);
            Rod(new(-.401f,1.095f,2.978f),new(-.401f,1.425f,2.978f),.014f,0x413d31|Cedar,8);
            Timber(new(1.533f,2.21f,3.115f),X*.134f,Y*.073f,Z*.075f,0x45392d|Cedar);
            Timber(new(1.547f,.391f,3.176f),Y*.746f,X*.096f,Z*.072f,0x493525|Cedar);
            // Inset tenon covers the joint between the fixed cabinet and the slide.
            Timber(new(1.479f,.411f,3.134f),Y*.791f,X*.133f,Z*.114f,0x4a3825|Cedar);
            AtShelter("Moving glass",true);
            Pane(-.405f,1.587f,3.126f);
            // The planting is rooted on the east return, beyond the running
            // track. This batch never participates in Slide, even on re-entry.
            AtShelter("East flower box");
            b.pivot+=new V(2.16f,0,.355f);
            Pottery(new(-.096f,.704f,3.366f),.205f,.649f,0x6c472f);
            foreach(float x in new[]{-.315f,1.394f})
                Box(x,.242f,3.36f,.103f,.484f,.193f,0x493729|Cedar);
            Box(.538f,.589f,3.36f,1.921f,.232f,.257f,0x332d21|Cedar);
            Box(.538f,.686f,3.365f,1.938f,.029f,.267f,0x5d5e41|Cedar);
            // The blades closest to the glass are shorter and arch across each other.
            for(int i=0;i<127;i++){
                float x=R(-.237f,1.435f);
                float depth=R(0,1);
                float reach=Min(.185f,Min(x+.414f,1.535f-x)*.66f);
                Rush(new(x,.693f,3.248f+.18f*depth),.6f+.405f*depth+.077f*Sin(x*6)+R(-.057f,.113f),reach);
            }
            foreach(float x in new[]{-.14f,.324f,.628f,1.028f,1.317f})
                Aster(new(x,.702f,R(3.286f,3.428f)),.981f+.256f*Abs(Sin(6*x)),.875f);
            // A loose tier of broad leaves behind the fine grass conceals the
            // low stone course without turning the entire skyline into a hedge.
            for(int i=0;i<23;i++)
                FanLeaves(new(-.274f+i*.075f,.708f,3.474f),1.01f+.074f*Sin(.79f*i));
            Orchard();
            CabinJoinery();
            NearWood();
            SashGarden();
            TrampledSoil();
        }

        void Stile(float x,float z,float width)
        {
            Timber(new(x,1.559f,z),Y*1.705f,X*width,Z*.09f,0x4b3929|Cedar);
            Box(x-width*.46f,1.569f,z-.046f,.006f,1.633f,.006f,0xa9895b|Cedar);
            Box(x+width*.51f,1.569f,z+.006f,.014f,1.635f,.052f,0x282e28|Cedar);
            foreach(float y in new[]{.861f,2.308f})Disc(new(x,y,z-.049f),.008f,.008f,0x352e23|Cedar,7);
        }

        void Pane(float x0,float x1,float z)
        {
            Face(new(x0,.714f,z),new(x1,.714f,z),new(x1,2.415f,z),new(x0,2.415f,z),0xffffff);
        }

        void Pottery(V p,float height,float sprig,uint clay)
        {
            float r=height*.493f;
            // Wheel-thrown clay. The underside of the lip is open to the
            // viewer, with a stepped heel and soil recessed below the rim.
            void Ring(float y0,float r0,float y1,float r1,uint c){
                const int n=30;
                V Point(int j,float y,float width){
                    float a=2*PI*j/n;
                    return p+Y*(height*y)+new V(Cos(a),0,Sin(a))*(r*width*(1+.005f*Sin(3*a)));
                }
                for(int j=0;j<n;j++)
                    Face(Point(j,y0,r0),Point(j+1,y0,r0),Point(j+1,y1,r1),Point(j,y1,r1),c|Clay);
            }
            Ring(0,.873f,.026f,.976f,Shade(clay,.55f));
            Ring(.026f,.976f,.066f,.994f,Shade(clay,.82f));
            Ring(.066f,.994f,.798f,1.254f,clay);
            Ring(.798f,1.254f,.829f,1.253f,Shade(clay,.73f));
            Ring(.829f,1.253f,.851f,1.342f,Shade(clay,.58f));
            Ring(.851f,1.342f,.87f,1.362f,Shade(clay,.66f));
            Ring(.87f,1.362f,.974f,1.366f,Shade(clay,.82f));
            Ring(.974f,1.366f,1,1.332f,Shade(clay,1.28f));
            Ring(1,1.332f,1,1.171f,Shade(clay,1.19f));
            Ring(1,1.171f,.936f,1.142f,Shade(clay,.56f));
            Rod(p+Y*(height*.907f),p+Y*(height*.944f),r*1.154f,0x2a2518|StillLife,24);
            for(int i=0;i<23;i++){
                float a=i*2.39f;
                V pebble=p+Y*(height*.944f)+new V(Cos(a),0,Sin(a))*r*(.3f+.704f*(i%7)/6);
                Rod(pebble,pebble+Y*(.0035f+.002f*Cos(a)),.0045f,
                    (i%3==0?0x7d7b35u:0x4c4127u)|StillLife,4,.68f);
            }
            for(int i=0;i<6;i++){
                float a=i*2.4f;
                V stem=p+Y*(height*.933f)+new V(Cos(a)*r*.42f,0,Sin(a)*r*.325f);
                V end=stem+new V(Cos(a)*.128f,sprig*R(.58f,1.01f),Sin(a)*.065f);
                // A shorter pair of laterals opens a gap between the blossoms.
                if(i%2==1)end=V.Lerp(stem,end,.702f+.077f*Sin(2.31f*i));
                V joint=V.Lerp(stem,end,.417f)+new V(.031f*Sin(a+.57f),0,-.023f*Cos(a));
                Rod(stem,joint,.0047f,0x596333|StillLife,5,.73f);
                Rod(joint,end,.00343f,0x7b8442|StillLife,4,.51f);
                for(int k=2;k<10;k++){
                    float f=a+2.4f*k;
                    V d=new V(Cos(f),R(.36f,.96f),Sin(f)*.55f)*R(.085f,.144f);
                    uint tone=Shade(k%3==1?0x72822au:0x536527u,R(.74f,1.15f));
                    if((i+k)%4==0 || k==9)continue;
                    float t=k*.103f;
                    V leaf=t<.417f?V.Lerp(stem,joint,t/.417f):V.Lerp(joint,end,(t-.417f)/.583f);
                    d.Y*=.75f;
                    FoldedLeaf(leaf,d,.024f+.003f*Sin(f),tone);
                }
                if(i%2==0)Flower(end,.575f+.041f*Sin(a),SunLeaf);
            }
        }

        void Rush(V foot,float height,float radius)
        {
            for(int i=0;i<8;i++){
                float a=R(0,6.283f);
                V dir=new(Cos(a),0,Sin(a));
                V lean=dir*(radius*R(.47f,1.16f));
                float h=height*R(.56f,1.06f);
                float curve=R(-.47f,.25f);
                float width=R(.009f,.025f);
                uint c=Shade(i%3==0?0x91aa35u:0x638021u,R(.72f,1.18f))|BladeTip;
                Ribbon(foot,lean,h,width,curve,c);
            }
        }
        void Aster(V foot,float height,float size)
        {
            V knot=foot+Y*(height*.67f)+X*R(-.076f,.076f);
            V end=foot+Y*height+new V(R(-.083f,.086f),0,R(-.071f,.065f));
            Rod(foot,knot,.009f,0x375128|Petal,4,.74f);
            Rod(knot,end,.0067f,0x617835|Petal,4,.63f);
            for(int j=0;j<5;j++){
                V p=V.Lerp(knot,end,.064f+j*.151f);
                float side=j%2==0?1:-1;
                V bend=p+new V(side*(.143f-.014f*j),.138f,R(-.052f,.06f))*size;
                V tip=bend+new V(.112f*side,R(-.088f,.018f),.03f)*size;
                V w=new V(.026f*side,-.032f,.053f)*size;
                Triangle(p,bend-w,tip,0x355522|Petal,0x355522|Petal,0x678333|Petal);
                Triangle(p,tip,bend+w,0x517124|Petal,0x91a94c|Petal,0x91a94c|Petal);
            }
            Flower(end,size,Petal);
        }
        void Flower(V p,float size,uint tag)
        {
            float r=.087f*size;
            if(tag==SunLeaf || tag==Petal){
                // The pale bracts cup a warm centre. Each midrib rises from
                // a different plane, revealing the underside from the desk.
                float turn=p.X*2.713f+5.04f*p.Z;
                V up=V.Normalize(new V(.24f*Sin(turn),.86f,-.42f+.128f*Cos(turn)));
                V right=V.Normalize(V.Cross(up,Z));
                V back=V.Cross(right,up);
                for(int j=0;j<7;j++){
                    float length=R(.87f,1.18f);
                    if(j==6)continue;
                    float a=PI*j/3+turn;
                    V ray=Cos(a)*right+Sin(a)*back;
                    V span=(-Sin(a)*right+Cos(a)*back)*r;
                    V mid=p+ray*(r*.58f)+up*(.112f*r);
                    V peak=p+ray*(r*length)+up*(r*(.364f+.198f*Sin(a+turn)));
                    V outer=mid+up*(.068f*r);
                    V w=span*(.247f+.034f*Sin(j));
                    uint cool=0x929d79|tag,ivory=0xe2e6cb|tag,warm=0xf6f2db|tag;
                    Face(p,outer-w,peak-span*.11f,mid,cool,ivory);
                    Face(p,mid,peak+span*.11f,outer+w,cool,warm);
                    Triangle(mid,peak-span*.11f,peak+span*.11f,ivory,warm,warm);
                }
                Rod(p-up*(r*.038f),p+up*(.233f*r),r*.214f,0xd1912d|tag,8,.81f);
                Rod(p+up*(.232f*r),p+up*(.278f*r),r*.163f,0xffc94d|tag,7,.668f);
                return;
            }
            for(int j=0;j<7;j++){
                float a=2*PI*j/7f;
                V d=new(Cos(a),.282f+Sin(a)*.37f,Sin(a));
                V w=new V(-Sin(a),.24f*Cos(a),Cos(a))*(.36f*r);
                V mid=p+d*r*.64f;
                V tip=p+d*r*R(.87f,1.18f);
                Face(p,mid-w,tip,mid+w,0xc6d4ae|tag,0xfffee4|tag);
            }
            Rod(p,p+Y*.012f,r*.206f,0xe4bc58|tag,6);
        }

        void FanLeaves(V foot,float height)
        {
            V branch=foot+Y*(height*.714f);
            Rod(foot,branch,.009f,0x3e592f|Petal,3,.53f);
            for(int j=0;j<7;j++){
                float a=j*2.39996f;
                V start=branch-Y*R(.008f,.165f);
                V tip=foot+new V(.102f*Cos(a),height*R(.944f,1.044f),.061f*Sin(a));
                V m=V.Lerp(start,tip,.624f)+Y*.042f-X*.046f;
                V w=new(.028f,-.019f*Cos(a),.012f*Sin(a));
                uint c=Shade(0x647f47,R(.61f,.952f))|Petal;
                Triangle(start,m-w,tip,Shade(c,.53f),Shade(c,.53f),c);
                Triangle(start,tip,m+w,Shade(c,.69f),Shade(c,1.19f),Shade(c,1.19f));
            }
        }
        void Orchard()
        {
            AtShelter("Wild oats");
            // A second rank starts beyond the fixed sill. Keep its roots out
            // of the door and off the playable west turn.
            for(int i=0;i<135;i++){
                float x=R(1.862f,3.82f),z=R(3.815f,5.391f);
                Rush(new(x,.012f,z),R(1.54f,1.821f)+.075f*Sin(x*6),.177f);
                if(i%19==0)Aster(new(x,.016f,z),R(1.746f,2.169f),R(.84f,1.26f));
            }
            for(int j=0;j<22;j++){
                float x=R(1.733f,2.05f);
                Rush(new(x,.018f,R(3.82f,4.38f)),R(1.59f,1.822f),.091f);
            }
            for(int j=0;j<34;j++)
                FanLeaves(new(1.816f+.071f*j,.014f,4.682f),1.691f+.096f*Sin(j*.54f));
        }
    }
}
