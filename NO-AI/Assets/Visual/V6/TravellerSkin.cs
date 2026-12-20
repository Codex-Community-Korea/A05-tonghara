using UnityEngine;
using State = Signa.DroneCrossing.LinkState;

namespace Signa.Visual
{
    [DefaultExecutionOrder(-40)]
    [DisallowMultipleComponent]
    public sealed class TravellerSkin : MonoBehaviour
    {
        [SerializeField, Range(.5f, 1.3f)] float scarfMotion = 1f;
        DroneCrossing game;
        public Transform HarnessL { get; private set; }
        public Transform HarnessR { get; private set; }
        readonly Transform[] shins=new Transform[2], boots=new Transform[2];
        readonly Vector3[] directions=new Vector3[N+1];
        float yaw, turn, hang, jump;
        bool resetCloth=true;
        Transform root, body, head, ribbon;
        readonly Transform[] upper = new Transform[2], lower = new Transform[2],
            hands = new Transform[2], legs = new Transform[2];
        readonly Material[] cloth = new Material[11];
        const int Shell=0, Seam=1, Ink=2, Red=3, Hem=4, Steel=5, N=24;
        const int Canvas=7, Leather=8, Binding=9, Patch=10;
        Mesh round, roll, silk, pocket, hair, shoe, tread;
        Texture2D weathering, panels;
        Material outer;
        Transform bag;
        readonly Vector3[] strip = new Vector3[(N+1)*8];
        float phase, speed, fall, stride, clock, impact;
        bool airborne;
        bool tracked, onFloor, firstFlight;
        float dip, bootLag, drive, scarfLift, scarfDrop;
        float floorY, visualY, slope;
        Vector3 lastFeet, floorNormal, flow;
        readonly Vector3[] anchors=new Vector3[2];
        readonly bool[] fixedStep=new bool[2];
        GrayboxRoute route;
        const float TautAt=.12f; // V5 CablePair.Impact, relative to the first rendered link frame.
        bool opening, firstSample;
        float shotAge, sightYaw, elevation, aim, tug, follow, legHang;
        float releaseAge, tension, recoil, balance, brace, bank, lowerBoots;
        readonly Vector3[] contactFeet=new Vector3[2];
        bool fromCable, planted, regrip;
        float landingTime=1, load, airTime, clothKick;
        readonly float[] hemPitch=new float[2], hemFlare=new float[2];

