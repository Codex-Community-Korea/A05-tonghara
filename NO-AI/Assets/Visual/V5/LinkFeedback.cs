using UnityEngine;
using State = Signa.DroneCrossing.LinkState;

namespace Signa.Visual
{
    [DefaultExecutionOrder(850), DisallowMultipleComponent]
    public sealed class LinkFeedback : MonoBehaviour
    {
        [SerializeField] Vector3 fallbackHarness = new Vector3(.242f, .99f, -.176f);
        [SerializeField] Vector3 fallbackPort = new Vector3(.24f, 1.6f, .42f);
        DroneCrossing game;
        GrayboxRoute route;
        Transform portAnchor;
        readonly Transform[] straps = new Transform[2], ports = new Transform[2];
        readonly CablePair cables = new CablePair();
        MeshRenderer display;
        Material skin;
        Mesh mesh;
        State state;
        float age, launchOffset;
        bool sampled;
        bool catchCue;
        AudioClip latch;
        AudioSource deferred;
        readonly System.Collections.Generic.List<AudioSource> channels = new System.Collections.Generic.List<AudioSource>(24);
        bool struck;
        bool activeShot;
        int retry;

        void Start()
        {
            game = GetComponentInParent<DroneCrossing>();
            if (!game) return;
            route = game.GetComponent<GrayboxRoute>();
            var shader = Resources.Load<Shader>("SignaV5Tether");
            if (!shader || !shader.isSupported)
            {
                Debug.LogWarning("LinkFeedback requires Resources/SignaV5Tether.", this);
                return;
            }
            skin = new Material(shader);
            mesh = new Mesh { name = "Twin spools" };
            mesh.MarkDynamic();
            mesh.vertices = cables.vertices;
            mesh.triangles = cables.triangles;
            var child = new GameObject("Harness cables");
            child.transform.SetParent(transform,false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            display = child.AddComponent<MeshRenderer>();
            display.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            display.receiveShadows = false;
            display.sharedMaterial = skin;
            display.enabled = false;
            latch = Resources.Load<AudioClip>("SignaV7/Latch");
            Subscribe();
        }

        void Subscribe()
        {
            game.StateChanged += Enter;
            SetVisualState(game.State, true);
            if (state == State.Linked) { sampled = true; deferred = null; struck = true; }
        }
        void OnEnable() { if (game && display) Subscribe(); }
        void OnDisable()
        {
            if (game) game.StateChanged -= Enter;
            if (display) display.enabled = false;
            sampled = false;
        }
        void OnDestroy()
        {
            if (display) Destroy(display.gameObject);
            if (mesh) Destroy(mesh);
            if (skin) Destroy(skin);
        }
        void Enter(State next) => SetVisualState(next, false);

        void SetVisualState(State next, bool initializing)
        {
            // Observe the gameplay transition only. No selection or reassignment here.
            catchCue = CablePair.IsCatch(state,next,false);
            // V7 on WorldArt assigns the latch clip in its earlier StateChanged
            // handler. Defer that exact channel in this same update, never add a voice.
            deferred = null;
            struck = false;
            if (next == State.Linked && latch && game.Progress == 0f && !initializing)
            {
                GetComponents(channels);
                foreach (var channel in channels)
                {
                    if (!channel || channel.clip != latch) continue;
                    channel.Stop();
                    deferred = channel;
                    break;
                }
            }
            activeShot = (next == State.Linked || next == State.FinalLinked) ||
                ((next == State.Released || next == State.Recalled) && sampled);
            state = next;
            launchOffset = age = 0;
            retry = 0;
            if (next == State.Linked || next == State.Ready) sampled = false;
            if (next == State.Ready)
            {
                portAnchor = ports[0] = ports[1] = null;
                display.enabled = false;
            }
        }

        static Transform FindSocket(Transform root, string label)
        {
            if (!root) return null;
            for (int i=0;i<root.childCount;i++)
            {
                var child = root.GetChild(i);
                if (child.name == label) return child;
                var found = FindSocket(child,label);
                if (found) return found;
            }
            return null;
        }

        void Resolve(Transform body)
        {
            // The first drone stays alive when the player catches the receiver.
            // Rebind both ends before the lookup throttle or any cable sampling.
            if (portAnchor != game.DroneAnchor)
            {
                portAnchor = game.DroneAnchor;
                ports[0] = ports[1] = null;
                retry = 0;
                sampled = false;
            }
            if (retry-- > 0) return;
            retry = 20;
            if (!straps[0]) straps[0] = FindSocket(body,"HarnessL");
            if (!straps[1]) straps[1] = FindSocket(body,"HarnessR");
            if (!ports[0]) ports[0] = FindSocket(portAnchor,"CablePortL");
            if (!ports[1]) ports[1] = FindSocket(portAnchor,"CablePortR");
        }

        void LateUpdate()
        {
            if (!display) return;
            if (!game || !game.Hand || !game.Hand.parent || !game.DroneAnchor ||
                !activeShot || state == State.Ready || CablePair.Finished(state,age))
            {
                display.enabled = false;
                return;
            }
            var body = game.Hand.parent;
            bool changed = portAnchor && portAnchor != game.DroneAnchor;
            // Released -> Linked already reset the launch clock in Enter.
            // Only an in-place anchor swap needs a new origin in LateUpdate.
            if (sampled && CablePair.IsCatch(state,state,changed))
            {
                catchCue = true;
                launchOffset = game.Progress*game.HoldSeconds;
                age = 0;
                struck = false;
            }
            Resolve(body);
            Vector3 right = body.right;
            if (straps[0] && straps[1])
            {
                var span = Vector3.ProjectOnPlane(straps[1].position-straps[0].position,Vector3.up);
                if (span.sqrMagnitude > .001f) right = span.normalized;
            }
            Vector3 back = Vector3.Cross(Vector3.up,right);
            bool final = state == State.FinalLinked ||
                (state == State.Linked && route && route.isActiveAndEnabled && route.IsFinalAttempt);
            bool reeling = state == State.Released || state == State.Recalled;
            bool linked = state == State.Linked;
            if (linked) age = sampled ? Mathf.Max(0, game.Progress*game.HoldSeconds-launchOffset) : 0;
            // First drawn frame always starts at the belt. Latch once for both hooks.
            if (linked && CablePair.Strike(ref struck,age))
            {
                if (deferred && deferred.clip == latch && deferred.isActiveAndEnabled)
                    deferred.Play();
                deferred = null;
            }
            for (int i=0;i<2;i++)
            {
                Vector3 side = right*(i==0?-1:1);
                // Follow V6's two belt clasps in harness space without moving either socket.
                Vector3 start = straps[i] && straps[i].parent ?
                    straps[i].parent.TransformPoint(new Vector3(i==0?-.242f:.242f,.11f,-.176f)) :
                    body.position + side*fallbackHarness.x + Vector3.up*fallbackHarness.y - back*fallbackHarness.z;
                Vector3 end = ports[i] ? ports[i].position :
                    game.DroneAnchor.position + side*fallbackPort.x + Vector3.up*fallbackPort.y - back*fallbackPort.z;
                if (!reeling)
                    cables.Shape(i,start,end,side,back,linked ? age : 1f);
                cables.Build(i,start,state,game.Progress,final,age,catchCue);
            }

            sampled = true;
            // WorldArt may move independently of the gameplay anchors.
            var inverse = display.transform.worldToLocalMatrix;
            for (int j=0;j<cables.vertices.Length;j++)
                cables.vertices[j] = inverse.MultiplyPoint3x4(cables.vertices[j]);
            mesh.vertices = cables.vertices;
            mesh.colors = cables.colors;
            mesh.RecalculateBounds();
            display.enabled = true;
            if (!linked) age += Time.deltaTime;
        }
    }

