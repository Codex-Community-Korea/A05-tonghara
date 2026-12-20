using UnityEngine;
using State = Signa.DroneCrossing.LinkState;

namespace Signa.Visual
{
    [DisallowMultipleComponent]
    public sealed class TravellerSkin : MonoBehaviour
    {
        [SerializeField, Range(.5f, 1.3f)] float scarfMotion = 1f;
        DroneCrossing game;
        Camera view;
        Transform root, body, head, ribbon;
        readonly Transform[] upper = new Transform[2], lower = new Transform[2],
            hands = new Transform[2], legs = new Transform[2];
        readonly Material[] cloth = new Material[6];
        const int White=0, Seam=1, Ink=2, Red=3, Hem=4, Steel=5, N=24;
        Mesh round, roll, silk;
        readonly Vector3[] strip = new Vector3[(N+1)*4];
        float phase, speed, lateral, fall, lift, reach, stride, clock, impact;
        bool airborne;

        void Start()
        {
            game = GetComponentInParent<DroneCrossing>();
            view = Camera.main;
            if (!game || !game.Hand || !game.Hand.parent || !view) return;
            Shader shader = Shader.Find("Standard");
            if (!shader) return;
            Color32[] palette = {
                new(244,245,237,255), new(169,187,194,255), new(38,49,60,255),
                new(203,28,45,255), new(255,131,105,255), new(86,109,120,255)
            };
            for (int i=0; i<cloth.Length; i++)
            {
                var m = cloth[i] = new Material(shader) { color = palette[i] };
                m.SetFloat("_Glossiness", i==Steel ? .55f : .19f);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", m.color * (i==Red ? .26f : .095f));
            }
            round = Lathe(false);
            roll = Lathe(true);
            root = Node(game.Hand.parent, "Traveller");
            body = Node(root, "Coat");
            Part(body, "Parka", White, new(0,1.13f,0), new(.46f,.66f,.31f), true);
            Part(body, "Flared skirt", White, new(0,.81f,0), new(.53f,.41f,.36f), true);
            Part(body, "Storm flap", Seam, new(0,1.28f,-.05f), new(.49f,.19f,.27f), true);
            Part(body, "Wrap", Red, new(0,1.46f,0), new(.4f,.15f,.36f), true);
            Part(body, "Fold", Red, new(0,1.51f,0), new(.37f,.11f,.35f), true).localRotation = Quaternion.Euler(0,0,9);
            head = Part(body, "Hood", White, new(0,1.66f,0), new(.36f,.39f,.37f));
            Part(body, "Hood lining", Ink, new(0,1.65f,.105f), new(.276f,.29f,.21f));
            for (int i=0; i<2; i++)
            {
                int side = 2*i-1;
                legs[i] = Node(body, "Leg");
                legs[i].localPosition = new(side*.116f,.84f,0);
                Part(legs[i],"Trouser",Ink,new(0,-.36f,0),new(.166f,.78f,.19f),true);
                Part(legs[i],"Boot",Steel,new(0,-.74f,.04f),new(.17f,.20f,.29f),true);
                upper[i] = Part(body,"Shoulder",White,default,Vector3.one,true);
                lower[i] = Part(root,"Sleeve",White,default,Vector3.one,true);
                // Sleeve coordinates run from -.5 at the elbow to +.5 at the wrist.
                Band(lower[i],Seam,-.23f,1.016f,.035f);
                Band(lower[i],Seam,.24f,1.014f,.032f);
                Band(lower[i],Ink,.39f,.98f,.19f);
                Band(lower[i],Red,.36f,1.002f,.044f);
                hands[i] = Node(root,"Glove");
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
            if(!game || !game.Hand || !view) { root.gameObject.SetActive(false); return; }
            Pose(Time.deltaTime);
        }

        void Pose(float dt)
        {
            bool close=(view.transform.position-root.position-Vector3.up*1.1f).sqrMagnitude<2.56f;
            if(body.gameObject.activeSelf==close) body.gameObject.SetActive(!close);
            Vector3 v=root.InverseTransformDirection(game.Velocity);
            bool held=game.State is State.Linked or State.FinalLinked or State.Recalled;
            bool ground=!held && game.IsGrounded;
            bool reset=game.State==State.Ready && v==Vector3.zero;
            float blend=reset ? 1 : 1-Mathf.Exp(-12*dt);
            if(airborne && ground) impact=fall;
            airborne=!ground;
            impact=reset ? 0 : impact*Mathf.Exp(-10*dt);
            clock+=dt;
            speed=Mathf.Lerp(speed,Mathf.Clamp01(new Vector2(v.x,v.z).magnitude/4),blend);
            lateral=Mathf.Lerp(lateral,Mathf.Clamp(v.x/4,-1,1),blend);
            fall=Mathf.Lerp(fall,ground || held ? 0 : Mathf.Clamp01(-v.y/7),blend);
            lift=Mathf.Lerp(lift,ground || held ? 0 : Mathf.Clamp01(v.y/5),blend);
            reach=Mathf.Lerp(reach,held ? 1 : 0,blend);
            stride=Mathf.Lerp(stride,ground ? speed : 0,blend);
            phase+=dt*10*speed;
            float bob=.009f*Mathf.Sin(clock*2.3f)-.055f*impact+.015f*stride*Mathf.Cos(phase*2);
            body.localPosition=Vector3.up*bob;
            head.localRotation=Quaternion.Euler(8*fall,10*lateral,0);
            for(int i=0;i<2;i++)
            {
                int s=i*2-1;
                float swing=s*stride*Mathf.Sin(phase);
                legs[i].localRotation=Quaternion.Euler(24*swing+12*reach-16*lift*s,0,s*5*fall);
                Vector3 shoulder=new(.205f*s,1.34f,0);
                Vector3 elbow=new(s*(.31f+.08f*fall),.79f+bob+.08f*lift,-.20f-.05f*swing);
                Vector3 wrist=new(s*(.38f+.09f*fall)-.033f*lateral,
                    .814f+bob+.068f*swing+.18f*fall+.095f*lift,.093f+.105f*swing);
                if(i==1)
                {
                    wrist=Vector3.Lerp(wrist,root.InverseTransformPoint(game.Hand.position)+new Vector3(.13f,-.114f,.006f),reach);
                    elbow=Vector3.Lerp(elbow,new(.38f,.916f,-.132f),reach);
                }
                else wrist.y+=.072f*reach;
                // Continue the near sleeves below the frame so no detached elbow is visible.
                if(close) elbow=new Vector3(s*(.293f+.033f*fall),.55f,-.319f);
                Span(upper[i],shoulder,elbow-Vector3.up*bob,.182f);
                Span(lower[i],elbow,wrist,.155f);
                hands[i].localPosition=wrist;
                hands[i].localRotation=Quaternion.Euler(42-30*reach*i,0,s*(12+21*reach*i));
            }
            Wave(close,bob);
        }

        static void Span(Transform t,Vector3 a,Vector3 b,float width)
        {
            t.localPosition=(a+b)*.5f;
            t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);
            t.localScale=new(width,(b-a).magnitude+.054f,width);
        }