        void Start()
        {
            game = GetComponentInParent<DroneCrossing>();
            if (!game || !game.Hand || !game.Hand.parent) return;
            Shader shader = Shader.Find("Standard");
            if (!shader) return;
            Color32[] palette = {
                new(205,213,208,255), new(160,170,164,255), new(21,26,32,255),
                new(172,21,33,255), new(148,22,32,255), new(67,82,91,255), new(255,127,20,255),
                new(69,79,70,255), new(101,65,45,255), new(55,53,43,255), new(181,151,105,255)
            };
            weathering=MakeFabric();
            for (int i=0; i<cloth.Length; i++)
            {
                var m = cloth[i] = new Material(shader) { color = palette[i] };
                m.SetFloat("_Glossiness", i==Steel ? .42f : i==Leather ? .26f : .11f);
                if(i!=Steel && i!=6) m.mainTexture=weathering;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", m.color * (i==6 ? 1.6f : i==Red ? .14f : .065f));
            }
            round = Lathe(false);
            roll = Lathe(true);
            sleeve=Lathe(true,false,true);
            pocket=Lathe(true,true);
            root = Node(game.Hand.parent, "Traveller");
            body = Node(root, "Coat");
            route=game.GetComponent<GrayboxRoute>();
            game.Retried+=ResetPose;
            game.StateChanged+=LinkChanged;
            hair=Hair();
            shoe=Footwear(false);
            tread=Footwear(true);
            BuildCoat();
            Part(body,"Coat",Shell,new(0,.322f,0),new(.371f,.544f,.268f),true);
            Part(body,"Yoke",Shell,new(0,.49f,0),new(.423f,.193f,.288f),true);
            Part(body,"Waist",Seam,new(0,.112f,0),new(.395f,.046f,.302f),true);
            Part(body,"Hood lining",Seam,new(0,.52f,-.119f),new(.343f,.179f,.163f));
            Part(body,"Hood cowl",Shell,new(0,.534f,-.123f),new(.356f,.172f,.18f));
            for(int s=-1;s<=1;s++)
            {
                Part(body,"Hood fold",Shell,new(.082f*s,.518f,-.192f),new(.208f,.061f,.064f))
                    .localRotation=Quaternion.Euler(0,0,s*24);
                Part(body,"Princess seam",Seam,new(.103f*s,.286f,-.131f),new(.005f,.308f,.009f),true)
                    .localRotation=Quaternion.Euler(0,0,-s*6);
            }
            Part(body,"Field radio",Ink,new(.188f,.112f,-.135f),new(.079f,.124f,.062f),true);
            Part(body,"Aerial",Ink,new(.21f,.203f,-.135f),new(.007f,.106f,.007f),true);
            Part(body,"Wrap",Red,new(0,.612f,0),new(.356f,.116f,.317f),true);
            Part(body,"Fold",Red,new(0,.654f,-.013f),new(.331f,.076f,.317f),true).localRotation=Quaternion.Euler(0,0,-9);
            Part(body,"Scarf knot",Red,new(-.156f,.618f,-.127f),new(.112f,.09f,.117f),true);
            Part(body,"Storm placket",Seam,new(.018f,.322f,.137f),new(.046f,.431f,.022f),true);
            head=Node(body,"Head");
            head.localPosition=new(0,.652f,0);
            head.localScale=new(.847f,.905f,.87f);
            Part(head,"Mask",Steel,new(0,.097f,.036f),new(.228f,.246f,.212f));
            Part(head,"Visor",Ink,new(0,.131f,.077f),new(.244f,.088f,.16f),true);
            Part(head,"Wind swept hair",Ink,new(0,.137f,-.019f),Vector3.one)
                .GetComponent<MeshFilter>().sharedMesh=hair;
            Transform pack=Node(body,"Harness");
            BuildPack(pack);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                Transform port=Node(pack,i==0?"HarnessL":"HarnessR");
                if(i==0) HarnessL=port; else HarnessR=port;
                port.localPosition=new(.158f*side,.494f,-.182f);
                Part(port,"Socket",Ink,new(0,0,.012f),new(.075f,.071f,.05f),true);
                Part(port,"Pin",Steel,new(0,0,-.013f),new(.044f,.045f,.021f),true);
                Span(Part(pack,"Webbing",Ink,default,Vector3.one,true),
                    new(.176f*side,.528f,-.145f),new(-.175f*side,.106f,-.148f),.046f);
                Part(pack,"Clasp",Ink,new(side*.171f,.107f,-.145f),new(.082f,.112f,.05f),true);
                Part(body,"Shoulder strap",Binding,new(.15f*side,.371f,.111f),new(.052f,.41f,.061f),true)
                    .localRotation=Quaternion.Euler(0,0,-side*7);
                Part(body,"Hip pocket",Seam,new(.135f*side,.184f,.121f),new(.148f,.115f,.059f),true);
                legs[i]=Part(root,"Thigh",Ink,default,Vector3.one,true);
                shins[i]=Part(root,"Shin",Ink,default,Vector3.one,true);
                boots[i]=Node(root,"Boot");
                Part(boots[i],"Laced boot",Binding,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=shoe;
                Part(boots[i],"Tread",Ink,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=tread;
                Part(boots[i],"Heel pull",Leather,new(0,.084f,-.061f),new(.025f,.071f,.014f),true);
                Part(boots[i],"Ankle strap",Ink,new(0,.057f,0),new(.129f,.032f,.147f),true);
                upper[i]=Part(body,"Shoulder",Shell,default,Vector3.one,true);
                lower[i] = Part(body,"Sleeve",Shell,default,Vector3.one,true);
                upper[i].GetComponent<MeshFilter>().sharedMesh=sleeve;
                lower[i].GetComponent<MeshFilter>().sharedMesh=sleeve;
                Band(upper[i],Seam,-.034f,1.055f,.072f);
                // Sleeve coordinates run from -.5 at the elbow to +.5 at the wrist.
                Band(lower[i],Seam,-.255f,1.023f,.11f);
                if(i==1) Band(lower[i],Patch,-.155f,1.035f,.062f);
                Band(lower[i],Seam,.24f,1.014f,.032f);
                Band(lower[i],Ink,.39f,.98f,.19f);
                Band(lower[i],Leather,.36f,1.002f,.063f);
                hands[i] = Node(body,"Glove");
                Part(hands[i],"Palm",Ink,new(0,.045f,0),new(.086f,.128f,.066f));
                Part(hands[i],"Back plate",Steel,new(0,.053f,-.029f),new(.06f,.059f,.012f),true);
                Part(hands[i],"Thumb",Ink,new(-side*.036f,.065f,.016f),new(.028f,.07f,.036f))
                    .localRotation = Quaternion.Euler(18,0,side*23);
                for (int j=0;j<4;j++)
                    Part(hands[i],"Finger",Ink,new(side*(j-1.5f)*.019f,.109f-.006f*Mathf.Abs(j-1),.012f),
                        new(.021f,.074f-.006f*Mathf.Abs(j-1),.031f),true).localRotation = Quaternion.Euler(21+4*j,0,0);
            }
            BuildScarf();
            Pose(0);
        }

        // All equipment is attached to the chest. Cable sockets stay on the rigid harness.
        void BuildPack(Transform harness)
        {
            bag=Node(harness,"Trail pack");
            bag.localPosition=new(0,.299f,-.202f);
            bag.localScale=new(.61f,.68f,.68f);
            Pouch("Canvas",Canvas,default,new(.322f,.361f,.178f));
            Pouch("Leather base",Leather,new(0,-.146f,-.005f),new(.326f,.087f,.18f));
            Pouch("Outer pocket",Canvas,new(0,-.058f,-.103f),new(.244f,.16f,.074f));
            Pouch("Lid binding",Binding,new(0,.091f,-.068f),new(.326f,.132f,.104f));
            Pouch("Flap",Seam,new(0,.101f,-.071f),new(.329f,.124f,.108f));
            for(int s=-1;s<=1;s+=2)
            {
                Pouch("Compression strap",Binding,new(.102f*s,.004f,-.133f),new(.031f,.287f,.023f));
                Pouch("Buckle",Steel,new(.102f*s,.011f,-.149f),new(.05f,.041f,.017f));
                Pouch("Anchor",Leather,new(.102f*s,-.126f,-.128f),new(.047f,.049f,.024f));
            }
            Pouch("Receiver",Ink,new(0,.074f,-.135f),new(.137f,.079f,.032f));
            Pouch("Signal",6,new(0,.074f,-.154f),new(.111f,.025f,.012f));
            Pouch("Canvas repair",Patch,new(-.029f,-.075f,-.144f),new(.092f,.064f,.012f))
                .localRotation=Quaternion.Euler(0,0,-12);
            for(int j=0;j<3;j++)
                Pouch("Darning",Binding,new(-.054f+j*.021f,-.069f-.005f*j,-.151f),new(.005f,.031f,.005f))
                    .localRotation=Quaternion.Euler(0,0,-32);
            Part(bag,"Canteen",Steel,new(.173f,-.037f,-.015f),new(.088f,.197f,.095f),true);
            Part(bag,"Cap",Binding,new(.173f,.066f,-.015f),new(.049f,.036f,.05f),true);
            Part(bag,"Bottle sling",Leather,new(.173f,-.061f,-.015f),new(.098f,.065f,.103f),true);
        }

        Transform Pouch(string label,int material,Vector3 position,Vector3 size)
        {
            Transform part=Part(bag,label,material,position,size,true);
            part.GetComponent<MeshFilter>().sharedMesh=pocket;
            return part;
        }

        // Small shared albedo map. Dirt collects near edges, with a finer woven grain.
        static Texture2D MakeFabric(bool seams=false)
        {
            const int size=128;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,true) {
                name="Weathered weave", wrapMode=TextureWrapMode.Clamp
            };
            var pixels=new Color32[size*size];
            var random=new System.Random(8417);
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float u=x/127f, v=y/127f;
                float wear=Mathf.PerlinNoise(8*u+3,9*v+1);
                float grit=Mathf.PerlinNoise(31*u,28*v);
                float edge=Mathf.SmoothStep(0,1,(Mathf.Abs(v-.5f)-.22f)*4);
                float dirt=edge*(.051f+.23f*wear)+.18f*Mathf.Max(0,.61f-grit);
                float light=.972f+.092f*(wear-.5f)+.052f*((float)random.NextDouble()-.5f);
                if(seams)
                {
                    float line=Mathf.Abs(Mathf.Abs(u-.5f)-.224f);
                    if(line<.004f || y==4) light-=.23f;
                    else if(line<.012f) light+=.045f;
                }
                pixels[x+y*size]=new Color(light-.78f*dirt,light-.9f*dirt,light-dirt,1);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        static Transform Node(Transform parent,string label)
        {
            Transform t = new GameObject(label).transform;
            t.SetParent(parent,false);
            return t;
        }

        Transform Part(Transform parent,string label,int color,Vector3 pos,Vector3 size,bool padded=false)
        {
            Transform t = Node(parent,label);
            t.localPosition = pos;
            t.localScale = size;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = padded ? roll : round;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = cloth[color];
            return t;
        }

        void Band(Transform parent,int color,float y,float diameter,float height) =>
            Part(parent,"Trim",color,new(0,y,0),new(diameter,height,diameter),true);

        // Cross sections from outsole to shin. Heel stays vertical while the toe rolls up.
        static Mesh Footwear(bool sole)
        {
            float[] heights=sole ? new[]{-.093f,-.089f,-.068f,-.062f} :
                new[]{-.069f,-.052f,-.017f,.007f,.039f,.092f,.123f};
            float[] tips=sole ? new[]{.177f,.194f,.195f,.19f} :
                new[]{.188f,.19f,.176f,.113f,.071f,.063f,.068f};
            float[] widths=sole ? new[]{.061f,.066f,.067f,.065f} :
                new[]{.064f,.065f,.062f,.06f,.056f,.059f,.063f};
            const int count=24;
            var v=new Vector3[count*heights.Length+2];
            var tris=new System.Collections.Generic.List<int>();
            for(int r=0;r<heights.Length;r++)
            for(int j=0;j<count;j++)
            {
                float a=j*Mathf.PI*2/count;
                float w=Mathf.Cos(a), f=Mathf.Sin(a);
                float z=Mathf.Lerp(-.071f,tips[r],.5f+.5f*Mathf.Sign(f)*Mathf.Pow(Mathf.Abs(f),.6f));
                int k=r*count+j, q=r*count+(j+1)%count;
                v[k]=new(widths[r]*Mathf.Sign(w)*Mathf.Pow(Mathf.Abs(w),.62f),
                    heights[r]+.012f*Mathf.SmoothStep(0,1,(z-.113f)/.08f),z);
                if(r>0) tris.AddRange(new[]{k-count,k,q-count,q-count,k,q});
                if(r==0) tris.AddRange(new[]{v.Length-2,k,q});
                if(r==heights.Length-1) tris.AddRange(new[]{v.Length-1,q,k});
            }
            v[v.Length-2]=Vector3.up*heights[0];
            v[v.Length-1]=Vector3.up*heights[heights.Length-1];
            var mesh=new Mesh {name="Trail boot",vertices=v,triangles=tris.ToArray()};
            mesh.RecalculateNormals();
            return mesh;
        }

        static Mesh Hair()
        {
            const int count=96, layers=15;
            var v=new Vector3[count*(layers+1)];
            var tris=new System.Collections.Generic.List<int>();
            for(int j=0;j<count;j++)
            for(int r=0;r<=layers;r++)
            {
                float u=r/(float)layers, a=j*2*Mathf.PI/count;
                float cut=.69f-.53f*Mathf.Sin(a)+.077f*Mathf.Sin(13*a);
                float b=Mathf.Lerp(-cut,Mathf.PI*.5f,u);
                float radius=Mathf.Cos(b)*(1+.027f*Mathf.Sin(27*a)+.013f*Mathf.Sin(39*a));
                int k=r*count+j,q=r*count+(j+1)%count;
                v[k]=new(.144f*radius*Mathf.Cos(a+.63f*u),.163f*Mathf.Sin(b),
                    .148f*radius*Mathf.Sin(a+.63f*u)-.018f*(1-u));
                if(r<layers) tris.AddRange(new[]{k,k+count,q,q,k+count,q+count});
            }
            var mesh=new Mesh {name="Combed locks",vertices=v,triangles=tris.ToArray()};
            mesh.RecalculateNormals();
            return mesh;
        }

        static Mesh Lathe(bool padded,bool squared=false,bool gathered=false)
        {
            const int sides=16;
            int rings=gathered?36:10;
            var v = new Vector3[sides*(rings+1)];
            var uv=new Vector2[v.Length];
            var indices = new int[sides*rings*6];
            int k=0;
            for(int r=0;r<=rings;r++)
            {
                float a = Mathf.PI*(r/(float)rings-.5f);
                float y = Mathf.Sin(a), radius = Mathf.Max(0,Mathf.Cos(a));
                if(padded) { y=Mathf.Sign(y)*Mathf.Pow(Mathf.Abs(y),.52f); radius=Mathf.Pow(radius,.52f); }
                for(int j=0;j<sides;j++)
                {
                    float angle = j*2*Mathf.PI/sides;
                    int p=r*sides+j, q=r*sides+(j+1)%sides;
                    float x=Mathf.Cos(angle), z=Mathf.Sin(angle);
                    if(squared)
                    {
                        x=Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),.44f);
                        z=Mathf.Sign(z)*Mathf.Pow(Mathf.Abs(z),.44f);
                    }
                    float width=radius;
                    if(gathered)
                    {
                        float bias=angle+.9f*Mathf.Sin(3*angle);
                        float fold=Mathf.Sin(23*y+bias)+.43f*Mathf.Sin(38*y-2*angle);
                        width*=1-.074f*y+.053f*fold;
                        width*=1-.11f*Mathf.Abs(y);
                    }
                    v[p]=new Vector3(width*x,y,width*z)*.5f;
                    uv[p]=new Vector2(.5f+v[p].x,.5f+v[p].y);
                    if(r==rings) continue;
                    indices[k++]=p; indices[k++]=p+sides; indices[k++]=q;
                    indices[k++]=q; indices[k++]=p+sides; indices[k++]=q+sides;
                }
            }
            var mesh = new Mesh { name="Traveller tailoring", vertices=v, uv=uv, triangles=indices };
            mesh.RecalculateNormals();
            return mesh;
        }

