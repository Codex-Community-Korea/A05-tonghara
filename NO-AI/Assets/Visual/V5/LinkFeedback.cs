using System.Collections.Generic;
using UnityEngine;
using State = Signa.DroneCrossing.LinkState;

namespace Signa.Visual
{
    [DefaultExecutionOrder(150)]
    public sealed class LinkFeedback : MonoBehaviour
    {
        DroneCrossing source;
        Camera view;
        Mesh mesh;
        Material ink;
        MeshRenderer display;
        readonly CableDrawing drawing = new CableDrawing();
        State state;
        float age;
        Vector2 hand, socket;
        bool projected;

        void Start()
        {
            source = GetComponentInParent<DroneCrossing>();
            if (!source) return;
            var shader = Resources.Load<Shader>("SignaV5Cable");
            if (!shader || !shader.isSupported) return;
            ink = new Material(shader);
            mesh = new Mesh { name = "SIG:NA cable" };
            mesh.MarkDynamic();
            var child = new GameObject("Link filament");
            child.transform.SetParent(transform, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            display = child.AddComponent<MeshRenderer>();
            display.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            display.receiveShadows = false;
            display.sharedMaterial = ink;
            Connect();
        }

        void OnEnable() { if (display && source) Connect(); }

        void Connect()
        {
            source.StateChanged += Change;
            Change(source.State);
        }

        void Change(State next)
        {
            state = next;
            age = 0;
            if (next == State.Ready || next == State.Linked) projected = false;
            if (next == State.Ready) display.enabled = false;
        }

        void OnDisable()
        {
            if (source) source.StateChanged -= Change;
            if (display) display.enabled = false;
        }

        void OnDestroy()
        {
            if (display) Destroy(display.gameObject);
            if (mesh) Destroy(mesh);
            if (ink) Destroy(ink);
        }

        void LateUpdate()
        {
            if (!display) return;
            if (!source || !source.Hand || !source.DroneAnchor || state == State.Ready ||
                (state == State.Released && age >= CableDrawing.Snap))
            {
                display.enabled = false;
                return;
            }
            if (!view) view = Camera.main;
            if (!view) { display.enabled = false; return; }

            // Keep the last connected silhouette through the snap, even as the player falls.
            if (state == State.Linked || !projected)
            {
                Vector3 h = view.WorldToViewportPoint(source.Hand.position);
                Vector3 d = view.WorldToViewportPoint(source.DroneAnchor.position);
                if (h.z <= 0 || d.z <= 0) { display.enabled = false; return; }
                hand = new Vector2((h.x - .5f) * view.aspect, h.y - .5f);
                socket = new Vector2((d.x - .5f) * view.aspect, d.y - .5f);
                projected = true;
            }

            float depth = view.nearClipPlane + .05f;
            var plane = display.transform;
            plane.SetPositionAndRotation(view.ViewportToWorldPoint(new Vector3(.5f,.5f,depth)), view.transform.rotation);
            float height = Vector3.Distance(plane.position, view.ViewportToWorldPoint(new Vector3(.5f,1,depth))) * 2;
            plane.localScale = Vector3.one * height;
            drawing.Draw(state, source.Progress, age, hand, socket);
            mesh.Clear();
            mesh.SetVertices(drawing.points);
            mesh.SetColors(drawing.colors);
            mesh.SetTriangles(drawing.indices, 0);
            display.enabled = true;
            age += Time.deltaTime; // Only transition decay. Never decides gameplay or warning.
        }
    }

    // Dimensions are fractions of view height. One reusable triangle batch.
    internal sealed class CableDrawing
    {
        internal const float Snap = .24f;
        internal readonly List<Vector3> points = new List<Vector3>(2304);
        internal readonly List<Color> colors = new List<Color>(2304);
        internal readonly List<int> indices = new List<int>(3456);
        static readonly Color Dark = new Color(.045f,.105f,.16f,.96f);
        static readonly Color White = new Color(.97f,1,1);
        static readonly Color Hot = new Color(1,.48f,.29f);
        const float Radius = .09f;
        Vector2 center;
        float alpha;

        static Vector2 Ray(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        void Stroke(Vector2 a, Vector2 b, float width, Color color)
        {
            var delta = b-a;
            float length = delta.magnitude;
            if (length < .00001f) return;
            var t = delta / length;
            var n = new Vector2(-t.y,t.x) * (width*.5f);
            var pad = t * Mathf.Min(.00065f, width*.22f);
            int i = points.Count;
            points.Add(a-n-pad); points.Add(a+n-pad);
            points.Add(b+n+pad); points.Add(b-n+pad);
            color.a *= alpha;
            for (int k=0;k<4;k++) colors.Add(color);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i); indices.Add(i+2); indices.Add(i+3);
        }

