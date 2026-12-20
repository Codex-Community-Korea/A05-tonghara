using V = System.Numerics.Vector3;
using static System.MathF;

namespace Signa.Visual
{
    internal sealed partial class RefugeArt
    {
        const uint OakPlank=28u<<24, CutFace=29u<<24, Spring=30u<<24, LeafBack=31u<<24;

        void CabinJoinery()
        {
            // The narrow, unglazed leaf runs west on the other side of the header.
            // Keep both panels and the flower box outside the walking corridor on approach.
            AtShelter("West pocket door");
            Box(-1.019f,.288f,2.875f,1.228f,.494f,.053f,0x211f1b|Cedar);
            Box(-1.019f,2.284f,2.875f,1.228f,.298f,.053f,0x211f1b|Cedar);
            for(int j=0;j<7;j++){
                float x=-1.548f+j*.176f;
                uint stain=Shade(j==5?0x5e472eu:0x413a2eu,R(.69f,1.16f))|OakPlank;
                if(j>0 && j<6){
                    Timber(new(x,.295f,2.822f),Y*.488f,X*.172f,Z*.065f,stain);
                    Box(x,2.277f,2.822f,.172f,.313f,.065f,stain);
                    continue;
                }
                Timber(new(x,1.242f,2.822f),Y*2.382f+X*R(-.009f,.009f),X*.172f,Z*.065f,stain);
                if(j%2==1)Knot(new(x+.009f,R(.88f,1.77f),2.787f),.026f);
                for(int i=0;i<4;i++){
                    float y=R(.47f,2.13f);
                    V a=new(x+R(-.078f,.076f),y,2.785f);
                    V tip=a+X*R(-.012f,.009f)+Y*R(.042f,.263f);
                    Face(a,a+X*.004f,tip,tip,0x7f6844|OakPlank,0x635641|OakPlank);
                }
            }
            // A single deep reveal keeps the left jamb readable against the woods.
            Timber(new(-1.006f,.547f,2.82f),X*1.064f,Y*.077f,Z*.179f,0x6a4c31|Cedar);
            Box(-1.006f,.585f,2.81f,1.053f,.007f,.173f,0xbb935e|Honey);
            Timber(new(-.614f,1.331f,2.81f),Y*1.682f,X*.108f,Z*.13f,0x4a3626|OakPlank);
            Box(-.669f,1.35f,2.81f,.009f,1.571f,.115f,0x815e3b|Cedar);
            foreach(float y in new[]{.243f,2.204f}){
                Timber(new(-1.002f,y,2.757f),X*1.199f+Y*.022f,Y*.128f,Z*.066f,0x443627|Cedar);
                foreach(float x in new[]{-1.45f,-1.084f,-.589f})
                    Disc(new(x,y,2.722f),.012f,.011f,0x221f1c|Cedar,8);
            }
            Timber(new(-.466f,1.21f,2.776f),Y*2.361f,X*.123f,Z*.132f,0x604632|OakPlank);
            Timber(new(-1.521f,1.207f,2.769f),Y*2.341f,X*.123f,Z*.128f,0x463625|OakPlank);
            Box(-.424f,1.255f,2.705f,.009f,2.226f,.007f,0x967750|Cedar);
            // Recessed iron latch, with the paint worn away around its fasteners.
            Box(-.604f,1.098f,2.766f,.092f,.317f,.044f,0x302c22|Cedar);
            foreach(float y in new[]{.983f,1.213f}){
                Rod(new(-.604f,y,2.743f),new(-.604f,y,2.688f),.022f,0x7a5836|Cedar,7,.69f);
                Disc(new(-.629f,y,2.741f),.006f,.006f,0x99784e|Cedar,7);
            }
            Rod(new(-.604f,.961f,2.691f),new(-.604f,1.234f,2.691f),.017f,0x5a4736|Cedar,8);
            // This trellis stands beside the hazel, in a separate stationary
            // mesh. Neither stems nor the planter can travel with the west leaf.
            AtShelter("West trellis");
            b.pivot+=new V(-1.017f,0,1.218f);
            foreach(float x in new[]{-1.415f,-1.098f})
                Box(x,1.082f,2.942f,.045f,2.164f,.046f,0x50422d|Cedar);
            Box(-1.277f,2.155f,2.917f,.459f,.053f,.059f,0x574433|Cedar);
            Box(-1.255f,.555f,2.882f,.36f,.04f,.175f,0x4d3926|Cedar);
            for(int j=0;j<5;j++){
                V a=new(-1.463f+j*.078f,2.161f,2.899f);
                int segments=8-j;
                for(int k=0;k<segments;k++){
                    float phase=k*1.74f+.914f*j;
                    V tip=a+new V(.032f+.047f*Sin(phase),-.068f+.031f*Cos(phase),.006f);
                    Rod(a,tip,.0048f,0x4f5632|Bough,4,.91f);
                    V mid=V.Lerp(a,tip,.76f);
                    V leaf=new V((k%2==0?.119f:-.105f)*(.83f+.17f*Cos(phase)),-.098f+.039f*Sin(phase),.04f);
                    FoldedLeaf(mid,leaf,.042f,Shade(0x7a862e,.86f+.22f*Sin(phase)));
                    a=tip;
                }
            }
            Box(-1.255f,.582f,2.88f,.351f,.068f,.103f,0x463528|Cedar);
            Box(-1.255f,.616f,2.88f,.336f,.01f,.091f,0x32261b|Cedar);
            for(int j=0;j<24;j++){
                V root=new(-1.414f+.012f*j,.618f,2.868f);
                float a=j*2.4f;
                V end=new(.11f*Cos(a)+.086f,0,.03f*Sin(a));
                Ribbon(root,end,.126f+.117f*(1+Cos(a)),.014f,.48f*Sin(a),0x869437|BladeTip);
            }
            // The exterior ledge meets the log face, covering the thin line of daylight at the joint.
            AtShelter("Cedar reveals");
            Timber(new(2.529f,.367f,3.529f),X*1.995f,Y*.742f,Z*.054f,0x4a3626|Cedar);
            Timber(new(1.576f,.384f,2.975f),Y*.77f,X*.099f,Z*.063f,0x63482e|Cedar);
            WornEdge(2.144f,2.932f,.06f);
            WornEdge(3.061f,2.932f,.119f);
            WornEdge(-1.654f,3.417f,.151f);
            for(int i=0;i<7;i++){
                float x=1.758f+i*.246f;
                float width=R(.061f,.187f);
                V corner=new(x,.681f,2.041f);
                Face(corner,corner+X*width,corner+X*width+Y*.004f,corner+Y*.007f,0xcda771|Honey);
                if(i%3==0)Disc(corner-Y*.031f,.006f,.006f,0x34291d|Cedar,7);
            }
            // End grain on the two short porch returns and a split firewood stack.
            AtShelter("Cedar log ends");
            foreach(int s in sides){
                float x=s*1.739f;
                int n=s<0?9:3;
                for(int j=0;j<n;j++){
                    float y=.137f+.277f*j;
                    V end=new(x+R(-.011f,.018f),y,R(3.83f,3.966f));
                    LogEnd(end,.143f,R(.286f,.395f),1);
                }
                for(int i=0;i<3;i++){
                    float xEdge=s*(2.345f+i*.497f);
                    Timber(new(xEdge,.419f,3.705f),Y*.794f,X*.114f,Z*.135f,0x624831|OakPlank);
                    Box(xEdge,.704f,3.778f,.116f,.045f,.021f,0x3d3a31|Cedar);
                }
            }
            // Only the portion of the pile on this side of the clearing belongs to V3.
            for(int j=0;j<4;j++){
                for(int k=0;k<4;k++){
                    V end=new(-2.978f+k*.245f+(j%2)*.014f,.126f+j*.233f,R(5.097f,5.195f));
                    LogEnd(end,R(.114f,.134f),5.622f-end.Z,-1);
                }
            }
            foreach(float x in new[]{-3.098f,-2.098f})
                Timber(new(x,.397f,5.433f),Y*.818f,X*.051f,Z*.428f,0x4a3828|Cedar);
        }