    internal sealed class CablePair
    {
        internal const int Steps=64, Sides=8, Count=(Steps+1)*Sides;
        internal const float Impact=.12f;
        internal static bool Strike(ref bool struck,float age)
        {
            if (struck || age < Impact-.00001f) return false;
            struck = true; return true;
        }
        internal static bool IsCatch(State previous, State current, bool newAnchor) =>
            current==State.Linked && (previous==State.Released || (previous==State.Linked && newAnchor));

        const int Parts=7, Extra=Parts*2*Sides;
        const float Release=.18f, Recall=.34f;
        internal readonly Vector3[] vertices = new Vector3[2*(Count+Extra)];
        internal readonly Color[] colors = new Color[2*(Count+Extra)];
        internal readonly int[] triangles = new int[2*(Steps+Parts)*Sides*6];
        readonly Vector3[,] path = new Vector3[2,Steps+1];
        readonly Vector3[] outward = new Vector3[2], bent = new Vector3[Steps+1];
        readonly float[] paid = new float[2], tension = new float[2];
        readonly Vector3[] lateral = new Vector3[2];
        readonly Vector2[] circle = new Vector2[Sides];
        static readonly Color Rubber = new Color(.045f,.061f,.073f);
        static readonly Color Amber = new Color(1,.42f,.055f);
        static readonly Color Core = new Color(1,.88f,.57f);

