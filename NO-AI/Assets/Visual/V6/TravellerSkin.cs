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
            game.Retried+=ResetPose;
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

        void ResetPose()
        {
            phase=speed=fall=jump=hang=stride=impact=yaw=turn=0;
            airborne=false;
            landingTime=1;
            load=airTime=clothKick=0;
            for(int i=0;i<2;i++) hemPitch[i]=hemFlare[i]=0;
            resetCloth=true;
        }

        void Pose(float dt)
        {
            Vector3 v=game.Velocity;
            bool held=game.State is State.Linked or State.FinalLinked or State.Recalled;
            bool grounded=!held && game.IsGrounded;
            float blend=1-Mathf.Exp(-13*dt);
            float planar=new Vector2(v.x,v.z).magnitude;
            float previous=yaw;
            if(planar>.08f)
                yaw=Mathf.MoveTowardsAngle(yaw,Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,540*dt);
            turn=Mathf.Lerp(turn,Mathf.DeltaAngle(previous,yaw)/Mathf.Max(.01f,540*dt),blend);
            root.rotation=Quaternion.Euler(0,yaw,0);
            // The controller may report one ungrounded frame on spawn or retry.
            if(airborne && grounded && airTime>.065f)
            {
                landingTime=0;
                load=Mathf.Clamp01(.26f+.77f*fall+.22f*hang);
            }
            airborne=!grounded;
            airTime=grounded?0:airTime+dt;
            if(!grounded) load=0;
            landingTime=Mathf.Min(1,landingTime+dt);
            impact=load*Pulse(landingTime,.105f,.51f);
            clothKick=load*Pulse(landingTime,.185f,.64f);
            clock+=dt;
            speed=Mathf.Lerp(speed,Mathf.Clamp01(planar/4),blend);
            hang=Mathf.Lerp(hang,held?1:0,blend);
            jump=Mathf.Lerp(jump,!grounded&&!held?Mathf.Clamp01(v.y/5):0,blend);
            fall=Mathf.Lerp(fall,!grounded&&!held?Mathf.Clamp01(-v.y/6):0,blend);
            stride=Mathf.Lerp(stride,grounded?Mathf.Clamp01(planar/4):0,blend);
            // Let both boots take weight before resuming the alternating step.
            float walk=stride*(1-load*(1-Mathf.SmoothStep(0,1,landingTime/.36f)));
            phase=Mathf.Repeat(phase+dt*walk*(4*Mathf.PI),Mathf.PI*2);
            float gait=Mathf.Sin(phase)*walk;
            float shift=-Mathf.Cos(phase)*walk;
            float sway=Mathf.Sin(clock*3.7f)*hang;
            float lean=8*walk-13*hang+31*impact-6*fall;
            body.localPosition=new(.048f*shift+.019f*sway,.865f-.045f*gait*gait-.217f*impact+
                .005f*Mathf.Sin(2*clock)+.022f*hang,-.084f*impact+.067f*hang);
            body.localRotation=Quaternion.Euler(lean,-13*gait+4*sway,
                -7*turn-5*shift+4*sway);
            head.localRotation=Quaternion.Euler(-7*walk+7*hang-17*impact,15*turn,2*shift);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float swing=s*gait;
                // One two-metre cycle. Move the support foot back at the ground speed.
                float cycle=Mathf.Repeat(phase/(2*Mathf.PI)+(s==1?.65f:.15f),1);
                float recovery=Mathf.Clamp01((cycle-.30f)/.70f);
                float step=cycle<.30f ? .30f-2*cycle : Mathf.SmoothStep(-.30f,.30f,recovery);
                float kneeLift=Mathf.Sin(recovery*Mathf.PI)*walk;
                float trail=hang*(.5f+.34f*s+.16f*s*sway);
                Vector3 hip=body.localPosition+new Vector3(.103f*s,0,0);
                float stance=.102f+.014f*hang+.068f*fall+.115f*impact;
                float airLift=grounded?0:.18f*jump+.052f*hang+.14f*trail+.061f*fall;
                Vector3 foot=new(stance*s+.045f*sway,
                    .093f+.19f*kneeLift+airLift,
                    step*walk-.081f*hang-.228f*trail+.154f*s*jump+.12f*s*fall+.076f*s*impact);
                foot=hip+Vector3.ClampMagnitude(foot-hip,.809f);
                Vector3 axis=foot-hip;
                Vector3 bend=Vector3.ProjectOnPlane(new Vector3(.36f*s*impact,0,1),axis).normalized;
                Vector3 knee=(hip+foot)*.5f+bend*Mathf.Sqrt(Mathf.Max(0,.405f*.405f-axis.sqrMagnitude*.25f));
                Span(legs[i],hip,knee,.144f);
                Span(shins[i],knee,foot,.133f);
                boots[i].localPosition=foot;
                boots[i].localRotation=Quaternion.Euler((41-49*recovery)*kneeLift+(grounded?0:19*hang+18*trail+15*jump),s*(5+13*impact),0);

                // Panels trail the thigh, fan out under load, then settle after the torso.
                float drag=1-Mathf.Exp(-dt*12);
                float ripple=Mathf.Sin(clock*7+s)*(.9f+4*speed+4*hang);
                float pitch=7*speed-24*swing+17*hang+8*trail+10*fall-lean*.78f+14*clothKick+ripple;
                float flare=4+5*kneeLift+13*hang+9*fall+21*clothKick;
                hemPitch[i]=Mathf.Lerp(hemPitch[i],pitch,drag);
                hemFlare[i]=Mathf.Lerp(hemFlare[i],flare,drag);
                knees[i]=knee;

                // Solve in chest space. Neither shoulder follows a world-space cable target.
                Vector3 shoulder=new(.188f*s,.494f+.026f*hang,0);
                float spread=6+5*kneeLift+22*hang+40*fall+22*jump+54*impact;
                float angle=36*swing-(36+17*s)*hang+8*s*sway-38*impact;
                Quaternion arm=Quaternion.Euler(angle,0,s*spread);
                Vector3 elbow=shoulder+arm*Vector3.down*.298f;
                Quaternion forearm=Quaternion.Euler(angle-15-29*walk-34*hang-12*impact,0,s*spread*.76f);
                Vector3 wrist=elbow+forearm*Vector3.down*.258f;
                Span(upper[i],shoulder,elbow,.131f);
                Span(lower[i],elbow,wrist,.111f);
                hands[i].localPosition=wrist;
                hands[i].localRotation=forearm*Quaternion.Euler(180,s*(57-26*hang),s*4);
            }
            bag.localPosition=new(0,.299f+.009f*gait*gait-.018f*clothKick,-.202f);
            bag.localRotation=Quaternion.Euler(-4*hang,0,3*shift+2*sway);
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
            Vector3 p=body.TransformPoint(new Vector3(-.181f,.63f,-.163f));
            float wind=Mathf.Clamp01(.62f*speed+.63f*hang+.7f*fall);
            float bounce=.087f*stride*Mathf.Sin(phase*2);
            float flutter=.075f+.082f*speed+.1f*hang;
            for(int i=0;i<=N;i++)
            {
                float u=i/(float)N;
                float wave=Mathf.Sin(5*clock-8*u);
                Vector3 goal=root.TransformDirection(new Vector3(
                    -.67f+.19f*u+flutter*wave*scarfMotion+.28f*turn-.19f*hang,
                    -.56f+.63f*wind+bounce+.25f*u*Mathf.Sin(3*clock-6*u)+.42f*impact-.48f*clothKick+
                    flutter*Mathf.Cos(7*clock-10*u)*scarfMotion,
                    -.39f-.87f*wind));
                // World-space direction lags the turn, with a faster response at the knot.
                Vector3 dir=Vector3.Lerp(directions[i],goal,resetCloth?1:1-Mathf.Exp(-dt*(24-19*u)));
                Vector3 local=root.InverseTransformDirection(dir);
                local.z=Mathf.Min(local.z,-.29f);
                local.x=Mathf.Min(local.x,-.12f);
                directions[i]=root.TransformDirection(local);
                if(i>0) p+=directions[i].normalized*(1.31f/N);
                float split=Mathf.SmoothStep(0,1,(u-.5f)*2);
                Vector3 edge=Vector3.Cross(local,new Vector3(1,.56f*wave,-.22f)).normalized;
                float width=.073f-.029f*u+.008f*wave;
                Vector3 centre=root.InverseTransformPoint(p);
                Vector3 stream=split*new Vector3(.045f*wave,.092f+.073f*Mathf.Sin(7*clock-7*u),.033f);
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

        void OnDisable() { if(root) root.gameObject.SetActive(false); }
        void OnEnable() { if(root) root.gameObject.SetActive(true); }
        void OnDestroy()
        {
            if(game) game.Retried-=ResetPose;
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
