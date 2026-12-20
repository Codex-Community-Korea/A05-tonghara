using UnityEngine;
using UnityEngine.Rendering;

namespace Signa.Visual
{
    // TravellerSkin poses the tread at -40. Read the finished pose, never move the rig.
    [DefaultExecutionOrder(120), DisallowMultipleComponent]
    public sealed class BootContact : MonoBehaviour
    {
        static readonly int Contact = Shader.PropertyToID("_Contact");
        readonly RaycastHit[] hits = new RaycastHit[8];
        readonly Vector3[] vertices = new Vector3[8];
        readonly Vector2[] sole = new Vector2[8], cast = new Vector2[8];
        readonly Color[] strength = new Color[8];
        readonly Surface[] surfaces = { new Surface(), new Surface() };
        DroneCrossing game;
        Transform[] boots;
        Mesh patch;
        Material shade;
        MeshRenderer display;

        public static void Initialize(DroneCrossing source, Transform[] pair)
        {
            if (!source || pair == null || pair.Length < 2 || !pair[0] || !pair[1]) return;
            Transform parent = pair[0].parent;
            if (!parent || parent.GetComponentInChildren<BootContact>(true)) return;
            var shader = Resources.Load<Shader>("SignaBootContact");
            if (!shader || !shader.isSupported) return;
            var go = new GameObject("Tread contact") { layer = pair[0].gameObject.layer };
            go.transform.SetParent(parent,false);
            var contact = go.AddComponent<BootContact>();
            contact.game = source;
            contact.boots = pair;
            contact.patch = new Mesh {name = "Two soles"};
            contact.patch.MarkDynamic();
            contact.patch.vertices = contact.vertices;
            contact.patch.triangles = new[]{0,2,1,1,2,3,4,6,5,5,6,7};
            go.AddComponent<MeshFilter>().sharedMesh = contact.patch;
            contact.shade = new Material(shader);
            var r = contact.display = go.AddComponent<MeshRenderer>();
            r.enabled = false;
            r.sharedMaterial = contact.shade;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        sealed class Surface
        {
            public BoxCollider box;
            public bool stairs, trail, junction, cabin;
            public Renderer renderer;
            public void Bind(BoxCollider next)
            {
                if (box == next) return;
                box = next;
                renderer = box.GetComponent<Renderer>();
                string id = box.name;
                trail = id == "Shelter clearing" || id.StartsWith("Trail ");
                junction = id is "South street arm" or "East-west cross street";
                cabin = id == "Log shelter floor";
                stairs = id is "Exterior steel stair lower" or "Exterior steel stair upper"
                    or "Alley service ramp" or "Service stair upper";
            }
        }

        void OnDisable() { if (display) display.enabled = false; }
        void OnDestroy()
        {
            if (patch) Destroy(patch);
            if (shade) Destroy(shade);
        }

        void LateUpdate()
        {
            if (!game || !game.gameObject.activeInHierarchy || !game.IsGrounded ||
                game.State != DroneCrossing.LinkState.Ready || !game.Hand || (game.Sky && game.Sky.Flying))
            {
                display.enabled = false;
                return;
            }
            Light sun = RenderSettings.sun;
            Vector3 rays = sun && sun.isActiveAndEnabled ? sun.transform.forward : Vector3.down;
            bool any = false;
            Matrix4x4 local = transform.worldToLocalMatrix;
            for (int i=0;i<2;i++)
            {
                if (boots[i] && boots[i].gameObject.activeInHierarchy && Project(i,rays,local)) any = true;
                else for (int j=0;j<4;j++)
                {
                    vertices[4*i+j] = Vector3.zero;
                    strength[4*i+j] = Color.clear;
                }
            }
            display.enabled = any;
            if (!any) return;
            patch.vertices = vertices;
            patch.uv = sole;
            patch.uv2 = cast;
            patch.colors = strength;
            patch.RecalculateBounds();
        }

        // Query both ends. A shoe can roll onto its toe while its heel is already airborne.
        BoxCollider Support(Vector3 p, out float distance)
        {
            distance = float.PositiveInfinity;
            BoxCollider floor = null;
            int count = Physics.RaycastNonAlloc(p+Vector3.up*.18f,Vector3.down,hits,.30f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for (int j=0;j<count;j++)
            {
                var h = hits[j];
                if (h.normal.y < .71f || !(h.collider is BoxCollider box) ||
                    box.transform.IsChildOf(game.Hand.parent) || Vector3.Dot(h.normal,box.transform.up)<.999f) continue;
                float gap = Mathf.Abs(h.distance-.18f);
                if (gap < distance) { floor = box; distance = gap; }
            }
            return floor;
        }

        static float Load(float height) =>
            1f - Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.012f,.092f,Mathf.Abs(height)));