        internal CablePair()
        {
            int k=0;
            for (int j=0;j<Sides;j++)
            {
                float angle = 2*Mathf.PI*j/Sides;
                circle[j] = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                for (int i=0;i<2;i++)
                for (int s=0;s<Steps;s++)
                {
                    int a=i*Count+s*Sides, b=a+(j+1)%Sides;
                    a+=j;
                    triangles[k++]=a; triangles[k++]=b; triangles[k++]=a+Sides;
                    triangles[k++]=b; triangles[k++]=b+Sides; triangles[k++]=a+Sides;
                }
            }
            for(int q=0;q<Parts*2;q++)
            for(int n=0;n<Sides;n++)
            {
                int j=2*Count+q*2*Sides;
                int a=j+n,b=j+(n+1)%Sides;
                triangles[k++]=a; triangles[k++]=b; triangles[k++]=a+Sides;
                triangles[k++]=b; triangles[k++]=b+Sides; triangles[k++]=a+Sides;
            }
        }

        internal static bool Finished(State state,float age) =>
            (state==State.Released && age>=Release) || (state==State.Recalled && age>=Recall);

        internal void Shape(int i,Vector3 a,Vector3 b,Vector3 side,Vector3 back,float elapsed)
        {
            // Route behind the shoulders until the line has cleared the head.
            outward[i] = side*.19f + back*.115f;
            lateral[i]=side;

            float slack = 1-Mathf.SmoothStep(0,1,(elapsed-Impact)/.04f);
            float settle = -.028f*Band(elapsed,.167f,.038f);
            float clearance = Mathf.Clamp01(Vector3.Dot(b-a,Vector3.up)/.9f);
            Vector3 lead = a + (side*.075f + back*.145f + Vector3.up*.50f)*clearance;
            Vector3 high = Vector3.Lerp(a,b,.69f) + side*.025f + back*.025f;
            high += back*Mathf.Max(0,Vector3.Dot(a-high,back)-.085f)*clearance;
            // A skin still at the physics origin needs a short outboard bend.
            var guard = (side*.064f+back*.10f+Vector3.up*.107f)*(1-clearance);
            lead += guard;
            high += guard;
            // Long runs pull straight beyond the belt guide. Both physical
            // sockets stay fixed to their live transforms, including on transfer.
            float span = (b-a).magnitude;
            float taut = Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.94f,3.15f,span))*(1-slack);
            tension[i] = taut;
            lead = Vector3.Lerp(lead,Vector3.Lerp(a,b,.32f)+side*.041f+back*.052f,taut);
            high = Vector3.Lerp(high,Vector3.Lerp(a,b,.68f),taut);
            var bow = (side*.079f + back*.062f + Vector3.down*.03f)*slack
                + (side + back*.46f)*settle;
            for (int s=0;s<=Steps;s++)
            {
                float t=(float)s/Steps, u=1-t;
                path[i,s]=a*(u*u*u)+lead*(3*u*u*t)+high*(3*u*t*t)+b*(t*t*t)+bow*(4*t*u);
            }
            // Spend just the first 12 cm at the belt even if the receiver is metres away.
            float first=.125f/Mathf.Max(.72f,(path[i,1]-a).magnitude*Steps);
            paid[i]=Mathf.Lerp(first,1,Mathf.Clamp01(elapsed/Impact));
        }

