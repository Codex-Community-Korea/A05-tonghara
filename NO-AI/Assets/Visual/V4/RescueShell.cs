using System.IO;
using UnityEngine;

namespace Signa.Visual
{
    [DisallowMultipleComponent]
    public sealed class RescueShell : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = 38f;
        // The prefab is instantiated by Gameplay once per anchor. Only the
        // primary owns the range projector. Each renderer has its own lamp state.
        internal enum Role { Primary, Receiver, Practice }
        internal static Role Identify(string anchor) => anchor switch
        {
            "Second Moving Drone" => Role.Receiver,
            "Market Practice Drone" => Role.Practice,
            _ => Role.Primary
        };

        static Mesh bodyMesh, ringMesh;
        static Material porcelain;
        static int users;
        static class Properties
        {
            internal static readonly int Signal = Shader.PropertyToID("_Signal");
            internal static readonly int Focus = Shader.PropertyToID("_Focus");
        }
        MaterialPropertyBlock lamps;
        MeshRenderer hull, halo;
        Transform leftPort, rightPort, anchor;
        DroneCrossing flight;
        GroundReach reach;
        Role role;
        bool ownsMesh, caught, takingLoad;
        float focus, beat, elapsed, loadTime;

        void Awake()
        {
            flight = GetComponentInParent<DroneCrossing>();
            anchor = transform.parent;
            role = Identify(anchor ? anchor.name : "");
            // An accidental second skin must not add sockets or a range renderer.
            if (anchor && flight && anchor != flight.transform &&
                anchor.GetComponentInChildren<RescueShell>(true) != this)
            {
                enabled = false;
                return;
            }
            leftPort = Port("CablePortL", -.211f);
            rightPort = Port("CablePortR", .211f);
        }

        float Scale => role == Role.Practice ? .72f : 1f;
        Transform Port(string label, float x)
        {
            var port = transform.Find(label);
            if (!port)
            {
                port = new GameObject(label).transform;
                port.SetParent(transform, false);
            }
            port.localPosition = new Vector3(x, .028f, -.084f) * Scale;
            return port;
        }

        void Start()
        {
            if (!leftPort || !rightPort) { enabled = false; return; }
            if (!porcelain)
            {
                var data = Resources.Load<TextAsset>("SignaV4/Shell");
                var shader = Resources.Load<Shader>("SignaV4/Porcelain");
                if (!data || !shader)
                {
                    Debug.LogWarning("RescueShell requires Resources/SignaV4/Shell and Porcelain.", this);
                    enabled = false;
                    return;
                }
                using (var input = new BinaryReader(new MemoryStream(data.bytes, false)))
                {
                    bodyMesh = ReadMesh(input, "Porcelain | Hull", true);
                    ringMesh = ReadMesh(input, "Porcelain | Halo");
                }
                porcelain = new Material(shader) { name = "Rescue Shell" };
            }
            users++;
            ownsMesh = true;
            lamps = new MaterialPropertyBlock();
            hull = Attach(bodyMesh, transform);
            hull.transform.localScale = Vector3.one * Scale;
            halo = Attach(ringMesh, hull.transform);
            if (flight && role == Role.Primary && anchor && (anchor.name == "Drone Anchor" || anchor == flight.DroneAnchor) &&
                !flight.transform.Find("V4 Ground Reach"))
                reach = new GroundReach(flight, transform);
        }