        bool Project(int index, Vector3 rays, Matrix4x4 local)
        {
            Transform boot = boots[index];
            Vector3 heel = boot.TransformPoint(0,-.093f,-.030f);
            Vector3 toe = boot.TransformPoint(0,-.092f,.130f);
            var back = Support(heel,out float h);
            var front = Support(toe,out float t);
            var box = h<=t ? back : front;
            if (!box) return false;
            var surface = surfaces[index];
            surface.Bind(box);
            Transform frame = box.transform;
            Vector3 size = Vector3.Scale(box.size,frame.lossyScale);
            Vector3 normal = frame.up, x = frame.right, z = frame.forward;
            Vector3 centre = frame.TransformPoint(box.center) + normal*(size.y*.5f);
            float lift = .005f;
            // V2 renders short, sloped steel pans over a continuous collision ramp.
            // Reconstruct only the supporting pan and clip exactly to its width and depth.
            if (surface.stairs && (!surface.renderer || !surface.renderer.enabled || surface.renderer.forceRenderingOff))
            {
                float span = size.z-.04f;
                int count = Mathf.Max(1,Mathf.CeilToInt(span*z.y/.172f-.0001f));
                float step = span/count;
                Vector3 low = centre-z*(.5f*span);
                float at = Vector3.Dot((h<=t ? heel : toe)-low,z);
                int k = Mathf.Clamp(Mathf.FloorToInt(at/step),0,count-1);
                centre = low+z*((k+.5f)*step)-Vector3.up*.031f;
                z.y *= .52f;
                size.z = step*z.magnitude;
                z.Normalize();
                normal = Vector3.Cross(z,x);
                centre += normal*.027f;
            }
            else if (surface.renderer && (!surface.renderer.enabled || surface.renderer.forceRenderingOff))
                lift = .012f;
            Vector3 middle = (heel+toe)*.5f;
            float heelLoad = back == box ? Load(Vector3.Dot(heel-centre,normal)) : 0f;
            float toeLoad = front == box ? Load(Vector3.Dot(toe-centre,normal)) : 0f;
            if (Mathf.Max(heelLoad,toeLoad)<.002f) return false;
            Vector3 along = Vector3.ProjectOnPlane(toe-heel,normal).normalized;
            if (along.sqrMagnitude<.5f) return false;
            Vector3 across = Vector3.Cross(normal,along);
            Vector3 light = Vector3.ProjectOnPlane(rays,normal);
            float length = .41f*Mathf.Clamp01(light.magnitude);
            Vector3 direction = light.normalized;
            Vector3 start = middle-centre;
            float u=Vector3.Dot(start,x), v=Vector3.Dot(start,z);
            float du=Vector3.Dot(direction,x)*length, dv=Vector3.Dot(direction,z)*length;
            float u0=Mathf.Max(-size.x*.5f,u-.19f+Mathf.Min(0,du));
            float u1=Mathf.Min( size.x*.5f,u+.19f+Mathf.Max(0,du));
            float v0=Mathf.Max(-size.z*.5f,v-.19f+Mathf.Min(0,dv));
            float v1=Mathf.Min( size.z*.5f,v+.19f+Mathf.Max(0,dv));
            if (u0>=u1 || v0>=v1) return false;
            var mat = surface.renderer ? surface.renderer.sharedMaterial : null;
            bool broad = mat && mat.HasProperty(Contact) && mat.GetVector(Contact).w>.01f;
            for (int j=0;j<4;j++)
            {
                int k=4*index+j;
                Vector3 p=centre + x*((j&1)==0?u0:u1) + z*(j<2?v0:v1);
                // V8 places a thin render-only soil layer above the walk collider.
                // Its last 0.75 m stretches another 1.94 m onto the crossing.
                float bias = surface.cabin ? .014f : lift;
                if (surface.trail || (surface.junction && p.x> -4.7f && p.x< -1.3f && p.z<17.87f))
                {
                    float apron = Mathf.InverseLerp(15.18f,17.87f,p.z);
                    float soil = .032f-.021f*apron;
                    if (p.z<5.95f) soil=.035f;
                    bias = Mathf.Max(bias,soil-p.y);
                }
                vertices[k]=local.MultiplyPoint3x4(p+normal*bias);
                Vector3 d=p-middle;
                sole[k]=new Vector2(Vector3.Dot(d,across),Vector3.Dot(d,along));
                cast[k]=new Vector2(Vector3.Dot(d,Vector3.Cross(normal,direction)),Vector3.Dot(d,direction));
                strength[k]=new Color(heelLoad,toeLoad,broad ? .62f : 1f,length);
            }
            return true;
        }
    }
}