        void Wire(Vector2 a, Vector2 b, float w, Color c)
        {
            Stroke(a,b,w+.004f,Dark);
            Stroke(a,b,w,c);
        }

        void Arc(Vector2 origin,float radius,float start,float end,float width,Color c)
        {
            int steps = Mathf.CeilToInt((end-start)/5f);
            Vector2 a = origin + Ray(start)*radius;
            for (int i=1;i<=steps;i++)
            {
                Vector2 b = origin + Ray(Mathf.Lerp(start,end,(float)i/steps))*radius;
                Stroke(a,b,width,c);
                a = b;
            }
        }

        void Ring(Vector2 origin,float radius,float width,Color c)
        {
            Arc(origin,radius,0,360,width+.004f,Dark);
            Arc(origin,radius,0,360,width,c);
        }

        static float Angle(float p) => 216 + 288*p;
        Vector2 At(float p) => center + Ray(Angle(p))*Radius;

        void Cable(float from,float to,Vector2 hand,Vector2 socket,float width,Color c)
        {
            if (from <= 0) Stroke(hand,At(0),width,c);
            Arc(center,Radius,Angle(from),Angle(to),width,c);
            if (to >= 1) Stroke(At(1),socket,width,c);
        }

        internal void Draw(State state,float p,float age,Vector2 hand,Vector2 socket)
        {
            points.Clear(); colors.Clear(); indices.Clear();
            alpha = 1;
            center = (hand+socket)*.5f + new Vector2(.115f,-.054f);
            if (state == State.Ready) return;

            if (state == State.Released)
            {
                float u = Mathf.Clamp01(age/Snap);
                if (u >= 1) return;
                alpha = 1-u*u;
                float gap = .035f + 1.05f*(1-(1-u)*(1-u));
                for (int pass=0;pass<2;pass++)
                {
                    float w = pass==0 ? .009f : .004f;
                    Color c = pass==0 ? Dark : White;
                    if (p>gap) Cable(0,p-gap,hand,socket,w,c);
                    if (p+gap<1) Cable(p+gap,1,hand,socket,w,c);
                }
                for (int i=0;i<6;i++)
                {
                    var r = Ray(Angle(p)+60*i);
                    var a = At(p)+r*(.009f+.065f*u);
                    Wire(a,a+r*(1-u)*(i%2==0?.033f:.016f),.003f,White);
                }
                return;
            }

            if (state == State.Recalled || state == State.FinalLinked)
            {
                bool locked = state == State.FinalLinked;
                float t = Mathf.Clamp01(age/.27f);
                float recoil = (1-t)*(1-t);
                float radius = .031f + .059f*recoil;
                Ring(center,radius,.004f,locked?White:Hot);
                if (!locked) Arc(center,radius,0,360,.0018f,White);
                if (locked)
                {
                    Ring(center,.022f+.022f*recoil,.002f,White);
                    for (int i=0;i<4;i++)
                    {
                        Vector2 dir = Ray(90*i);
                        Wire(center+dir*(radius-.008f),center+dir*(radius+.006f),.004f,White);
                    }
                }
                else
                {
                    for (int i=0;i<2;i++)
                    {
                        Vector2 bar = Ray(45+90*i)*(.019f+.047f*recoil);
                        Wire(center-bar,center+bar,.005f,White);
                    }
                }
                return;
            }

            const float gate = DroneCrossing.WarningProgress;
            bool warning = state == State.Linked && p >= gate;
            float beat = warning ? Mathf.InverseLerp(gate,1,p)*2 : p*p*4;
            float pulse = .5f+.5f*Mathf.Cos(beat*2*Mathf.PI);
            Color fill = warning ? Hot : White;
            Cable(0,1,hand,socket,.010f,Dark);
            Cable(0,1,hand,socket,.002f,new Color(.52f,.66f,.71f));
            Cable(0,p,hand,socket,.004f+.002f*pulse,fill);
            if (warning) Cable(0,p,hand,socket,.002f,White);
            Vector2 axis = Ray(Angle(gate));
            if (!warning)
            {
                for (int i=-1;i<=1;i+=2)
                    Wire(At(gate)+axis*(i*.006f),At(gate)+axis*(i*.018f),.004f,White);
            }
            else
            {
                // Open jaws stay separated throughout danger, even at the pulse trough.
                var normal = new Vector2(-axis.y,axis.x);
                for (int i=-1;i<=1;i+=2)
                {
                    Vector2 tip = At(gate)+axis*(i*(.029f+.014f*pulse));
                    Vector2 basePoint = tip-axis*(i*.014f);
                    Wire(basePoint-normal*.015f,tip,.005f,White);
                    Wire(basePoint+normal*.015f,tip,.005f,White);
                }
            }
            Ring(At(p),.008f+.004f*pulse,.004f,White);
            if (age < .15f)
                Ring(socket,.011f+.034f*(1-age/.15f),.003f,White);
        }
    }
}
