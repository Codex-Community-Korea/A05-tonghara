using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;
using static System.MathF;

namespace Signa.Visual
{
    // One weathered remnant between the hollow and the market. Collision belongs to the route.
    [DisallowMultipleComponent]
    public sealed class HiddenWicket : MonoBehaviour
    {
        GameObject ruin;
        Mesh masonry;
        Material weather;

        void Start()
        {
            if (ruin) return;
            // Reuse the forest's stone, mist and wind. No new shader variant or update loop.
            var shader = Resources.Load<Shader>("SignaSunbank");
            if (!shader || !shader.isSupported) shader = Resources.Load<Shader>("SignaRefuge");
            if (!shader || !shader.isSupported) return;
            var works = new Remnant();
            works.Build();
            masonry = new Mesh { name = "Hollow | broken arch and telegraph" };
            if (works.points.Count > 65535) masonry.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            masonry.SetVertices(works.points);
            masonry.SetColors(works.tints);
            masonry.SetTriangles(works.triangles, 0);
            weather = new Material(shader) { name = "Wicket | damp limestone" };
            ruin = new GameObject(masonry.name);
            ruin.transform.SetParent(transform, false);
            ruin.transform.SetPositionAndRotation(V.zero, Quaternion.identity);
            ruin.AddComponent<MeshFilter>().sharedMesh = masonry;
            var display = ruin.AddComponent<MeshRenderer>();
            display.sharedMaterial = weather;
            display.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            masonry.UploadMeshData(true);
        }

        void OnDestroy()
        {
            if (ruin) Destroy(ruin);
            if (weather) Destroy(weather);
            if (masonry) Destroy(masonry);
        }

        internal sealed class Remnant
        {
            internal readonly List<V> points = new(28000);
            internal readonly List<int> triangles = new(44000);
            internal readonly List<Color32> tints = new(28000);
            readonly System.Random rng = new(84216);
            static readonly V X = V.right, Y = V.up, Z = V.forward;
            const float Axis = 19.1f, Gate = -11.98f, Spring = 3.94f;
            const int Soot = 0x313537, Patina = 0x4e615c, Rust = 0x945839, Salt = 0xd5c9a3;
            static readonly int[] Strata = { 0x70756c, 0x7c7b6b, 0x676f69, 0x737573, 0x746f60, 0x6f7460 };
            float R(float a, float b) => a + (b-a) * (float)rng.NextDouble();
            int Stone => Strata[rng.Next(Strata.Length)];

            static int Tint(int rgb, float k)
            {
                int Ch(int n) => (int)Min(255, ((rgb>>n)&255)*k) << n;
                return Ch(16) | Ch(8) | Ch(0);
            }

            void Vertex(V p, int rgb, byte flex = 0)
            {
                // Break patches of light across the same sunward planes as the forest floor.
                // Bake the slow falloff once. Sunbank supplies the moving leaf shadows.
                float u=p.x+.56f*p.y, v=p.z-.26f*p.y;
                float opening=Sin(3.3f*u+.8f*Sin(v*4.2f))+.62f*Cos(5.2f*v-u*2.4f)+.31f*Sin(13*u+6*v);
                float sun=Mathf.SmoothStep(0,1,Mathf.Clamp01((opening-.31f)*1.18f));
                float dry=Mathf.Clamp01((p.x+14.7f)*.31f);
                float shade=.81f+.22f*dry+.12f*Mathf.Clamp01(p.y/4);
                float light=sun*(.23f+.18f*dry);
                byte Channel(int shift,float strength) => (byte)Min(255,((rgb>>shift)&255)*(shade+light*strength));
                points.Add(p);
                tints.Add(new Color32(Channel(16,1.18f),Channel(8,1),Channel(0,.57f),flex));
            }

            void Tri(V a,V b,V c,int ca,int cb,int cc,byte middle=0,byte tip=0,byte start=0)
            {
                int i = points.Count;
                Vertex(a,ca,start); Vertex(b,cb,middle); Vertex(c,cc,tip);
                triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
            }

