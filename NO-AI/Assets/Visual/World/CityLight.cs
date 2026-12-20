using UnityEngine;
using UnityEngine.Rendering;

namespace Signa.Visual
{
    public sealed class CityLight : MonoBehaviour
    {
        [SerializeField] Shader skyShader;
        [SerializeField] Shader deckShader;
        [SerializeField, Range(.002f,.04f)] float density = .013f;
        Material sky, deck;

        // DroneCrossing creates its light after instantiating WorldArt.
        void Start()
        {
            if (!GetComponentInParent<DroneCrossing>()) return;
            Color mist = new Color32(194, 212, 219, 255);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = density;
            RenderSettings.fogColor = mist;
            if (skyShader)
            {
                sky = new Material(skyShader);
                sky.SetColor("_Mist", mist);
                RenderSettings.skybox = sky;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(157, 183, 206, 255);
            RenderSettings.ambientEquatorColor = new Color32(110, 139, 162, 255);
            RenderSettings.ambientGroundColor = new Color32(74, 96, 119, 255);
            RenderSettings.reflectionIntensity = .32f;

            // Only style the three G1 scene roots. Leave route objects untouched.
            if (deckShader) deck = new Material(deckShader);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root.name == "Prototype Sun" && root.TryGetComponent(out Light sun))
                {
                    sun.transform.rotation = Quaternion.Euler(40, -26, 0);
                    sun.color = new Color32(255, 242, 222, 255);
                    sun.intensity = .78f;
                    sun.shadows = LightShadows.Soft;
                    sun.shadowStrength = .48f;
                }
                else if (deck && (root.name == "Departure" || root.name == "Landing")
                    && root.TryGetComponent(out MeshRenderer surface))
                    surface.sharedMaterial = deck;
            }
        }

        void OnDestroy()
        {
            if (sky) Destroy(sky);
            if (deck) Destroy(deck);
        }
    }
}
