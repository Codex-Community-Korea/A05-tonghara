using UnityEngine;
using Link = Signa.DroneCrossing.LinkState;

namespace Signa.Visual
{
    // Runs after G1 camera positioning and before V5 samples the ports.
    [DefaultExecutionOrder(250), DisallowMultipleComponent]
    public sealed class RouteArt : MonoBehaviour
    {
        DroneCrossing flight;
        GrayboxRoute route;
        Transform shell;
        Vector3 dock;
        Camera view;
        Renderer[] coat;
        bool hidden;
        MeshRenderer relay;
        Material station, previous;

        void Start()
        {
            route = GetComponentInParent<GrayboxRoute>();
            flight = GetComponentInParent<DroneCrossing>();
            if (!route || !flight || !flight.Hand || !flight.DroneAnchor) { enabled = false; return; }
            var marker = route.transform.Find("Graybox Relay");
            var shader = Resources.Load<Shader>("SignaRelay");
            if (marker && shader && marker.TryGetComponent(out relay))
            {
                previous = relay.sharedMaterial;
                station = new Material(shader);
                relay.sharedMaterial = station;
            }
            var skin = flight.DroneAnchor.GetComponentInChildren<RescueShell>();
            if (skin && skin.transform != flight.DroneAnchor)
            {
                shell = skin.transform;
                dock = shell.localPosition;
            }
            var rig = flight.Hand.parent ? flight.Hand.parent.Find("Traveller") : null;
            if (rig) coat = rig.GetComponentsInChildren<Renderer>(true);
        }

        void LateUpdate()
        {
            if (!route || !flight || !route.isActiveAndEnabled || !flight.Hand)
            {
                Restore();
                return;
            }
            if (station) station.SetFloat("_RelayActive", route.CurrentStage >= GrayboxRoute.Stage.SecondCrossing ? 1f : 0f);
            if (!view) view = Camera.main;
            float distance = view ? Vector3.Distance(view.transform.position, flight.Hand.position) : 4;
            // Leave the harness transforms active when a wall shortens the camera boom.
            HideCoat(distance < (hidden ? 1.65f : 1.45f));
            if (!shell || flight.State == Link.Released) return;
            // Hand and DroneAnchor coincide. Offset only the visual root and its two ports.
            float weight = flight.State == Link.Linked
                ? Mathf.SmoothStep(0,1,flight.Progress * flight.HoldSeconds / .18f)
                : flight.State == Link.Ready ? 0 : 1;
            float wide = Mathf.InverseLerp(1.5f, 3.5f, distance);
            Vector3 lift = Vector3.Lerp(new Vector3(0,.17f,1.45f),new Vector3(0,1.57f,.5f),wide);
            shell.localPosition = dock + weight * lift;
        }

        void HideCoat(bool hide)
        {
            if (coat == null || hidden == hide) return;
            hidden = hide;
            foreach (Renderer part in coat)
                if (part) part.forceRenderingOff = hide;
        }

        void Restore()
        {
            if (shell) shell.localPosition = dock;
            HideCoat(false);
        }

        void OnDestroy()
        {
            if (relay && relay.sharedMaterial == station) relay.sharedMaterial = previous;
            if (station) Destroy(station);
        }

        void OnDisable() => Restore();
    }
}