        void Knot(V p,float size)
        {
            Disc(p,size,size*1.88f,0x2e261d|OakPlank,11);
            Disc(p-Z*.0009f,size*.813f,size*1.508f,0x73573b|OakPlank,11);
            Disc(p-Z*.0018f,size*.691f,size*1.381f,0x413224|OakPlank,10);
            V tip=p+Y*(size*5.1f)-Z*.002f;
            Face(p-X*(size*.506f),p+X*(size*.21f),tip,tip,0x271f1d|OakPlank);
        }
        void WornEdge(float x,float z,float width)
        {
            foreach(float side in new[]{-.44f,.42f})
            {
                for(int i=0;i<14;i++){
                    V p=new(x+width*(side+R(-.04f,.04f)),R(.796f,2.203f),z-.003f);
                    V d=Y*R(.011f,.137f)+X*R(-.004f,.004f);
                    V w=X*R(.002f,.008f);
                    Face(p,p+w,p+d+w*.217f,p+d,Shade(0xc89662,R(.56f,.97f))|OakPlank);
                }
            }
            Knot(new(x,.938f,z-.006f),width*.14f);
        }
        void LogEnd(V end,float radius,float length,int outward)
        {
            V forward=Z*outward;
            V start=end-forward*length;
            const int count=12;
            float phase=R(0,2*PI);
            V Rim(float a)=>new V(Cos(a),Sin(a),0)*radius*(1+.038f*Sin(3*a+phase)+.031f*Cos(5*a));
            V heart=end+X*R(-.018f,.018f)+Y*R(-.015f,.014f);
            uint cut=Shade(0x986f48,R(.79f,1.149f))|CutFace;
            for(int i=0;i<count;i++){
                V a=Rim(i*2*PI/count),d=Rim((i+1)*2*PI/count);
                uint bark=Shade(0x463727,R(.65f,1.16f))|OakPlank;
                Face(start+a,start+d,end+d,end+a,bark);
                Face(end+a,end+d,end+d*.834f,end+a*.834f,bark,0x69513c|CutFace);
                Face(heart,heart,end+d*.834f,end+a*.834f,Shade(cut,.738f),cut);
                for(int j=1;j<5;j++){
                    float ring=.163f*j;
                    V p=heart+forward*.0015f;
                    Face(p+a*ring,p+d*ring,p+d*(ring+.019f),p+a*(ring+.019f),Shade(cut,.623f));
                }
                if(i%5==1){
                    V p=heart+forward*.003f;
                    Face(p+a*.197f,p+a*.197f,p+a*.768f,p+(a*.71f+d*.071f),0x44311e|CutFace);
                }
            }
        }
        void NearWood()
        {
            // The glade and the distant stand belong to V8. Only branches rooted
            // beside the log returns and the east garden are authored here.
            AtShelter("Hazel boughs");
            V left=new(-1.977f,.018f,3.985f);
            V leftKnee=left+new V(-.027f,1.681f,.132f);
            V fork=new(-1.664f,2.409f,4.262f);
            Rod(left,leftKnee,.137f,0x39362a|Bough,9,.805f);
            Rod(leftKnee,fork,.11f,0x4a4332|Bough,8,.721f);
            Rod(fork,new(-1.492f,3.655f,4.537f),.076f,0x433c2d|Bough,8,.52f);
            Branch(fork,new(-.583f,2.748f,4.72f),new(.304f,2.738f,4.89f),.061f,0x607346);
            Branch(leftKnee,new(-2.188f,2.228f,4.32f),new(-2.711f,2.464f,4.681f),.053f,0x3c5f37);
            Branch(fork,new(-1.879f,2.745f,4.622f),new(-2.674f,3.079f,4.98f),.058f,0x6b783f);
            V right=new(3.561f,-.023f,4.963f);
            V knee=right+new V(-.342f,1.744f,-.048f);
            V crown=new(3.027f,2.615f,4.91f);
            Rod(right,knee,.14f,0x373629|Bough,9,.72f);
            Rod(knee,crown,.101f,0x483d2e|Bough,8,.69f);
            Rod(crown,new(3.408f,4.201f,4.889f),.069f,0x4e4736|Bough,7,.32f);
            Branch(crown,new(2.5f,2.897f,4.875f),new(1.867f,3.106f,4.884f),.058f,0x718456);
            Branch(crown,new(1.831f,2.76f,4.967f),new(.739f,2.641f,4.735f),.062f,0x638248);
            Branch(knee,new(2.652f,2.16f,4.927f),new(1.951f,2.079f,4.922f),.047f,0x57734a);
            Branch(knee,new(3.766f,2.034f,4.859f),new(4.585f,2.348f,4.744f),.043f,0x547856);
            // The highest sprays sit outside the eye line. The east opening
            // looks across a windbreak with a sunlit, receding edge.
            AtShelter("East ash");
            for(int j=0;j<5;j++){
                float z=-1.15f+j*1.143f;
                V root=new(5.67f+.414f*Sin(j*2.7f),-.012f,z);
                V crotch=root+new V(.229f,1.183f+.36f*Cos(j),.18f);
                V high=root+new V(.29f,2.967f,.236f);
                Rod(root,crotch,.097f,0x524939|Bough,8,.62f);
                Rod(crotch,high,.061f,0x473924|Bough,7,.25f);
                for(int k=0;k<3;k++){
                    V stem=V.Lerp(crotch,high,.23f*k);
                    V tip=stem+new V(R(-.434f,.422f),R(.366f,.838f),(k%2==0?1:-1)*R(.608f,.928f));
                    Branch(stem,V.Lerp(stem,tip,.493f)+Y*.164f,tip,.033f,j%2==0?0x49734fu:0x577858u);
                }
            }
            // Small, overlapping sprays give the far edge a soft contour.
            // Leave negative space between the dark, near branches.
            for(int i=0;i<21;i++){
                float z=-2.62f+i*.34f;
                V core=new(6.226f+R(-.16f,.27f),1.519f+.346f*Sin(z*2.17f),z);
                V basePoint=core-Y*1.42f;
                V high=core+new V(.125f,1.041f+R(-.05f,.67f),.127f);
                Rod(basePoint,high,.041f,0x45543c|Bough,5,.31f);
                for(int j=0;j<6;j++){
                    V p=V.Lerp(basePoint,high,.345f+.106f*j);
                    V tip=p+new V(R(-.285f,.301f),R(.134f,.393f),R(-.251f,.245f));
                    Rod(p,tip,.02f,0x5a6645|Bough,4,.27f);
                    LeafSpray(tip,R(.299f,.476f),Shade(0x6e8877,R(.71f,1.23f)),LeafBack);
                }
            }
            // A narrow fringe behind the right-hand flower bed masks the
            // street at grazing angles. Its silhouette stays below the high rail.
            AtShelter("Linden fringe");
            for(int j=0;j<12;j++){
                float x=1.939f+j*.199f;
                V basePoint=new(x,.014f,5.11f+.082f*Sin(j));
                V head=basePoint+new V(.019f,1.86f+.086f*Sin(j*1.23f),.006f);
                Rod(basePoint,head,.027f,0x4a5538|Bough,6,.33f);
                for(int k=0;k<3;k++){
                    V tip=head+new V(R(-.137f,.118f),R(-.105f,.184f),R(-.092f,.097f));
                    Rod(head-Y*.268f,tip,.009f,0x50623d|Bough,4,.31f);
                    LeafSpray(tip,R(.171f,.260f),Shade(0x678762,R(.82f,1.15f)),Crown);
                }
            }
        }

