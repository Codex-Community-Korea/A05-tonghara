using UnityEngine;
using State = Signa.DroneCrossing.LinkState;

namespace Signa.Visual
{
    [DefaultExecutionOrder(850), DisallowMultipleComponent]
    public sealed class LinkFeedback : MonoBehaviour
    {
        [SerializeField] Vector3 fallbackHarness = new Vector3(.145f, 1.32f, -.225f);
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
        float age;
        bool sampled;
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
            Subscribe();
        }

        void Subscribe()
        {
            game.StateChanged += Enter;
            Enter(game.State);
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
        void Enter(State next)
        {
            state = next;
            age = 0;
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
                state == State.Ready || CablePair.Finished(state,age))
            {
                display.enabled = false;
                return;
            }
            var body = game.Hand.parent;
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
            for (int i=0;i<2;i++)
            {
                Vector3 side = right*(i==0?-1:1);
                Vector3 start = straps[i] ? straps[i].position :
                    body.position + side*fallbackHarness.x + Vector3.up*fallbackHarness.y - back*fallbackHarness.z;
                Vector3 end = ports[i] ? ports[i].position :
                    game.DroneAnchor.position + side*fallbackPort.x + Vector3.up*fallbackPort.y - back*fallbackPort.z;
                if (!reeling || !sampled)
                    cables.Shape(i,start,end,side,back,state==State.Linked ? game.Progress*game.HoldSeconds : 1f);
                cables.Build(i,end,state,game.Progress,final,age);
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
            age += Time.deltaTime;
        }
    }

    internal sealed class CablePair
    {
        internal const int Steps=64, Sides=8, Count=(Steps+1)*Sides;
        const float Release=.23f, Recall=.34f;
        internal readonly Vector3[] vertices = new Vector3[2*Count];
        internal readonly Color[] colors = new Color[2*Count];
        internal readonly int[] triangles = new int[2*Steps*Sides*6];
        readonly Vector3[,] path = new Vector3[2,Steps+1];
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
        }

        internal static bool Finished(State state,float age) =>
            (state==State.Released && age>=Release) || (state==State.Recalled && age>=Recall);

        internal void Shape(int i,Vector3 a,Vector3 b,Vector3 side,Vector3 back,float elapsed)
        {
            // Route behind the shoulders until the line has cleared the head.
            float slack = 1-Mathf.SmoothStep(0,1,elapsed/.18f);
            float clearance = Mathf.Clamp01(Vector3.Dot(b-a,Vector3.up)/.9f);
            Vector3 lead = a + (side*.14f + back*.22f + Vector3.up*.28f)*clearance;
            Vector3 high = Vector3.Lerp(a,b,.69f) + side*.06f + back*.08f;
            high += back*Mathf.Max(0,Vector3.Dot(a-high,back)+.06f)*clearance;
            // A skin still at the physics origin needs a short outboard bend.
            var guard = (side*.16f+back*.20f)*(1-clearance);
            lead += guard;
            high += guard;
            var bow = (side*.16f + back*.17f + Vector3.down*.23f)*slack;
            for (int s=0;s<=Steps;s++)
            {
                float t=(float)s/Steps, u=1-t;
                path[i,s]=a*(u*u*u)+lead*(3*u*u*t)+high*(3*u*t*t)+b*(t*t*t)+bow*(4*t*u);
            }
        }

        static float Band(float x,float center,float width) =>
            1-Mathf.SmoothStep(0,1,Mathf.Abs(x-center)/width);

        internal static float Signal(float t,State state,float p,bool final,float age)
        {
            if (state==State.Released) return Band(t,0,.13f);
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

        internal void Build(int i,Vector3 end,State state,float p,bool final,float age)
        {
            // Reel the captured curve towards its moving port, never follow a falling body.
            float reel = state==State.Released ? age/Release : state==State.Recalled ? age/Recall : 0;
            float cut = Mathf.Clamp01(reel*(1.65f-.65f*reel));
            Vector3 offset = end-path[i,Steps];
            Vector3 normal = Vector3.right;
            for (int s=0;s<=Steps;s++)
            {
                float t=(float)s/Steps;
                float f=Mathf.Lerp(cut,1,t)*Steps;
                int j=Mathf.Min((int)f,Steps-1);
                Vector3 center=Vector3.Lerp(path[i,j],path[i,j+1],f-j)+offset;
                Vector3 tangent=(path[i,j+1]-path[i,j]).normalized;
                if (tangent.sqrMagnitude<.5f) tangent=Vector3.up;
                if (Mathf.Abs(Vector3.Dot(normal,tangent))>.99f)
                    normal=Mathf.Abs(tangent.y)<.9f ? Vector3.up : Vector3.forward;
                var axis=Vector3.Cross(tangent,normal).normalized;
                normal=Vector3.Cross(axis,tangent);
                float light=Signal(t,state,p,final,age);
                float radius=(.013f+.017f*light+.005f*Band(t,1,.05f)) * Mathf.Clamp01((1-reel)*6);
                for (int n=0;n<Sides;n++)
                {
                    int v=i*Count+s*Sides+n;
                    var radial=normal*circle[n].x+axis*circle[n].y;
                    vertices[v]=center+radial*radius;
                    Color baseColor=Rubber*(1+.45f*radial.y+.35f*radial.x);
                    var color=Color.Lerp(baseColor,Amber,light*1.9f);
                    colors[v]=Color.Lerp(color,Core,(light-.78f)*4);
                    colors[v].a=1;
                }
            }
        }
    }
}
