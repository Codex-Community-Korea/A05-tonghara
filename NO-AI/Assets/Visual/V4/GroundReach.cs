using System;
using UnityEngine;

namespace Signa.Visual
{
    // Read the controller's own properties. Older projects keep the shell without a guessed range.
    internal sealed class GroundReach
    {
        readonly DroneCrossing crossing;
        readonly GrayboxRoute route;
        readonly Func<bool> inRange, release;
        readonly Func<float> handHeight;
        readonly float reach;
        readonly Mesh mesh;
        readonly Material ink;
        readonly MeshRenderer surface;
        readonly Renderer original;
        bool masked, previousMask;
        Collider roof;
        GrayboxRoute.Stage stage;

        static Func<T> Getter<T>(DroneCrossing source, string name)
        {
            var getter = typeof(DroneCrossing).GetProperty(name)?.GetGetMethod();
            return getter == null || getter.ReturnType != typeof(T) ? null :
                (Func<T>)Delegate.CreateDelegate(typeof(Func<T>), source, getter);
        }

        internal GroundReach(DroneCrossing source, Transform skin)
        {
            crossing = source;
            route = source.GetComponent<GrayboxRoute>();
            if (!route) return;
            inRange = Getter<bool>(source, "IsInLinkRange");
            release = Getter<bool>(source, "MustReleaseLinkKey");
            handHeight = Getter<float>(source, "StandingHandHeight");
            var field = typeof(DroneCrossing).GetField("LinkReach");
            if (field == null || !field.IsLiteral || inRange == null || release == null || handHeight == null)
                return;
            reach = (float)field.GetRawConstantValue();
            var shader = Resources.Load<Shader>("SignaV4/Reach");
            if (!shader || !shader.isSupported) return;
            var old = source.transform.Find("Link Range Outline");
            if (old) original = old.GetComponent<MeshRenderer>();
            var plane = new GameObject("V4 Ground Reach") { layer = skin.gameObject.layer };
            plane.transform.SetParent(source.transform, false);
            mesh = new Mesh { name = "Roof footprint" };
            mesh.vertices = new[] {new Vector3(-.5f,0,-.5f),new Vector3(-.5f,0,.5f),
                                   new Vector3(.5f,0,.5f),new Vector3(.5f,0,-.5f)};
            mesh.triangles = new[] {0,1,2,0,2,3};
            plane.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface = plane.AddComponent<MeshRenderer>();
            surface.enabled = false;
            surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            surface.receiveShadows = false;
            ink = new Material(shader);
            surface.sharedMaterial = ink;
        }

        static string Floor(GrayboxRoute.Stage s) => s switch
        {
            GrayboxRoute.Stage.FirstCrossing => "Departure",
            GrayboxRoute.Stage.SecondCrossing => "Landing",
            GrayboxRoute.Stage.FinalCrossing => "Graybox Second Landing",
            _ => null
        };

        internal bool Refresh()
        {
            if (!surface || !crossing || !crossing.DroneAnchor || !route || !route.isActiveAndEnabled ||
                !route.CanLink || crossing.State != DroneCrossing.LinkState.Ready)
            {
                Hide();
                return false;
            }
            if (!roof || stage != route.CurrentStage)
            {
                stage = route.CurrentStage;
                var name = Floor(stage);
                roof = name == null ? null : GameObject.Find(name)?.GetComponent<Collider>();
            }
            if (!roof || !roof.enabled || !roof.gameObject.activeInHierarchy) { Hide(); return false; }

            var b = roof.bounds;
            var a = crossing.DroneAnchor.position;
            float radius = ReachDisplay.Radius(reach, a.y, b.max.y, handHeight());
            bool inside = inRange(), lift = release();
            int mode = ReachDisplay.Mode(inside, lift);
            if (original && !masked)
            {
                previousMask = original.forceRenderingOff;
                original.forceRenderingOff = true;
                masked = true;
            }
            // Keep the centerline on the collider plane. The shader biases depth along the view ray.
            surface.transform.position = new Vector3(b.center.x, b.max.y, b.center.z);
            surface.transform.localScale = new Vector3(b.size.x, 1, b.size.z);
            ink.SetVector("_Circle", new Vector4(a.x, a.z, radius, mode));
            surface.enabled = radius > .025f;
            return mode == 1;
        }

        internal void Hide()
        {
            if (surface) surface.enabled = false;
            if (masked && original) original.forceRenderingOff = previousMask;
            masked = false;
        }

        internal void Dispose()
        {
            Hide();
            if (surface) UnityEngine.Object.Destroy(surface.gameObject);
            if (ink) UnityEngine.Object.Destroy(ink);
            if (mesh) UnityEngine.Object.Destroy(mesh);
        }
    }

    internal static class ReachDisplay
    {
        internal static float Radius(float reach, float anchorY, float top, float height)
        {
            float dy = anchorY - (top + height);
            return (float)Math.Sqrt(Math.Max(0f, reach * reach - dy * dy));
        }
        internal static float Focus(bool available, float previous, float dt)
            => available ? Math.Min(1f, previous + 8f * dt) : 0f;

        internal static int Mode(bool inside, bool lift) => lift ? 2 : inside ? 1 : 0;
    }
}