        static float Band(float x,float center,float width) =>
            1-Mathf.SmoothStep(0,1,Mathf.Abs(x-center)/width);

        internal static float Signal(float t,State state,float p,bool final,float age)
        {
            if (state==State.Released) return Band(t,1,.145f);
            if (state==State.Recalled) return Band(t,1-age/Recall,.26f);
            if (final)
            {
                float focus = 1-(1-p)*(1-p);
                return Mathf.Max(Band(t,focus,.14f),Band(t,1,.055f+.12f*p)*p);
            }
            if (state==State.Linked && p>=DroneCrossing.WarningProgress)
            {
                float cycle = Mathf.Repeat(2*Mathf.InverseLerp(DroneCrossing.WarningProgress,1,p),1);
                float head=.24f+.76f*cycle;
                return Mathf.Max(Band(t,head,.09f),Band(t,head-.20f,.075f));
            }
            return Band(t,Mathf.Repeat(p*3/DroneCrossing.WarningProgress,1),.125f);
        }

        // Tapered metal housing, barrel, hook shank and opposed articulated jaws.
        void Part(int i,int id,Vector3 a,Vector3 b,float r,float r2,Color c,Color tip)
        {
            var dir=(b-a).normalized;
            if (dir.sqrMagnitude<.5f) dir=Vector3.up;
            var x=Vector3.Cross(dir,Mathf.Abs(dir.z)<.9f?Vector3.forward:Vector3.up).normalized;
            var y=Vector3.Cross(dir,x);
            for(int n=0;n<Sides;n++)
            {
                int v=2*Count+i*Extra+id*2*Sides+n;
                var ray=x*circle[n].x+y*circle[n].y;
                vertices[v]=a+ray*r;
                vertices[v+Sides]=b+ray*r2;
                float shade=.86f+.14f*ray.y+.10f*ray.x;
                colors[v]=c*shade;
                colors[v+Sides]=tip*shade;
            }
        }

        void Hardware(int i,float scale,float flash,float open)
        {
            var side=lateral[i];
            var a=bent[0];
            var tip=bent[Steps];
            var dir=(tip-bent[Steps-3]).normalized;
            if(dir.sqrMagnitude<.5f) dir=Vector3.up;
            var span=Vector3.ProjectOnPlane(side,dir).normalized;
            if(span.sqrMagnitude<.5f) span=Vector3.forward;
            var steel=new Color(.39f,.49f,.54f);
            var hot=Color.Lerp(Amber,Core,flash);
            var up=Vector3.up;
            var root=a-side*.052f;
            Part(i,0,root-up*.084f,a-up*.01f,.067f,.072f,Rubber,steel);
            Part(i,1,a-up*.01f,a+up*.024f,.067f,.051f,Rubber,Rubber);
            Part(i,2,a+up*.024f,a+up*.041f,.051f,.044f,hot,hot);
            var stem=tip-dir*(.092f*scale);
            Part(i,3,stem,tip+dir*(.022f*scale),.033f*scale,.018f*scale,steel,hot);
            Part(i,4,stem-dir*(.018f*scale),stem+dir*(.017f*scale),.047f*scale,.047f*scale,hot,hot);
            for(int j=0;j<2;j++)
            {
                var barb=tip+((j==0?-1:1)*span*(.038f+.038f*open)-dir*.061f)*scale;
                Part(i,5+j,tip,barb,.022f*scale,.006f*scale,hot,steel);
            }
        }

