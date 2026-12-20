using UnityEngine;
using State = Signa.DroneCrossing.LinkState;

namespace Signa.Visual
{
    [DefaultExecutionOrder(-40)]
    [DisallowMultipleComponent]
    public sealed class TravellerSkin : MonoBehaviour
    {
        DroneCrossing game;
        public Transform HarnessL { get; private set; }
        public Transform HarnessR { get; private set; }
        readonly Transform[] shins=new Transform[2], boots=new Transform[2];
        float yaw, turn, hang, jump;
        bool resetCloth=true;
        Transform root, body, head, ponytail;
        readonly Transform[] upper = new Transform[2], lower = new Transform[2],
            hands = new Transform[2], legs = new Transform[2];
        readonly Material[] cloth = new Material[21];
        const int Shell=0, Seam=1, Ink=2, UpperLip=3, LowerLip=4, Steel=5;
        const int Canvas=7, Leather=8, Binding=9, Patch=10, Ash=11, LipLine=20;
        Mesh round, roll, pocket, hair, shoe, tread, jacket, hood, hoodRoll, neck, collar, lining, tiedHair;
        Texture2D skinMap, lipMap, eyeMap, sleeveMap, weathering, panels, backMap, hoodMap;
        Material outer, backCloth, hoodCloth, sleeveCloth;
        Transform bag,waistBand;
        float phase, speed, fall, stride, clock, impact;
        bool airborne;
        bool tracked, onFloor, firstFlight;
        float dip, bootLag, drive, sweep, windup, tuckLeft, catchFold;
        float floorY, visualY, slope, run, loadedShoulder;
        Vector3 transferHeading;
        Vector3 lastFeet, floorNormal;
        float tailPitch, tailYaw;
        readonly Vector3[] anchors=new Vector3[2];
        readonly bool[] fixedStep=new bool[2];
        GrayboxRoute route;
        const float TautAt=.12f; // V5 CablePair.Impact, relative to the first rendered link frame.
        bool opening, firstSample, marketRide;
        float launchKick, snatch, loadPull, beltLift, marketLoad;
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
                new(205,139,129,255), new(226,160,149,255), new(67,82,91,255), new(255,127,20,255),
                new(49,53,58,255), new(101,65,45,255), new(37,39,42,255), new(180,149,107,255), new(38,36,43,255),
                new(231,188,169,255), new(215,162,143,255), new(49,32,33,255), new(212,200,196,255),
                new(139,93,67,255), new(33,22,26,255), new(255,244,227,255), new(164,107,92,255), new(148,87,79,255)
            };
            weathering=MakeFabric();
            var handPaint=Resources.Load<Shader>("TravellerLight");
            for (int i=0; i<cloth.Length; i++)
            {
                bool lip=i==UpperLip || i==LowerLip;
                bool custom=handPaint && handPaint.isSupported && (lip || i==LipLine || i==Shell || i==Seam || i==Canvas || (i>=Ash && i<LipLine));
                var m = cloth[i] = new Material(custom ? handPaint : shader) { color = palette[i] };
                // Use the same soft light as the cheeks. Only the mouth seam uses crease shading.
                if (custom) m.SetFloat("_Slot", i);
                m.SetFloat("_Glossiness", i>=Iris && i<=Glint ? .36f : i==Ash ? .32f : i==Shell ? .235f : i==LowerLip ? .24f : i==Steel ? .42f : i==Leather ? .26f : .11f);
                if(i<Skin && i!=Steel && i!=6 && i!=UpperLip && i!=LowerLip) m.mainTexture=weathering;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", m.color * (i==Glint ? .66f : i==Skin ? .081f : i==6 ? 1.15f : i==LowerLip ? .103f : i==Shell ? .112f : i==Seam ? .105f : .065f));
            }
            lipMap=MakeLipTint();
            cloth[UpperLip].mainTexture=cloth[LowerLip].mainTexture=lipMap;
            skinMap=MakeComplexion();
            cloth[Skin].mainTexture=skinMap;
            eyeMap=MakeComplexion(true);
            cloth[Iris].mainTexture=cloth[Sclera].mainTexture=eyeMap;
            sleeveMap=MakeFabric(sleevePanel:true);
            sleeveCloth=new Material(cloth[Shell]) {mainTexture=sleeveMap};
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
            waistBand=Node(body,"Belt recoil");
            Part(waistBand,"Waist",Binding,new(0,.117f,0),new(.224f,.042f,.232f),true);
            Part(waistBand,"Belt facing",Leather,new(0,.118f,0),new(.226f,.012f,.234f),true);
            Case(waistBand,"Buckle edge",Steel,new(0,.117f,.12f),new(.059f,.044f,.009f));
            Case(waistBand,"Buckle inset",Binding,new(0,.117f,.125f),new(.045f,.033f,.006f));
            Case(waistBand,"Buckle pin",Steel,new(.014f,.117f,.129f),new(.027f,.006f,.004f));
            hood=Hood();
            var cowl=Part(body,"Gathered hood",Shell,default,Vector3.one);
            cowl.GetComponent<MeshFilter>().sharedMesh=hood;
            Tailoring(torso,cowl);
            hoodRoll=HoodRoll();
            Part(body,"Folded hood edge",Shell,default,Vector3.one)
                .GetComponent<MeshFilter>().sharedMesh=hoodRoll;
            for(int s=-1;s<=1;s+=2)
            {
                Part(body,"Princess seam",Seam,new(.079f*s,.406f,-.091f),new(.004f,.182f,.007f),true)
                    .localRotation=Quaternion.Euler(0,0,-s*6);
                Part(waistBand,"Belt loop",Shell,new(.065f*s,.118f,-.092f),new(.017f,.056f,.021f),true);
            }
            var radio=Node(waistBand,"Field radio");
            radio.localPosition=new(.108f,.064f,-.106f);
            radio.localScale=new(.81f,.87f,.78f);
            Case(radio,"Shell",Binding,default,new(.082f,.125f,.055f));
            Case(radio,"Display",Canvas,new(0,.029f,-.03f),new(.068f,.041f,.009f));
            Case(radio,"Pilot",6,new(-.018f,.03f,-.037f),new(.009f,.008f,.004f));
            for(int j=0;j<4;j++)
                Case(radio,"Grille",Ink,new(0,-.009f-.009f*j,-.03f),new(.06f,.004f,.007f));
            Part(radio,"Aerial",Ink,new(.026f,.108f,0),new(.006f,.123f,.006f),true)
                .localRotation=Quaternion.Euler(0,0,-5);
            BuildCollar();
            Part(body,"Storm placket",Shell,new(.012f,.43f,.119f),new(.042f,.217f,.013f),true);
            for(int k=0;k<4;k++)
            {
                float y=.341f+.058f*k;
                Part(body,"Horn button",Binding,new(.014f,y,.131f-.004f*(k-2)*(k-2)),new(.017f,.017f,.009f),true);
            }
            head=Node(body,"Head");
            head.localPosition=new(0,.658f,.005f);
            head.localScale=new(.738f,.815f,.762f);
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
                Case(port,"Anchor pad",Binding,new(0,-.002f,.042f),new(.052f,.05f,.067f));
                Part(port,"Pin",Steel,new(0,0,-.013f),new(.03f,.034f,.015f),true);
                Span(Part(pack,"Webbing",Ink,default,Vector3.one,true),
                    new(.155f*side,.494f,-.168f),new(-.094f*side,.299f,-.11f),.027f);
                Case(pack,"Belt saddle",Binding,new(.095f*side,.296f,-.09f),new(.037f,.043f,.062f));
                Part(pack,"Clasp",Ink,new(side*.095f,.299f,-.109f),new(.044f,.042f,.027f),true);
                Span(Part(body,"Shoulder strap",Binding,default,Vector3.one,true),
                    new(.136f*side,.552f,.073f),new(.079f*side,.318f,.081f),.023f);
                Case(body,"Shoulder adjuster",Steel,new(.131f*side,.485f,.092f),new(.038f,.029f,.011f));
                Case(body,"Strap tab",Binding,new(.131f*side,.485f,.099f),new(.025f,.018f,.005f));
                Part(body,"Pocket welting",Seam,new(.10f*side,.222f,.084f),new(.062f,.013f,.019f),true)
                    .localRotation=Quaternion.Euler(0,side*29,side*18);
                legs[i]=Node(root,"Thigh");
                shins[i]=Node(root,"Shin");
                BuildLeg(i);
                boots[i]=Node(root,"Boot");
                boots[i].localScale=new(.732f,1,.87f);
                Part(boots[i],"Laced boot",Binding,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=shoe;
                Part(boots[i],"Tread",Ink,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=tread;
                for(int j=0;j<6;j++)
                    Part(boots[i],"Lace",Canvas,new(0,.002f+.009f*j,.122f-.011f*j+.007f*Bell(j-5,.83f)),new(.074f,.0055f,.009f),true)
                        .localRotation=Quaternion.Euler(-5,0,j%2==1?15:-15);
                Part(boots[i],"Heel pull",Leather,new(0,.084f,-.061f),new(.025f,.071f,.014f),true);
                Part(boots[i],"Ankle strap",Ink,new(0,.057f,0),new(.134f,.033f,.16f),true);
                Case(boots[i],"Brass eyelet",Steel,new(.062f*side,.059f,.024f),new(.015f,.031f,.047f));
                upper[i]=Node(body,"Upper sleeve guide");
                lower[i]=Node(body,"Lower sleeve guide");
                BuildSleeve(i);
                hands[i] = Node(body,"Glove");
                hands[i].localScale=new(.84f,.96f,.9f);
                Part(hands[i],"Palm",Ink,new(0,.045f,0),new(.086f,.128f,.066f));
                Part(hands[i],"Back plate",Steel,new(0,.053f,-.029f),new(.06f,.059f,.012f),true);
                Part(hands[i],"Thumb",Ink,new(-side*.036f,.065f,.016f),new(.028f,.07f,.036f))
                    .localRotation = Quaternion.Euler(18,0,side*23);
                for (int j=0;j<4;j++)
                    Part(hands[i],"Finger",Ink,new(side*(j-1.5f)*.019f,.109f-.006f*Mathf.Abs(j-1),.012f),
                        new(.021f,.074f-.006f*Mathf.Abs(j-1),.031f),true).localRotation = Quaternion.Euler(21+4*j,0,0);
            }
            TieHair();
            BootContact.Initialize(game,boots);
            Pose(0);
        }

        // All equipment is attached to the chest. Cable sockets stay on the rigid harness.
        void BuildPack(Transform harness)
        {
            bag=Node(harness,"Trail pack");
            bag.localScale=new(.74f,.723f,.69f);
            bag.localPosition=new(0,.386f,-.153f);
            Case(bag,"Cordura backing",Binding,new(0,0,.035f),new(.161f,.192f,.058f));
            Case(bag,"Receiver",Canvas,default,new(.148f,.183f,.097f));
            Case(bag,"Face bevel",Binding,new(0,.004f,-.048f),new(.132f,.154f,.01f));
            Case(bag,"Recess",Ink,new(0,.005f,-.053f),new(.107f,.086f,.012f));
            Case(bag,"Signal",6,new(0,.004f,-.061f),new(.075f,.016f,.006f));
            for(int s=-1;s<=1;s+=2)
            {
                Case(bag,"Side rail",Steel,new(.072f*s,0,-.007f),new(.009f,.157f,.064f));
                Case(bag,"Rivet",Steel,new(.056f*s,-.063f,-.055f),new(.005f,.005f,.004f));
                Case(bag,"Buckle",Ink,new(.083f*s,-.061f,.024f),new(.026f,.038f,.032f));
            }
        }

