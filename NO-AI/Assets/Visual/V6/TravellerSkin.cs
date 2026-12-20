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
        readonly Material[] cloth = new Material[7];
        const int White=0, Seam=1, Ink=2, Red=3, Hem=4, Steel=5, N=24;
        Mesh round, roll, silk;
        readonly Vector3[] strip = new Vector3[(N+1)*4];
        float phase, speed, fall, stride, clock, impact;
        bool airborne;

        void Start()
        {
            game = GetComponentInParent<DroneCrossing>();
            if (!game || !game.Hand || !game.Hand.parent) return;
            Shader shader = Shader.Find("Standard");
            if (!shader) return;
            Color32[] palette = {
                new(244,245,237,255), new(169,187,194,255), new(21,26,32,255),
                new(203,28,45,255), new(157,18,34,255), new(67,82,91,255), new(255,127,20,255)
            };
            for (int i=0; i<cloth.Length; i++)
            {
                var m = cloth[i] = new Material(shader) { color = palette[i] };
                m.SetFloat("_Glossiness", i==Steel ? .55f : .19f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", m.color * (i==6 ? 1.6f : i==Red ? .26f : .095f));
            }
            round = Lathe(false);
            roll = Lathe(true);
            root = Node(game.Hand.parent, "Traveller");
            body = Node(root, "Coat");
            game.Retried+=ResetPose;
            Part(body,"Coat",White,new(0,.302f,0),new(.424f,.599f,.274f),true);
            Part(body,"Yoke",White,new(0,.49f,0),new(.484f,.204f,.305f),true);
            Part(body,"Waist",Ink,new(0,.112f,0),new(.44f,.056f,.309f),true);
            Part(body,"Collar",White,new(0,.562f,-.042f),new(.431f,.153f,.346f));
            Part(body,"Wrap",Red,new(0,.612f,0),new(.384f,.13f,.33f),true);
            Part(body,"Fold",Red,new(0,.654f,-.013f),new(.351f,.092f,.328f),true).localRotation=Quaternion.Euler(0,0,-9);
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
            Part(pack,"Receiver",Ink,new(0,.313f,-.174f),new(.181f,.253f,.088f),true);
            Part(pack,"Housing",Steel,new(0,.315f,-.214f),new(.144f,.19f,.027f),true);
            Part(pack,"Signal",6,new(0,.341f,-.232f),new(.098f,.024f,.012f),true);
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
                tails[i]=Node(body,"Split hem");
                tails[i].localPosition=new(.105f*side,.103f,0);
                Part(tails[i],"Panel",White,new(0,-.206f,0),new(.257f,.474f,.347f),true);
                legs[i]=Part(root,"Thigh",Ink,default,Vector3.one,true);
                shins[i]=Part(root,"Shin",Ink,default,Vector3.one,true);
                boots[i]=Node(root,"Boot");
                Part(boots[i],"Leather",Ink,new(0,0,.038f),new(.147f,.153f,.265f),true);
                Part(boots[i],"Sole",Steel,new(0,-.075f,.04f),new(.15f,.036f,.27f),true);
                Part(boots[i],"Gaiter",Steel,new(0,.083f,0),new(.145f,.098f,.148f),true);
                upper[i]=Part(body,"Shoulder",White,default,Vector3.one,true);
                lower[i] = Part(body,"Sleeve",White,default,Vector3.one,true);
                // Sleeve coordinates run from -.5 at the elbow to +.5 at the wrist.
                Band(lower[i],Seam,-.23f,1.016f,.035f);
                Band(lower[i],Seam,.24f,1.014f,.032f);
                Band(lower[i],Ink,.39f,.98f,.19f);
                Band(lower[i],Red,.36f,1.002f,.044f);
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

        static Mesh Lathe(bool padded)
        {
            const int sides=16, rings=10;
            var v = new Vector3[sides*(rings+1)];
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
                    v[p]=new Vector3(radius*Mathf.Cos(angle),y,radius*Mathf.Sin(angle))*.5f;
                    if(r==rings) continue;
                    indices[k++]=p; indices[k++]=p+sides; indices[k++]=q;
                    indices[k++]=q; indices[k++]=p+sides; indices[k++]=q+sides;
                }
            }
            var mesh = new Mesh { name="Traveller tailoring", vertices=v, triangles=indices };
            mesh.RecalculateNormals();
            return mesh;
        }

        void BuildScarf()
        {
            ribbon=Node(root,"Scarf");
            silk=new Mesh { name="Double sided scarf" };
            silk.MarkDynamic();
            silk.vertices=strip;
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
            if(airborne && grounded) impact=Mathf.Max(fall,.28f);
            else impact*=Mathf.Exp(-9*dt);
            airborne=!grounded;
            clock+=dt;
            speed=Mathf.Lerp(speed,Mathf.Clamp01(planar/4),blend);
            hang=Mathf.Lerp(hang,held?1:0,blend);
            jump=Mathf.Lerp(jump,!grounded&&!held?Mathf.Clamp01(v.y/5):0,blend);
            fall=Mathf.Lerp(fall,!grounded&&!held?Mathf.Clamp01(-v.y/6):0,blend);
            stride=Mathf.Lerp(stride,grounded?Mathf.Clamp01(planar/4):0,blend);
            phase=Mathf.Repeat(phase+dt*stride*11,Mathf.PI*2);
            float gait=Mathf.Sin(phase)*stride;
            body.localPosition=new(.024f*gait,.865f-.046f*gait*gait-.147f*impact+
                .005f*Mathf.Sin(2*clock)+.043f*hang,0);
            body.localRotation=Quaternion.Euler(11*stride+19*hang+22*impact-5*fall,
                -10*gait,-7*turn-3*gait);
            head.localRotation=Quaternion.Euler(-8*stride-15*hang,15*turn,0);
            for(int i=0;i<2;i++)
            {
                int s=2*i-1;
                float swing=s*gait;
                float kneeLift=Mathf.Max(0,s*Mathf.Cos(phase))*stride;
                Vector3 hip=body.localPosition+new Vector3(.103f*s,0,0);
                Vector3 foot=new(.119f*s,.093f+.221f*kneeLift+.18f*jump+.12f*hang+.061f*fall,
                    .305f*swing-.36f*hang+.154f*s*jump+.12f*s*fall);
                foot=hip+Vector3.ClampMagnitude(foot-hip,.809f);
                Vector3 axis=foot-hip;
                Vector3 bend=Vector3.ProjectOnPlane(Vector3.forward,axis).normalized;
                Vector3 knee=(hip+foot)*.5f+bend*Mathf.Sqrt(Mathf.Max(0,.405f*.405f-axis.sqrMagnitude*.25f));
                Span(legs[i],hip,knee,.151f);
                Span(shins[i],knee,foot,.133f);
                boots[i].localPosition=foot;
                boots[i].localRotation=Quaternion.Euler(31*kneeLift+26*hang+15*jump,s*5,0);
                tails[i].localRotation=Quaternion.Euler(10*speed-21*swing+18*hang+5*Mathf.Sin(clock*7+s),0,s*(6+4*fall));

                // Solve in chest space. Neither shoulder follows a world-space cable target.
                Vector3 shoulder=new(.214f*s,.49f,0);
                float spread=12+24*hang+43*fall+22*jump;
                float angle=39*swing+17*hang;
                Quaternion arm=Quaternion.Euler(angle,0,s*spread);
                Vector3 elbow=shoulder+arm*Vector3.down*.298f;
                Quaternion forearm=Quaternion.Euler(angle-19-45*stride-18*impact,0,s*spread*.76f);
                Vector3 wrist=elbow+forearm*Vector3.down*.258f;
                Span(upper[i],shoulder,elbow,.15f);
                Span(lower[i],elbow,wrist,.127f);
                hands[i].localPosition=wrist;
                hands[i].localRotation=forearm*Quaternion.Euler(180,0,0);
            }
            Wave(dt);
        }

        static void Span(Transform t,Vector3 a,Vector3 b,float width)
        {
            t.localPosition=(a+b)*.5f;
            t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            t.localScale=new(width,(b-a).magnitude+.054f,width);
        }

        void Wave(float dt)
        {
            Vector3 p=body.TransformPoint(new Vector3(-.124f,.63f,-.125f));
            float wind=Mathf.Clamp01(.78f*speed+.38f*hang+.56f*fall);
            for(int i=0;i<=N;i++)
            {
                float u=i/(float)N;
                float wave=Mathf.Sin(5*clock-8*u);
                Vector3 goal=root.TransformDirection(new Vector3(
                    -.64f+.23f*u+.22f*wave*scarfMotion+.32f*turn,
                    -.82f+.75f*wind+.17f*Mathf.Cos(7*clock-10*u)*scarfMotion,
                    -.39f-.87f*wind));
                // World-space direction lags the turn, with a faster response at the knot.
                Vector3 dir=Vector3.Lerp(directions[i],goal,resetCloth?1:1-Mathf.Exp(-dt*(24-19*u)));
                Vector3 local=root.InverseTransformDirection(dir);
                local.z=Mathf.Min(local.z,-.29f);
                local.x=Mathf.Min(local.x,-.12f);
                directions[i]=root.TransformDirection(local);
                if(i>0) p+=directions[i].normalized*(1.31f/N);
                Vector3 edge=Vector3.Cross(local,new Vector3(1,.3f*wave,-.22f)).normalized*(.071f-.017f*u);
                Vector3 centre=root.InverseTransformPoint(p);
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
            foreach(var m in cloth) if(m) Destroy(m);
        }
    }
}
