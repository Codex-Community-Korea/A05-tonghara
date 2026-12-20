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
        Transform anchor, shell, departing;
        Vector3 dock, departingDock;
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
            BindShell();
            var rig = flight.Hand.parent ? flight.Hand.parent.Find("Traveller") : null;
            if (rig) coat = rig.GetComponentsInChildren<Renderer>(true);
        }

        void BindShell()
        {
            // Both V4 skins can be live during a transfer. Leave their gameplay
            // anchors alone and settle the departing visual independently.
            if (departing) departing.localPosition = departingDock;
            departing = null;
            if (shell)
            {
                if (flight.State == Link.Linked && shell.gameObject.activeInHierarchy)
                {
                    departing = shell;
                    departingDock = dock;
                }
                else shell.localPosition = dock;
            }
            anchor = flight.DroneAnchor;
            shell = null;
            if (!anchor) return;
            var skin = anchor.GetComponentInChildren<RescueShell>();
            if (skin && skin.transform != anchor)
            {
                shell = skin.transform;
                dock = shell.localPosition;
            }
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
            HideCoat(!route.InCloseUp && distance < (hidden ? 1.65f : 1.45f));
            if (anchor != flight.DroneAnchor) BindShell();
            if (departing)
            {
                departing.localPosition = Vector3.MoveTowards(departing.localPosition, departingDock, 6f * Time.deltaTime);
                if (departing.localPosition == departingDock) departing = null;
            }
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
            if (departing) departing.localPosition = departingDock;
            departing = null;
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