        void Branch(V start,V bend,V end,float radius,uint green)
        {
            Rod(start,bend,radius,0x483e30|Bough,7,.6f);
            Rod(bend,end,radius*.6f,0x5c543d|Bough,6,.113f);
            for(int k=0;k<7;k++){
                V p=k<2 ? V.Lerp(start,bend,.48f+k*.297f) : V.Lerp(bend,end,(k-2)*.221f);
                float a=k*2.399f+.32f;
                V knee=p+new V(Cos(a)*.195f,R(-.086f,.222f),Sin(a)*.217f);
                V tip=knee+new V(Cos(a+.276f)*.173f,R(-.101f,.121f),Sin(a-.39f)*.131f);
                Rod(p,knee,radius*.27f,0x464131|Bough,5,.33f);
                Rod(knee,tip,radius*.117f,0x506037|Bough,4,.17f);
                for(int j=0;j<3;j++){
                    V basePoint=V.Lerp(knee,tip,j*.489f);
                    LeafSpray(basePoint,R(.094f,.202f),Shade(green,R(.69f,1.19f)),Spring);
                }
            }
        }
        void LeafSpray(V root,float r,uint green,uint tag)
        {
            float turn=R(-PI,PI);
            for(int j=0;j<9;j++){
                float a=j*2.4f+turn;
                V stem=new(Cos(a),R(-.518f,1.043f),Sin(a));
                V tip=root+stem*(r*R(.693f,1.16f));
                V w=new V(-Sin(a),.184f*Cos(a),Cos(a))*r*(tag==Spring?.167f:.292f);
                V mid=V.Lerp(root,tip,.481f)+Y*(r*(.096f+.081f*Sin(a)));
                uint pigment=Shade(green,R(.734f,1.139f))|tag;
                uint shade=Shade(pigment,.593f),lit=Shade(pigment,1.168f);
                if(tag==LeafBack || root.X<4.85f){
                    Triangle(root,mid-w,tip,shade,shade,pigment);
                    Triangle(root,tip,mid+w,Shade(pigment,.84f),lit,lit);
                }else{
                    // The nearest leaves fold along their midribs. Keep the
                    // distant silhouette light and broken around the branches.
                    V ridge=mid+Y*(.049f*r);
                    Triangle(root,mid-w,ridge,shade,pigment,lit);
                    Triangle(ridge,mid-w,tip,lit,shade,pigment);
                    Triangle(root,ridge,mid+w,shade,pigment,lit);
                    Triangle(mid+w,ridge,tip,lit,pigment,lit);
                }
            }
        }
    }
}