        void Case(Transform parent,string label,int material,Vector3 position,Vector3 size)
        {
            Part(parent,label,material,position,size).GetComponent<MeshFilter>().sharedMesh=pocket;
        }

        static float SleeveShade(float u,float v)
        {
            float a=2*u-1;
            float joint=v-.445f+.046f*a;
            float rib=joint*69+.68f*Mathf.Sin(7*a)+2*a*a;
            return .975f-.15f*Bell(v-.801f,.017f)-.17f*Bell(v-.212f,.018f)
                -.095f*Bell(v-.107f,.039f)-.062f*Bell(v-.976f,.065f)
                +Bell(joint,.145f)*(.075f*Mathf.Sin(rib)-.048f*Mathf.Cos(1.53f*rib)-.034f);
        }

        // Map the padded X harness to the rear panel in garment coordinates.
        // The soft contact band falls off across the webbing and receiver edges.
        static float Seat(float u,float v)
        {
            float x=Mathf.Abs(u-.5f)*.38f,y=.087f+.519f*v;
            float diagonal=Mathf.Abs(y-.383f)*1.18f;
            float straps=Bell(x-diagonal,.035f)*Mathf.SmoothStep(0,1,(.51f-y)/.05f);
            float pad=Bell(Mathf.Max(0,x-.076f),.023f)*Bell(Mathf.Max(0,Mathf.Abs(y-.386f)-.069f),.024f);
            float belt=Bell(y-.306f,.025f);
            float hoodShade=Bell(y-.403f-.092f*x*x/.024f,.042f);
            return 1-.21f*straps-.24f*pad-.23f*belt-.14f*hoodShade;
        }

        void Tailoring(Transform torso,Transform cowl)
        {
            backMap=MakeFabric(false,true);
            hoodMap=MakeFabric(false,false,true);
            backCloth=new Material(cloth[Shell]) {mainTexture=backMap};
            hoodCloth=new Material(cloth[Shell]) {mainTexture=hoodMap};
            torso.GetComponent<MeshRenderer>().sharedMaterial=backCloth;
            cowl.GetComponent<MeshRenderer>().sharedMaterial=hoodCloth;
        }

        static Texture2D MakeLipTint()
        {
            const int n=48;
            var tint=new Texture2D(n,n,TextureFormat.RGBA32,true) {name="Soft lip tint",wrapMode=TextureWrapMode.Clamp};
            var colors=new Color32[n*n];
            for(int j=0;j<n;j++)for(int i=0;i<n;i++)
            {
                float x=(i+.5f)*2/n-1,y=(j+.5f)*2/n-1;
                float feather=1-Mathf.SmoothStep(0,1,(Mathf.Abs(y)-.54f)/.46f);
                float pigment=feather*(1-.42f*x*x)*(.57f+.19f*y+.15f*Bell(y,.23f));
                float glint=.064f*Bell(y+.38f,.20f)*Bell(x+.12f,.38f);
                colors[j*n+i]=new Color(.982f-.036f*pigment+glint, .972f-.277f*pigment+glint,.971f-.241f*pigment+glint,1);
            }
            tint.SetPixels32(colors);
            tint.Apply(true,true);
            return tint;
        }

