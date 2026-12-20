using UnityEngine;
using UnityEngine.Rendering;

namespace Signa.Visual
{
    [DefaultExecutionOrder(300)]
    public sealed class CityLight : MonoBehaviour
    {
        [SerializeField] Shader skyShader;
        [SerializeField] Shader deckShader;
        [SerializeField, Range(.002f,.04f)] float density = .013f;
        Material sky, deck;
        Sunbank bank;
        bool initialized;

        void OnEnable()
        {
            if (initialized) Grow();
        }

        void Grow()
        {
            bank = new Sunbank();
            bank.Install(transform);
        }
        void OnDisable()
        {
            bank?.Dispose();
            bank = null;
        }

        // DroneCrossing creates its light after instantiating WorldArt.
        void Start()
        {
            if (!GetComponentInParent<DroneCrossing>()) return;
            initialized = true;
            Grow();
            Color mist = new Color32(204, 220, 226, 255);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            // Keep both sides of the first jump clear. Retain the serialized density control.
            RenderSettings.fogStartDistance = 17f;
            RenderSettings.fogEndDistance = 17f + 1.3f / Mathf.Max(.002f,density);
            RenderSettings.fogColor = mist;
            if (skyShader)
            {
                sky = new Material(skyShader);
                sky.SetColor("_Mist", mist);
                RenderSettings.skybox = sky;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(161, 184, 207, 255);
            RenderSettings.ambientEquatorColor = new Color32(118, 146, 164, 255);
            RenderSettings.ambientGroundColor = new Color32(86, 99, 108, 255);
            RenderSettings.reflectionIntensity = .32f;

            // Only style the three G1 scene roots. Leave route objects untouched.
            if (deckShader) deck = new Material(deckShader);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root.name == "Prototype Sun" && root.TryGetComponent(out Light sun))
                {
                    sun.transform.rotation = Quaternion.Euler(48, -48, 0);
                    sun.color = new Color32(255, 232, 193, 255);
                    sun.intensity = .89f;
                    sun.shadows = LightShadows.Soft;
                    sun.shadowStrength = .46f;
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
