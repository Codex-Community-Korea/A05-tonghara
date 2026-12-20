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
        readonly Material[] cloth = new Material[20];
        const int Shell=0, Seam=1, Ink=2, Red=3, Hem=4, Steel=5, N=24;
        const int Canvas=7, Leather=8, Binding=9, Patch=10, Ash=11;
        Mesh round, roll, silk, pocket, hair, shoe, tread, jacket, hood;
        Texture2D weathering, panels;
        Material outer;
        Transform bag;
        readonly Vector3[] strip = new Vector3[(N+1)*8];
        float phase, speed, fall, stride, clock, impact;
        bool airborne;
        bool tracked, onFloor, firstFlight;
        float dip, bootLag, drive, scarfLift, scarfDrop, sweep, windup, tuckLeft, catchFold;
        float floorY, visualY, slope, run;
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
                new(235,239,231,255), new(175,185,182,255), new(21,26,32,255),
                new(199,23,39,255), new(161,16,33,255), new(67,82,91,255), new(255,127,20,255),
                new(49,53,58,255), new(101,65,45,255), new(37,39,42,255), new(180,149,107,255), new(40,39,40,255),
                new(231,185,155,255), new(227,172,148,255), new(54,35,31,255), new(220,212,201,255),
                new(113,68,35,255), new(23,17,17,255), new(255,249,227,255), new(155,100,83,255)
            };
            weathering=MakeFabric();
            for (int i=0; i<cloth.Length; i++)
            {
                var m = cloth[i] = new Material(shader) { color = palette[i] };
                m.SetFloat("_Glossiness", i>=Sclera && i<=Glint ? .44f : i==Ash ? .35f : i==Steel ? .42f : i==Leather ? .26f : .11f);
                if(i<Skin && i!=Steel && i!=6) m.mainTexture=weathering;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", m.color * (i==Glint ? .72f : i==Skin ? .13f : i==6 ? 1.15f : i==Red ? .21f : i==Shell ? .15f : i==Seam ? .105f : .065f));
            }
            round = Lathe(false);
            roll = Lathe(true);
            sleeve=Lathe(true,true);
            pocket=Housing();
            jacket=Jacket();
            root = Node(game.Hand.parent, "Traveller");
            body = Node(root, "Coat");
            route=game.GetComponent<GrayboxRoute>();
            game.Retried+=ResetPose;
            game.StateChanged+=LinkChanged;
            hair=Hair();
            shoe=Footwear(false);
            tread=Footwear(true);
            BuildCoat();
            var torso=Part(body,"Coat",Shell,default,Vector3.one);
            torso.GetComponent<MeshFilter>().sharedMesh=jacket;
            torso.GetComponent<MeshRenderer>().sharedMaterial=outer;
            Part(body,"Waist",Binding,new(0,.117f,0),new(.407f,.043f,.345f),true);
            Part(body,"Belt facing",Seam,new(0,.118f,0),new(.410f,.031f,.35f),true);
            hood=Hood();
            Part(body,"Gathered hood",Shell,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=hood;
            for(int s=-1;s<=1;s+=2)
            {
                Part(body,"Princess seam",Seam,new(.103f*s,.282f,-.125f),new(.005f,.316f,.008f),true)
                    .localRotation=Quaternion.Euler(0,0,-s*6);
                Part(body,"Belt loop",Shell,new(.123f*s,.122f,-.144f),new(.024f,.069f,.023f),true);
            }
            var radio=Node(body,"Field radio");
            radio.localPosition=new(.178f,.117f,-.152f);
            Case(radio,"Shell",Binding,default,new(.082f,.125f,.055f));
            Case(radio,"Display",Canvas,new(0,.029f,-.03f),new(.068f,.041f,.009f));
            Case(radio,"Pilot",6,new(-.018f,.03f,-.037f),new(.009f,.008f,.004f));
            for(int j=0;j<4;j++)
                Case(radio,"Grille",Ink,new(0,-.009f-.009f*j,-.03f),new(.06f,.004f,.007f));
            Part(radio,"Aerial",Ink,new(.026f,.108f,0),new(.006f,.123f,.006f),true)
                .localRotation=Quaternion.Euler(0,0,-5);
            Part(body,"Wrap",Red,new(0,.612f,0),new(.323f,.096f,.30f),true);
            Part(body,"Fold",Red,new(0,.654f,-.013f),new(.302f,.070f,.301f),true).localRotation=Quaternion.Euler(0,0,-9);
            Part(body,"Scarf knot",Red,new(-.156f,.618f,-.127f),new(.115f,.107f,.117f),true);
            Part(body,"Storm placket",Seam,new(.018f,.322f,.137f),new(.046f,.431f,.022f),true);
            head=Node(body,"Head");
            head.localPosition=new(0,.652f,0);
            head.localScale=new(.803f,.868f,.844f);
            BuildPortrait();
            Part(head,"Wind swept hair",Ash,new(0,.137f,-.019f),Vector3.one)
                .GetComponent<MeshFilter>().sharedMesh=hair;
            Transform pack=Node(body,"Harness");
            BuildPack(pack);
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                Transform port=Node(pack,i==0?"HarnessL":"HarnessR");
                if(i==0) HarnessL=port; else HarnessR=port;
                port.localPosition=new(.158f*side,.494f,-.182f);
                Part(port,"Socket",Ink,new(0,0,.012f),new(.053f,.057f,.039f),true);
                Part(port,"Pin",Steel,new(0,0,-.013f),new(.03f,.034f,.015f),true);
                Span(Part(pack,"Webbing",Ink,default,Vector3.one,true),
                    new(.155f*side,.509f,-.177f),new(-.166f*side,.115f,-.14f),.037f);
                Part(pack,"Clasp",Ink,new(side*.171f,.107f,-.145f),new(.057f,.063f,.037f),true);
                Part(body,"Shoulder strap",Binding,new(.124f*side,.354f,.095f),new(.045f,.346f,.055f),true)
                    .localRotation=Quaternion.Euler(0,0,-side*7);
                Part(body,"Hip pocket",Seam,new(.135f*side,.184f,.121f),new(.148f,.115f,.059f),true);
                legs[i]=Part(root,"Thigh",Ink,default,Vector3.one,true);
                shins[i]=Part(root,"Shin",Canvas,default,Vector3.one,true);
                legs[i].GetComponent<MeshFilter>().sharedMesh=sleeve;
                shins[i].GetComponent<MeshFilter>().sharedMesh=sleeve;
                Band(shins[i],Binding,.246f,1.034f,.41f);
                Band(shins[i],Ink,.09f,1.075f,.068f);
                Band(shins[i],Leather,.137f,1.023f,.025f);
                boots[i]=Node(root,"Boot");
                Part(boots[i],"Laced boot",Binding,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=shoe;
                Part(boots[i],"Tread",Ink,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=tread;
                for(int j=0;j<3;j++)
                    Part(boots[i],"Lace",Canvas,new(0,.019f+.016f*j,.079f-.006f*j),new(.082f,.009f,.012f),true)
                        .localRotation=Quaternion.Euler(0,0,j==1?9:-9);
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
            Case(bag,"Cordura backing",Binding,new(0,0,.035f),new(.159f,.192f,.046f));
            Case(bag,"Receiver",Canvas,default,new(.148f,.183f,.097f));
            Case(bag,"Recess",Ink,new(0,.005f,-.05f),new(.107f,.086f,.012f));
            Case(bag,"Signal",6,new(0,.004f,-.058f),new(.075f,.016f,.006f));
            for(int s=-1;s<=1;s+=2)
            {
                Case(bag,"Side rail",Steel,new(.072f*s,0,-.007f),new(.009f,.157f,.064f));
                Case(bag,"Buckle",Ink,new(.083f*s,-.061f,.024f),new(.026f,.038f,.032f));
            }
        }

        void Case(Transform parent,string label,int material,Vector3 position,Vector3 size)
        {
            Part(parent,label,material,position,size).GetComponent<MeshFilter>().sharedMesh=pocket;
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

        // All distances are local to the head. The cheek surface also sets the
        // depth for the lid margins, brows and the upper edge of the wool.
        static float Bell(float d,float width)
        {
            float q=d/width;
            return Mathf.Exp(-q*q);
        }

        static float SkullWidth(float y) =>
            .112f*Mathf.Sqrt(Mathf.Max(.001f,1-Mathf.Pow((y-.138f)/.149f,2)))*
            (.89f+.11f*Mathf.SmoothStep(0,1,(y-.037f)/.085f));

        static float SkinDepth(float x,float y)
        {
            float a=Mathf.Abs(x);
            float dx=x/SkullWidth(y);
            float arc=Mathf.Sqrt(Mathf.Max(0,1-dx*dx));
            float sphere=Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow((y-.138f)/.149f,2)));
            float nose=Bell(x,.016f)*(.014f*Bell(y-.122f,.047f)+.014f*Bell(y-.094f,.016f));
            float cheek=.009f*Bell(a-.056f,.032f)*Bell(y-.11f,.029f);
            float socket=.006f*Bell(a-.042f,.027f)*Bell(y-.14f,.016f);
            float brow=.004f*Bell(a-.043f,.038f)*Bell(y-.161f,.017f);
            return .003f+arc*(.128f*sphere+.015f*dx*dx+nose+cheek-socket+brow);
        }

        const int Skin=12, Lid=13, Lash=14, Sclera=15, Iris=16, Pupil=17, Glint=18, Crease=19;
        Mesh portrait;
        Vector3[] openFace,shutFace,facePoints;
        float blinkWeight;
        int movingCount;

        // Two meshes' worth of vertex positions with one shared topology. Only the
        // lid region changes, and only during a blink. The irises remain round and
        // are progressively hidden behind the moving skin.
        void BuildPortrait()
        {
            var open=new System.Collections.Generic.List<Vector3>();
            var shut=new System.Collections.Generic.List<Vector3>();
            int[] tones={Skin,Lid,Lash,Sclera,Iris,Pupil,Glint,Crease,Red,Hem,Ash};
            var groups=new System.Collections.Generic.List<int>[tones.Length];
            for(int i=0;i<tones.Length;i++) groups[i]=new System.Collections.Generic.List<int>();
            void Grid(int tone,int cols,int rows,System.Func<float,float,float,Vector3> at,bool moving=false)
            {
                int start=open.Count;
                var f=groups[System.Array.IndexOf(tones,tone)];
                for(int r=0;r<=rows;r++)
                for(int j=0;j<=cols;j++)
                {
                    float u=j/(float)cols,v=r/(float)rows;
                    Vector3 p=at(u,v,0);
                    open.Add(p);
                    if(moving) shut.Add(at(u,v,1));
                    if(r==rows||j==cols)continue;
                    int k=start+r*(cols+1)+j;
                    f.Add(k);f.Add(k+1);f.Add(k+cols+1);
                    f.Add(k+1);f.Add(k+cols+2);f.Add(k+cols+1);
                }
            }
            const float centre=.041f,half=.0211f;
            float Arch(float d)=>Mathf.Pow(Mathf.Max(0,1-d*d),.79f);
            float Edge(float d)=>.137f+.0023f*d-.0048f*Arch(d);
            float Rim(float d,float closed)=>Edge(d)+(.0115f-.0012f*d)*Arch(d)*(1-closed);
            float Orb(float x,float y)
            {
                float d=(Mathf.Abs(x)-centre)/half;
                float arch=Arch(d);
                return SkinDepth(x,y)+.00066f+.0049f*arch*Bell(y-.138f,.018f);
            }
            Vector3 Eye(int side,float d,float y,float rise)
            {
                float x=side*(centre+d*half);
                return new(x,y,Orb(x,y)+rise);
            }

            for(int side=-1;side<=1;side+=2)
            {
                int s=side;
                Grid(Skin,32,7,(u,v,b)=>{
                    float d=s*(2*u-1),rim=Rim(d,b);
                    float y=Mathf.Lerp(rim,.139f+.0023f*d+.015f*Arch(d),v);
                    float x=s*(centre+half*d);
                    float lift=(.0021f+.0016f*Mathf.Sin(Mathf.PI*v))*Arch(d);
                    float z=Mathf.Lerp(Orb(x,y)+lift,SkinDepth(x,y)-.00085f,Mathf.SmoothStep(0,1,(y-Rim(d,0)-.0007f)/.0062f));
                    return new Vector3(x,y,z);
                },true);
                Grid(Lash,36,2,(u,v,b)=>{
                    float d=s*(2*u-1);
                    float y=Rim(d,b)+(.0021f*v-.0006f)*Arch(d);
                    return Eye(s,d,y,.0032f*Arch(d)+.0002f);
                },true);
                Grid(Crease,28,1,(u,v,b)=>{
                    float d=.90f*s*(2*u-1);
                    float y=Rim(d,b)+(.0034f+.00072f*v)*Arch(d);
                    return Eye(s,d,y,.0036f*Arch(d));
                },true);
            }
            movingCount=shut.Count;
            Grid(Skin,96,54,(u,v,b)=>{
                float a=(2*u-1)*Mathf.PI,y=Mathf.Lerp(-.01f,.286f,v);
                float x=SkullWidth(y)*Mathf.Sin(a);
                float z=Mathf.Cos(a)>=0?SkinDepth(x,y):.003f+1.10f*SkullWidth(y)*Mathf.Cos(a);
                return new Vector3(x,y,z);
            });
            for(int side=-1;side<=1;side+=2)
            {
                int s=side;
                Grid(Sclera,32,6,(u,v,b)=>{
                    float d=s*(2*u-1);
                    return Eye(s,d,Mathf.Lerp(Edge(d),Rim(d,0),v),0);
                });
                Grid(Skin,32,4,(u,v,b)=>{
                    float d=s*(2*u-1);
                    float y=Edge(d)-.005f*(1-v)*Arch(d);
                    float x=s*(centre+d*half);
                    float z=Mathf.Lerp(SkinDepth(x,y)-.0005f,Orb(x,y)+.0008f,v);
                    return new Vector3(x,y,z);
                });
                Grid(Crease,26,1,(u,v,b)=>{
                    float d=s*(2*u-1);
                    return Eye(s,d,Edge(d)+.00067f*v*Arch(d),.0011f*Arch(d));
                });
                // Place concentric layers on the convex sclera, clipping the
                // top and bottom of the limbus against the resting lids.
                void Disk(int tone,float cx,float cy,float radius,float depth)
                {
                    Grid(tone,24,5,(u,v,b)=>{
                        float x=cx+radius*Mathf.Sin((u-.5f)*Mathf.PI);
                        float span=radius*Mathf.Cos((u-.5f)*Mathf.PI);
                        float d=(Mathf.Abs(x)-centre)/half;
                        float y=Mathf.Clamp(cy+(2*v-1)*span,Edge(d),Rim(d,0));
                        return new Vector3(x,y,Orb(x,y)+depth);
                    });
                }
                float gaze=s*(centre-.0013f);
                Disk(Lash,gaze,.1391f,.0086f,.00025f);
                Disk(Iris,gaze,.1391f,.00755f,.00053f);
                Disk(Pupil,gaze,.1391f,.0043f,.00084f);
                Disk(Glint,gaze+.0025f,.14145f,.00148f,.00116f);
                Disk(Glint,gaze-.0034f,.1362f,.00053f,.00113f);
                Grid(Lash,30,3,(u,v,b)=>{
                    float t=s==1?u:1-u;
                    float x=s*(.019f+.052f*t);
                    float y=.159f+.0073f*Mathf.Sin(t*2.72f)-.0042f*t*t+
                        (v-.5f)*.0058f*(1-t*t)*Mathf.SmoothStep(.43f,1,t*6);
                    return new Vector3(x,y,SkinDepth(x,y)+.0018f);
                });
                // The small flyaways follow the sweep of the brow.
                for(int j=0;j<10;j++)
                {
                    int index=j;
                    Grid(Lash,4,1,(u,v,b)=>{
                        float q=s==1?u:1-u,t=.09f*index+.116f*q;
                        float x=s*(.019f+.052f*t);
                        float y=.159f+.0073f*Mathf.Sin(t*2.72f)-.0042f*t*t+
                            (.004f*q-.002f+.0007f*v)*(1-t);
                        return new Vector3(x,y,SkinDepth(x,y)+.0021f);
                    });
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                int s=side;
                Grid(Lid,28,14,(u,v,b)=>{
                    float a=2*Mathf.PI*u,q=Mathf.PI*(v-.5f);
                    float x=s*.108f+.012f*Mathf.Cos(q)*Mathf.Sin(a);
                    return new Vector3(x,.114f+.032f*Mathf.Sin(q),.016f+.018f*Mathf.Cos(q)*Mathf.Cos(a));
                });
            }
            // Fine fringe resting over the broader locks. Offset the part, taper
            // the ends, and follow the temples instead of cutting across the eyes.
            var seeds=new System.Random(611);
            float Pick()=>(float)seeds.NextDouble();
            for(int j=0;j<42;j++)
            {
                float t=j/41f;
                float endX=Mathf.Lerp(-.115f,.115f,t);
                float temple=Mathf.SmoothStep(0,1,(Mathf.Abs(endX)-.074f)/.038f);
                float strand=Pick();
                float endY=.181f+.024f*strand-.089f*temple+.011f*Mathf.Sin(11*t);
                float rootX=endX*.32f-.017f;
                float breadth=(j%3==0?.011f:.0044f)*(.69f+.67f*Pick());
                float curl=(.008f+.006f*Pick())*(1-.95f*temple);
                float lift=.004f+.006f*Pick();
                Grid(Ash,4,13,(u,v,b)=>{
                    float across=2*u-1;
                    float x=Mathf.Lerp(endX,rootX,Mathf.Lerp(v,v*v,temple))+curl*Mathf.Sin(v*3.86f)+
                        breadth*across*Mathf.Sin(v*2.64f);
                    float y=Mathf.Lerp(endY,.262f,v);
                    float arch=Mathf.Sqrt(Mathf.Max(.015f,1-x*x/.0177f-(y-.137f)*(y-.137f)/.0272f));
                    float z=.176f*arch-.034f+lift+.005f*(1-across*across)*Mathf.Sin(v*3.1f);
                    z-=.028f*Mathf.SmoothStep(0,1,(v-.63f)/.37f);
                    return new Vector3(x,y,Mathf.Max(SkinDepth(x,y)+.003f,z));
                });
            }
            // A rounded fold fits over the bridge, rising above the nose at
            // the front and dipping into the lower collar behind the ears.
            Vector3 Wool(float u,float v,float rise)
            {
                float a=(2*u-1)*Mathf.PI,c=Mathf.Cos(a),s=Mathf.Sin(a);
                float f=Mathf.Max(0,c);
                float top=.042f+.066f*f+.006f*Bell(s,.18f)*f-.005f*s;
                float y=Mathf.Lerp(-.065f,top,v);
                float r=.005f*Mathf.Sin(14*v+2*s)+.003f*Mathf.Cos(25*v-3*s)+rise;
                float width=.18f-.059f*v+r;
                float depth=.17f-.038f*v+.024f*Mathf.Pow(f,12)*v+r;
                return new Vector3(width*s,y,depth*c);
            }
            Grid(Red,72,20,(u,v,b)=>Wool(u,v,0));
            Grid(Hem,72,2,(u,v,b)=>Wool(u,.933f+.02f*v,.0015f));
            Grid(Red,72,5,(u,v,b)=>{
                Vector3 p=Wool(u,1,.002f*Mathf.Sin(Mathf.PI*v)-.013f*v*v);
                p.y+=.004f*Mathf.Sin(Mathf.PI*v);
                return p;
            });
            openFace=open.ToArray();
            facePoints=(Vector3[])openFace.Clone();
            shutFace=shut.ToArray();
            portrait=new Mesh {name="Portrait and scarf"};
            portrait.MarkDynamic();
            portrait.vertices=facePoints;
            portrait.subMeshCount=tones.Length;
            for(int i=0;i<tones.Length;i++) portrait.SetTriangles(groups[i],i);
            portrait.RecalculateNormals();
            AttachPortrait(tones);
        }

        void AttachPortrait(int[] tones)
        {
            var skin=Node(head,"Portrait");
            skin.gameObject.AddComponent<MeshFilter>().sharedMesh=portrait;
            var materials=new Material[tones.Length];
            for(int i=0;i<tones.Length;i++) materials[i]=cloth[tones[i]];
            skin.gameObject.AddComponent<MeshRenderer>().sharedMaterials=materials;
        }

        void Blink()
        {
            float t=Mathf.Repeat(clock,11.68f);
            float weight=Pulse(t-2.41f,.068f,.186f)+Pulse(t-6.54f,.071f,.205f)+Pulse(t-9.60f,.061f,.163f);
            if(weight==blinkWeight) return;
            blinkWeight=weight;
            for(int i=0;i<movingCount;i++) facePoints[i]=Vector3.Lerp(openFace[i],shutFace[i],weight);
            portrait.vertices=facePoints;
            portrait.RecalculateNormals();
        }

        // Short uneven layers grow from a part just off the crown. Each lock has a
        // raised spine and a tapered tip, with longer sideburns and a broken nape.
        static Mesh Hair()
        {
            var vertices=new System.Collections.Generic.List<Vector3>();
            var faces=new System.Collections.Generic.List<int>();
            var tex=new System.Collections.Generic.List<Vector2>();
            Vector3 Scalp(float a,float t,float lift)
            {
                float side=Mathf.Cos(a), front=Mathf.Sin(a);
                float bang=Mathf.SmoothStep(0,1,(front-.46f)/.37f);
                float length=Mathf.Lerp(2.12f-.44f*front,1.035f+.055f*side,bang)+.054f*Mathf.Sin(7*a);
                float angle=t*length;
                float az=a-.61f*(1-t)+.085f*Mathf.Sin(3*a)*t+.1f*Mathf.Sin(t*3.8f);
                float radius=Mathf.Sin(angle);
                float crown=.023f*(1-t)*(1-t);
                return new Vector3(crown+(.134f+lift)*radius*Mathf.Cos(az),
                    (.165f+lift)*Mathf.Cos(angle)+.005f*side*radius,
                    -.012f+(.141f+.053f*Mathf.Max(0,Mathf.Sin(az))+lift)*radius*Mathf.Sin(az)-.012f*t);
            }
            void Quad(int i,int j,int step)
            {
                faces.Add(i);faces.Add(j);faces.Add(i+step);
                faces.Add(j);faces.Add(j+step);faces.Add(i+step);
            }
            const int columns=64;
            for(int r=0;r<=14;r++)
            for(int j=0;j<columns;j++)
            {
                float t=r/14f;
                int k=vertices.Count;
                vertices.Add(Scalp(j*2*Mathf.PI/columns,t,0));
                tex.Add(new(.25f,t));
                if(r<14) Quad(k,r*columns+(j+1)%columns,columns);
            }
            var rnd=new System.Random(603);
            float Noise()=>(float)rnd.NextDouble();
            for(int layer=0;layer<3;layer++)
            {
                int locks=layer==0?27:layer==1?43:61;
                for(int j=0;j<locks;j++)
                {
                    float a=(j+.32f*Noise())*Mathf.PI*2/locks;
                    float start=layer==0?.017f:layer==1?.22f+.23f*Noise():.03f+.33f*Noise();
                    float end=layer==0?.68f+.22f*Noise():.95f+.19f*Noise();
                    float breadth=(layer==0? .167f:layer==1?.098f:.033f)*(.78f+.39f*Noise());
                    float height=(layer==2?.013f:.009f)+.007f*Noise();
                    float flick=(Noise()-.56f)*.28f;
                    for(int r=0;r<=10;r++)
                    for(int c=-1;c<=1;c++)
                    {
                        float u=r*.1f, t=Mathf.Lerp(start,end,u);
                        float w=breadth*(1-.976f*u*u);
                        float ridge=height*(c==0?1:.43f)*Mathf.Sin(2.47f*u);
                        Vector3 p=Scalp(a+flick*u*u+w*c,t,ridge);
                        p.y-=.011f*u*u*u;
                        int k=vertices.Count;
                        vertices.Add(p);
                        tex.Add(new(.5f+.35f*c,1-u));
                        if(r<10 && c<1) Quad(k,k+1,3);
                    }
                }
            }
            var mesh=new Mesh {name="Layered crop",vertices=vertices.ToArray(),uv=tex.ToArray(),triangles=faces.ToArray()};
            mesh.RecalculateNormals();
            return mesh;
        }

        // The empty hood lies flat against the shoulder blades. Its lower edge
        // hangs in the centre and the top is gathered into the scarf.
        static Mesh Hood()
        {
            const int cols=42,rows=26;
            var v=new Vector3[(cols+1)*(rows+1)];
            var uv=new Vector2[v.Length];
            var tri=new int[rows*cols*6];
            int k=0;
            for(int i=0;i<=rows;i++)
            for(int j=0;j<=cols;j++)
            {
                float t=i/(float)rows,x=j*2f/cols-1;
                float lip=Mathf.Sin(t*Mathf.PI);
                float gather=.012f*Mathf.Sin(t*14+.85f*x)+.004f*Mathf.Sin(22*t+3*x);
                float y=.409f+.181f*t+(.096f-.089f*t)*x*x+.005f*x;
                float z=-.123f-.064f*lip+gather+.096f*x*x;
                int p=i*(cols+1)+j;
                v[p]=new(x*(.153f+.022f*lip),y,z);
                uv[p]=new(.5f+.5f*x,t);
                if(j==cols||i==rows)continue;
                tri[k++]=p;tri[k++]=p+cols+1;tri[k++]=p+1;
                tri[k++]=p+1;tri[k++]=p+cols+1;tri[k++]=p+cols+2;
            }
            var mesh=new Mesh {name="Gathered hood",vertices=v,uv=uv,triangles=tri};
            mesh.RecalculateNormals();
            return mesh;
        }

        // Continuous fitted shoulder line and diagonal creases converging on the belt.
        static Mesh Jacket()
        {
            const int n=64,m=40;
            var v=new Vector3[(m+1)*n];
            var uv=new Vector2[v.Length];
            var indices=new int[6*m*n];
            int k=0;
            for(int r=0;r<=m;r++)
            for(int j=0;j<n;j++)
            {
                float u=r/(float)m,a=j*Mathf.PI*2/n;
                float x=Mathf.Sin(a), z=-Mathf.Cos(a);
                float cap=Mathf.SmoothStep(0,1,(u-.79f)/.21f);
                float y=.087f+.519f*u-.037f*cap*x*x;
                float w=.176f+.029f*Mathf.SmoothStep(0,1,u)-.084f*cap;
                float d=.137f+.015f*Mathf.Sin(Mathf.PI*u)-.041f*cap;
                float pleat=Mathf.Sin(21*u+4*Mathf.Abs(x)+.25f*Mathf.Sin(8*a));
                float fold=.0055f*pleat*(1-u)+.0025f*Mathf.Cos(12*a+2*u);
                float welt=.004f*Mathf.Exp(-1500*(u-.67f)*(u-.67f));
                int p=r*n+j,q=r*n+(j+1)%n;
                v[p]=new(x*(w+fold+welt),y,z*(d+fold+welt));
                uv[p]=new(.5f+.5f*x,u);
                if(r==m) continue;
                indices[k++]=p;indices[k++]=p+n;indices[k++]=q;
                indices[k++]=q;indices[k++]=p+n;indices[k++]=q+n;
            }
            var mesh=new Mesh {name="Field jacket",vertices=v,uv=uv,triangles=indices};
            mesh.RecalculateNormals();
            return mesh;
        }

        // A small hard-shell unit on the soft webbing. Flat faces and chamfered edges
        // share a single mesh, with hard normals on the different planes.
        static Mesh Housing()
        {
            var v=new System.Collections.Generic.List<Vector3>();
            var uv=new System.Collections.Generic.List<Vector2>();
            var f=new System.Collections.Generic.List<int>();
            Vector3 Corner(int j,int row)
            {
                float b=row==0||row==3?.471f:.5f;
                float z=row==0?-.5f:row==1?-.46f:row==2?.46f:.5f;
                float x=j==0||j==1||j==4||j==5?b:b-.058f;
                return new(j<3||j==7?x:-x,j==0||j>4?-((b+b-.058f)-x):((b+b-.058f)-x),z);
            }
            void Add(Vector3 p){v.Add(p);uv.Add(new(.5f+p.x,.5f+p.y));}
            for(int j=0;j<8;j++)
            {
                int next=(j+1)%8;
                for(int row=0;row<3;row++)
                {
                    int k=v.Count;
                    Add(Corner(j,row));Add(Corner(next,row));Add(Corner(j,row+1));Add(Corner(next,row+1));
                    f.AddRange(new[]{k,k+1,k+2,k+2,k+1,k+3});
                }
                int p=v.Count;
                Add(new(0,0,-.5f));Add(Corner(next,0));Add(Corner(j,0));
                Add(new(0,0,.5f));Add(Corner(j,3));Add(Corner(next,3));
                f.AddRange(new[]{p,p+1,p+2,p+3,p+4,p+5});
            }
            var mesh=new Mesh {name="Chamfered case",vertices=v.ToArray(),uv=uv.ToArray(),triangles=f.ToArray()};
            mesh.RecalculateNormals();
            return mesh;
        }

        static Mesh Lathe(bool padded,bool gathered=false)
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
                float hemY=hip.y-.401f+.046f*Mathf.Pow(back,12)+.38f*lift+.01f*fold+back*(.033f*speed*gust+.053f*hang);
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
                    float gather=.016f*Mathf.Sin(t*9+fold)*Mathf.Exp(-7*t);
                    float ripple=(.018f*fold-.011f*rib)*t+gather;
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
            Blink();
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
            visualY=slope=run=0;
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
            dip=bootLag=drive=scarfLift=scarfDrop=sweep=windup=tuckLeft=catchFold=0;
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
            if(firstFlight && game.State==State.Linked && game.DroneAnchor)
            {
                float t=game.Progress*game.HoldSeconds;
                // Match the primary winch. The extra reach is secondary motion, never a root offset.
                Vector3 gap=game.DroneAnchor.position-game.Hand.position;
                float descent=Mathf.Clamp01(gap.y/1.6f)*Mathf.SmoothStep(0,1,(t-.36f)/.12f);
                dip=.70f*descent+.30f*Pulse(t-.14f,.625f,1.145f);
                bootLag=Pulse(t-.355f,.491f,.93f);
                drive=Pulse(t-.754f,.288f,.531f);
                sweep=Pulse(t-.29f,.366f,.595f);
                windup=Mathf.SmoothStep(0,1,(t-.062f)/.102f)*Mathf.SmoothStep(1,0,(t-.465f)/.24f)
                    *Mathf.SmoothStep(0,1,(new Vector2(gap.x,gap.z).magnitude-.48f)/.83f);
                // Roll the left shoulder under the moving guide as it passes the collar.
                tuckLeft=Pulse(t-.395f,.20f,.40f);
                scarfLift=Pulse(t-.404f,.39f,.588f);
                scarfDrop=Pulse(t-.79f,.299f,.495f);
            }
            else
            {
                float fade=grounded?0:Mathf.Exp(-(opening?32:13)*dt);
                windup*=fade;
                tuckLeft*=fade;
                sweep*=fade;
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
                // Drive the stride from displacement, including the stop against a wall.
                Vector3 actual=Vector3.ClampMagnitude(delta/dt,6.6f);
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
            float catchTarget=regrip && held ? Mathf.SmoothStep(1,0,(shotAge-.205f)/.205f) : 0;
            catchFold=Mathf.Lerp(catchFold,catchTarget,1-Mathf.Exp(-dt*40));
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
            // A full running cycle covers 2.96 m. The shorter support fraction
            // keeps each planted foot travelling backward at the measured speed.
            float effort=grounded && !justLanded ? Mathf.SmoothStep(0,1,(planar-4.04f)/2.56f) : 0;
            run=Mathf.Lerp(run,effort,1-Mathf.Exp(-dt*15));
            float fast=run*walk;
            float support=.30f-.10f*fast;
            float stepScale=(1+.48f*fast)*(1-.32f*slope);
            float travelled=grounded && !justLanded?planar*dt:0;
            phase=Mathf.Repeat(phase+travelled*Mathf.PI/stepScale,Mathf.PI*2);
            float uphill=-root.InverseTransformDirection(floorNormal).z;
            float gait=Mathf.Sin(phase)*walk;
            float shift=-Mathf.Cos(phase)*walk;
            // On a loaded line the harness limits lateral roll. Keep the idle
            // phase from carrying the temple across a guide after a running start.
            float sway=Mathf.Sin(clock*3.7f)*hang*(1-.78f*Mathf.Clamp01(dip+drive+windup));
            float bearing=Mathf.Clamp(Mathf.DeltaAngle(yaw,sightYaw),-72,72);
            Vector3 travel=root.InverseTransformDirection(CityLayout.FirstVelocity.normalized);
            float duck=opening ? (regrip ? Pulse(shotAge-.051f,.035f,.13f) :
                1.1f*Pulse(shotAge-.012f,.062f,.123f)) : 0;
            float twist=-(13+4*fast)*gait+4*sway+22*windup+aim*(.44f*bearing-8)+6*bank;
            float lean=8*walk+10*fast-13*hang+31*impact-6*fall+7*aim-10*tug+21*recoil+9*brace+13*uphill*walk+7*dip-10*drive+4*windup;
            body.localPosition=new((.036f-.014f*fast)*shift+.019f*sway+.018f*bank,.865f-.028f*fast-(.045f+.027f*fast)*gait*gait-.217f*impact+
                .005f*Mathf.Sin(2*clock)+.022f*hang+.031f*tug-.03f*brace-.109f*slope-.128f*dip+.025f*drive,
                -.084f*impact+.067f*hang+.054f*tug+.043f*recoil+.04f*dip+.063f*drive);
            body.localRotation=Quaternion.Euler(lean,twist,
                -7*turn-5*shift+4*sway-5*bank-10*duck);
            head.localRotation=Quaternion.Euler(-7*walk-8*fast+7*hang-17*impact-aim*(7+.55f*elevation)+4*tug-13*recoil-5*windup-4*dip+9*drive,
                15*turn+aim*(bearing-twist),2*shift+3*bank);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float swing=s*gait;
                // Keep the two feet half a cycle apart across the speed transition.
                float cycle=Mathf.Repeat(phase/(2*Mathf.PI)+.5f*support+(s==1?.5f:0),1);
                float recovery=Mathf.Clamp01((cycle-support)/(1-support));
                float step=cycle<support ? support-2*cycle : Mathf.SmoothStep(-support,support,recovery)
                    -.104f*fast*Mathf.Sin(2*Mathf.PI*recovery);
                float kneeLift=Mathf.Sin(recovery*Mathf.PI)*walk;
                float trail=legHang*(.5f+.34f*s+.16f*s*sway);
                Vector3 hip=body.localPosition+new Vector3(.103f*s,0,0);
                float stance=.102f-.017f*fast+.014f*legHang+.068f*fall+.115f*impact+.019f*balance;
                float airLift=grounded?0:.18f*jump+.052f*legHang+.14f*trail+.061f*fall*(1-brace)
                    +.042f*follow+.051f*recoil+(.029f-.018f*s)*balance;
                Vector3 foot=new(stance*s+.045f*sway,
                    .093f+(.19f+.10f*fast)*kneeLift+.048f*fast*kneeLift*Mathf.Sin(2*Mathf.PI*recovery)+airLift*(1-.79f*lowerBoots),
                    step*walk*stepScale-.081f*legHang-.228f*trail-.072f*follow+.154f*s*jump+.12f*s*fall+.076f*s*impact
                    -.103f*recoil+.044f*s*balance-.04f*s*brace);
                // The tuck trails the belt. Sweep the ankles through after the low point.
                foot.y-=(.075f+.036f*s)*bootLag;
                foot.y+=.123f*i*sweep;
                foot-=travel*((.116f-.053f*s)*sweep);
                Vector3 kick=hip+travel*(i==1?.395f:.136f);
                kick.x+=s*.086f;
                kick.y=i==1?.278f:.181f;
                foot=Vector3.Lerp(foot,kick,drive);
                if(planted)
                {
                    float plant=(1-Mathf.SmoothStep(0,1,(landingTime-.135f)/.245f))*(1-walk);
                    foot.x=Mathf.Lerp(foot.x,contactFeet[i].x,plant);
                    foot.z=Mathf.Lerp(foot.z,contactFeet[i].z,plant);
                }
                FitBoot(i,cycle<support?walk:0,ref foot,out Vector3 normal);
                foot=hip+Vector3.ClampMagnitude(foot-hip,.809f);
                Vector3 axis=foot-hip;
                Vector3 bend=Vector3.ProjectOnPlane(new Vector3(.36f*s*impact,0,1),axis).normalized;
                Vector3 knee=(hip+foot)*.5f+bend*Mathf.Sqrt(Mathf.Max(0,.405f*.405f-axis.sqrMagnitude*.25f));
                Span(legs[i],hip,knee,.136f);
                Span(shins[i],knee,foot,.121f);
                boots[i].localPosition=foot;
                boots[i].localRotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler((41-49*recovery+fast*(30-44*recovery))*kneeLift+
                    (grounded?0:(19*legHang+18*trail+15*jump+9*follow+12*recoil)*(1-.8f*lowerBoots)+9*bootLag-(21+29*i)*drive),s*(5+13*impact)+drive*26,0);

                // Panels trail the thigh, fan out under load, then settle after the torso.
                float drag=1-Mathf.Exp(-dt*12);
                float ripple=Mathf.Sin(clock*7+s)*(.9f+4*speed+4*hang);
                float pitch=7*speed+13*fast-(24+9*fast)*swing+17*hang+8*trail+10*fall-lean*.78f+14*clothKick+ripple+17*recoil+16*bootLag-31*drive+12*windup;
                float flare=4+5*kneeLift+8*fast+13*hang+9*fall+21*clothKick+(6+3*s)*balance;
                hemPitch[i]=Mathf.Lerp(hemPitch[i],pitch,drag);
                hemFlare[i]=Mathf.Lerp(hemFlare[i],flare,drag);
                knees[i]=knee;

                // Solve in chest space. Neither shoulder follows a world-space cable target.
                float reach=aim*(i==1?1:.38f);
                float clear=opening?Pulse(shotAge,.058f,.17f):0;
                float tuck=regrip && i==0?clear:0;
                float draw=Mathf.Clamp01(1.55f*dip+drive+windup);
                float inside=i==0?tuckLeft:0;
                Vector3 shoulder=new((.188f-.025f*draw-.028f*windup-.026f*catchFold)*s-.046f*tuck+.073f*inside,.494f+.026f*hang+.019f*reach+.013f*tug-.027f*tuck,
                    .052f*reach+.062f*clear+.05f*draw+.02f*windup+.07f*inside);
                float spread=6+5*kneeLift+22*hang+40*fall+22*jump+54*impact
                    +12*recoil+(27+8*s)*balance-10*brace+4*draw-12*catchFold-34*windup;
                float angle=13*fast+(30+16*fast)*swing-(36+17*s)*hang+8*s*sway-38*impact
                    +12*recoil-(6+19*s)*balance-24*brace-4*draw-13*windup-15*catchFold;
                float forward=(Mathf.Clamp(bearing-twist,-48,48)-8*catchFold)*reach;
                float raised=Mathf.Lerp(angle,-82-elevation-lean-12*catchFold,reach);
                Quaternion arm=Quaternion.Euler(raised,forward,s*Mathf.Lerp(spread,4,reach));
                Vector3 elbow=shoulder+arm*Vector3.down*.307f;
                float bent=Mathf.Lerp(angle-12-20*walk-37*fast-34*hang-12*impact,-100-elevation-lean,reach);
                Quaternion forearm=Quaternion.Euler(bent,forward,s*Mathf.Lerp(spread*.76f,2,reach));
                Vector3 wrist=elbow+forearm*Vector3.down*.273f;
                Span(upper[i],shoulder,elbow,.118f);
                Span(lower[i],elbow,wrist,.102f);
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
            Vector3 air=root.TransformDirection(Vector3.back)*(speed+.64f*run);
            flow=Vector3.Lerp(flow,air,resetCloth?1:1-Mathf.Exp(-dt*8));
            float wind=Mathf.Clamp01(.62f*flow.magnitude+.63f*hang+.7f*fall);
            float bounce=.087f*stride*Mathf.Sin(phase*2)+.18f*recoil-.09f*balance;
            float flutter=.075f+.082f*speed+.1f*hang+.061f*run;
            for(int i=0;i<=N;i++)
            {
                float u=i/(float)N;
                float delay=.185f*u*u+.04f*u;
                float pulse=clock-delay;
                float gust=(.47f*scarfLift-.43f*scarfDrop)*(.27f+.73f*u);
                float wave=Mathf.Sin(5*pulse-6*u)+run*.24f*Mathf.Sin(phase*2-7*u);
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
                local=Vector3.Lerp(local,new Vector3(-.27f-.72f*catchFold,.14f+.07f*wave+.32f*catchFold,-1),guide);
                directions[i]=root.TransformDirection(local);
                if(i>0) p+=directions[i].normalized*(1.31f/N);
                float split=Mathf.SmoothStep(0,1,(u-.5f)*2);
                Vector3 edge=Vector3.Cross(local,new Vector3(.43f,.19f*wave,-1)).normalized;
                // The knot rolls onto its edge as the hooks pass. Keep the split tips broad.
                float fold=catchFold*(1-Mathf.SmoothStep(0,1,(u-.16f)/.31f));
                float width=(.062f-.019f*u+.005f*wave)*(1-.65f*fold)*Mathf.SmoothStep(.54f,1,7*u);
                Vector3 centre=root.InverseTransformPoint(p);
                Vector3 stream=split*new Vector3(.051f*wave,.084f+.058f*Mathf.Sin(7*pulse-5*u),.046f);
                int k=i*8;
                strip[k]=strip[k+4]=centre-edge*width+stream-directions[i].normalized*(.182f*split);
                strip[k+1]=strip[k+5]=centre-edge*(width*.28f)+stream-directions[i].normalized*(.168f*split);
                strip[k+2]=strip[k+6]=centre-edge*(width*.22f)-stream*.44f;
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
            if(portrait) Destroy(portrait);
            if(jacket) Destroy(jacket);
            if(hood) Destroy(hood);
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
