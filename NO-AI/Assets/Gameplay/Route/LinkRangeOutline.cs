using System.Collections.Generic;
using UnityEngine;

namespace Signa
{
    public sealed class LinkRangeOutline : MonoBehaviour
    {
        static readonly Color Available = new(.22f, .9f, .68f);
        static readonly Color Waiting = new(1f, .7f, .3f);
        const float RibbonWidth = .055f;

        DroneCrossing crossing;
        GrayboxRoute route;
        Mesh mesh;
        MeshRenderer surface;
        Material material;
        Collider roof;
        Vector3 anchor;
        Color tint;

        public bool IsVisible => surface && surface.enabled;
        public float HorizontalRadius { get; private set; }

        public void Initialize(DroneCrossing controller, GrayboxRoute map)
        {
            crossing = controller;
            route = map;
            Shader shader = Shader.Find("Standard");
            if (!shader) return;
            mesh = new Mesh { name = "Drone link range ribbon" };
            material = new Material(shader);
            material.EnableKeyword("_EMISSION");
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface = gameObject.AddComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.enabled = false;
        }

        void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (!surface) return;
            if (!route.isActiveAndEnabled || !route.CanLink || crossing.State != DroneCrossing.LinkState.Ready)
            {
                surface.enabled = false;
                return;
            }

            string floor = route.CurrentStage switch
            {
                GrayboxRoute.Stage.FirstCrossing => "Departure",
                GrayboxRoute.Stage.SecondCrossing => "Landing",
                GrayboxRoute.Stage.FinalCrossing => "Graybox Second Landing",
                _ => ""
            };
            if (!roof || roof.name != floor)
            {
                roof = GameObject.Find(floor)?.GetComponent<Collider>();
                anchor = new Vector3(float.NaN, 0, 0);
            }
            if (!roof)
            {
                surface.enabled = false;
                return;
            }

            Vector3 point = crossing.DroneAnchor.position;
            if (anchor != point)
            {
                anchor = point;
                BuildRibbon(roof.bounds);
            }
            Color nextTint = crossing.IsInLinkRange && !crossing.MustReleaseLinkKey ? Available : Waiting;
            if (tint != nextTint)
            {
                tint = nextTint;
                material.color = tint;
                material.SetColor("_EmissionColor", tint * .56f);
            }
            surface.enabled = mesh.vertexCount > 0;
        }

        void BuildRibbon(Bounds bounds)
        {
            float deltaY = anchor.y - (bounds.max.y + crossing.StandingHandHeight);
            float radiusSquared = DroneCrossing.LinkReach * DroneCrossing.LinkReach - deltaY * deltaY;
            HorizontalRadius = Mathf.Sqrt(Mathf.Max(0, radiusSquared));
            mesh.Clear();
            if (HorizontalRadius < RibbonWidth) return;

            Rect area = Rect.MinMaxRect(bounds.min.x, bounds.min.z, bounds.max.x, bounds.max.z);
            Vector2 origin = new(anchor.x, anchor.z);
            float top = bounds.max.y + .032f;
            const int dashCount = 36;
            const int segments = 3;
            var vertices = new List<Vector3>(dashCount * segments * 4);
            var triangles = new List<int>(dashCount * segments * 6);

            for (int dash = 0; dash < dashCount; dash++)
            for (int segment = 0; segment < segments; segment++)
            {
                const float arc = 2 * Mathf.PI / dashCount;
                float from = (dash + .6f * segment / segments) * arc;
                float to = (dash + .6f * (segment + 1) / segments) * arc;
                Vector2 first = origin + new Vector2(Mathf.Cos(from), Mathf.Sin(from)) * HorizontalRadius;
                Vector2 second = origin + new Vector2(Mathf.Cos(to), Mathf.Sin(to)) * HorizontalRadius;
                Vector2 along = second - first;
                if (!Clip(area, ref first, ref second)) continue;
                Vector2 halfWidth = new Vector2(-along.y, along.x).normalized * (RibbonWidth * .5f);
                int offset = vertices.Count;
                Add(first + halfWidth);
                Add(first - halfWidth);
                Add(second + halfWidth);
                Add(second - halfWidth);
                triangles.Add(offset);
                triangles.Add(offset + 2);
                triangles.Add(offset + 1);
                triangles.Add(offset + 1);
                triangles.Add(offset + 2);
                triangles.Add(offset + 3);
            }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();

            void Add(Vector2 value)
            {
                float x = Mathf.Clamp(value.x, area.xMin, area.xMax);
                float z = Mathf.Clamp(value.y, area.yMin, area.yMax);
                vertices.Add(transform.InverseTransformPoint(new Vector3(x, top, z)));
            }
        }

        static bool Clip(Rect area, ref Vector2 first, ref Vector2 second)
        {
            Vector2 delta = second - first;
            float start = 0;
            float end = 1;
            if (!ClipAxis(first.x, delta.x, area.xMin, area.xMax, ref start, ref end) ||
                !ClipAxis(first.y, delta.y, area.yMin, area.yMax, ref start, ref end))
                return false;
            second = first + delta * end;
            first += delta * start;
            return true;
        }

        static bool ClipAxis(float origin, float delta, float low, float high, ref float start, ref float end)
        {
            if (Mathf.Abs(delta) < .00001f) return origin >= low && origin <= high;
            float a = (low - origin) / delta;
            float b = (high - origin) / delta;
            start = Mathf.Max(start, Mathf.Min(a, b));
            end = Mathf.Min(end, Mathf.Max(a, b));
            return start < end;
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            if (material) Destroy(material);
        }
    }
}
