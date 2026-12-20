using System.Collections.Generic;
using UnityEngine;

namespace Signa.Visual
{
    // GrayboxRoute creates these world labels in Awake. MaintenanceArt owns
    // their plates and character sizes. Neither the font nor the HUD is edited.
    internal sealed class RouteSignDepth
    {
        readonly List<(MeshRenderer mesh, Material original, Material ink)> bound = new(9);
        readonly Dictionary<Material,Material> inks = new();
        Transform west, alley;
        Quaternion westRotation;
        Vector3 alleyScale;

        internal void Attach(Transform owner)
        {
            if (!owner || bound.Count != 0) return;
            var shader = Resources.Load<Shader>("SignaRouteText");
            if (!shader || !shader.isSupported)
            {
                Debug.LogWarning("V3 | SignaRouteText unavailable. Retaining original world labels.",owner);
                return;
            }

            // Two object names contain a literal slash. Transform.Find would
            // interpret those as hierarchy separators, so inspect direct children.
            var street = owner.Find("Forest and Market Street");
            if (street)
            {
                foreach (Transform item in street)
                {
                    if (item.name is not ("STAIRS" or "SERVICE ALLEY" or "CLOSED  /  MARKET WEST")) continue;
                    if (!Bind(item,shader)) continue;
                    if (item.name == "CLOSED  /  MARKET WEST")
                    {
                        // This one sign was spawned perpendicular to its west
                        // shutter, burying half of the word when depth is enabled.
                        var shutter = street.Find("West dead end shutter");
                        if (!shutter) continue;
                        west = item;
                        westRotation = west.localRotation;
                        west.rotation = Quaternion.LookRotation(-shutter.right,shutter.up);
                    }
                    else if (item.name == "SERVICE ALLEY")
                    {
                        // MarketFront.SignBracket is 2.43 m wide. Keep full letter
                        // height. Leave room for the post on oblique approaches.
                        float span = item.GetComponent<MeshRenderer>().localBounds.size.x * Mathf.Abs(item.lossyScale.x);
                        if (span <= 2.066f) continue;
                        alley = item;
                        alleyScale = item.localScale;
                        alley.localScale = new Vector3(alleyScale.x * (2.066f/span),alleyScale.y,alleyScale.z);
                    }
                }
            }
            var service = owner.Find("Maintenance District");
            if (service)
                foreach (Transform item in service)
                    if (item.name is "TOOLS" or "POWER" or "SERVICE  /  FAN" or "RELAY")
                        Bind(item,shader);
            Bind(owner.Find("Graybox Rooftops/Relay Building/Relay Roof Label"),shader);
            Bind(owner.Find("Graybox Rooftops/Records Building/Records Roof Label"),shader);
            if (bound.Count != 0) Font.textureRebuilt += RefreshAtlases;
        }

        bool Bind(Transform item, Shader shader)
        {
            if (!item || !item.TryGetComponent(out TextMesh label) ||
                !item.TryGetComponent(out MeshRenderer mesh)) return false;
            var original = mesh.sharedMaterial;
            var source = label.font ? label.font.material : original;
            if (!source || !source.mainTexture) source = original;
            if (!source || !source.mainTexture) return false;
            if (!inks.TryGetValue(source,out var ink))
            {
                ink = new Material(shader)
                {
                    name = "V3 | World sign ink",
                    mainTexture = source.mainTexture
                };
                if (source.HasProperty("_Color")) ink.color = source.color;
                inks.Add(source,ink);
            }
            bound.Add((mesh,original,ink));
            mesh.sharedMaterial = ink;
            return true;
        }

        void RefreshAtlases(Font _)
        {
            // A dynamic font can replace its atlas when requesting new glyphs.
            foreach (var pair in inks)
                if (pair.Key && pair.Value && pair.Key.mainTexture)
                    pair.Value.mainTexture = pair.Key.mainTexture;
        }

        internal void Detach()
        {
            Font.textureRebuilt -= RefreshAtlases;
            foreach (var entry in bound)
                if (entry.mesh && entry.mesh.sharedMaterial == entry.ink)
                    entry.mesh.sharedMaterial = entry.original;
            if (west) west.localRotation = westRotation;
            if (alley) alley.localScale = alleyScale;
            west = alley = null;
            bound.Clear();
            foreach (var ink in inks.Values) if (ink) Object.Destroy(ink);
            inks.Clear();
        }
    }
}