        // The exterior and lining have separate normals. Avoid a slit along the back.
        const int Sides=64, Rows=13, SideCount=Sides*(Rows+1);
        readonly Vector3[] skirt=new Vector3[SideCount*2];
        readonly Vector3[] knees=new Vector3[2];
        Mesh coat, sleeve;
        void BuildCoat()
        {
            coat=new Mesh {name="Gored field coat"};
            coat.MarkDynamic();
            coat.vertices=skirt;
            var outside=new System.Collections.Generic.List<int>();
            var binding=new System.Collections.Generic.List<int>();
            var uv=new Vector2[skirt.Length];
            for(int row=0; row<=Rows;row++)
            for(int j=0;j<Sides;j++)
            {
                int p=row*Sides+j, q=row*Sides+(j+1)%Sides;
                float a=j*Mathf.PI*2/Sides;
                uv[p]=uv[p+SideCount]=new(.5f+.5f*Mathf.Sin(a),1-row/(float)Rows);
                if(row==Rows) continue;
                var face=row==Rows-1?binding:outside;
                face.AddRange(new[]{p,q,p+Sides,q,q+Sides,p+Sides});
                p+=SideCount; q+=SideCount;
                binding.AddRange(new[]{p,p+Sides,q,q,p+Sides,q+Sides});
            }
            coat.uv=uv;
            coat.subMeshCount=2;
            coat.SetTriangles(outside,0);
            coat.SetTriangles(binding,1);
            var panel=Node(root,"Wind shell");
            panel.gameObject.AddComponent<MeshFilter>().sharedMesh=coat;
            panels=MakeFabric(true);
            outer=new Material(cloth[Shell]) {mainTexture=panels};
            panel.gameObject.AddComponent<MeshRenderer>().sharedMaterials=new[]{outer,cloth[Seam]};
        }