            void Panel(V a,V b,V c,V d,int low,int high)
            {
                int i = points.Count;
                Vertex(a,low); Vertex(b,low); Vertex(c,high); Vertex(d,high);
                triangles.Add(i); triangles.Add(i+1); triangles.Add(i+2);
                triangles.Add(i); triangles.Add(i+2); triangles.Add(i+3);
            }

            // Mitred corners and a shallow broken arris on each exposed face.
            // The two end profiles can have different widths for radial voussoirs.
            readonly V[] rings = new V[32];
            void Ashlar(V basePoint, V across, V rise, V depth, int tone, float flare=1, float chip=.042f)
            {
                float width = across.magnitude, height = rise.magnitude;
                V w = across/width, h = rise/height, f = depth.normalized;
                float bevel = Min(chip, Min(Min(width,height), depth.magnitude)*.19f);
                float thickness = depth.magnitude*.5f;
                for(int band=0;band<4;band++)
                {
                    float sign = band<2 ? -1 : 1;
                    bool edge = band==0 || band==3;
                    float inset = edge ? bevel : 0;
                    float cut = Min(bevel*R(1.18f,2.2f), Min(height,width*Min(1,flare))*.25f);
                    V o = basePoint + f*sign*(thickness - (edge ? 0 : bevel));
                    for(int j=0;j<8;j++)
                    {
                        bool top = j>=3 && j<=6;
                        float side = j>=1 && j<=4 ? 1 : -1;
                        bool flat = j==0 || j==1 || j==4 || j==5;
                        float dx = width*.5f*(top ? flare : 1) - inset - (flat ? cut : 0);
                        float dy = inset + (flat ? 0 : cut);
                        rings[band*8+j] = o + w*(side*dx) + h*(top ? height-dy : dy)
                            + f*(bevel*R(-.16f,.16f));
                    }
                }
                for(int j=0;j<8;j++)
                {
                    int k = (j+1)%8;
                    float lit = j==0 ? .54f : j==4 ? 1.26f : .86f;
                    for(int band=0;band<3;band++)
                    {
                        int a=band*8+j,b=band*8+k;
                        float gain=lit*(band==1 ? .94f : 1.08f)*R(.93f,1.06f);
                        Panel(rings[a],rings[b],rings[b+8],rings[a+8],Tint(tone,.9f*gain),Tint(tone,gain));
                    }
                    for(int side=0;side<2;side++)
                    {
                        int a=side*24+j,b=side*24+k;
                        V mid=basePoint + rise*.51f + depth*(side-.5f);
                        float Edge(V p)=>.7f+.37f*V.Dot(p-basePoint,h)/height;
                        Tri(mid,rings[a],rings[b],tone,Tint(tone,Edge(rings[a])),Tint(tone,Edge(rings[b])));
                    }
                }
            }

            void Tube(V a,V b,float start,float end,int tone,int n=6)
            {
                V tangent=(b-a).normalized;
                V u=V.Cross(tangent,Abs(tangent.y)>.9f ? Z : Y).normalized;
                V v=V.Cross(u,tangent);
                V prev=u;
                for(int i=1;i<=n;i++)
                {
                    float t=i*2*PI/n;
                    V next=u*Cos(t)+v*Sin(t);
                    float k=.88f+.19f*(prev.y+next.y);
                    Panel(a+prev*start,a+next*start,b+next*end,b+prev*end,Tint(tone,k),Tint(tone,k*1.05f));
                    prev=next;
                }
            }

            // Four raised facets per leaf, with the midrib and tips moving in the forest breeze.
            void Leaf(V p,V delta,V width,int color)
            {
                V far=p+delta, mid=p+delta*.46f;
                V rib=mid+Y*width.magnitude*.35f;
                V a=mid-width, b=mid+width;
                int baseTone=Tint(color,.52f), highlight=Tint(color,1.34f), edge=Tint(color,.86f);
                Tri(p,a,rib,baseTone,edge,highlight,31,31);
                Tri(p,rib,b,baseTone,highlight,color,31,31);
                Tri(far,rib,a,highlight,color,edge,31,31,62);
                Tri(far,b,rib,highlight,edge,highlight,31,31,62);
            }

