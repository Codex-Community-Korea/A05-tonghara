using System.IO;
using UnityEngine;

namespace Signa.Visual
{
    [DisallowMultipleComponent]
    public sealed class RescueShell : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = 38f;
        readonly Mesh[] meshes = new Mesh[2];
        Material finish;
        Transform hull, halo, leftPort, rightPort;
        GroundReach reach;
        float focus;

        void Awake()
        {
            leftPort = Port("CablePortL", -.211f);
            rightPort = Port("CablePortR", .211f);
        }

        Transform Port(string label, float x)
        {
            var port = new GameObject(label).transform;
            port.SetParent(transform, false);
            port.localPosition = new Vector3(x, .028f, -.084f);
            return port;
        }

        void Start()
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
                meshes[0] = ReadMesh(input, "Porcelain | Hull");
                meshes[1] = ReadMesh(input, "Porcelain | Halo");
            }
            finish = new Material(shader) { name = "Rescue Shell" };
            hull = Attach(meshes[0], transform);
            halo = Attach(meshes[1], hull);
            var crossing = GetComponentInParent<DroneCrossing>();
            if (crossing) reach = new GroundReach(crossing, transform);
        }

        static Mesh ReadMesh(BinaryReader input, string label)
        {
            int count = input.ReadInt32(), size = input.ReadInt32();
            var positions = new Vector3[count];
            var normals = new Vector3[count];
            var colors = new Color32[count];
            var triangles = new int[size];
            for (int i = 0; i < count; i++)
            {
                positions[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                normals[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                colors[i] = new Color32(input.ReadByte(), input.ReadByte(), input.ReadByte(), input.ReadByte());
            }
            for (int i = 0; i < size; i++) triangles[i] = input.ReadUInt16();
            var mesh = new Mesh { name = label, vertices = positions, normals = normals,
                colors32 = colors, triangles = triangles };
            mesh.UploadMeshData(true);
            return mesh;
        }

        Transform Attach(Mesh mesh, Transform parent)
        {
            var child = new GameObject(mesh.name) { layer = gameObject.layer };
            child.transform.SetParent(parent, false);
            child.AddComponent<MeshFilter>().sharedMesh = mesh;
            child.AddComponent<MeshRenderer>().sharedMaterial = finish;
            return child.transform;
        }

        void LateUpdate()
        {
            if (!halo) return;
            bool available = reach != null && reach.Refresh();
            // Never retain an approach signal after losing access, including early E.
            focus = ReachDisplay.Focus(available, focus, Time.deltaTime);
            halo.Rotate(0f, degreesPerSecond * (1f - .74f * focus) * Time.deltaTime, 0f, Space.Self);
            finish.SetFloat("_Focus", focus);
        }

        void OnEnable() { if (hull) hull.gameObject.SetActive(true); }
        void OnDisable()
        {
            focus = 0f;
            if (finish) finish.SetFloat("_Focus", 0f);
            reach?.Hide();
            if (hull) hull.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            reach?.Dispose();
            if (leftPort) Destroy(leftPort.gameObject);
            if (rightPort) Destroy(rightPort.gameObject);
            if (hull) Destroy(hull.gameObject);
            foreach (var mesh in meshes) if (mesh) Destroy(mesh);
            if (finish) Destroy(finish);
        }
    }
}