        // Follow the belt near the top. Lower folds follow each thigh independently.
        // Tangent planes enclosing each thigh from hip to knee, evaluated once per gore.
        static Vector3 Support(float x,float z,Vector3 joint,Vector3 knee)
        {
            Vector3 axis=knee-joint;
            float slope=(axis.x*x+axis.z*z)/Mathf.Min(-.04f,axis.y);
            float radius=.084f*Mathf.Sqrt(1+slope*slope);
            return new Vector3(joint.x*x+radius,slope,.084f+Mathf.Max(joint.x*x,knee.x*x+knee.z*z));
        }

        void Drape()
        {
            Vector3 hip=body.localPosition;
            for(int j=0;j<Sides;j++)
            {
                float a=j*2*Mathf.PI/Sides;
                float x=Mathf.Sin(a), z=-Mathf.Cos(a);
                float side=Mathf.SmoothStep(0,1,.5f+1.45f*x);
                Vector3 knee=Vector3.Lerp(knees[0],knees[1],side);
                float pitch=Mathf.Lerp(hemPitch[0],hemPitch[1],side);
                float flare=Mathf.Lerp(hemFlare[0],hemFlare[1],side);
                float gust=Mathf.Sin(5*clock+3*a-2*side);
                float fold=Mathf.Cos(9*a+(.24f+.55f*speed)*gust);
                float rib=Mathf.Pow(Mathf.Max(0,Mathf.Cos(8*a)),8);
                Vector3 belt=hip+body.localRotation*new Vector3(.188f*x,.129f,.148f*z);
                float back=Mathf.Max(0,-z);
                float lift=Mathf.Clamp(knee.y-hip.y+.39f,0,.29f);
                float hemY=hip.y-.387f+.046f*Mathf.Pow(back,12)+.38f*lift+.01f*fold+back*(.033f*speed*gust+.053f*hang);
                float width=.25f+.0023f*flare+.058f*impact;
                float depth=.182f+.073f*impact;
                float trail=.003f*pitch+.069f*speed+.064f*hang+.029f*gust*speed;
                Vector3 end=new(hip.x*.36f+x*width,hemY,
                    hip.z+z*depth+Mathf.Lerp(.74f,.08f,back)*(knee.z-hip.z)-trail*back);
                Vector3 clearance=Support(x,z,new Vector3(-.103f,0,0),knees[0]-hip);
                Vector3 other=Support(x,z,new Vector3(.103f,0,0),knees[1]-hip);
                for(int r=0;r<=Rows;r++)
                {
                    float t=r==Rows?1:r*.082f;
                    Vector3 p=Vector3.Lerp(belt,end,t);
                    float gather=.012f*Mathf.Sin(t*9+fold)*Mathf.Exp(-7*t);
                    float ripple=(.014f*fold-.009f*rib)*t+gather;
                    p.x+=x*(ripple-.014f*Mathf.Sin(Mathf.PI*t));
                    p.z+=z*ripple;
                    float gap=Mathf.Min(clearance.z,clearance.x+clearance.y*(p.y-hip.y))-x*(p.x-hip.x)-z*(p.z-hip.z);
                    float gapR=Mathf.Min(other.z,other.x+other.y*(p.y-hip.y))-x*(p.x-hip.x)-z*(p.z-hip.z);
                    float push=Mathf.Max(0,Mathf.Max(gap,gapR));
                    p.x+=x*push;
                    p.z+=z*push;
                    int k=r*Sides+j;
                    skirt[k]=skirt[k+SideCount]=p;
                }
            }
            coat.vertices=skirt;
            coat.RecalculateNormals();
            coat.RecalculateBounds();
        }