            void Ivy(V p,V side,V outwards,int count)
            {
                V node=p;
                float phase=R(0,6);
                for(int j=0;j<count;j++)
                {
                    float weight=1-j/(float)count;
                    V tip=p+side*(.068f*Sin(phase+j*.7f)) - Y*(.089f*(j+1)) + outwards*(.039f*Sin(j*.57f));
                    Tube(node,tip,.009f*weight+.003f,.007f*weight+.002f,0x4b5030,4);
                    float scale=.41f+.59f*weight;
                    V direction=side*((j%2==0?1:-1)*R(.054f,.146f)) - Y*R(.072f,.179f) + outwards*R(.047f,.097f);
                    int hue=j%3==0 ? 0x839043 : j%3==1 ? 0x596c3b : 0x475a32;
                    Leaf(tip,direction*scale,V.Cross(direction,outwards).normalized*(.059f*scale),hue);
                    node=tip;
                }
            }

            void Fern(V p,float scale)
            {
                for(int k=0;k<5;k++)
                {
                    float a=R(-.23f,.23f)+k*1.257f;
                    V d=X*Cos(a)+Z*Sin(a),side=V.Cross(Y,d);
                    V previous=p;
                    float span=R(.22f,.37f)*scale;
                    for(int j=1;j<=6;j++)
                    {
                        float u=j/6f;
                        V q=p+span*(d*u+Y*(2.12f*u-1.65f*u*u));
                        Tube(previous,q,.0035f,.0021f,0x889548,3);
                        for(int sign=-1;sign<=1;sign+=2)
                        {
                            V blade=span*(d*.13f+side*(sign*.27f*(1.18f-u))+Y*.035f);
                            V margin=V.Cross(blade,Y).normalized*(.014f*scale*(1.35f-u));
                            Tri(q,q+blade*.5f+margin,q+blade,0x43522f,0x94a64f,0xb3b65e,31,56);
                            Tri(q,q+blade,q+blade*.45f-margin,0x36462c,0xb3b65e,0x70843b,56,31);
                        }
                        previous=q;
                    }
                }
            }

            void Bank(int s)
            {
                V outwards=-s*Z;
                // Low broken wing walls flank the shoulder, leaving both vistas open.
                int rows=s>0?3:4;
                for(int row=0;row<rows;row++)
                {
                    float start=-14.72f+row*(s>0?.71f:.46f) + (row==1?.22f:0);
                    float end=-12.35f;
                    float x=start;
                    while(x<end-.08f)
                    {
                        float w=Min(end-x,R(.48f,.91f));
                        if(end-x-w<.26f)w=end-x;
                        float h=.347f+R(-.021f,.014f);
                        V origin=new(x+w*.5f,-.091f+.337f*row,Axis+s*(2.93f+.047f*row+R(-.043f,.043f)));
                        int tone=Tint(Stone,.72f+.088f*row);
                        Ashlar(origin,X*(w-.005f),Y*h,Z*.58f,tone,1,.036f);
                        if(row==rows-1 || x<start+.34f)
                        {
                            V cap=origin+Y*(h-.024f);
                            // Tufts follow the uneven broken edge, leaving patches of stone exposed.
                            Ashlar(cap+Z*.032f*s,X*(w*.78f),Y*R(.052f,.093f),Z*.51f,0x5e693b,.7f,.017f);
                            Ivy(cap+outwards*.28f+Y*.043f,X,outwards,3+row);
                            if(row>0) Fern(cap+outwards*.11f,1.09f);
                        }
                        x+=w;
                    }
                }
                // Cracked rubble on the approach, gently scattered to the outside of the path.
                for(int i=0;i<12;i++)
                {
                    float a=R(-.44f,.44f);
                    V basePoint = new(R(-14.46f,-11.25f),-.038f,Axis+s*R(2.53f,2.84f));
                    Ashlar(basePoint,X*R(.13f,.38f),(Y+X*a)*R(.102f,.25f),Z*R(.12f,.27f),
                        Tint(Stone,.71f),R(.58f,.88f),.021f);
                }
                for(int j=0;j<4;j++)
                    Fern(new V(-14.32f+j*.78f,.024f,Axis+s*2.73f),R(.74f,1.1f));
            }