        internal void Build(int i,Vector3 waist,State state,float p,bool final,float age,bool transfer=false)
        {
            bool release=state==State.Released, recall=state==State.Recalled;
            bool linked=state==State.Linked;
            float reel=release?Mathf.Clamp01(age/Release):recall?Mathf.Clamp01(age/Recall):0;
            float fraction=paid[i]*(1-reel)*(1-reel);
            float since=age-Impact;
            bool flight=linked && since<-.00001f;
            float flash=linked && !flight ? 1-Mathf.SmoothStep(0,1,since/.112f) : 0;
            float wave=linked && !flight ? 1-Mathf.SmoothStep(0,1,since/.22f):0;
            float kick=release ? Band(reel,.23f,.23f)*Mathf.Min(1,paid[i]*2):0;
            Vector3 offset=waist-path[i,0];
            Vector3 normal=Vector3.right;
            for(int s=0;s<=Steps;s++)
            {
                float t=(float)s/Steps;
                float f=fraction*t*Steps;
                int j=Mathf.Min((int)f,Steps-1);
                bent[s]=Vector3.Lerp(path[i,j],path[i,j+1],f-j)+offset+outward[i]*(kick*t*t*.60f);
            }
            // Transport the cross section along the deflected wire, including its free end.
            for (int s=0;s<=Steps;s++)
            {
                float t=(float)s/Steps;
                var center=bent[s];
                Vector3 tangent=(bent[Mathf.Min(s+1,Steps)]-bent[Mathf.Max(0,s-1)]).normalized;
                if (tangent.sqrMagnitude<.5f) tangent=Vector3.up;
                if (Mathf.Abs(Vector3.Dot(normal,tangent))>.99f)
                    normal=Mathf.Abs(tangent.y)<.9f ? Vector3.up : Vector3.forward;
                var axis=Vector3.Cross(tangent,normal).normalized;
                normal=Vector3.Cross(axis,tangent);
                float light=Signal(t,state,p,final,age);
                if(flight) light=Band(t,1,.21f);
                else if(linked && wave>0)
                {
                    float front=1-Mathf.Clamp01(since/.18f);
                    float echo=Band(t,front,.135f)*wave;
                    if(p<DroneCrossing.WarningProgress || final)
                        light=Mathf.Lerp(light,echo,Mathf.Clamp01(wave*2));
                    light=Mathf.Max(light,flash*Band(t,1,transfer?.24f:.16f));
                }
                // A pair of small ferrules grows farther apart with the real span.
                // Keep them still and dim compared with the moving warning pulse.
                float mark = tension[i]*(Band(t,.328125f,.028f)+Band(t,.671875f,.028f));
                float collar=Band(t,.96875f,.03f);
                float sleeve=Mathf.Max(collar,Band(t,.03125f,.03f));
                float radius=(.017f+.003f*tension[i]+.006f*mark+.009f*sleeve+.017f*light+.029f*flash*collar)
                    *Mathf.Clamp01((1-reel)*5);
                for (int n=0;n<Sides;n++)
                {
                    int v=i*Count+s*Sides+n;
                    var radial=normal*circle[n].x+axis*circle[n].y;
                    vertices[v]=center+radial*radius;
                    Color baseColor=Rubber*(1+.45f*radial.y+.35f*radial.x);
                    baseColor = Color.Lerp(baseColor,new Color(.29f,.345f,.37f),sleeve*.88f);
                    baseColor = Color.Lerp(baseColor,new Color(.85f,.59f,.29f),mark*.72f);
                    var color=Color.Lerp(baseColor,Amber,light*1.85f);
                    colors[v]=Color.Lerp(color,Core,(light-.78f)*4);
                    colors[v].a=1;
                }
            }
            float length=(bent[Steps]-bent[0]).magnitude;
            Hardware(i,Mathf.Clamp01(length/.135f),flash,flight||release?1:flash);
        }
    }
}