        void BuildScarf()
        {
            ribbon=Node(root,"Scarf");
            silk=new Mesh { name="Double sided scarf" };
            silk.MarkDynamic();
            silk.vertices=strip;
            var uv=new Vector2[strip.Length];
            for(int i=0;i<=N;i++)
            {
                for(int j=0;j<8;j++)
                    uv[i*8+j]=new((j%4)/3f,i/(float)N);
            }
            silk.uv=uv;
            silk.subMeshCount=2;
            var fabric=new System.Collections.Generic.List<int>();
            var stitch=new System.Collections.Generic.List<int>();
            for(int i=0;i<N;i++)
            for(int lane=0;lane<3;lane++)
            {
                if(lane==1 && i>=N/2) continue;
                var dst=lane==0 ? stitch : fabric;
                int k=i*8+lane;
                dst.AddRange(new[]{k,k+8,k+1,k+1,k+8,k+9,k+4,k+5,k+12,k+5,k+13,k+12});
            }
            silk.SetTriangles(fabric,0);
            silk.SetTriangles(stitch,1);
            ribbon.gameObject.AddComponent<MeshFilter>().sharedMesh=silk;
            var renderer=ribbon.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials=new[]{cloth[Red],cloth[Hem]};
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            if(!root) return;
            if(!game || !game.Hand) { root.gameObject.SetActive(false); return; }
            Pose(Time.deltaTime);
        }

        // Read only solid walkable surfaces. The controller, including its skin, is never adjusted.
        readonly RaycastHit[] floorHits=new RaycastHit[12];
        bool FloorAt(Vector3 sample,out float y,out Vector3 normal)
        {
            float nearest=float.PositiveInfinity;
            y=sample.y;
            normal=Vector3.up;
            int count=Physics.RaycastNonAlloc(sample+Vector3.up*.48f,Vector3.down,floorHits,.98f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                RaycastHit hit=floorHits[i];
                if(hit.normal.y<.71f || hit.distance>=nearest ||
                    hit.collider.transform.IsChildOf(game.Hand.parent)) continue;
                nearest=hit.distance;
                y=hit.point.y;
                normal=hit.normal;
            }
            return count>0 && nearest<1;
        }

        void ResetPose()
        {
            phase=speed=fall=jump=hang=stride=impact=yaw=turn=0;
            opening=false;
            shotAge=aim=tug=follow=legHang=0;
            ClearRelease();
            airborne=tracked=onFloor=fixedStep[0]=fixedStep[1]=false;
            visualY=slope=0;
            flow=Vector3.zero;
            landingTime=1;
            load=airTime=clothKick=0;
            for(int i=0;i<2;i++) hemPitch[i]=hemFlare[i]=0;
            resetCloth=true;
        }

        void LinkChanged(State next)
        {
            firstFlight=false;
            if(next==State.Released)
            {
                // Capture load before G1 clears progress on contact. A loose hook gives no kick.
                float age=opening?shotAge:game.Progress*game.HoldSeconds;
                tension=age>=TautAt-.00001f?Mathf.Clamp01(hang+.24f*tug):0;
                releaseAge=0;
                fromCable=true;
            }
            else tension=0;
            opening=false;
            if(next==State.Linked)
            {
                regrip=fromCable;
                fromCable=false;
            }
            if(next!=State.Linked || !isActiveAndEnabled || !game.Hand || !game.DroneAnchor) return;
            if(route && route.isActiveAndEnabled && route.CurrentStage!=GrayboxRoute.Stage.FirstCrossing) return;

            // At this event G1 has already selected the receiver but hasn't moved the player.
            // Reading the same vector in LateUpdate would often give a zero-length shot.
            Vector3 toDrone=game.DroneAnchor.position-game.Hand.position;
            float distance=new Vector2(toDrone.x,toDrone.z).magnitude;
            sightYaw=distance>.025f ? Mathf.Atan2(toDrone.x,toDrone.z)*Mathf.Rad2Deg : yaw;
            elevation=Mathf.Clamp(Mathf.Atan2(toDrone.y,distance)*Mathf.Rad2Deg,-10,34);
            firstFlight=!regrip && !game.HasTransferred;
            opening=firstSample=true;
            shotAge=aim=tug=follow=0;
        }

        void LinkPose(float dt,bool held,float blend)
        {
            // Visual only. Use the same zero-based sample order as the two hook meshes.
            float chest=held?1:0, legs=chest;
            if(opening && game.State==State.Linked)
            {
                shotAge=firstSample?0:game.Progress*game.HoldSeconds;
                firstSample=false;
                float since=shotAge-TautAt;
                aim=Mathf.SmoothStep(.10f,1,shotAge/(regrip?.104f:.072f))*Mathf.SmoothStep(1,0,since/.115f);
                tug=since<=0?0:Pulse(since,.061f,.232f);
                follow=since<=.064f?0:Pulse(since-.064f,.096f,.30f);
                chest=since>=-.00001f?1:0;
                legs=since>=.064f?1:0;
                if(shotAge>.50f) opening=false;
            }
            else
            {
                // Release before impact cancels the pull; let the arm return without a snap.
                float decay=Mathf.Exp(-25*dt);
                aim*=decay;
                tug*=decay;
                follow*=decay;
            }
            hang=Mathf.Lerp(hang,chest,blend);
            legHang=Mathf.Lerp(legHang,legs,blend);
        }

        void ClearRelease()
        {
            releaseAge=tension=recoil=balance=brace=bank=lowerBoots=0;
            fromCable=planted=regrip=firstFlight=false;
            dip=bootLag=drive=scarfLift=scarfDrop=0;
        }

        void ReleasePose(float dt,bool grounded,float vertical)
        {
            if(game.State==State.Released && !grounded && tension>0)
            {
                // Shoulders tip during cable retraction. Hands open out a beat later.
                releaseAge=Mathf.Min(1,releaseAge+dt);
                lowerBoots=tension*Mathf.SmoothStep(0,1,releaseAge/.135f);
                recoil=tension*Pulse(releaseAge,.112f,.33f);
                float spread=Pulse(Mathf.Max(0,releaseAge-.048f),.19f,.61f);
                balance=tension*spread;
                bank=.75f*recoil-balance;
                // Lower the boots with descent; the controller alone reports ground contact.
                float descent=Mathf.SmoothStep(0,1,(-vertical-2.2f)/4.1f);
                brace=Mathf.Lerp(brace,tension*descent,1-Mathf.Exp(-19*dt));
                return;
            }
            // Hand off to landing compression or a new aim without playing stale keys.
            float decay=Mathf.Exp(-(grounded?18:32)*dt);
            recoil*=decay;
            balance*=decay;
            bank*=decay;
            lowerBoots*=decay;
            brace*=decay;
        }

