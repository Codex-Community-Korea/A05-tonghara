using System;
using System.Collections.Generic;
using V = System.Numerics.Vector3;
using static System.MathF;

namespace Signa.Visual
{
    // Independent geometry batches. Coordinates in metres, viewer at the origin looking +Z.
    internal sealed partial class RefugeArt
    {
        internal sealed class Batch
        {
            internal readonly List<V> vertices = new();
            internal readonly List<uint> colors = new();
            internal readonly List<int> indices = new();
            internal V pivot;
            internal float xAngle;
            internal string anchor;
            internal bool visible = true;
            internal void FreeGeometry()
            {
                vertices.Clear(); vertices.TrimExcess();
                indices.Clear(); indices.TrimExcess();
                colors.Clear(); colors.TrimExcess();
            }
        }
        internal readonly Dictionary<string,Batch> parts = new();
        readonly Random random = new(841);
        Batch b;
        const uint Ink=0x15272c, Iron=0x345059, Edge=0x879991, Ivory=0xffedba,
            Pine=0x234a40, Oak=0x985e3d, Red=0xcd4831, Gold=0xffbd55, Mint=0x8fffe3;
        const uint Leaf=1u<<24, Lamp=2u<<24, Dust=4u<<24;
        static readonly V X=V.UnitX, Y=V.UnitY, Z=V.UnitZ;
        float R(float a,float c)=>a+(c-a)*(float)random.NextDouble();
        void Group(string key,V pivot=default) { b=new Batch{pivot=pivot}; parts.Add(key,b); }
        static uint Shade(uint c,float k)
        {
            uint Channel(int n)=>(uint)Min(255,((c>>n)&255)*k)<<n;
            return c&0xff000000 | Channel(16)|Channel(8)|Channel(0);
        }
        void Face(V a,V d,V e,V f,uint c,uint? top=null)
        {
            int i=b.vertices.Count;
            b.vertices.Add(a); b.vertices.Add(d); b.vertices.Add(e); b.vertices.Add(f);
            b.colors.Add(c); b.colors.Add(c); b.colors.Add(top??c); b.colors.Add(top??c);
            b.indices.Add(i); b.indices.Add(i+1); b.indices.Add(i+2);
            b.indices.Add(i); b.indices.Add(i+2); b.indices.Add(i+3);
        }
        void Block(V p,V x,V y,V z,uint c)
        {
            x*=.5f; y*=.5f; z*=.5f;
            Face(p-x-y-z,p+x-y-z,p+x+y-z,p-x+y-z,Shade(c,.86f),c);
            Face(p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z,Shade(c,.76f));
            Face(p-x+y-z,p+x+y-z,p+x+y+z,p-x+y+z,Shade(c,1.28f));
            Face(p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,Shade(c,.46f));
            foreach(int s in sides)
                Face(p+s*x-y-z,p+s*x-y+z,p+s*x+y+z,p+s*x+y-z,Shade(c,s<0?.68f:.54f));
        }
        static readonly int[] sides={-1,1};
        void Box(float x,float y,float z,float w,float h,float d,uint c)
            =>Block(new(x,y,z),X*w,Y*h,Z*d,c);
        void Rod(V a,V end,float radius,uint c,int n=8,float taper=1)
        {
            V axis=V.Normalize(end-a);
            V u=V.Normalize(V.Cross(axis,Abs(axis.Y)<.9f?Y:Z)),v=V.Cross(axis,u);
            V Rim(int i)=>radius*(u*Cos(2*PI*i/n)+v*Sin(2*PI*i/n));
            for(int i=0;i<n;i++){
                V p=Rim(i),q=Rim(i+1);
                Face(a+p,a+q,end+q*taper,end+p*taper,Shade(c,.8f+.22f*Sin(2*PI*i/n)));
                Face(end,end,end+q*taper,end+p*taper,c);
            }
        }
        void Disc(V p,float w,float h,uint c,int n=10)
        {
            V Rim(int i)=>p+X*(w*Cos(2*PI*i/n))+Y*(h*Sin(2*PI*i/n));
            for(int i=0;i<n;i++) Face(p,p,Rim(i),Rim(i+1),c);
        }
        void Blade(V p,V delta,float width,uint c)
        {
            V edge=V.Normalize(new V(-delta.Y,delta.X,.08f))*width;
            V mid=p+delta*.52f+Y*(width*.85f);
            Face(p,mid-edge,p+delta,mid,Shade(c,.68f),c);
            Face(p,mid,p+delta,mid+edge,c,Shade(c,1.2f));
        }
        void Plant(V p,float scale,int count)
        {
            for(int i=0;i<count;i++){
                float t=R(-1,1);
                Blade(p,new V(t*.61f,R(.62f,1.15f)-.48f*t*t,R(-.32f,.32f))*scale,
                    scale*R(.05f,.13f),Shade(i%3==0?0x90b54bu:0x419061u,R(.62f,1.2f))|Leaf);
            }
        }
        void Fern(V root,float spread)
        {
            for(int j=-3;j<=3;j++){
                float side=j/3f;
                V Point(float a)=>root+spread*new V(side*a,.95f*a-.69f*a*a*Abs(side),.17f*Sin(j)*a);
                for(int k=0;k<12;k++){
                    float t=k/12f;
                    var p=Point(t);
                    Rod(p,Point(t+1f/12),.004f,0xb3c858,3);
                    if(k<2)continue;
                    float len=spread*(.18f-.12f*t);
                    foreach(int sign in sides)
                        Blade(p,new V(sign*.88f,.53f-.78f*sign*side,-.14f)*len,.24f*len,
                            Shade(0x80bc45,.65f+t*.55f)|Leaf);
                }
            }
        }
        void Pot(V p,float size)
        {
            Rod(p,p+Y*size,.4f*size,0xad5e38,14,1.38f);
            Rod(p+Y*(size*.84f),p+Y*size,.61f*size,0xe39961,14);
            Rod(p+Y*size,p+Y*(size*1.02f),.5f*size,0x392f25,14);
            Plant(p+Y*size,1.68f*size,23);
        }
        void Radio()
        {
            Group("Receiver");
            Box(0,.168f,0,.59f,.336f,.236f,Ink);
            Box(0,.17f,-.119f,.554f,.296f,.019f,0x99704b);
            Box(0,.172f,-.136f,.535f,.279f,.02f,0x394749);
            for(int i=0;i<14;i++)
                Box(-.125f,.061f+i*.017f,-.15f,.241f,.01f,.016f,Ink);
            Box(.121f,.244f,-.155f,.224f,.074f,.018f,0xf8bb62|Lamp);
            for(int i=0;i<18;i++)Box(.022f+.0116f*i,.264f,-.167f,.004f,i%4==0?.03f:.016f,.005f,Ink);
            Box(.146f,.244f,-.17f,.007f,.063f,.004f,Red);
            for(int i=0;i<2;i++){
                V dial=new(.068f+.106f*i,.12f,-.15f);
                Rod(dial,dial-Z*.032f,.05f,Ink,20);
                Rod(dial-Z*.032f,dial-Z*.04f,.039f,Edge,20);
                Box(dial.X,.139f,-.193f,.006f,.027f,.004f,Ink);
            }
            Rod(new(-.24f,.314f,0),new(-.41f,.957f,.032f),.012f,Edge,8,.44f);
            Disc(new(-.41f,.957f,.032f),.015f,.015f,Ink);
            for(int i=0;i<4;i++) Box(.06f+.047f*i,.344f,0,.037f,.022f,.071f,i==3?Red:Edge);
            Disc(new(-.24f,.292f,-.168f),.014f,.014f,Red|Lamp);
        }
        static readonly Dictionary<char,string> font=new()
        {
            ['E']="111111101001101001", ['X']="110011001100110011",
            ['I']="100001111111100001", ['T']="000001111111000001",
            ['R']="111111001101110011", ['A']="111110001001111110",
            ['N']="111111001100111111", ['G']="111111100001111001",
            ['H']="111111100100111111", ['-']="001000001000001000",
            ['0']="111111100001111111", ['8']="111111101001111111",
            ['4']="001111001000111111", ['1']="100010111111100000",
            ['2']="111001101001101111", ['L']="111111100000100000",
            ['O']="011110100001011110", ['P']="111111001001000111"
        };
        void Text(string word,float x,float y,float z,float unit,uint color)
        {
            x-=(word.Length*4-2)*.5f*unit;
            foreach(char glyph in word){
                string pattern=font[glyph];
                for(int i=0;i<18;i++)if(pattern[i]=='1'){
                    V p=new(x+i/6*unit,y+(i%6-2.5f)*unit,z);
                    V u=X*(unit*.485f),v=Y*(unit*.485f);
                    Face(p-u-v,p+u-v,p+u+v,p-u+v,color);
                }
                x+=unit*4;
            }
        }
        internal const float Cycle=2.4f;
        static readonly V hinge=new(0,-.547f,2.01f);
        void Computer()
        {
            Group("Deck");
            Box(0,-.566f,1.756f,.785f,.035f,.545f,Edge);
            Box(0,-.547f,1.785f,.723f,.007f,.315f,Ink);
            for(int j=0;j<5;j++)
                for(int i=0;i<14;i++)
                    Box((i-6.5f)*.05f,-.538f,1.664f+j*.06f,.045f,.016f,.05f,Iron);
            Box(0,-.546f,1.558f,.253f,.004f,.125f,Iron);
            Rod(hinge-X*.36f,hinge+X*.36f,.021f,Ink,10);
            Group("Lid",hinge);
            Box(0,.231f,0,.785f,.462f,.026f,Ink);
            Box(0,.231f,-.014f,.746f,.423f,.004f,0x28444b);
            Box(0,.231f,-.017f,.73f,.405f,.002f,0x071a21);
            Disc(new(0,.448f,-.016f),.005f,.005f,Edge);
            Group("Broadcast",hinge);
            Text("H-0841",0,.324f,-.022f,.018f,Mint);
            Text("LOOP",.237f,.074f,-.022f,.006f,Gold);
            Disc(new(.162f,.074f,-.022f),.009f,.009f,Gold|Lamp);
            for(int i=0;i<108;i++){
                float t=i/108f;
                float Beat(float center,float width)=>Exp(-Pow((t-center)/width,2));
                float h=.003f+(.03f*Beat(.15f,.05f)+.104f*Beat(.28f,.027f)+.045f*Beat(.62f,.114f)+.066f*Beat(.77f,.04f))*(.6f+.4f*Cos(2.1f*i));
                Box(-.321f+t*.648f,.178f,-.021f,.0036f,h,.001f,Mint);
            }
            Box(0,.113f,-.021f,.65f,.002f,.001f,Iron);
            Group("Scan",hinge);
            Box(0,.174f,-.025f,.004f,.147f,.002f,Gold);
        }
        void Lock()
        {
            Group("Clamp");
            Box(0,.06f,2.18f,.65f,.27f,.092f,Ink);
            Box(0,.06f,2.125f,.606f,.223f,.025f,Iron);
            foreach(int s in sides){
                Box(s*.26f,.06f,2.103f,.022f,.18f,.02f,Red|Lamp);
                Box(s*.49f,.06f,2.205f,.34f,.084f,.049f,Edge);
            }
            Group("Identity");
            Box(0,.053f,2.097f,.463f,.206f,.012f,0x131f23);
            Text("H-0842",0,.093f,2.086f,.015f,Ivory);
            for(int i=0;i<52;i++)
                Box((i-25.5f)*.007f,.001f,2.086f,i%7<2?.0058f:i%5<2?.0034f:.0018f,.059f,.002f,Ivory);
        }
        internal enum Shot { Hidden, Opening, Laptop, Locked }
        static float Ease(float t)
        {
            t=Max(0,Min(1,t));
            return t*t*(3-2*t);
        }
        internal RefugeArt()
        {
            Entry();
            Grove();
            Planter("WestPlanterAnchor",-1);
            Planter("EastPlanterAnchor",1);
            Threshold();
            Window();
            DerelictCabin();
            RadioWindow();
            Group("Console");
            Box(0,-.614f,1.74f,.94f,.06f,.68f,Iron);
            Box(0,-.74f,1.74f,.88f,.215f,.669f,Ink);
            Box(0,-.913f,1.74f,.62f,.248f,.483f,Slate);
            Box(0,-1.077f,1.74f,.78f,.089f,.585f,Ink);
            Box(0,-.722f,1.394f,.47f,.013f,.012f,Gold|Lamp);
            Computer();
            foreach(string key in new[]{"Console","Deck","Lid","Broadcast","Scan"})
                parts[key].anchor="Graybox Notebook";
        }
        internal void Pose(Shot shot,float time,bool final,out float wave)
        {
            bool laptop=shot==Shot.Laptop, locked=shot==Shot.Locked && final;
            foreach(var pair in parts)pair.Value.visible=shot!=Shot.Hidden;
            float open=locked?1-Ease(time/.84f):shot==Shot.Opening?Ease((time-.1f)/1.45f):1;
            float shake=locked?Abs(Sin(time*61))*.022f*Ease((time-1.55f)*18)*Exp(-10*Max(0,time-1.63f)):0;
            parts["West"].pivot=-X*(.68f*open+shake);
            parts["East"].pivot=-parts["West"].pivot;
            parts["Clamp"].visible=locked && time>=.83f;
            parts["Clamp"].pivot=Y*(.48f*(1-Ease((time-.83f)/.27f)));
            parts["Identity"].visible=locked && time>=1.15f;
            parts["Lid"].xAngle=parts["Broadcast"].xAngle=parts["Scan"].xAngle=laptop?-81+94*Ease(time/.9f):-81;
            parts["Broadcast"].visible=parts["Scan"].visible=laptop && time>=.9f;
            parts["Scan"].pivot=hinge+X*(.648f*(Max(0,time-.9f)%Cycle/Cycle-.5f));
            wave=locked?1:laptop?Ease((time-3.3f)/2.45f):0;
        }
    }
}