        // Fixed in face-local space, independent of heading and blink phase.
        static Texture2D MakeComplexion(bool eyes=false)
        {
            const int n=96;
            var tex=new Texture2D(n,n,TextureFormat.RGBA32,true) {
                name=eyes?"Lid occlusion":"Hairline and orbital shade", wrapMode=TextureWrapMode.Clamp
            };
            var pixels=new Color32[n*n];
            for(int j=0;j<n;j++)
            for(int i=0;i<n;i++)
            {
                float u=(i+.5f)/n,v=(j+.5f)/n;
                Vector3 p=eyes ? Vector3.one*LidShade(u,v) : Complexion(u*.25f-.125f,v*.30f);
                pixels[i+j*n]=new Color(p.x,p.y,p.z,1);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        // Small shared albedo map. Dirt collects near edges, with a finer woven grain.
        static Texture2D MakeFabric(bool seams=false,bool jacketPanel=false,bool hoodPanel=false,bool sleevePanel=false)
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
                float nap=.013f*((x&1)==0?1:-1)+.012f*((y&1)==0?1:-1);
                float light=.984f+.11f*(wear-.5f)+nap+.046f*((float)random.NextDouble()-.5f);
                if(jacketPanel)
                {
                    // Both front and back use a half of the same texture.
                    float panel=u<.5f?u*2:2*u-1;
                    if(u<.5f) light*=Seat(panel,v);
                    float gather=Bell(v-.20f,.21f);
                    float diagonal=panel*41+v*19+1.6f*Mathf.Sin(panel*17-v*9);
                    light+=.036f*gather*Mathf.Sin(diagonal);
                    light-=.09f*Bell(v-.049f,.021f);
                    float line=Mathf.Abs(Mathf.Abs(panel-.5f)-.268f);
                    if(line<.009f) light*=.86f;
                }
                if(sleevePanel)
                {
                    // Creases converge at the elbow, beneath the sewn upper band and cuff.
                    light*=SleeveShade(u,v);
                }
                if(hoodPanel)
                {
                    float thread=Mathf.Abs(u-.5f+.003f*Mathf.Sin(12*v));
                    if(thread<.0065f) light*=y%4==0?.86f:.73f;
                    else if(thread<.016f) light+=.056f;
                    light*=1-.14f*Bell(v-.95f,.14f)-.09f*Bell(v-.37f,.08f);
                }
                if(seams)
                {
                    float line=Mathf.Abs(Mathf.Abs(u-.5f)-.224f);
                    float mud=Mathf.SmoothStep(0,1,(.205f-v+.14f*(wear-.5f))/.17f);
                    dirt+=mud*(.06f+.52f*Mathf.Max(0,grit-.37f));
                    if(line<.005f || y==4) light-=y%4==0?.125f:.245f;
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

        const int TrouserRings=42,TrouserSides=20;
        readonly Mesh[] trouser=new Mesh[2];
        readonly Vector3[][] pants={new Vector3[(TrouserRings+1)*TrouserSides],new Vector3[(TrouserRings+1)*TrouserSides]};
        readonly Vector2[] trouserCircle=new Vector2[TrouserSides];
        void BuildLeg(int side)
        {
            var v=pants[side];
            var uv=new Vector2[v.Length];
            var tri=new int[TrouserRings*TrouserSides*6];
            int k=0;
            for(int j=0;j<TrouserSides;j++)
            {
                float a=2*Mathf.PI*j/TrouserSides;
                trouserCircle[j]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                for(int i=0;i<=TrouserRings;i++)
                {
                    int p=i*TrouserSides+j,q=i*TrouserSides+(j+1)%TrouserSides;
                    uv[p]=new Vector2(.5f+.5f*trouserCircle[j].x,1-i/(float)TrouserRings);
                    if(i==TrouserRings)continue;
                    tri[k++]=p;tri[k++]=q;tri[k++]=p+TrouserSides;
                    tri[k++]=q;tri[k++]=q+TrouserSides;tri[k++]=p+TrouserSides;
                }
            }
            var leg=trouser[side]=new Mesh{name="Tapered canvas",vertices=v,uv=uv,triangles=tri};
            leg.MarkDynamic();
            Part(root,"Field trousers",Canvas,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=leg;
        }

        void DressLeg(int side,Vector3 hip,Vector3 knee,Vector3 foot)
        {
            Vector3 a=(knee-hip).normalized,b=(foot-knee).normalized;
            float bend=Mathf.Clamp01(1-Vector3.Dot(a,b));
            var points=pants[side];
            for(int i=0;i<=TrouserRings;i++)
            {
                float t=i/(float)TrouserRings;
                float d=.757f*t-.405f;
                float w=Mathf.Clamp01(.5f+d/.134f);
                Vector3 center=d<-.067f?knee+d*a:d>.067f?knee+d*b:
                    knee+.067f*(b*w*w-a*(1-w)*(1-w));
                Vector3 axis=Vector3.Lerp(a,b,w).normalized;
                Vector3 across=Vector3.ProjectOnPlane(Vector3.right,axis).normalized;
                Vector3 front=Vector3.Cross(axis,across);
                float joint=Bell(d,.067f),cuff=Bell(d-.29f,.042f);
                float width=.041f+.019f*Mathf.SmoothStep(1,0,t/.57f)
                    +.006f*Bell(d-.132f,.086f)-.0085f*Mathf.SmoothStep(0,1,(d-.145f)/.17f);
                float ripple=80*d+1.1f*side+1.3f*bend;
                float p=Mathf.Sin(ripple),q=Mathf.Cos(ripple);
                for(int j=0;j<TrouserSides;j++)
                {
                    float x=trouserCircle[j].x,z=trouserCircle[j].y;
                    float fold=(.001f+.0029f*joint+.0026f*cuff)*(p*(x*x-z*z)+2*q*x*z+.54f*p);
                    float r=width+fold+.0011f*Bell(1-Mathf.Abs(x),.035f);
                    float depth=r+.004f*joint-.009f*bend*joint*Mathf.Max(0,-z);
                    points[i*TrouserSides+j]=center+across*(r*x)+front*(depth*z+.012f*bend*joint)
                        +axis*(.004f*joint*x*z);
                }
            }
            var leg=trouser[side];
            leg.vertices=points;
            leg.RecalculateNormals();
            leg.RecalculateBounds();
        }

        // One continuous sleeve per arm. The sleeve follows both bones, with a
        // curved centreline and compression folds on the inside of the elbow.
        const int Rings=44, Around=24;
        readonly Mesh[] sleeves=new Mesh[2];
        readonly Vector3[][] clothPoints={new Vector3[(Rings+1)*Around],new Vector3[(Rings+1)*Around]};
        readonly Vector2[] circle=new Vector2[Around];

        void BuildSleeve(int side)
        {
            var mesh=sleeves[side]=new Mesh {name=side==0?"Left sleeve":"Right sleeve"};
            mesh.MarkDynamic();
            var uv=new Vector2[(Rings+1)*Around];
            var panels=new System.Collections.Generic.List<int>[5];
            for(int i=0;i<panels.Length;i++)panels[i]=new System.Collections.Generic.List<int>();
            for(int j=0;j<Around;j++){
                float theta=2*Mathf.PI*j/Around;
                circle[j]=new Vector2(Mathf.Cos(theta),Mathf.Sin(theta));
                for(int r=0;r<=Rings;r++){
                    int p=r*Around+j,q=r*Around+(j+1)%Around;
                    uv[p]=new Vector2(.5f+.5f*circle[j].x,1-r/(float)Rings);
                    if(r==Rings)continue;
                    int material=r==8||r==34?1:r==40?2:r>=41?3:side==1&&r==29?4:0;
                    var tris=panels[material];
                    tris.Add(p);tris.Add(q);tris.Add(p+Around);
                    tris.Add(q);tris.Add(q+Around);tris.Add(p+Around);
                }
            }
            mesh.vertices=clothPoints[side];
            mesh.uv=uv;
            mesh.subMeshCount=panels.Length;
            for(int i=0;i<panels.Length;i++)mesh.SetTriangles(panels[i],i);
            var part=Node(body,mesh.name);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterials=
                new[]{sleeveCloth,cloth[Seam],cloth[Leather],cloth[Ink],cloth[Patch]};
        }

        void DressArm(int side,Vector3 shoulder,Vector3 elbow,Vector3 wrist,Quaternion arm,Quaternion forearm)
        {
            Vector3 upperAxis=arm*Vector3.down,lowerAxis=forearm*Vector3.down;
            Vector3 inward=lowerAxis-upperAxis;
            float bend=Mathf.Clamp01(1-Vector3.Dot(upperAxis,lowerAxis));
            const float upperLength=.307f,lowerLength=.273f;
            var points=clothPoints[side];
            for(int r=0;r<=Rings;r++)
            {
                float t=r/(float)Rings;
                float distance=t*(upperLength+lowerLength+.073f)-.056f;
                float along=distance-upperLength;
                float mix=Mathf.Clamp01(.5f+along/.15f);
                // A quadratic fillet keeps the tangent continuous at the elbow.
                Vector3 mid=along<-.075f ? shoulder+upperAxis*distance :
                    along>.075f ? wrist+lowerAxis*(distance-upperLength-lowerLength) :
                    elbow+.075f*(lowerAxis*(mix*mix)-upperAxis*((1-mix)*(1-mix)));
                Vector3 axis=Vector3.Lerp(upperAxis,lowerAxis,mix).normalized;
                Vector3 cross=Vector3.ProjectOnPlane(Vector3.Lerp(arm*Vector3.right,forearm*Vector3.right,mix),axis).normalized;
                Vector3 depth=Vector3.Cross(axis,cross);
                float cap=Mathf.Sqrt(Mathf.Clamp01(1-Mathf.Pow(Mathf.Min(0,distance)/.056f,2)));
                float width=(.051f-.012f*t-.003f*Bell(t-.688f,.22f))*cap;
                // Continue the shoulder cap under the hood, including the raised seam.
                mid.x-=Mathf.Sign(shoulder.x)*.026f*Bell(distance+.03f,.061f)*Mathf.SmoothStep(0,1,(shoulder.y-.522f)/.013f)
                    *Mathf.SmoothStep(0,1,(-upperAxis.y-.52f)/.31f);
                if(r==Rings)width=.035f;
                else if(r>=40)width=.041f;
                else if(r==8||r==9||r==34||r==35)width+=.0016f;
                float crease=Bell(along,.113f);
                float bunched=Bell(t-.846f,.064f);
                float buckle=.5f*turn+.28f*run+.44f*tug+.36f*impact;
                float phase=distance*104+side*1.82f+buckle;
                float slack=(.0012f+.0026f*crease+.0024f*bunched)*cap;
                float rib=Mathf.Sin(phase*.61f);
                float p=Mathf.Sin(phase),q=Mathf.Cos(phase);
                for(int j=0;j<Around;j++)
                {
                    float x=circle[j].x,z=circle[j].y;
                    Vector3 ray=cross*x+depth*z;
                    float inside=Mathf.Max(0,Vector3.Dot(ray,inward));
                    float wave=p*(x*x-z*z)+q*2*x*z;
                    float fold=slack*(.83f*wave+rib+.34f*x*z)*(1+.32f*inside);
                    float radius=width+(r<40?fold:0)-.006f*inside*bend*crease;
                    points[r*Around+j]=mid+ray*radius+axis*(.0028f*x*z*cap);
                }
            }
            var mesh=sleeves[side];
            mesh.vertices=points;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        // Circular sections follow the throat into the jacket. The split stand collar
        // sits inside the old hood and hides the base of the neck on a deep tuck.
        static Mesh SectionMesh(string label,int n,int m,System.Func<float,float,Vector3> section)
        {
            var v=new Vector3[(n+1)*(m+1)];
            var tex=new Vector2[v.Length];
            var tri=new int[n*m*6];
            int k=0;
            for(int i=0;i<=m;i++)for(int j=0;j<=n;j++)
            {
                float u=j/(float)n,t=i/(float)m;
                int a=i*(n+1)+j,b=a+n+1;
                v[a]=section(u,t);
                tex[a]=new(.5f+.22f*Mathf.Sin(u*2*Mathf.PI),.05f+.15f*t);
                if(i==m||j==n)continue;
                tri[k++]=a;tri[k++]=a+1;tri[k++]=b;
                tri[k++]=b;tri[k++]=a+1;tri[k++]=b+1;
            }
            var mesh=new Mesh{name=label,vertices=v,uv=tex,triangles=tri};
            mesh.RecalculateNormals();
            return mesh;
        }

        void BuildCollar()
        {
            neck=SectionMesh("Neck",48,18,(u,t)=>{
                float a=(u-.5f)*2*Mathf.PI,c=Mathf.Cos(a),s=Mathf.Sin(a);
                float w=.0347f+.032f*Bell(t,.263f)+.009f*Bell(t-1,.21f);
                float tendon=.0018f*Bell(Mathf.Abs(s)-.40f-.45f*t,.12f);
                return new Vector3(s*(w+tendon),-.111f+.176f*t,-.006f+(w+.004f+tendon+.008f*t*t)*c);
            });
            // Keep throat vertices in face-local height so the brow shadow misses the neck.
            Part(body,"Neck",Skin,new(0,.668f,0),Vector3.one).GetComponent<MeshFilter>().sharedMesh=neck;
            collar=SectionMesh("Turned up collar",56,20,(u,t)=>{
                float a=.15f+u*(2*Mathf.PI-.30f),s=Mathf.Sin(a),c=Mathf.Cos(a);
                float fold=Mathf.Sin(t*Mathf.PI);
                float open=Mathf.Pow(Mathf.Max(0,c),2.2f);
                float top=.658f-.088f*open+.005f*s+.004f*Mathf.Sin(3*a);
                float flare=Mathf.SmoothStep(0,1,(fold-.72f)/.28f);
                float w=.118f+.011f*Mathf.Sin(2*Mathf.PI*t)-.011f*t-.048f*fold+.007f*flare
                    +.005f*Mathf.Sin(4*a+2*t)*fold+.028f*open*fold;
                return new Vector3(w*s,Mathf.Lerp(.55f,top,fold),c*(w+.012f)-.002f);
            });
            Part(body,"Storm collar",Shell,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=collar;
            lining=SectionMesh("Jacket lining",48,14,(u,t)=>{
                float a=(u-.5f)*2*Mathf.PI,c=Mathf.Cos(a),s=Mathf.Sin(a);
                float radius=.092f-.052f*t-.012f*Mathf.Pow(t,9);
                float fold=.002f*Mathf.Sin(14*t+2*s)*Mathf.Sin(Mathf.PI*t);
                float edge=.642f-.011f*Mathf.Pow(Mathf.Max(c,0),4)+.002f*s;
                return new Vector3(s*radius,Mathf.Lerp(.546f,edge,t)+fold,
                    -.005f+c*(radius+.015f-.010f*t+fold));
            });
            Part(body,"Collar facing",Seam,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=lining;
            Case(body,"Zip pull",Steel,new(.003f,.552f,.121f),new(.012f,.037f,.007f));
        }

        // A short tied tail with curved sections and individually tapered ends.
        // The first section stays inside the tie while the tips turn down and out.
        static Mesh TailMesh()
        {
            var v=new System.Collections.Generic.List<Vector3>();
            var uv=new System.Collections.Generic.List<Vector2>();
            var f=new System.Collections.Generic.List<int>();
            const int n=10,m=20;
            var random=new System.Random(162);
            float Noise()=>(float)random.NextDouble();
            for(int strand=0;strand<28;strand++)
            {
                float a=strand*2.4f,dx=Mathf.Sin(a),dz=Mathf.Cos(a);
                float length=strand==0?.92f:.65f+.46f*Noise();
                float fan=strand==0?0:.022f+.013f*Noise();
                float baseWidth=strand==0?.031f:strand<13?.0102f:.0021f;
                float curl=.8f+.4f*Noise();
                for(int i=0;i<=m;i++)for(int j=0;j<=n;j++)
                {
                    float t=i/(float)m,q=j/(float)n,angle=q*Mathf.PI*2;
                    float wave=Mathf.Sin(6.8f*t+.48f*dx);
                    float x=.010f*wave*t+dx*fan*(.40f+.61f*Mathf.Sin(t*2))+.018f*dx*t*t;
                    float y=-.168f*t*t*length+.015f*dz*t+.012f*Mathf.Sin(t*5)*t-.025f*t;
                    float z=-length*(.108f*t+.021f*Mathf.Sin(3.44f*t))+.018f*dz*t-.023f*t*t*t*curl-.009f*wave*t;
                    float radius=baseWidth*(.66f+.55f*Mathf.Sin(t*3.3f))*Mathf.Pow(1-.999f*t*t,.74f);
                    float bend=.16f+1.29f*t;
                    var p=new Vector3(x,y,z)+radius*new Vector3(Mathf.Cos(angle),
                        -Mathf.Sin(angle)*Mathf.Cos(bend),Mathf.Sin(angle)*Mathf.Sin(bend));
                    int k=v.Count;
                    v.Add(p);uv.Add(new Vector2(.18f+.64f*q,1-t));
                    if(j<n && i<m)f.AddRange(new[]{k,k+1,k+n+1,k+1,k+n+2,k+n+1});
                }
            }
            var mesh=new Mesh{name="Gathered locks",vertices=v.ToArray(),uv=uv.ToArray(),triangles=f.ToArray()};
            mesh.RecalculateNormals();
            return mesh;
        }

        void TieHair()
        {
            ponytail=Node(head,"Low ponytail");
            ponytail.localPosition=new(0,.070f,-.145f);
            tiedHair=TailMesh();
            Part(ponytail,"Short waves",Ash,default,Vector3.one).GetComponent<MeshFilter>().sharedMesh=tiedHair;
            Part(head,"Nape",Ash,new(0,.090f,-.116f),new(.132f,.087f,.095f))
                .localRotation=Quaternion.Euler(-19,0,0);
            Part(head,"Tie",Binding,new(0,.071f,-.154f),new(.078f,.074f,.044f),true)
                .localRotation=Quaternion.Euler(90,0,0);
            Case(head,"Folded clasp",Steel,new(-.035f,.074f,-.164f),new(.015f,.025f,.016f));
            // Two narrow staggered enamel pins over the left temple.
            for(int j=0;j<2;j++)
            {
                var pin=Part(head,"Trail pin",j==0?Patch:Steel,
                    new(-.12f,.177f-.010f*j,.078f),new(.004f,.050f-.01f*j,.0048f),true);
                pin.localRotation=Quaternion.Euler(61,29,0);
            }
        }

        // Cross sections from outsole to shin. Heel stays vertical while the toe rolls up.
        static Mesh Footwear(bool sole)
        {
            float[] heights=sole ? new[]{-.093f,-.089f,-.068f,-.062f} :
                new[]{-.069f,-.052f,-.017f,.007f,.039f,.092f,.123f};
            float[] tips=sole ? new[]{.177f,.194f,.195f,.19f} :
                new[]{.188f,.19f,.176f,.108f,.071f,.058f,.057f};
            float[] widths=sole ? new[]{.061f,.066f,.067f,.065f} :
                new[]{.064f,.065f,.062f,.056f,.052f,.056f,.059f};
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
        // depth for the lid margins, brows and lips.
        static float Bell(float d,float width)
        {
            float q=d/width;
            return Mathf.Exp(-q*q);
        }

        const float ChinBase=.027f;
        static float SkullWidth(float y)
        {
            float ry=y<.138f?.138f-ChinBase:.149f;
            float cranium=.112f*Mathf.Sqrt(Mathf.Max(.0001f,1-Mathf.Pow((y-.138f)/ry,2)));
            float cheek=.796f+.204f*Mathf.SmoothStep(0,1,(y-.047f)/.095f);
            return cranium*cheek;
        }

        static float JawCentre(float y) => .003f+.070f*Mathf.Exp(-Mathf.Max(0,y-ChinBase)/.014f);

        static float SkinDepth(float x,float y)
        {
            float a=Mathf.Abs(x),dx=x/SkullWidth(y);
            float arc=Mathf.Sqrt(Mathf.Max(0,1-dx*dx));
            float sphere=Mathf.Sqrt(Mathf.Max(0,1-Mathf.Pow((y-.138f)/.149f,2)));
            float nose=.0078f*Bell(x,.012f)*Bell(y-.116f,.038f)
                +.0116f*Bell(x,.0104f)*Bell(y-.096f,.0106f)
                +.0049f*Bell(a-.009f,.0067f)*Bell(y-.091f,.0071f);
            float cheek=.0097f*Bell(a-.052f,.041f)*Bell(y-.105f,.033f);
            // The lateral orbital rim supports the outer lid even in a three-quarter view.
            float socket=(.0027f*Bell(a-.035f,.030f)-.0046f*Bell(a-.064f,.019f))*Bell(y-.14f,.022f);
            float brow=.0021f*Bell(a-.043f,.038f)*Bell(y-.16f,.020f);
            float muzzle=.0063f*Bell(x,.027f)*Bell(y-.063f,.014f)
                +.0031f*Bell(x,.019f)*Bell(y-.0625f,.0058f)
                +.00065f*Bell(a-.005f,.003f)*Bell(y-.075f,.007f);
            float chin=.0013f*Bell(y-.038f,.009f)*Bell(x,.035f)
                -.0008f*Bell(y-.052f,.005f)*Bell(x,.023f);
            float jaw=JawCentre(y),radius=.128f*sphere+.015f*dx*dx;
            float curve=Mathf.Clamp01((.046f-y)/(.046f-ChinBase));
            float mandible=.073f+.0265f*Mathf.Sqrt(1-curve*curve);
            float front=Mathf.Lerp(.003f+radius,mandible,Mathf.SmoothStep(0,1,(.073f-y)/.037f));
            return jaw+arc*(front-jaw+nose+cheek-socket+brow+muzzle+chin);
        }

        static float LidShade(float u,float v)
        {
            float x=Mathf.Abs(u-.5f)*2;
            float rim=.74f+(u-.5f)*.12f-.26f*x*x;
            return 1-.46f*Mathf.SmoothStep(0,1,(v-rim+.29f)/.31f)-.20f*x*x;
        }

        static Vector3 Complexion(float x,float y)
        {
            float a=Mathf.Abs(x);
            float part=.185f+.022f*Bell(x+.029f,.029f)-.043f*Mathf.SmoothStep(0,1,(a-.049f)/.051f);
            float shade=.24f*Mathf.SmoothStep(0,1,(y-part+.037f)/.049f)
                +.14f*Bell(a-.095f,.024f)+.105f*Bell(a-.041f,.026f)*Bell(y-.146f,.012f)
                +.075f*Bell(a-.014f,.005f)*Bell(y-.093f,.014f)
                +.061f*Bell(y-.086f,.0036f)*Bell(x,.016f)
                +.04f*Bell(y-.053f,.004f)*Bell(x,.021f)
                +.14f*Mathf.SmoothStep(0,1,(.037f-y)/.021f);
            float flush=.108f*Bell(a-.060f,.032f)*Bell(y-.118f,.016f)+.056f*Bell(x,.023f)*Bell(y-.089f,.012f)+.075f*Bell(x,.020f)*Bell(y-.062f,.007f);
            float k=1-shade;
            return new Vector3(k,k-.65f*flush-.12f*shade,k-.52f*flush-.08f*shade);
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
            var coords=new System.Collections.Generic.List<Vector2>();
            int[] tones={Skin,Lid,Lash,Sclera,Iris,Pupil,Glint,Crease,UpperLip,LowerLip,Ash,LipLine};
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
                    if(tone==Sclera || tone==Iris)
                        coords.Add(new Vector2(.5f+(Mathf.Abs(p.x)-.0414f)/.053f,.5f+(p.y-.139f)/.029f));
                    else if(tone==UpperLip || tone==LowerLip)
                        coords.Add(new Vector2(u,(tone==UpperLip?.5f:0)+.5f*v));
                    else if(tone==Ash)
                        coords.Add(new Vector2(u,v));
                    else coords.Add(new Vector2(.5f+p.x*4,p.y/.3f));
                    if(moving) shut.Add(at(u,v,1));
                    if(r==rows||j==cols)continue;
                    int k=start+r*(cols+1)+j;
                    f.Add(k);f.Add(k+1);f.Add(k+cols+1);
                    f.Add(k+1);f.Add(k+cols+2);f.Add(k+cols+1);
                }
            }
            const float centre=.0396f,half=.0232f;
            float Arch(float d)=>Mathf.Pow(Mathf.Max(0,1-d*d),.83f);
            float Edge(float d)=>.1375f+.00242f*d-.00445f*Arch(d)-.0009f*Arch(d)*d;
            float Rim(float d,float closed)=>Edge(d)+(.01455f-.0006f*d)*Arch(d)*(1-closed);
            float Orb(float x,float y)
            {
                float d=(Mathf.Abs(x)-centre)/half;
                float arch=Arch(d);
                return SkinDepth(x,y)+.00044f+.00238f*arch*Bell(y-.138f,.018f);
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
                    float y=Mathf.Lerp(rim,.139f+.0026f*d+.018f*Arch(d),v);
                    float x=s*(centre+half*d);
                    float lift=(.00132f+.00046f*Mathf.Sin(Mathf.PI*v))*Arch(d);
                    float z=Mathf.Lerp(Orb(x,y)+lift,SkinDepth(x,y)-.00085f,Mathf.SmoothStep(0,1,(y-Rim(d,0)-.0007f)/.0084f));
                    return new Vector3(x,y,z);
                },true);
                Grid(Lash,36,2,(u,v,b)=>{
                    float d=s*(2*u-1);
                    float y=Rim(d,b)+(.00305f*v-.00055f)*Mathf.Sqrt(Arch(d))*(1+.46f*d);
                    return Eye(s,d,y,.00228f*Arch(d)+.00015f);
                },true);
                // A tapered outer lash follows the lid as it closes.
                Grid(Lash,10,2,(u,v,b)=>{
                    float q=s==1?u:1-u,d=.71f+.29f*q;
                    float y=Rim(d,b)+(.0030f*v-.00057f)*(1-q)+.00325f*q*q;
                    float x=s*(centre+half*d+.0047f*q*q);
                    return new Vector3(x,y,Orb(x,y)+.0021f);
                },true);
                Grid(Crease,28,1,(u,v,b)=>{
                    float d=.91f*s*(2*u-1);
                    float y=Rim(d,b)+(.00425f+.00053f*v)*Arch(d);
                    return Eye(s,d,y,.00238f*Arch(d));
                },true);
            }
            movingCount=shut.Count;
            Grid(Skin,144,108,(u,v,b)=>{
                float a=(2*u-1)*Mathf.PI,y=Mathf.Lerp(ChinBase+.000001f,.286f,v*v*(2-v));
                float x=SkullWidth(y)*Mathf.Sin(a);
                float z=Mathf.Cos(a)>=0?SkinDepth(x,y):JawCentre(y)+1.10f*SkullWidth(y)*Mathf.Cos(a);
                float jawRise=.011f*Mathf.SmoothStep(0,1,(.077f-y)/.05f)*Mathf.SmoothStep(0,1,(y-ChinBase)/.009f)*(1-Mathf.Cos(a))*.5f;
                return new Vector3(x,y+jawRise,z);
            });
            for(int side=-1;side<=1;side+=2)
            {
                int s=side;
                Grid(Sclera,32,6,(u,v,b)=>{
                    float d=s*(2*u-1);
                    return Eye(s,d,Mathf.Lerp(Edge(d),Rim(d,0),v),0);
                });
                Grid(Skin,32,8,(u,v,b)=>{
                    float d=s*(2*u-1);
                    float y=Edge(d)-.011f*(1-v);
                    float x=s*(centre+d*half);
                    float surface=SkinDepth(x,y);
                    float z=surface+Mathf.Lerp(-.00025f,(Orb(x,y)-surface+.00075f)*Arch(d),Mathf.SmoothStep(0,1,v));
                    return new Vector3(x,y,z);
                });
                Grid(Crease,26,1,(u,v,b)=>{
                    float d=s*(2*u-1);
                    return Eye(s,d,Edge(d)+.00039f*v*Arch(d),.00097f*Arch(d));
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
                float gaze=s*(centre-.00075f);
                Disk(Lash,gaze,.141f,.01141f,.00023f);
                Disk(Iris,gaze,.141f,.0105f,.00045f);
                Disk(Pupil,gaze,.1413f,.00492f,.00072f);
                Disk(Glint,gaze+.0038f,.14249f,.00120f,.00099f);
                Disk(Glint,gaze+.006f,.14165f,.00042f,.00093f);
                // Fine radial fibres disappear under the upper lash.
                for(int j=0;j<17;j++)
                {
                    float a=-1.26f+.153f*j;
                    float start=.0052f+.0011f*Mathf.Sin(j*4.2f);
                    Grid(Lash,1,2,(u,v,b)=>{
                        float theta=a+(u-.5f)*.036f;
                        float r=Mathf.Lerp(.0102f,start,v);
                        float x=gaze+r*Mathf.Sin(theta);
                        float d=(Mathf.Abs(x)-centre)/half;
                        float y=Mathf.Clamp(.141f-r*Mathf.Cos(theta),Edge(d),Rim(d,0));
                        return new Vector3(x,y,Orb(x,y)+.00054f);
                    });
                }
                Disk(Glint,gaze-.0058f,.1363f,.00079f,.00096f);
                for(int j=0;j<5;j++)
                {
                    int index=j;
                    Grid(Crease,4,1,(u,v,b)=>{
                        float q=s==1?u:1-u;
                        float d=.38f+.115f*index+.053f*(1-v)+q*.022f;
                        float y=Edge(d)-(.0016f+.00024f*index)*(1-v);
                        return Eye(s,d,y,.00067f);
                    });
                }
                // Broken inner edge and a soft, almost straight arch.
                Vector3 Brow(float t,float across)
                {
                    float x=s*(.016f+.052f*t);
                    float thickness=(1-t*t)*Mathf.SmoothStep(.20f,1,t*4.7f);
                    float y=.1558f+.0048f*Mathf.Sin(2.94f*t)-.0017f*t*t+
                        .00225f*across*thickness+s*.00054f*t;
                    return new Vector3(x,y,SkinDepth(x,y)+.0011f);
                }
                Grid(Lash,32,2,(u,v,b)=>Brow(s==1?u:1-u,v*2-1));
                for(int j=0;j<14;j++)
                {
                    int index=j;
                    Grid(Lash,5,1,(u,v,b)=>{
                        float q=s==1?u:1-u,t=.065f*index+(.073f+.062f*index/14)*q;
                        Vector3 p=Brow(t,1.05f*q);
                        p.y+=(.0023f*q-.00173f+.0004f*v)*(1-t);
                        p.z=SkinDepth(p.x,p.y)+.00123f;
                        return p;
                    });
                }
            }
            for(int side=-1;side<=1;side+=2)
            {
                int s=side;
                Grid(Lid,36,24,(u,v,b)=>{
                    float a=2*Mathf.PI*u,q=Mathf.PI*(v-.5f);
                    float h=Mathf.Sin(q),w=Mathf.Cos(q)*Mathf.Cos(a);
                    float cup=.005f*Bell(w-.09f,.46f)*Bell(h-.13f,.55f);
                    float helix=.0031f*Bell(h*h+w*w-.70f,.17f)
                        +.0029f*Bell(h-.35f+.51f*w,.16f)*Bell(w,.6f);
                    float x=s*(.111f+.001f*h-.003f*w)+(.011f+helix-cup)*Mathf.Cos(q)*Mathf.Sin(a);
                    return new Vector3(x,.111f+.027f*h,.009f+.016f*w*(1+.14f*h)-.007f*h);
                });
            }
            // The part opens above the left brow. Broad curved locks overlap
            // at the temples and pass over the ear toward the tie.
            void Sweep(float x0,float x1,float x2,float bottom,float width,float height,float arc)
            {
                Grid(Ash,9,28,(u,v,b)=>{
                    float t=1-v,r=2*u-1;
                    float centreX=(1-t)*(1-t)*x0+2*v*t*x1+t*t*x2;
                    float bend=Mathf.SmoothStep(0,1,(t-.49f)/.51f);
                    centreX+=Mathf.Sign(x2)*(.007f+.003f*Mathf.Sin(180*x2))*Mathf.Sin(t*Mathf.PI*1.2f)*bend;
                    float envelope=Mathf.Pow(Mathf.Max(.00001f,1-t*t*t*t),1.06f)*Mathf.SmoothStep(.07f,1,t*3.1f);
                    float x=centreX+r*width*envelope;
                    float y=Mathf.Lerp(.272f+.008f*Mathf.Sin(x1*99),bottom,t)-arc*r*envelope*t
                        +.026f*Mathf.Sin(Mathf.PI*t)*v;
                    float section=1-x*x/.0219f-(y-.137f)*(y-.137f)/.0314f;
                    float z=.193f*Mathf.Sqrt(Mathf.Max(.016f,section))-.046f;
                    float sideLock=Mathf.SmoothStep(0,1,(Mathf.Abs(x)-.057f)/.048f);
                    float low=Mathf.SmoothStep(0,1,(.200f-y)/.075f);
                    z-=sideLock*low*.044f;
                    z+=height*envelope*(1-.76f*r*r)+.004f*t;
                    z-=.042f*Mathf.SmoothStep(0,1,(v-.66f)/.34f);
                    float skin=SkinDepth(x,y)+.0035f;
                    // Keep each lock continuous where the cheek narrows under the temple.
                    float shell=.106f*Mathf.Sqrt(Mathf.Clamp01(1-x*x/.0156f));
                    float cheek=Mathf.SmoothStep(0,1,(.201f-y)/.028f)*sideLock;
                    return new Vector3(x,y,Mathf.Max(skin,Mathf.Lerp(z,Mathf.Max(z,shell),cheek)));
                });
            }
            Sweep(-.039f,.065f,.099f,.115f,.038f,.01f,.014f);
            Sweep(-.04f,.008f,.074f,.148f,.032f,.012f,.019f);
            Sweep(-.031f,-.019f,.046f,.153f,.014f,.013f,.012f);
            Sweep(-.035f,-.068f,-.096f,.108f,.036f,.012f,-.013f);
            Sweep(-.032f,-.036f,-.082f,.137f,.023f,.015f,-.009f);
            Sweep(-.028f,-.032f,-.057f,.169f,.009f,.01f,-.009f);
            Sweep(-.029f,-.028f,.024f,.136f,.0065f,.012f,.008f);
            Sweep(-.027f,-.029f,.009f,.137f,.0035f,.012f,.005f);
            Sweep(-.031f,-.021f,.027f,.145f,.0018f,.014f,.005f);
            Sweep(-.029f,-.055f,-.058f,.161f,.0016f,.013f,-.004f);
            for(int side=-1;side<=1;side+=2)
            {
                int s=side;
                Sweep(.036f*s,.143f*s,.095f*s,.050f+.008f*s,.014f,.011f,.009f*s);
                Sweep(.041f*s,.119f*s,.112f*s,.088f,.011f,.009f,.006f*s);
                Sweep(.031f*s,.113f*s,.082f*s,.069f,.006f,.008f,.006f*s);
                Sweep(.04f*s,.120f*s,.075f*s,.097f,.0033f,.009f,.004f*s);
                Sweep(.04f*s,.125f*s,.082f*s,.080f,.0033f,.008f,.002f*s);
                Sweep(.05f*s,.126f*s,.086f*s,.059f,.003f,.009f,.002f*s);
            }
            // Curved locks continue out from the part and over the cheek.
            // Give the wisp a shallow cross-section so it can catch the rim light.
            void Wisp(Vector3 a,Vector3 b,Vector3 c,Vector3 tip,float width)
            {
                Grid(Ash,3,16,(u,v,_blink)=>{
                    float t=1-v;
                    Vector3 p=v*v*v*a+3*v*v*t*b+3*v*t*t*c+t*t*t*tip;
                    Vector3 tangent=v*v*(a-b)+2*t*v*(b-c)+t*t*(c-tip);
                    Vector3 across=new Vector3(tangent.y,-tangent.x,0).normalized;
                    float r=2*u-1;
                    return p+width*Mathf.Sin(.17f+2.97f*t)*(r*across+.52f*(1-r*r)*Vector3.forward);
                });
            }
            for(int j=0;j<11;j++)
            {
                float k=j/10f;
                float seed=Mathf.Sin(21*j);
                Wisp(new(-.032f,.274f,.046f),new(-.063f+.04f*k,.23f,.134f),
                    new(-.016f+.073f*k,.161f,.170f-.022f*k),
                    new(.010f+.090f*k,.132f+.047f*k+.006f*seed,.140f-.044f*k),j%4==0?.00137f:.00051f);
            }
            for(int side=-1;side<=1;side+=2)
            for(int j=0;j<9;j++)
            {
                int s=side;
                float k=j/8f;
                float length=.047f+.016f*Mathf.Sin(4.53f*j+s)+.061f*k;
                Wisp(new(-.029f,.282f,.039f),new(.115f*s,.251f,.139f),
                    new((.098f+.047f*k)*s,.12f,.101f-.12f*k),
                    new((.094f+.018f*k+.009f*Mathf.Sin(j*5))*s,length,.072f-.12f*k),
                    j%4==0?.0025f:.00061f);
                if(j<5)
                    Wisp(new(.08f*s,.224f,.071f),new((.119f+.042f*k)*s,.164f,.16f-.12f*k),
                        new((.09f+.084f*k)*s,.074f,.098f-.16f*k),
                        new((.073f+.108f*k)*s,.08f-.07f*k+.014f*Mathf.Cos(2*j+s),.09f-.19f*k),.0013f);
            }
            for(int side=-1;side<=1;side+=2)
            for(int j=0;j<8;j++)
            {
                float k=j/7f,s=side;
                float curl=Mathf.Sin(2.4f*j+.44f*s);
                Wisp(new(.081f*s,.232f,.062f),new((.135f-.012f*k)*s,.159f,.042f+.036f*k),
                    new((.113f-.019f*k)*s,.093f,.034f+.046f*k),
                    new((.107f-.017f*k+.010f*curl)*s,.046f+.022f*k+.014f*curl,.012f+.040f*k),
                    j%3==1?.0077f:j%2==0?.0034f:.0011f);
            }
            // Round the locks over the hollow in front of the ears.
            for(int side=-1;side<=1;side+=2)
            for(int j=0;j<8;j++)
            {
                float k=j/7f,s=side;
                float length=.071f+.016f*Mathf.Sin(j*4.7f+s)+.008f*s;
                Wisp(new(.067f*s,.234f,.099f),new((.141f-.048f*k)*s,.171f,.048f+.094f*k),
                    new((.106f-.015f*k)*s,.121f,.050f+.043f*k),
                    new((.107f-.028f*k)*s,length,.030f+.056f*k),
                    j==0||j==7?.0021f:.0084f);
            }
            // Fine temple hair crosses the root of the ear and tucks under the tie.
            for(int s=-1;s<=1;s+=2)
            for(int j=0;j<8;j++)
            {
                float k=j/7f,side=s;
                Wisp(new(.087f*side,.212f,.044f),new(.145f*side,.154f,.065f-.03f*k),
                    new(.118f*side,.119f-.032f*k,.016f-.046f*k),
                    new((.084f+.011f*k)*side,.092f-.011f*k,-.051f-.045f*k),
                    j%3==0?.0028f:.00072f);
            }
            // A short curved edge frames each earlobe before the hair gathers at the nape.
            for(int side=-1;side<=1;side+=2)
            for(int j=0;j<6;j++)
            {
                float k=j/5f,s=side;
                Wisp(new(.089f*s,.212f,.063f),new(.129f*s,.149f,.028f+.026f*k),
                    new(.106f*s,.076f,.026f+.027f*k),
                    new((.083f+.013f*k)*s,.052f+.012f*Mathf.Sin(j*5),-.011f+.045f*k),
                    j%2==1?.0022f:.004f);
            }
            // Primary locks sweep away from a low side part. Offset the arcs
            // in both depth and height so their highlights do not line up.
            for(int j=0;j<12;j++)
            {
                float k=j/11f, lean=Mathf.Sin(5.3f*j);
                Wisp(new(-.027f,.264f+.015f*k,.07f),new(-.012f+.047f*k,.285f-.042f*k,.157f),
                    new(.078f+.048f*k,.148f+.022f*lean,.169f-.052f*k),
                    new(.069f+.047f*k,.149f-.073f*k+.013f*lean,.134f-.104f*k),
                    j==3||j==7?.0064f:j%3==0?.0023f:.00068f);
            }
            for(int j=0;j<7;j++)
            {
                float k=j/6f;
                Wisp(new(-.027f,.27f,.062f),new(-.065f-.032f*k,.305f,.074f),
                    new(-.103f-.037f*k,.185f,.146f-.077f*k),
                    new(-.09f-.034f*k,.103f+.023f*Mathf.Sin(j*1.4f),.068f-.059f*k),
                    j==3?.0031f:.00062f);
            }
            // Break up the part with a second, shallower fan and outward curls.
            for(int j=0;j<9;j++)
            {
                float u=j/8f;
                Wisp(new(-.031f,.275f,.05f), new(-.018f-.065f*u,.254f,.151f),
                    new(-.06f-.045f*u,.163f,.143f-.024f*u),
                    new(-.071f-.047f*u,.153f+.029f*Mathf.Sin(3.25f*u),.126f-.026f*u),j==3?.003f:.00082f);
            }
            for(int side=-1;side<=1;side+=2)
            for(int j=0;j<4;j++)
            {
                float u=j/3f;
                Wisp(new(.096f*side,.187f,.046f),new((.144f-.021f*u)*side,.14f,.081f),
                    new((.08f+.049f*u)*side,.071f,.082f),
                    new((.087f+.034f*u)*side,.026f+.068f*u,.041f+.018f*u),
                    j==2?.003f:.00096f);
            }
            // The cupid's bow and lower lip meet along a narrow, rising seam.
            Vector3 Mouth(float u,float v,int layer)
            {
                float q=2*u-1,a=Mathf.Abs(q),x=q*(layer==2?.0204f:.0232f);
                float arc=Mathf.Pow(1-q*q,.93f);
                float m=x/.0232f;
                float line=.064f+.00224f*m*m-.0003f*Bell(Mathf.Abs(m)-.31f,.29f)+.00021f*m;
                float y=line;
                if(layer==0)y+=v*arc*(.0031f+.00155f*Bell(a-.30f,.21f));
                if(layer==1)y-=(1-v)*arc*.0052f;
                if(layer==2)y+=(v-.50f)*(.00076f*arc+.000035f);
                float f=layer==0?1-v:v;
                float bulge=layer==2?.00101f:.00093f*f*f*(3-2*f)
                    +(layer==0?.00032f:.00053f)*Mathf.Pow(Mathf.Sin(v*Mathf.PI),2);
                return new Vector3(x,y,SkinDepth(x,y)+.00038f+arc*bulge+(layer==2?.00051f:0));
            }
            Grid(UpperLip,40,6,(u,v,b)=>Mouth(u,v,0));
            Grid(LowerLip,40,7,(u,v,b)=>Mouth(u,v,1));
            Grid(LipLine,40,2,(u,v,b)=>Mouth(u,v,2));
            for(int side=-1;side<=1;side+=2)
            {
                int s=side;
                Grid(Crease,16,3,(u,v,b)=>{
                    float q=2*u-1,x=s*.0072f+q*.0024f;
                    float y=.087f+.00036f*s*q+(.00113f*v-.00018f)*(1-q*q)+.00049f*(1-q*q);
                    return new Vector3(x,y,SkinDepth(x,y)+.00064f);
                });
            }
            openFace=open.ToArray();
            facePoints=(Vector3[])openFace.Clone();
            shutFace=shut.ToArray();
            portrait=new Mesh {name="Portrait"};
            portrait.MarkDynamic();
            portrait.vertices=facePoints;
            portrait.uv=coords.ToArray();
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
        // raised spine and a tapered tip, swept back into the low tie.
        static Mesh Hair()
        {
            var vertices=new System.Collections.Generic.List<Vector3>();
            var faces=new System.Collections.Generic.List<int>();
            var tex=new System.Collections.Generic.List<Vector2>();
            Vector3 Scalp(float a,float t,float lift)
            {
                float side=Mathf.Cos(a), front=Mathf.Sin(a);
                float bang=Mathf.SmoothStep(0,1,(front-.50f)/.36f);
                float part=Bell(side+.22f,.23f);
                float length=Mathf.Lerp(1.89f-.48f*front,1.202f+.15f*side-.202f*part,bang)
                    +.028f*Mathf.Sin(7*a);
                float angle=t*Mathf.Lerp(1.61f,length,Mathf.SmoothStep(0,1,t*1.67f));
                float az=a-(.64f+.04f*bang*side)*(1-t)+.044f*Mathf.Sin(3*a)*t+.054f*Mathf.Sin(t*3.8f);
                float radius=Mathf.Sin(angle);
                float crown=-.024f*(1-t)*(1-t);
                float fullness=Bell(angle-1.74f,.54f)*(-.004f+.003f*side)+.003f*Mathf.Sin(5*a+3*t);
                float groove=.003f*Bell(side+.26f,.13f)*Mathf.Max(0,front)*Bell(angle-.38f,.5f)*Mathf.SmoothStep(0,1,t*8);
                Vector3 p=new Vector3(crown+(.14f+lift+fullness)*radius*Mathf.Cos(az),
                    (.165f+lift)*Mathf.Cos(angle)+.008f*side*radius-groove-.0015f*Mathf.Sin(6*a)*radius,
                    -.012f+(.141f+.053f*Mathf.Max(0,Mathf.Sin(az))+lift)*radius*Mathf.Sin(az)-.012f*t);
                float comb=Mathf.SmoothStep(0,1,(t-.43f)/.63f)*Mathf.SmoothStep(0,1,(.49f-front)/.65f);
                p.x*=1-.63f*comb;
                p.z=Mathf.Lerp(p.z,-.137f+.021f*side*side-.5f*lift,comb);
                p.y=Mathf.Lerp(p.y,-.076f+.009f*side+.003f*Mathf.Sin(9*a),comb*.87f);
                return p;
            }
            void Quad(int i,int j,int step)
            {
                faces.Add(i);faces.Add(j);faces.Add(i+step);
                faces.Add(j);faces.Add(j+step);faces.Add(i+step);
            }
            const int columns=88;
            for(int r=0;r<=14;r++)
            for(int j=0;j<columns;j++)
            {
                float t=r/14f;
                int k=vertices.Count;
                vertices.Add(Scalp(j*2*Mathf.PI/columns,t,0));
                tex.Add(new(.25f,1-t));
                if(r<14) Quad(k,r*columns+(j+1)%columns,columns);
            }
            var rnd=new System.Random(603);
            float Noise()=>(float)rnd.NextDouble();
            for(int layer=0;layer<3;layer++)
            {
                int locks=layer==0?20:layer==1?32:39;
                for(int j=0;j<locks;j++)
                {
                    float a=(j+.85f*Noise())*Mathf.PI*2/locks;
                    float front=Mathf.SmoothStep(0,1,(Mathf.Sin(a)-.29f)/.43f);
                    float start=layer==0?.017f:layer==1?.22f+.23f*Noise():.03f+.29f*Noise();
                    float end=layer==0?.84f+.15f*Noise():.96f+.096f*Noise();
                    end-=front*(.08f+.06f*Noise());
                    float breadth=(layer==0?.214f:layer==1?.095f:.029f)*(.8f+.41f*Noise());
                    float height=(layer==2?.013f:.010f)+.0057f*Noise();
                    float flick=(Noise()-.55f)*.31f;
                    const int lateral=4, rings=12;
                    for(int r=0;r<=rings;r++)
                    for(int c=0;c<=lateral;c++)
                    {
                        float u=r/(float)rings,t=Mathf.Lerp(start,end,u);
                        float side=2*c/(float)lateral-1;
                        float w=breadth*Mathf.Sqrt(1-.998f*u*u*u);
                        float ridge=height*(1-.59f*side*side)*Mathf.Sin(3.06f*u)
                            *(1-.81f*front*Bell(t-.33f,.28f))
                            *Mathf.SmoothStep(.05f,1,(t-.11f-.14f*front)/.5f);
                        Vector3 p=Scalp(a+flick*u*u+w*side,t,ridge);
                        int k=vertices.Count;
                        vertices.Add(p);
                        tex.Add(new(.5f+.35f*side,1-u));
                        if(r<rings && c<lateral) Quad(k,k+1,lateral+1);
                    }
                }
            }
            var mesh=new Mesh {name="Layered crop",vertices=vertices.ToArray(),uv=tex.ToArray(),triangles=faces.ToArray()};
            mesh.RecalculateNormals();
            return mesh;
        }

        // The empty hood lies flat against the shoulder blades. Its lower edge
        // hangs in the centre and the top frames the nape.
        // The folded opening curves down to meet the placket on both sides.
        static Mesh HoodRoll()
        {
            const int n=64,m=16;
            var v=new Vector3[n*m];
            var uv=new Vector2[v.Length];
            var tri=new int[n*m*6];
            int k=0;
            for(int i=0;i<n;i++)
            {
                float a=2*Mathf.PI*i/n, x=Mathf.Sin(a), z=Mathf.Cos(a);
                float back=Mathf.Max(0,-z), front=Mathf.Max(0,z);
                float drop=Mathf.Pow(front,5);
                float crest=.59f+.011f*back-.067f*drop+.009f*x;
                for(int j=0;j<m;j++)
                {
                    float b=j*Mathf.PI*2/m;
                    float r=(.025f+.005f*Mathf.Sin(3*b+5*a)+.002f*Mathf.Cos(a*7-b))*(1-.53f*drop);
                    float side=r*Mathf.Cos(b), rim=.025f*Mathf.Sin(b);
                    int p=i*m+j,q=((i+1)%n)*m+j,h=i*m+(j+1)%m,l=((i+1)%n)*m+(j+1)%m;
                    v[p]=new Vector3(x*(.134f+side+.28f*rim),
                        crest+rim+.009f*Mathf.Sin(3*a+2*b),z*(.115f+side+.015f*drop));
                    uv[p]=new Vector2(.5f+.5f*x,.5f+.49f*Mathf.Sin(b));
                    tri[k++]=p;tri[k++]=q;tri[k++]=h;
                    tri[k++]=q;tri[k++]=l;tri[k++]=h;
                }
            }
            var mesh=new Mesh {name="Hood lip",vertices=v,uv=uv,triangles=tri};
            mesh.RecalculateNormals();
            return mesh;
        }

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
                float y=.419f+.183f*t+(.092f-.079f*t)*x*x+.007f*x;
                float ridge=.004f*Bell(x,.039f)-.002f*Bell(Mathf.Abs(x)-.062f,.028f);
                float z=-.119f-.052f*lip+gather+.061f*x*x+ridge*lip;
                y-=.048f*t*x*x;
                z+=.05f*t*x*x;
                int p=i*(cols+1)+j;
                v[p]=new(x*(.137f+.018f*lip-.013f*t),y,z);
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
                float u=.395f+.605f*r/m,a=j*Mathf.PI*2/n;
                float x=Mathf.Sin(a), z=-Mathf.Cos(a);
                float cap=Mathf.SmoothStep(0,1,(u-.79f)/.21f);
                float opening=cap*cap*Mathf.Pow(Mathf.Max(0,z),8);
                float y=.087f+.519f*u-.019f*cap*x*x-.034f*opening;
                float w=.105f+.057f*Mathf.SmoothStep(0,1,(u-.423f)/.339f)-.027f*cap;
                float d=.099f+.028f*Bell(u-.715f,.19f)-.027f*cap-.012f*opening;
                float pleat=Mathf.Sin(21*u+4*Mathf.Abs(x)+.25f*Mathf.Sin(8*a));
                float fold=.0055f*pleat*(1-u)+.0025f*Mathf.Cos(12*a+2*u);
                float welt=.004f*Mathf.Exp(-1500*(u-.67f)*(u-.67f));
                int p=r*n+j,q=r*n+(j+1)%n;
                v[p]=new(x*(w+fold+welt),y,z*(d+fold+welt));
                uv[p]=new((z>0?.75f:.25f)+.248f*x,u);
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
                        width*=1-.115f*y+.043f*fold;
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
                // Recess the central overlap and expose the shaded inner facing.
                bool front=j==Sides/2 || j==Sides/2-1;
                if(front && row>=Rows-5) continue;
                var face=row==Rows-1 || front && row>1 ?binding:outside;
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
            float radius=.086f*Mathf.Sqrt(1+slope*slope);
            return new Vector3(joint.x*x+radius,slope,.086f+Mathf.Max(joint.x*x,knee.x*x+knee.z*z));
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
                float gust=.82f*Mathf.Sin(5*clock+3*a-2*side)+.18f*Mathf.Sin(2.75f*clock+a);
                float fold=Mathf.Cos(9*a+(.24f+.55f*speed)*gust);
                float rib=Mathf.Pow(Mathf.Max(0,Mathf.Cos(8*a)),8);
                Vector3 belt=hip+body.localRotation*new Vector3(.108f*x,.307f,.105f*z);
                float back=Mathf.Max(0,-z);
                float lift=Mathf.Clamp(knee.y-hip.y+.39f,0,.29f);
                float hemY=hip.y-.089f+.019f*Mathf.Pow(back,12)+.25f*lift+.006f*fold+.016f*x*gust+back*(.033f*speed*gust+.053f*hang);
                float width=.218f+.0019f*flare+.044f*impact;
                float depth=.162f+.056f*impact;
                float trail=.0021f*pitch+.049f*speed+.047f*hang+.029f*gust*speed;
                Vector3 end=new(hip.x*.36f+x*width+.006f*Mathf.Sin(2.75f*clock-.32f),hemY,
                    hip.z+z*depth+Mathf.Lerp(.54f,.06f,back)*(knee.z-hip.z)-trail*back);
                Vector3 clearance=Support(x,z,new Vector3(-.088f,0,0),knees[0]-hip);
                Vector3 other=Support(x,z,new Vector3(.088f,0,0),knees[1]-hip);
                for(int r=0;r<=Rows;r++)
                {
                    float t=r==Rows?1:r*.082f;
                    Vector3 p=Vector3.Lerp(belt,end,t);
                    float gather=.005f*Mathf.Sin(t*9+fold)*Mathf.Exp(-7*t);
                    float ripple=(.016f*fold-.009f*rib)*t+gather+.003f*Mathf.Sin(a*14+t*10)*t;
                    p.x+=x*(ripple-.014f*Mathf.Sin(Mathf.PI*t));
                    p.z+=z*ripple;
                    float gap=Mathf.Min(clearance.z,clearance.x+clearance.y*(p.y-hip.y))-x*(p.x-hip.x)-z*(p.z-hip.z);
                    float gapR=Mathf.Min(other.z,other.x+other.y*(p.y-hip.y))-x*(p.x-hip.x)-z*(p.z-hip.z);
                    float push=Mathf.Max(0,Mathf.Max(gap,gapR))*Mathf.SmoothStep(0,1,(t-.09f)/.53f);
                    float vent=Mathf.Max(0,z)*Bell(x,.119f)*t;
                    p.y+=.013f*vent;
                    if(z>.94f && Mathf.Abs(j-Sides/2)==1)
                        p.x-=Mathf.Sign(x)*.009f*Mathf.SmoothStep(0,1,(t-.35f)/.38f);
                    p.z+=.012f*vent-.025f*vent*Bell(x,.042f);
                    p.x-=x*.003f*Mathf.Sin(Mathf.PI*t);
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
            transferHeading=Vector3.zero;
            loadedShoulder=0;
            opening=false;
            shotAge=aim=tug=follow=legHang=0;
            ClearRelease();
            airborne=tracked=onFloor=fixedStep[0]=fixedStep[1]=false;
            visualY=slope=run=0;
            landingTime=1;
            load=airTime=clothKick=0;
            for(int i=0;i<2;i++) hemPitch[i]=hemFlare[i]=0;
            resetCloth=true;
        }

        void LinkChanged(State next)
        {
            firstFlight=false;
            marketRide=false;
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
                transferHeading=Vector3.zero;
                fromCable=false;
            }
            if(next!=State.Linked || !isActiveAndEnabled || !game.Hand || !game.DroneAnchor) return;
            if(route && route.isActiveAndEnabled)
            {
                var stage=route.CurrentStage;
                marketRide=stage is GrayboxRoute.Stage.Intersection or GrayboxRoute.Stage.Approach;
                if(!marketRide && stage!=GrayboxRoute.Stage.FirstCrossing) return;
            }

            // At this event G1 has already selected the receiver but hasn't moved the player.
            // Reading the same vector in LateUpdate would often give a zero-length shot.
            Vector3 toDrone=game.DroneAnchor.position-game.Hand.position;
            float distance=new Vector2(toDrone.x,toDrone.z).magnitude;
            sightYaw=distance>.025f ? Mathf.Atan2(toDrone.x,toDrone.z)*Mathf.Rad2Deg : yaw;
            elevation=Mathf.Clamp(Mathf.Atan2(toDrone.y,distance)*Mathf.Rad2Deg,-10,marketRide?68:34);
            firstFlight=!marketRide && !regrip && !game.HasTransferred;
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
                // The buckle recoils before the chest. The line takes weight at
                // the impact frame and the acceleration crests a little later.
                launchKick=Pulse(shotAge,.047f,.126f);
                beltLift=-.007f*Pulse(shotAge,.042f,.119f)+.011f*Pulse(since,.043f,.173f);
                loadPull=Pulse(since,.124f,.296f);
                snatch=regrip ? Pulse(shotAge-.04f,.05f,.13f) : 0;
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
                launchKick*=decay;
                beltLift*=decay;
                snatch*=decay;
                loadPull*=decay;
                aim*=decay;
                tug*=decay;
                follow*=decay;
            }
            // A stage change during the low-altitude ride must not restart the shot.
            marketLoad=Mathf.Lerp(marketLoad,marketRide && !regrip && held ? legs : 0,1-Mathf.Exp(-dt*11));
            hang=Mathf.Lerp(hang,chest,blend);
            legHang=Mathf.Lerp(legHang,legs,blend);
        }

        void ClearRelease()
        {
            releaseAge=tension=recoil=balance=brace=bank=lowerBoots=0;
            fromCable=planted=regrip=firstFlight=marketRide=false;
            launchKick=snatch=loadPull=beltLift=marketLoad=0;
            dip=bootLag=drive=sweep=windup=tuckLeft=catchFold=0;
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
            bool receiving=regrip && (game.HasTransferred || marketRide) && game.State==State.Linked;
            loadedShoulder=receiving ? Mathf.SmoothStep(0,1,(game.Progress*game.HoldSeconds-.075f)/.09f)
                : loadedShoulder*Mathf.Exp(-dt*16);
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
            }
            else if(receiving && game.DroneAnchor)
            {
                // Receiver swing. Keep the handoff clear through the hook strike.
                // Read the new travel axis, never the position of a roof or the player root.
                float t=game.Progress*game.HoldSeconds;
                Vector3 tangent=Vector3.ProjectOnPlane(game.Velocity,Vector3.up);
                if(tangent.sqrMagnitude>.09f)
                    transferHeading=Vector3.Lerp(transferHeading,tangent.normalized,1-Mathf.Exp(-dt*7));
                windup=tuckLeft=0;
                dip=.83f*Pulse(t-.19f,.40f,.89f);
                bootLag=.81f*Pulse(t-.32f,.35f,.68f);
                sweep=.74f*Pulse(t-.27f,.24f,.45f);
                drive=.87f*Pulse(t-.592f,.294f,.619f);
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
            var sky=game.Sky;
            bool freeFlight=sky && sky.Flying;
            bool held=(freeFlight && sky.Attached) || game.State is State.Linked or State.FinalLinked or State.Recalled;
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
                if(held && !freeFlight && game.DroneAnchor)
                {
                    Vector3 forward=game.DroneAnchor.forward;
                    float dockYaw=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
                    heading+=Mathf.DeltaAngle(heading,dockYaw)*.76f*Mathf.Clamp01(2*hang);
                }
                bool receiving=regrip && !grounded;
                float limit=receiving ? 195f : 540f;
                float correction=Mathf.DeltaAngle(yaw,heading);
                float stepTurn=Mathf.Min(limit*dt,Mathf.Abs(correction)*(1-Mathf.Exp(-dt*13)));
                yaw=Mathf.MoveTowardsAngle(yaw,heading,freeFlight?285*dt:(receiving?stepTurn:limit*dt)*steer);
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
            float walk=Mathf.SmoothStep(0,1,stride)*(1-load*(1-Mathf.SmoothStep(0,1,landingTime/.36f)));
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
            if(regrip && (game.HasTransferred || marketRide))
                travel=Vector3.Lerp(Vector3.forward,root.InverseTransformDirection(transferHeading),
                    Mathf.SmoothStep(0,1,(shotAge-.18f)/.29f)).normalized;
            float duck=opening ? (regrip ? Pulse(shotAge-.051f,.035f,.13f) :
                1.1f*Pulse(shotAge-.012f,.062f,.123f)) : 0;
            float twist=(6.1f+3.2f*fast)*gait+4*sway+22*windup+aim*(.44f*bearing-8)+6*bank;
            float lean=5*walk+9*fast-13*hang+31*impact-6*fall+7*aim-10*tug+21*recoil+9*brace+13*uphill*walk+7*dip-10*drive+4*windup;
            lean+=-(regrip?9.4f:5.2f)*launchKick+3.4f*loadPull;
            // On the short approach the right guide swings across the shoulder.
            // The chest follows the pull so the upper arm stays seated in the jacket.
            float leanIn=marketRide && regrip ? loadedShoulder*Pulse(game.Progress*game.HoldSeconds-.09f,.116f,.25f) : 0;
            lean+=12*leanIn;
            float pendulum=marketLoad*Mathf.Sin(game.Progress*game.HoldSeconds*5.7f);
            float idle=grounded ? (1-walk)*(1-impact)*(1-slope)*Mathf.SmoothStep(0,1,(landingTime-.36f)/.32f) : 0;
            body.localPosition=new(.024f*idle+(.009f-.003f*fast)*shift+.019f*sway+.018f*bank,.865f-.021f*fast-(.029f+.015f*fast)*gait*gait-.217f*impact
                -.019f*launchKick+.032f*loadPull+.005f*Mathf.Sin(2*clock)+.022f*hang+.031f*tug-.03f*brace-.109f*slope-.128f*dip+.025f*drive,
                -.034f*launchKick+.048f*loadPull-.084f*impact+.067f*hang+.054f*tug+.043f*recoil+.04f*dip+.063f*drive);
            if(sky)
            {
                lean+=sky.Impact*21f;
                if(freeFlight)lean+=Mathf.Clamp(planar*.52f-v.y*.6f,-9,20);
            }
            body.localRotation=Quaternion.Euler(lean,twist+3.2f*idle,
                2.7f*idle-(freeFlight?7:5)*turn-(1.05f+.32f*fast)*shift+4*sway-5*bank-10*duck-3*snatch+2*pendulum-(sky?sky.Bank*23:0));
            waistBand.localPosition=new Vector3(0,.189f+beltLift,-.005f*launchKick);
            waistBand.localRotation=Quaternion.Euler(1.3f*launchKick-.89f*tug,0,-1.6f*launchKick+.88f*tug);
            // Hold the gaze forward while the shoulders counter-swing. Blend it out
            // before a shot so that the target direction still drives the head.
            float steady=grounded ? (1-impact)*(1-hang)*(1-aim) : 0;
            float rest=steady*(1-walk);
            float focus=steady*((-5.15f-2.8f*fast)*gait+.29f*shift)
                +rest*(1.54f*Mathf.Sin(clock*1.12f)+.52f*Mathf.Sin(clock*2.45f));
            float nod=rest*.69f*Mathf.Sin(clock*2-.18f)
                +steady*walk*(.69f+.4f*fast)*Mathf.Sin(phase*2-.55f);
            head.localRotation=Quaternion.Euler(nod+2.6f*launchKick-1.7f*loadPull-4.6f*walk-8*fast+7*hang-17*impact-aim*(7+.55f*elevation)+4*tug-13*recoil-5*windup-4*dip+9*drive,
                15*turn+aim*(bearing-twist)+focus,(2-1.18f*steady)*shift+3*bank);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float swing=s*gait;
                // Keep the two feet half a cycle apart across the speed transition.
                float cycle=Mathf.Repeat(phase/(2*Mathf.PI)+.5f*support+(s==1?.5f:0),1);
                float recovery=Mathf.Clamp01((cycle-support)/(1-support));
                float step=cycle<support ? support-2*cycle : Mathf.SmoothStep(-support,support,recovery)
                    -.104f*fast*Mathf.Sin(2*Mathf.PI*recovery);
                float swingArc=Mathf.Sin(recovery*Mathf.PI);
                float kneeLift=swingArc*walk;
                // The boot leaves from the ball and leads with the heel on return.
                float toeOff=Pulse(recovery,.112f,.32f);
                float heelIn=Pulse(recovery-.701f,.203f,.299f);
                float rock=steady*walk*((14+6*fast)*toeOff-8*heelIn);
                float trail=legHang*(.5f+.34f*s+.16f*s*sway);
                float settle=idle;
                Vector3 hip=body.localPosition+new Vector3(.088f*s,(.021f+.006f*s)*settle-.003f*s*shift,.014f*s*gait);
                float stance=.092f-.031f*steady*walk-.004f*fast+(.025f-.01f*s)*settle+.014f*legHang+.068f*fall+.115f*impact+.019f*balance;
                float airLift=grounded?0:.18f*jump+.052f*legHang+.14f*trail+.061f*fall*(1-brace)
                    +.042f*follow+.051f*recoil+(.029f-.018f*s)*balance;
                Vector3 foot=new(stance*s+.045f*sway,
                    .093f+(.100f+.112f*fast)*kneeLift+.023f*fast*kneeLift*Mathf.Sin(2*Mathf.PI*recovery)+airLift*(1-.79f*lowerBoots),
                    step*walk*stepScale+.057f*s*settle-.081f*legHang-.228f*trail-.072f*follow+.154f*s*jump+.12f*s*fall+.076f*s*impact
                    -.103f*recoil+.044f*s*balance-.04f*s*brace);
                if(grounded && rock!=0)
                {
                    // Offset the ankle around a sole pivot. Flat support stays world-locked.
                    Vector3 pivot=new(0,-.093f,rock>0?.118f:-.059f);
                    foot+=pivot-Quaternion.Euler(rock,0,0)*pivot;
                }
                // The tuck trails the belt. Sweep the ankles through after the low point.
                if(!grounded)
                {
                    foot.y+=.043f*loadPull*(1+.46f*s)+marketLoad*(.051f-.025f*s)+.033f*s*pendulum;
                    foot.z-=.068f*loadPull+s*.048f*pendulum;
                }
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
                Vector3 bend=Vector3.ProjectOnPlane(new Vector3(s*(.36f*impact+.11f*settle),0,1),axis).normalized;
                Vector3 knee=(hip+foot)*.5f+bend*Mathf.Sqrt(Mathf.Max(0,.405f*.405f-axis.sqrMagnitude*.25f));
                Span(legs[i],hip,knee,.117f);
                Span(shins[i],knee,foot,.098f);
                DressLeg(i,hip,knee,foot);
                boots[i].localPosition=foot;
                // The leading boot dorsiflexes slightly before heel contact.
                float heel=steady*kneeLift*Mathf.SmoothStep(0,1,(recovery-.53f)/.29f);
                boots[i].localRotation=Quaternion.FromToRotation(Vector3.up,normal)*Quaternion.Euler(rock-3*heel+(17-19*recovery+fast*(24-30*recovery))*kneeLift+
                    (grounded?0:(19*legHang+18*trail+15*jump+9*follow+12*recoil)*(1-.8f*lowerBoots)+9*bootLag-(21+29*i)*drive),s*(5-2.5f*steady*walk+13*impact+idle*(10-9*s))+drive*26,0);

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
                Vector3 shoulder=new((.174f-.011f*draw-.028f*windup-.012f*catchFold)*s-.069f*tuck+.073f*inside,.494f+.026f*hang+.019f*reach+.013f*tug-.027f*tuck,
                    .052f*reach+.062f*clear+.05f*draw+.02f*windup+.07f*inside);
                shoulder+=new Vector3(.014f*snatch*i,-.013f*launchKick+.012f*loadPull,
                    -.022f*launchKick+.034f*loadPull+.062f*tuck);
                // Relax the shoulder seam and cuff at rest. Keep the airborne grip at full extension.
                float relaxed=idle*(1-reach);
                shoulder.y+=.041f*relaxed;
                // Round the shoulder girdle inside the guides as the second line straightens.
                shoulder.x-=s*.022f*loadedShoulder;
                shoulder.z+=loadedShoulder*(.059f-.026f*draw+.014f*i);
                if(loadedShoulder>.001f)
                {
                    float receiverTime=game.Progress*game.HoldSeconds;
                    float rollIn=i==0 ? Pulse(receiverTime-.237f,.134f,.25f)
                        : marketRide ? Pulse(receiverTime-.113f,.088f,.202f) : 0;
                    shoulder.z+=loadedShoulder*rollIn*(i==0?.022f:.004f);
                    shoulder.x-=s*.01f*rollIn*loadedShoulder+i*.035f*leanIn;
                }
                float spread=6+(5f+1.7f*s)*idle+2*kneeLift+22*hang+40*fall+22*jump+54*impact
                    +12*recoil+(27+8*s)*balance-10*brace+4*draw-12*catchFold-34*windup;
                float angle=(27+1.5f*s)*idle+13*fast+(16+12*fast)*swing-(36+17*s)*hang+8*s*sway-38*impact
                    +12*recoil-(6+19*s)*balance-24*brace-4*draw-13*windup-15*catchFold;
                angle+=5*launchKick-7*loadPull+marketLoad*(12-5*s)+7*s*pendulum;
                spread-=4*loadPull+marketLoad*(6+3*s);
                float forward=(Mathf.Clamp(bearing-twist,-48,48)-8*catchFold)*reach;
                // Drop the elbow below the rising cable and open the wrist. The harness
                // and the physical flight path are independent of the pose.
                forward+=9*snatch*i;
                float raised=Mathf.Lerp(angle,-82-elevation-lean-12*catchFold,reach);
                raised+=23*snatch*i;
                Quaternion arm=Quaternion.Euler(raised,forward,s*Mathf.Lerp(spread,4,reach));
                Vector3 elbow=shoulder+arm*Vector3.down*.307f;
                // On stride reversal the wrist finishes its swing just after the shoulder.
                float delay=steady*s*shift*(3+3*fast);
                float bent=Mathf.Lerp(angle+delay-(52+1.5f*s)*relaxed-11*marketLoad-12-11*walk-34*fast-34*hang-12*impact,-100-elevation-lean,reach);
                Quaternion forearm=Quaternion.Euler(bent,forward,s*Mathf.Lerp(spread*.76f,2,reach));
                Vector3 wrist=elbow+forearm*Vector3.down*.273f;
                Span(upper[i],shoulder,elbow,.118f);
                Span(lower[i],elbow,wrist,.102f);
                DressArm(i,shoulder,elbow,wrist,arm,forearm);
                hands[i].localPosition=wrist;
                hands[i].localRotation=forearm*Quaternion.Euler(180,s*(57-26*hang),s*4);
            }
            bag.localPosition=new(0,.386f+.55f*beltLift+.009f*gait*gait-.018f*clothKick,-.153f);
            bag.localRotation=Quaternion.Euler(3*launchKick-2*loadPull-4*hang-5*recoil,0,.65f*shift+2*sway+3*bank);
            Drape();
            CatchWind(dt);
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

        void CatchWind(float dt)
        {
            float lift=Mathf.Clamp01(.31f*speed+.29f*run+.88f*hang+.48f*fall);
            float wind=Mathf.Sin(2.75f*clock)+.35f*Mathf.Sin(5.1f*clock);
            float pitch=-3+lift*43+2.5f*wind+5*drive-8*clothKick+
                stride*(4+4*run)*Mathf.Sin(phase*2-1.25f)+9*launchKick-6*loadPull;
            float side=3.4f*wind+21*turn+7*stride*Mathf.Sin(phase-.83f)+5*bank;
            float mix=resetCloth?1:1-Mathf.Exp(-dt*10.6f);
            tailPitch=Mathf.Lerp(tailPitch,pitch,mix);
            tailYaw=Mathf.Lerp(tailYaw,side,mix);
            ponytail.localRotation=Quaternion.Euler(tailPitch,tailYaw,-.47f*tailYaw);
            resetCloth=false;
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
            if(neck) Destroy(neck);
            if(collar) Destroy(collar);
            if(lining) Destroy(lining);
            if(tiedHair) Destroy(tiedHair);
            if(portrait) Destroy(portrait);
            if(jacket) Destroy(jacket);
            if(hoodRoll) Destroy(hoodRoll);
            if(hood) Destroy(hood);
            if(round) Destroy(round);
            if(roll) Destroy(roll);
            if(pocket) Destroy(pocket);
            if(sleeve) Destroy(sleeve);
            foreach(var m in trouser) if(m) Destroy(m);
            foreach(var m in sleeves) if(m) Destroy(m);
            if(coat) Destroy(coat);
            if(outer) Destroy(outer);
            if(backCloth) Destroy(backCloth);
            if(hoodCloth) Destroy(hoodCloth);
            if(backMap) Destroy(backMap);
            if(hoodMap) Destroy(hoodMap);
            if(panels) Destroy(panels);
            if(skinMap) Destroy(skinMap);
            if(lipMap) Destroy(lipMap);
            if(eyeMap) Destroy(eyeMap);
            if(sleeveMap) Destroy(sleeveMap);
            if(sleeveCloth) Destroy(sleeveCloth);
            if(weathering) Destroy(weathering);
            foreach(var m in cloth) if(m) Destroy(m);
        }
    }
}