        // Secondary motion only. G1 owns the trajectory and the time of each successful link.
        void SwingPose(float dt,bool grounded)
        {
            if(firstFlight && game.State==State.Linked)
            {
                float t=game.Progress*game.HoldSeconds;
                dip=Pulse(t-.12f,.57f,1.10f);
                bootLag=Pulse(t-.25f,.55f,1f);
                drive=Pulse(t-.70f,.31f,.55f);
                scarfLift=Pulse(t-.31f,.44f,.66f);
                scarfDrop=Pulse(t-.81f,.26f,.44f);
            }
            else
            {
                float fade=grounded?0:Mathf.Exp(-(opening?32:13)*dt);
                dip*=fade;
                bootLag*=fade;
                drive*=fade;
                scarfLift*=fade;
                scarfDrop*=fade;
            }
        }

        void SampleStride(bool grounded,float dt,ref Vector3 v)
        {
            Vector3 here=game.FeetPosition;
            Vector3 delta=here-lastFeet;
            delta.y=0;
            if(grounded && tracked && !airborne && dt>.00001f && delta.sqrMagnitude<.49f)
            {
                // Intended speed can remain four m/s against a retaining wall.
                Vector3 actual=Vector3.ClampMagnitude(delta/dt,4);
                v.x=actual.x;
                v.z=actual.z;
            }
            lastFeet=here;
            tracked=true;
            float incline=0, offset=0;
            onFloor=grounded && FloorAt(here,out floorY,out floorNormal);
            if(onFloor)
            {
                offset=Mathf.Clamp(floorY-here.y+.004f,-.23f,.10f);
                incline=Mathf.Clamp01((1-floorNormal.y)/.17f);
            }
            else floorNormal=Vector3.up;
            float response=1-Mathf.Exp(-dt*22);
            slope=Mathf.Lerp(slope,incline,response);
            visualY=onFloor?offset:Mathf.Lerp(visualY,0,response);
            root.localPosition=Vector3.up*visualY;
        }

        void FitBoot(int i,float support,ref Vector3 foot,out Vector3 normal)
        {
            normal=Vector3.up;
            if(!onFloor){fixedStep[i]=false;return;}
            // Keep a planted ankle in the same world location during the load-bearing arc.
            if(support>.94f)
            {
                if(!fixedStep[i]) anchors[i]=root.TransformPoint(foot);
                Vector3 local=root.InverseTransformPoint(anchors[i]);
                Vector2 error=new Vector2(local.x-foot.x,local.z-foot.z);
                if(error.sqrMagnitude<.0064f)
                {
                    foot.x=local.x;
                    foot.z=local.z;
                }
                else anchors[i]=root.TransformPoint(foot);
                fixedStep[i]=true;
            }
            else fixedStep[i]=false;

            Vector3 sample=root.TransformPoint(new Vector3(foot.x,0,foot.z));
            if(!FloorAt(sample,out float y,out Vector3 n) || Mathf.Abs(y-floorY)>.30f)
            {
                n=floorNormal;
                y=floorY-Vector3.Dot(n,sample-game.FeetPosition-Vector3.up*visualY)/n.y;
            }
            normal=root.InverseTransformDirection(n);
            // Compensate for the distance between ankle pivot and tread along the surface normal.
            foot.y+=y-floorY+.093f*(1/normal.y-1);
        }