            void Spandrel(int s)
            {
                V outside=Z*s;
                V root=new(Gate,0,Axis+s*3.08f);
                for(int j=0;j<9;j++)
                {
                    float y=-.11f+j*.45f;
                    bool baseCourse=j<2;
                    int tone=Tint(Stone,.76f+.033f*j);
                    V p=root+Y*y+X*R(-.02f,.02f);
                    Ashlar(p,X*(baseCourse?1.18f:.98f),Y*.451f,Z*(baseCourse?1.03f:.875f),tone,1,.043f);
                    if(j==1 || j==7)
                        Ashlar(p+Y*.36f,X*1.085f,Y*.128f,Z*.993f,Tint(tone,1.25f),1,.022f);
                    if(j<5)
                    {
                        float width=.84f-.074f*j;
                        Ashlar(p+outside*(.44f+width*.48f),Z*width,Y*.45f,X*.77f,Stone,1,.04f);
                    }
                }
                // Two unequal surviving ribs. No lintel or roof over the walking axis.
                int count=s>0?6:4;
                float step=.205f;
                for(int i=0;i<count;i++)
                {
                    float a=(i+.5f)*step;
                    V radial=outside*Cos(a)+Y*Sin(a);
                    V tangent=Y*Cos(a)-outside*Sin(a);
                    float radius=2.74f;
                    V heel=new V(Gate,Spring,Axis)+radial*radius;
                    float depth=i==count-1 ? .55f : R(.69f,.76f);
                    float width=2*radius*Tan(step*.5f);
                    Ashlar(heel,tangent*width,radial*depth,X*.93f,Stone,1+depth/radius,.052f);
                    // Outer return tapers into a fractured coping. Its face catches the skylight.
                    V rim=heel+radial*(depth-.047f);
                    Ashlar(rim,tangent*(width+.145f),radial*.139f,X*1.014f,i%3==1?0x7c874c:0x959681,1.04f,.026f);
                    if(i%2==0 || i==count-1)
                        Ivy(rim-X*.499f+radial*.044f,tangent,-X,4+(i*7+s+3)%9);
                }
                for(int j=0;j<3;j++)
                    Ivy(root+Y*(3.65f-j*.51f)-X*.509f+outside*(.29f-.29f*j),Z,-X,10+j*3);
                // Old roots run down the front return and split at the damp foot.
                V rootTip=root-X*.497f+Y*3.79f+outside*.31f;
                for(int i=1;i<=16;i++)
                {
                    float u=i/16f;
                    V next=root-X*(.502f+.12f*u)+Y*(3.79f*(1-u))+outside*(.28f*Cos(u*5.2f)+.047f*Sin(24*u));
                    Tube(rootTip,next,.056f-.035f*u,.056f-.038f*u,0x544331);
                    if(i%4==0) Tube(rootTip,next+outside*.18f-X*.048f,.022f,.005f,0x524832,5);
                    rootTip=next;
                }
            }

            void Verge(int s)
            {
                // Upright blades with ivory seed heads where the wall has crumbled.
                for(int j=0;j<19;j++)
                {
                    V p=new V(R(-14.41f,-11.33f),-.021f,Axis+s*R(2.575f,2.74f));
                    float height=R(.14f,.49f);
                    for(int i=0;i<9;i++)
                    {
                        float a=i*2.4f+j;
                        V lean=(X*Sin(a)+Z*Cos(a))*R(.067f,.187f);
                        V high=p+Y*(height*R(.6f,1.18f));
                        V knee=V.Lerp(p,high,.68f)+lean*.29f;
                        V tip=high+lean;
                        V w=V.Cross(Y,lean).normalized*R(.013f,.036f);
                        int grass=i%3==1?0x9a9a4e:0x748341;
                        Tri(p-w,p+w,knee+w*.62f,0x343f24,0x3d4725,grass,0,22);
                        Tri(p-w,knee+w*.62f,knee-w*.62f,0x343f24,grass,0x687537,22,22);
                        Tri(knee-w*.62f,knee+w*.62f,tip,0x687537,grass,0xbfbc69,22,88,22);
                    }
                    if(j%4!=0) continue;
                    V bud=p+Y*(height+.095f)+X*.072f;
                    Tube(p,bud,.006f,.0035f,0x616634,4);
                    for(int k=0;k<5;k++)
                    {
                        float a=k*PI*.4f+.8f*j;
                        V blade=(X*Sin(a)+Z*Cos(a)+Y*.49f)*.058f;
                        V w=V.Cross(Y,blade)*.27f;
                        Tri(bud,bud+blade*.63f-w,bud+blade,0xcc9c4c,0xf9ebbb,0xfff6ce,5,10);
                        Tri(bud,bud+blade,bud+blade*.63f+w,0xcc9c4c,0xfff6ce,0xe8dbab,10,5);
                    }
                }
                for(int j=0;j<4;j++)
                {
                    V knot=new V(Gate-.38f+j*.216f,3.65f-.33f*(j%3),Axis+s*2.60f);
                    Ivy(knot,X,Z*(-s),8+j*2);
                }
            }