        void Wave(bool close,float bob)
        {
            float wind=.34f*speed+.51f*fall+.15f*reach;
            Vector3 start=close ? new(-.22f,.51f,-.29f) : new(-.13f,1.49f,-.135f);
            for(int i=0;i<=N;i++)
            {
                float u=i/(float)N;
                float wave=Mathf.Sin(5*clock+phase*.28f-8*u);
                float drift=scarfMotion*u*(.034f+.048f*wind);
                Vector3 p=start+new Vector3(-.292f*u-.055f*lateral*u+drift*wave,
                    bob+u*(close ? .43f+.29f*wind : -.58f+.57f*wind)+drift*Mathf.Cos(clock*6-7*u),
                    u*(close ? .063f : -.45f)+.035f*wave*u);
                Vector3 edge=new Vector3(.054f*(1-.29f*u),close ? .029f : -.018f,.027f*wave);
                strip[4*i]=strip[4*i+2]=p-edge;
                strip[4*i+1]=strip[4*i+3]=p+edge;
            }
            silk.vertices=strip;
            silk.RecalculateNormals();
            silk.RecalculateBounds();
        }

        void OnDisable() { if(root) root.gameObject.SetActive(false); }
        void OnEnable() { if(root) root.gameObject.SetActive(true); }
        void OnDestroy()
        {
            if(root) Destroy(root.gameObject);
            if(round) Destroy(round);
            if(roll) Destroy(roll);
            if(silk) Destroy(silk);
            foreach(var m in cloth) if(m) Destroy(m);
        }
    }
}