        void Pose(float dt)
        {
            Vector3 v=game.Velocity;
            bool held=game.State is State.Linked or State.FinalLinked or State.Recalled;
            bool grounded=!held && game.IsGrounded;
            float blend=1-Mathf.Exp(-13*dt);
            SampleStride(grounded,dt,ref v);
            float planar=new Vector2(v.x,v.z).magnitude;
            LinkPose(dt,held,blend);
            ReleasePose(dt,grounded,v.y);
            SwingPose(dt,grounded);
            // On a hand-off the receiver may already be travelling away from its catch point.
            float steer=opening?Mathf.SmoothStep(0,1,(shotAge-TautAt)/.11f):1;
            float previous=yaw;
            if(planar>.08f)
            {
                float heading=Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg;
                // Keep the shoulders between the two guides as the receiver turns across the route.
                if(held && game.DroneAnchor)
                {
                    Vector3 forward=game.DroneAnchor.forward;
                    float dockYaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
                    heading+=Mathf.DeltaAngle(heading,dockYaw)*.76f*Mathf.Clamp01(2*hang);
                }
                yaw=Mathf.MoveTowardsAngle(yaw,heading,540*dt*steer);
            }
            turn=Mathf.Lerp(turn,Mathf.DeltaAngle(previous,yaw)/Mathf.Max(.01f,540*dt),blend);
            root.rotation=Quaternion.Euler(0,yaw,0);
            // The controller may report one ungrounded frame on spawn or retry.
            bool justLanded=airborne && grounded && airTime>.065f;
            if(justLanded)
            {
                planted=fromCable;
                if(planted)
                {
                    for(int i=0;i<2;i++) contactFeet[i]=boots[i].localPosition;
                }
                landingTime=0;
                load=Mathf.Clamp01(.26f+.77f*fall+.22f*hang);
            }
            if(grounded) fromCable=false;
            else planted=false;
            airborne=!grounded;
            airTime=grounded?0:airTime+dt;
            if(!grounded) load=0;
            if(!justLanded || !planted) landingTime=Mathf.Min(1,landingTime+dt);
            if(landingTime>=.38f) planted=false;
            impact=load*Pulse(landingTime,.105f,.51f);
            clothKick=load*Pulse(landingTime,.185f,.64f);
            clock+=dt;
            speed=Mathf.Lerp(speed,Mathf.Clamp01(planar/4),blend);
            jump=Mathf.Lerp(jump,!grounded&&!held?Mathf.Clamp01(v.y/5):0,blend);
            fall=Mathf.Lerp(fall,!grounded&&!held?Mathf.Clamp01(-v.y/6):0,blend);
            // On the contact frame Velocity can still contain the drone's forward speed.
            stride=justLanded && planted?0:Mathf.Lerp(stride,grounded?Mathf.Clamp01(planar/(4-1.4f*slope)):0,blend);
            // Let both boots take weight before resuming the alternating step.
            float walk=stride*(1-load*(1-Mathf.SmoothStep(0,1,landingTime/.36f)));
            float stepScale=1-.32f*slope;
            float travelled=grounded && !justLanded?planar*dt:0;
            phase=Mathf.Repeat(phase+travelled*Mathf.PI/stepScale,Mathf.PI*2);
            float uphill=-root.InverseTransformDirection(floorNormal).z;
            float gait=Mathf.Sin(phase)*walk;
            float shift=-Mathf.Cos(phase)*walk;
            float sway=Mathf.Sin(clock*3.7f)*hang;
            float bearing=Mathf.Clamp(Mathf.DeltaAngle(yaw,sightYaw),-72,72);
            float duck=regrip && opening ? Pulse(shotAge-.051f,.035f,.13f):0;
            float twist=-13*gait+4*sway+aim*(.44f*bearing-8)+6*bank;
            float lean=8*walk-13*hang+31*impact-6*fall+7*aim-10*tug+21*recoil+9*brace+13*uphill*walk+6*dip-9*drive;
            body.localPosition=new(.048f*shift+.019f*sway+.018f*bank,.865f-.045f*gait*gait-.217f*impact+
                .005f*Mathf.Sin(2*clock)+.022f*hang+.031f*tug-.03f*brace-.109f*slope-.118f*dip,
                -.084f*impact+.067f*hang+.054f*tug+.043f*recoil+.04f*dip+.063f*drive);
            body.localRotation=Quaternion.Euler(lean,twist,
                -7*turn-5*shift+4*sway-5*bank-10*duck);
            head.localRotation=Quaternion.Euler(-7*walk+7*hang-17*impact-aim*(7+.55f*elevation)+4*tug-13*recoil-4*dip+6*drive,
                15*turn+aim*(bearing-twist),2*shift+3*bank);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float swing=s*gait;
                // One two-metre cycle. Move the support foot back at the ground speed.
                float cycle=Mathf.Repeat(phase/(2*Mathf.PI)+(s==1?.65f:.15f),1);
                float recovery=Mathf.Clamp01((cycle-.30f)/.70f);
                float step=cycle<.30f ? .30f-2*cycle : Mathf.SmoothStep(-.30f,.30f,recovery);
                float kneeLift=Mathf.Sin(recovery*Mathf.PI)*walk;
                float trail=legHang*(.5f+.34f*s+.16f*s*sway);
                Vector3 hip=body.localPosition+new Vector3(.103f*s,0,0);
                float stance=.102f+.014f*legHang+.068f*fall+.115f*impact+.019f*balance;
                float airLift=grounded?0:.18f*jump+.052f*legHang+.14f*trail+.061f*fall*(1-brace)
                    +.042f*follow+.051f*recoil+(.029f-.018f*s)*balance;
                Vector3 foot=new(stance*s+.045f*sway,
                    .093f+.19f*kneeLift+airLift*(1-.79f*lowerBoots),
                    step*walk*stepScale-.081f*legHang-.228f*trail-.072f*follow+.154f*s*jump+.12f*s*fall+.076f*s*impact
                    -.103f*recoil+.044f*s*balance-.04f*s*brace);
                // The tuck trails the belt. Sweep the ankles through after the low point.
                foot.y-=(.087f+.027f*s)*bootLag;
                foot.y+=(.079f-.024f*s)*drive*drive;
                foot.z=Mathf.Lerp(foot.z-.046f*bootLag,.301f-.063f*s,drive);
                if(planted)
                {
                    float plant=(1-Mathf.SmoothStep(0,1,(landingTime-.135f)/.245f))*(1-walk);
                    foot.x=Mathf.Lerp(foot.x,contactFeet[i].x,plant);
                    foot.z=Mathf.Lerp(foot.z,contactFeet[i].z,plant);
                }
                FitBoot(i,cycle<.30f?walk:0,ref foot,out Vector3 normal);
                foot=hip+Vector3.ClampMagnitude(foot-hip,.809f);
                Vector3 axis=foot-hip;
                Vector3 bend=Vector3.ProjectOnPlane(new Vector3(.36f*s*impact,0,1),axis).normalized;
                Vector3 knee=(hip+foot)*.5f+bend*Mathf.Sqrt(Mathf.Max(0,.405f*.405f-axis.sqrMagnitude*.25f));
                Span(legs[i],hip,knee,.144f);
                Span(shins[i],knee,foot,.133f);
                boots[i].localPosition=foot;
                boots[i].localRotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler((41-49*recovery)*kneeLift+
                    (grounded?0:(19*legHang+18*trail+15*jump+9*follow+12*recoil)*(1-.8f*lowerBoots)+8*bootLag-38*drive),s*(5+13*impact),0);

                // Panels trail the thigh, fan out under load, then settle after the torso.
                float drag=1-Mathf.Exp(-dt*12);
                float ripple=Mathf.Sin(clock*7+s)*(.9f+4*speed+4*hang);
                float pitch=7*speed-24*swing+17*hang+8*trail+10*fall-lean*.78f+14*clothKick+ripple+17*recoil+10*bootLag-19*drive;
                float flare=4+5*kneeLift+13*hang+9*fall+21*clothKick+(6+3*s)*balance;
                hemPitch[i]=Mathf.Lerp(hemPitch[i],pitch,drag);
                hemFlare[i]=Mathf.Lerp(hemFlare[i],flare,drag);
                knees[i]=knee;

                // Solve in chest space. Neither shoulder follows a world-space cable target.
                float reach=aim*(i==1?1:.38f);
                float clear=opening?Pulse(shotAge,.058f,.17f):0;
                float tuck=regrip && i==0?clear:0;
                float draw=Mathf.Clamp01(1.55f*dip+drive);
                Vector3 shoulder=new((.188f-.025f*draw)*s-.031f*tuck,.494f+.026f*hang+.019f*reach+.013f*tug-.027f*tuck,
                    .052f*reach+.062f*clear+.05f*draw);
                float spread=6+5*kneeLift+22*hang+40*fall+22*jump+54*impact
                    +12*recoil+(27+8*s)*balance-10*brace+4*draw;
                float angle=36*swing-(36+17*s)*hang+8*s*sway-38*impact
                    +12*recoil-(6+19*s)*balance-24*brace-4*draw;
                float forward=Mathf.Clamp(bearing-twist,-48,48)*reach;
                float raised=Mathf.Lerp(angle,-82-elevation-lean,reach);
                Quaternion arm=Quaternion.Euler(raised,forward,s*Mathf.Lerp(spread,4,reach));
                Vector3 elbow=shoulder+arm*Vector3.down*.298f;
                float bent=Mathf.Lerp(angle-15-29*walk-34*hang-12*impact,-100-elevation-lean,reach);
                Quaternion forearm=Quaternion.Euler(bent,forward,s*Mathf.Lerp(spread*.76f,2,reach));
                Vector3 wrist=elbow+forearm*Vector3.down*.258f;
                Span(upper[i],shoulder,elbow,.131f);
                Span(lower[i],elbow,wrist,.111f);
                hands[i].localPosition=wrist;
                hands[i].localRotation=forearm*Quaternion.Euler(180,s*(57-26*hang),s*4);
            }
            bag.localPosition=new(0,.299f+.009f*gait*gait-.018f*clothKick,-.202f);
            bag.localRotation=Quaternion.Euler(-4*hang-5*recoil,0,3*shift+2*sway+3*bank);
            Drape();
            Wave(dt);
        }

        static float Pulse(float t,float peak,float end)
        {
            return t<peak ? Mathf.SmoothStep(0,1,t/peak) :
                Mathf.SmoothStep(1,0,(t-peak)/(end-peak));
        }

        static void Span(Transform t,Vector3 a,Vector3 b,float width)
        {
            t.localPosition=(a+b)*.5f;
            t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            t.localScale=new(width,(b-a).magnitude+.054f,width);
        }

        void Wave(float dt)
        {
            Vector3 p=body.TransformPoint(new Vector3(-.151f,.63f,-.17f));
            // Filter wind in world space. A turn changes the knot first and then the free end.
            Vector3 air=root.TransformDirection(Vector3.back)*speed;
            flow=Vector3.Lerp(flow,air,resetCloth?1:1-Mathf.Exp(-dt*8));
            float wind=Mathf.Clamp01(.62f*flow.magnitude+.63f*hang+.7f*fall);
            float bounce=.087f*stride*Mathf.Sin(phase*2)+.18f*recoil-.09f*balance;
            float flutter=.075f+.082f*speed+.1f*hang;
            for(int i=0;i<=N;i++)
            {
                float u=i/(float)N;
                float delay=.185f*u*u+.04f*u;
                float pulse=clock-delay;
                float gust=(.47f*scarfLift-.43f*scarfDrop)*(.27f+.73f*u);
                float wave=Mathf.Sin(5*pulse-6*u);
                Vector3 goal=root.TransformDirection(new Vector3(
                    -.67f+.19f*u+flutter*wave*scarfMotion+.28f*turn-.19f*hang,
                    -.48f+.62f*wind+bounce+gust+.3f*u*Mathf.Sin(3*pulse-5*u)+.42f*impact-.48f*clothKick+
                    flutter*Mathf.Cos(7*pulse-8*u)*scarfMotion,
                    -.39f-.41f*wind))+.36f*flow;
                // World-space direction lags the turn, with a faster response at the knot.
                Vector3 dir=Vector3.Lerp(directions[i],goal,resetCloth?1:1-Mathf.Exp(-dt/(.03f+.145f*u*u)));
                Vector3 local=root.InverseTransformDirection(dir);
                float free=Mathf.SmoothStep(0,1,(u-.22f)/.78f);
                local.z=Mathf.Min(local.z,-.31f+.35f*free);
                local.x=Mathf.Min(local.x,-.23f+.42f*free);
                if(local.sqrMagnitude<.065f) local.z=-.26f;
                // Guide the knot behind the left cable before the free end catches the wind.
                float guide=1-Mathf.SmoothStep(0,1,(u-.12f)/.19f);
                local=Vector3.Lerp(local,new Vector3(-.27f,.14f+.07f*wave,-1),guide);
                directions[i]=root.TransformDirection(local);
                if(i>0) p+=directions[i].normalized*(1.31f/N);
                float split=Mathf.SmoothStep(0,1,(u-.5f)*2);
                Vector3 edge=Vector3.Cross(local,new Vector3(.43f,.19f*wave,-1)).normalized;
                float width=.073f-.029f*u+.008f*wave;
                Vector3 centre=root.InverseTransformPoint(p);
                Vector3 stream=split*new Vector3(.045f*wave,.092f+.073f*Mathf.Sin(7*pulse-5*u),.033f);
                int k=i*8;
                strip[k]=strip[k+4]=centre-edge*width+stream;
                strip[k+1]=strip[k+5]=centre-edge*(width*.34f)+stream;
                strip[k+2]=strip[k+6]=centre-edge*(width*.29f)-stream*.44f;
                strip[k+3]=strip[k+7]=centre+edge*width-stream*.44f;
            }
            resetCloth=false;
            silk.vertices=strip;
            silk.RecalculateNormals();
            silk.RecalculateBounds();
        }

        void OnDisable() { resetCloth=true; tracked=opening=false; aim=tug=follow=0; ClearRelease(); if(root) root.gameObject.SetActive(false); }
        void OnEnable() { if(root) root.gameObject.SetActive(true); }
        void OnDestroy()
        {
            if(game)
            {
                game.StateChanged-=LinkChanged;
                game.Retried-=ResetPose;
            }
            if(root) Destroy(root.gameObject);
            if(shoe) Destroy(shoe);
            if(tread) Destroy(tread);
            if(hair) Destroy(hair);
            if(round) Destroy(round);
            if(roll) Destroy(roll);
            if(silk) Destroy(silk);
            if(pocket) Destroy(pocket);
            if(sleeve) Destroy(sleeve);
            if(coat) Destroy(coat);
            if(outer) Destroy(outer);
            if(panels) Destroy(panels);
            if(weathering) Destroy(weathering);
            foreach(var m in cloth) if(m) Destroy(m);
        }
    }
}
