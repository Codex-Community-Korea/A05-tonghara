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
        readonly Transform[] shins=new Transform[2], boots=new Transform[2], tails=new Transform[2];
        readonly Vector3[] directions=new Vector3[N+1];
        float yaw, turn, hang, jump;
        bool resetCloth=true;
        Transform root, body, head, ribbon;
        readonly Transform[] upper = new Transform[2], lower = new Transform[2],
            hands = new Transform[2], legs = new Transform[2];
        readonly Material[] cloth = new Material[11];
        const int Shell=0, Seam=1, Ink=2, Red=3, Hem=4, Steel=5, N=24;
        const int Canvas=7, Leather=8, Binding=9, Patch=10;
        Mesh round, roll, silk, pocket;
        Texture2D weathering;
        Transform bag;
        readonly Vector3[] strip = new Vector3[(N+1)*4];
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
                new(215,209,185,255), new(146,144,119,255), new(21,26,32,255),
                new(221,32,38,255), new(148,22,32,255), new(67,82,91,255), new(255,127,20,255),
                new(82,90,68,255), new(101,65,45,255), new(55,53,43,255), new(181,151,105,255)
            };
            weathering=MakeFabric();
            for (int i=0; i<cloth.Length; i++)
            {
                var m = cloth[i] = new Material(shader) { color = palette[i] };
                m.SetFloat("_Glossiness", i==Steel ? .42f : i==Leather ? .26f : .11f);
                if(i!=Steel && i!=6) m.mainTexture=weathering;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", m.color * (i==6 ? 1.6f : i==Red ? .26f : .095f));
            }
            round = Lathe(false);
            roll = Lathe(true);
            pocket=Lathe(true,true);
            root = Node(game.Hand.parent, "Traveller");
            body = Node(root, "Coat");
            game.Retried+=ResetPose;
            Part(body,"Coat",Shell,new(0,.302f,0),new(.424f,.599f,.274f),true);
            Part(body,"Yoke",Seam,new(0,.49f,0),new(.484f,.204f,.305f),true);
            Part(body,"Waist",Leather,new(0,.112f,0),new(.44f,.056f,.309f),true);
            Part(body,"Folded hood",Seam,new(0,.562f,-.042f),new(.431f,.153f,.346f));
            Part(body,"Wrap",Red,new(0,.612f,0),new(.384f,.13f,.33f),true);
            Part(body,"Fold",Red,new(0,.654f,-.013f),new(.351f,.092f,.328f),true).localRotation=Quaternion.Euler(0,0,-9);
            Part(body,"Scarf knot",Red,new(-.156f,.618f,-.127f),new(.141f,.119f,.134f),true);
            Part(body,"Storm placket",Seam,new(.018f,.322f,.137f),new(.046f,.431f,.022f),true);
            head=Node(body,"Head");
            head.localPosition=new(0,.646f,0);
            Part(head,"Mask",Steel,new(0,.097f,.036f),new(.228f,.246f,.212f));
            Part(head,"Visor",Ink,new(0,.131f,.077f),new(.244f,.088f,.16f),true);
            Part(head,"Hair",Ink,new(0,.148f,-.02f),new(.288f,.316f,.281f));
            for(int j=0;j<13;j++)
            {
                float a=(j-6)*.278f;
                Part(head,"Lock",Ink,new(.126f*Mathf.Sin(a),.12f+.013f*Mathf.Sin(j*4),-.022f-.116f*Mathf.Cos(a)),
                    new(.055f,.235f,.063f)).localRotation=Quaternion.Euler(-9,0,9+6*Mathf.Cos(j));
            }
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
                tails[i]=Node(body,"Split hem");
                tails[i].localPosition=new(.105f*side,.103f,0);
                Part(tails[i],"Anorak skirt",Shell,new(0,-.134f,0),new(.251f,.33f,.35f),true);
                Part(tails[i],"Muddy hem",Seam,new(0,-.252f,0),new(.235f,.085f,.317f),true);
                if(i==0)
                    Part(tails[i],"Mended tear",Patch,new(-.013f,-.176f,-.166f),new(.099f,.072f,.014f),true)
                        .localRotation=Quaternion.Euler(0,0,13);
                legs[i]=Part(root,"Thigh",Ink,default,Vector3.one,true);
                shins[i]=Part(root,"Shin",Ink,default,Vector3.one,true);
                boots[i]=Node(root,"Boot");
                Part(boots[i],"Leather",Leather,new(0,0,.038f),new(.147f,.153f,.265f),true);
                Part(boots[i],"Sole",Steel,new(0,-.075f,.04f),new(.15f,.036f,.27f),true);
                Part(boots[i],"Gaiter",Canvas,new(0,.083f,0),new(.145f,.098f,.148f),true);
                upper[i]=Part(body,"Shoulder",Shell,default,Vector3.one,true);
                lower[i] = Part(body,"Sleeve",Shell,default,Vector3.one,true);
                // Sleeve coordinates run from -.5 at the elbow to +.5 at the wrist.
                Band(lower[i],Seam,-.255f,1.023f,.28f);
                if(i==1) Band(lower[i],Patch,-.155f,1.035f,.062f);
                Band(lower[i],Seam,.24f,1.014f,.032f);
                Band(lower[i],Ink,.39f,.98f,.19f);
                Band(lower[i],Leather,.36f,1.002f,.063f);
                hands[i] = Node(body,"Glove");
                Part(hands[i],"Palm",Ink,new(0,.045f,0),new(.117f,.157f,.096f));
                Part(hands[i],"Back plate",Steel,new(0,.056f,-.038f),new(.084f,.084f,.025f),true);
                Part(hands[i],"Thumb",Ink,new(-side*.053f,.066f,.017f),new(.052f,.097f,.065f))
                    .localRotation = Quaternion.Euler(18,0,side*23);
                for (int j=0;j<4;j++)
                    Part(hands[i],"Finger",Ink,new(side*(j-1.5f)*.026f,.112f-j*.004f,.018f),
                        new(.028f,.076f,.062f),true).localRotation = Quaternion.Euler(35,0,0);
            }
            BuildScarf();
            Pose(0);
        }

        // All equipment is attached to the chest. Cable sockets stay on the rigid harness.
        void BuildPack(Transform harness)
        {
            bag=Node(harness,"Trail pack");
            bag.localPosition=new(0,.281f,-.218f);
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
            Pouch("Signal",6,new(0,.074f,-.154f),new(.092f,.021f,.012f));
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
        static Texture2D MakeFabric()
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
                float dirt=edge*(.09f+.36f*wear)+.18f*Mathf.Max(0,.61f-grit);
                float light=.95f+.12f*(wear-.5f)+.075f*((float)random.NextDouble()-.5f);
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

        static Mesh Lathe(bool padded,bool squared=false)
        {
            const int sides=16, rings=10;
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
                    v[p]=new Vector3(radius*x,y,radius*z)*.5f;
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

        void BuildScarf()
        {
            ribbon=Node(root,"Scarf");
            silk=new Mesh { name="Double sided scarf" };
            silk.MarkDynamic();
            silk.vertices=strip;
            var uv=new Vector2[strip.Length];
            for(int i=0;i<=N;i++)
            {
                uv[4*i]=uv[4*i+2]=new(0,i/(float)N);
                uv[4*i+1]=uv[4*i+3]=new(1,i/(float)N);
            }
            silk.uv=uv;
            silk.subMeshCount=2;
            var fabric=new System.Collections.Generic.List<int>();
            var stitch=new System.Collections.Generic.List<int>();
            for(int i=0;i<N;i++)
            {
                var dst = i==N-3 || i==N-5 ? stitch : fabric;
                int p=4*i;
                dst.AddRange(new[]{p,p+4,p+1,p+1,p+4,p+5,p+2,p+3,p+6,p+3,p+7,p+6});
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
            phase=Mathf.Repeat(phase+dt*walk*11,Mathf.PI*2);
            float gait=Mathf.Sin(phase)*walk;
            float shift=-Mathf.Cos(phase)*walk;
            float sway=Mathf.Sin(clock*3.7f)*hang;
            float lean=9*walk+24*hang+31*impact-6*fall;
            body.localPosition=new(.048f*shift+.019f*sway,.865f-.045f*gait*gait-.217f*impact+
                .005f*Mathf.Sin(2*clock)+.048f*hang,-.084f*impact);
            body.localRotation=Quaternion.Euler(lean,-13*gait+4*sway,
                -7*turn-5*shift+4*sway);
            head.localRotation=Quaternion.Euler(-7*walk-20*hang-17*impact,15*turn,2*shift);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float swing=s*gait;
                float kneeLift=Mathf.Max(0,s*Mathf.Cos(phase))*walk;
                float trail=hang*(.5f+.34f*s+.16f*s*sway);
                Vector3 hip=body.localPosition+new Vector3(.103f*s,0,0);
                float stance=.116f+.079f*hang+.068f*fall+.115f*impact;
                float airLift=grounded?0:.18f*jump+.101f*hang+.16f*trail+.061f*fall;
                Vector3 foot=new(stance*s+.045f*sway,
                    .093f+.19f*kneeLift+airLift,
                    .305f*swing-.235f*hang-.21f*trail+.154f*s*jump+.12f*s*fall+.076f*s*impact);
                foot=hip+Vector3.ClampMagnitude(foot-hip,.809f);
                Vector3 axis=foot-hip;
                Vector3 bend=Vector3.ProjectOnPlane(new Vector3(.36f*s*impact,0,1),axis).normalized;
                Vector3 knee=(hip+foot)*.5f+bend*Mathf.Sqrt(Mathf.Max(0,.405f*.405f-axis.sqrMagnitude*.25f));
                Span(legs[i],hip,knee,.151f);
                Span(shins[i],knee,foot,.133f);
                boots[i].localPosition=foot;
                boots[i].localRotation=Quaternion.Euler(29*kneeLift+(grounded?0:24*hang+14*trail+15*jump),s*(5+13*impact),0);

                // Panels trail the thigh, fan out under load, then settle after the torso.
                float drag=1-Mathf.Exp(-dt*12);
                float ripple=Mathf.Sin(clock*7+s)*(.9f+4*speed+4*hang);
                float pitch=7*speed-24*swing+17*hang+8*trail+10*fall-lean*.78f+14*clothKick+ripple;
                float flare=4+5*kneeLift+13*hang+9*fall+21*clothKick;
                hemPitch[i]=Mathf.Lerp(hemPitch[i],pitch,drag);
                hemFlare[i]=Mathf.Lerp(hemFlare[i],flare,drag);
                tails[i].localRotation=Quaternion.Euler(hemPitch[i],s*6*hang,s*hemFlare[i]);

                // Solve in chest space. Neither shoulder follows a world-space cable target.
                Vector3 shoulder=new(.214f*s,.49f,0);
                float spread=11+6*kneeLift+32*hang+48*fall+22*jump+54*impact;
                float angle=42*swing+9*hang+7*s*sway-38*impact;
                Quaternion arm=Quaternion.Euler(angle,0,s*spread);
                Vector3 elbow=shoulder+arm*Vector3.down*.298f;
                Quaternion forearm=Quaternion.Euler(angle-18-33*walk-12*impact,0,s*spread*.76f);
                Vector3 wrist=elbow+forearm*Vector3.down*.258f;
                Span(upper[i],shoulder,elbow,.15f);
                Span(lower[i],elbow,wrist,.127f);
                hands[i].localPosition=wrist;
                hands[i].localRotation=forearm*Quaternion.Euler(180,0,0);
            }
            bag.localPosition=new(0,.281f+.009f*gait*gait-.018f*clothKick,-.218f);
            bag.localRotation=Quaternion.Euler(-4*hang,0,3*shift+2*sway);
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
                    -.81f+.81f*wind+bounce+.42f*impact-.48f*clothKick+
                    flutter*Mathf.Cos(7*clock-10*u)*scarfMotion,
                    -.39f-.87f*wind));
                // World-space direction lags the turn, with a faster response at the knot.
                Vector3 dir=Vector3.Lerp(directions[i],goal,resetCloth?1:1-Mathf.Exp(-dt*(24-19*u)));
                Vector3 local=root.InverseTransformDirection(dir);
                local.z=Mathf.Min(local.z,-.29f);
                local.x=Mathf.Min(local.x,-.12f);
                directions[i]=root.TransformDirection(local);
                if(i>0) p+=directions[i].normalized*(1.31f/N);
                Vector3 edge=Vector3.Cross(local,new Vector3(1,.3f*wave,-.22f)).normalized*(.083f-.018f*u);
                Vector3 centre=root.InverseTransformPoint(p);
                if(i==N) centre+=root.InverseTransformDirection(directions[i]).normalized*.025f;
                strip[4*i]=strip[4*i+2]=centre-edge;
                strip[4*i+1]=strip[4*i+3]=centre+edge;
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
            if(round) Destroy(round);
            if(roll) Destroy(roll);
            if(silk) Destroy(silk);
            if(pocket) Destroy(pocket);
            if(weathering) Destroy(weathering);
            foreach(var m in cloth) if(m) Destroy(m);
        }
    }
}