        static Mesh ReadMesh(BinaryReader input, string label, bool sockets = false)
        {
            int count = input.ReadInt32(), size = input.ReadInt32();
            int extra = sockets ? SocketFaces : 0;
            var positions = new Vector3[count + 4*extra];
            var normals = new Vector3[positions.Length];
            var colors = new Color32[positions.Length];
            var triangles = new int[size + 6*extra];
            for (int i = 0; i < count; i++)
            {
                positions[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                normals[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                colors[i] = new Color32(input.ReadByte(), input.ReadByte(), input.ReadByte(), input.ReadByte());
            }
            for (int i = 0; i < size; i++) triangles[i] = input.ReadUInt16();
            if (sockets) AddSockets(count,size,positions,normals,colors,triangles);
            var mesh = new Mesh { name = label, vertices = positions, normals = normals,
                colors32 = colors, triangles = triangles };
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Two recessed ferrules on the original cable axes. Append to the
        // shared body mesh so they do not need separate renderers or lights.
        const int Sides = 12;
        internal const int SocketFaces = 2*Sides*6;
        internal static void AddSockets(int v, int t, Vector3[] points, Vector3[] normals,
            Color32[] paint, int[] indices)
        {
            var graphite = new Color32(27,39,50,0);
            var nickel = new Color32(137,152,155,0);
            var lens = new Color32(118,74,35,128);
            for (int side=-1; side<=1; side+=2)
            {
                var foot = new Vector3(.211f*side,0,-.084f);
                for (int j=0;j<Sides;j++)
                {
                    Vector3 Axis(int k)
                    {
                        float a = 2f*Mathf.PI*k/Sides;
                        return new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                    }
                    Vector3 a=Axis(j), b=Axis(j+1);
                    void Band(float r,float y,float end,float top,Color32 color)
                    {
                        points[v]=foot+a*r+Vector3.up*y;
                        points[v+1]=foot+a*end+Vector3.up*top;
                        points[v+2]=foot+b*end+Vector3.up*top;
                        points[v+3]=foot+b*r+Vector3.up*y;
                        Vector3 normal=Vector3.Cross(points[v+1]-points[v],points[v+3]-points[v]).normalized;
                        for(int k=0;k<4;k++){ normals[v+k]=normal; paint[v+k]=color; }
                        indices[t++]=v; indices[t++]=v+1; indices[t++]=v+2;
                        indices[t++]=v; indices[t++]=v+2; indices[t++]=v+3;
                        v+=4;
                    }
                    // Inside surface, bevel, glass inset, dark sleeve, seating flange.
                    Band(.030f,.074f,.030f,.028f,graphite);
                    Band(.030f,.028f,.048f,.028f,nickel);
                    Band(.048f,.028f,.054f,.038f,graphite);
                    Band(.054f,.038f,.054f,.051f,lens);
                    Band(.054f,.051f,.060f,.074f,graphite);
                    Band(.060f,.074f,.073f,.155f,nickel);
                }
            }
        }

        MeshRenderer Attach(Mesh mesh, Transform parent)
        {
            var child = parent.Find(mesh.name);
            if (!child)
            {
                child = new GameObject(mesh.name) { layer = gameObject.layer }.transform;
                child.SetParent(parent, false);
            }
            if (!child.TryGetComponent(out MeshFilter filter)) filter = child.gameObject.AddComponent<MeshFilter>();
            if (!child.TryGetComponent(out MeshRenderer surface)) surface = child.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh = mesh;
            surface.sharedMaterial = porcelain;
            return surface;
        }

        // x: passive beacon, y: mechanical catch, z: practice enamel, w: travel.
        // The pilot light never implies that pressing E will work.
        internal static Vector4 Indication(Role kind, bool transferred, float time, float age)
        {
            if (kind == Role.Practice) return new Vector4(0,0,1,0);
            if (kind != Role.Receiver) return Vector4.zero;
            if (!transferred)
                return new Vector4(.59f+.27f*(float)System.Math.Sin(time*3.05f),0,0,.019f);
            // The halo slides on its bearing, seats, and springs back once.
            float stroke = Mathf.SmoothStep(0,1,(age-.058f)/.062f);
            float seat = Mathf.SmoothStep(0,1,(age-.120f)/.065f);
            float rest = Mathf.SmoothStep(0,1,(age-.185f)/.055f);
            return new Vector4(0,stroke*(1-rest),0,.019f-.060f*stroke+.048f*seat-.007f*rest);
        }

        void LateUpdate()
        {
            if (!halo) return;
            float dt = Time.deltaTime;
            bool available = false;
            bool connected = role == Role.Receiver && flight && flight.HasTransferred && flight.DroneAnchor == anchor;
            if (role == Role.Primary && reach != null)
            {
                if (flight && flight.DroneAnchor == anchor) available = reach.Refresh();
                else reach.Hide();
            }
            else if (flight && !flight.MustReleaseLinkKey)
            {
                if (role == Role.Receiver && !connected && flight.State == DroneCrossing.LinkState.Released)
                    available = flight.HandoffInRange;
                if (role == Role.Practice) available = flight.AtPracticePad;
            }
            if (connected && !caught) elapsed = 0;
            caught = connected;
            beat += dt;
            elapsed = Mathf.Min(.25f, elapsed + dt);
            var state = Indication(role, connected, beat, elapsed);
            focus = ReachDisplay.Focus(available, focus, dt);
            halo.transform.localPosition = Vector3.up * state.w;
            halo.transform.Rotate(0f, degreesPerSecond * (1f - .74f * focus - .95f * state.y) * dt, 0f, Space.Self);
            // V5's ferrule seats at 120 ms. The amber slit only lights while
            // the corresponding anchor is actually carrying the harness.
            bool loaded = flight && flight.DroneAnchor == anchor && flight.State == DroneCrossing.LinkState.Linked;
            if (loaded && !takingLoad) loadTime = 0;
            takingLoad = loaded;
            loadTime = Mathf.Min(.25f, loadTime + dt);
            state.w = loaded ? Mathf.SmoothStep(0,1,(loadTime-.095f)/.025f) : 0f;
            lamps.SetFloat(Properties.Focus, focus);
            lamps.SetVector(Properties.Signal, state);
            hull.SetPropertyBlock(lamps);
            halo.SetPropertyBlock(lamps);
        }

        void OnEnable() { if (hull) hull.gameObject.SetActive(true); }
        void OnDisable()
        {
            focus = beat = elapsed = 0;
            caught = takingLoad = false;
            reach?.Hide();
            if (hull) hull.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            reach?.Dispose();
            if (leftPort) Destroy(leftPort.gameObject);
            if (rightPort) Destroy(rightPort.gameObject);
            if (hull) Destroy(hull.gameObject);
            if (!ownsMesh || --users > 0) return;
            if (bodyMesh) Destroy(bodyMesh);
            if (ringMesh) Destroy(ringMesh);
            if (porcelain) Destroy(porcelain);
            bodyMesh = ringMesh = null;
            porcelain = null;
        }
    }
}