            void Cable(V a,V b,float dip,float radius,int tone)
            {
                V previous=a;
                for(int i=1;i<=16;i++)
                {
                    float u=i/16f;
                    V p=V.Lerp(a,b,u)-Y*(4*dip*u*(1-u));
                    Tube(previous,p,radius,radius,tone,5);
                    previous=p;
                }
            }

            void Telegraph()
            {
                // The insulators sit on through-bolted iron. Even the lower slack span is above 5 m.
                for(int j=0;j<2;j++)
                {
                    V Pin(int s) => new V(Gate-.58f-.103f*j, 5.81f+.082f*s+.118f*j, Axis+2.46f*s);
                    for(int s=-1;s<=1;s+=2)
                    {
                        V p=Pin(s);
                        Tube(p+X*.32f,p-X*.053f,.043f,.041f,Rust,7);
                        for(int ring=0;ring<3;ring++)
                        {
                            V q=p+X*(.022f*ring);
                            Tube(q,q+X*.014f,.073f,.064f,Salt,8);
                        }
                    }
                    Cable(Pin(-1),Pin(1),j==0?.598f:.42f,j==0?.015f:.009f,Soot);
                }

                // The forest side has an old cast junction box, not a second interaction point.
                V plate=new V(Gate-.504f,1.32f,Axis-3.01f);
                Ashlar(plate-Y*.304f,Z*.434f,Y*.609f,X*.121f,0x444f50,1,.018f);
                V face=plate-X*.074f;
                Ashlar(face-Y*.249f,Z*.393f,Y*.517f,X*.061f,Patina,1,.016f);
                Ashlar(face+Y*.303f-X*.019f,Z*.52f,Y*.032f,X*.262f,0x594637,1,.007f);
                for(int i=0;i<5;i++)
                    Ashlar(face-X*.039f+Y*(.034f+.031f*i),Z*.248f,Y*.015f,X*.019f,Soot,1,.003f);
                for(int s=-1;s<=1;s+=2)
                {
                    V bolt=face-X*.052f+Z*(s*.158f);
                    for(int j=-1;j<=1;j+=2)
                    {
                        V q=bolt+Y*(.212f*j);
                        Tube(q+X*.024f,q,.017f,.014f,Rust,7);
                        Tube(q,q-X*.004f,.013f,.002f,Salt,7);
                    }
                    V wire=plate-X*.071f+Z*(s*.092f);
                    Tube(wire-Y*.302f,wire-Y*1.46f,.022f,.024f,Soot);
                    V bend=wire+Y*2.41f;
                    Tube(wire+Y*.296f,bend,.019f,.019f,Soot);
                    Cable(bend,new V(Gate-.58f-.103f*(s+1)*.5f,5.728f+.059f*(s+1),Axis-2.46f),.12f,.016f,Soot);
                    for(int k=0;k<4;k++)
                    {
                        V clipPoint=wire+Y*(.58f+.56f*k);
                        Tube(clipPoint,clipPoint+Y*.051f,.03f,.03f,0x96816a);
                    }
                }
                // A small warm reflection on the worn brass nameplate, without lettering.
                Ashlar(face-X*.038f-Y*.161f,Z*.193f,Y*.08f,X*.015f,0xc09a64,1,.003f);
            }

            internal void Build()
            {
                Bank(-1);
                Bank(1);
                Spandrel(-1);
                Spandrel(1);
                Telegraph();
                Verge(1);
                Verge(-1);
            }
        }
    }
}
