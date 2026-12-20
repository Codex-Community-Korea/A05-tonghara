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
        Material sky, deck, basin, asphalt;
        static readonly string[] Roads = {
            "East-west cross street", "North street arm", "South street arm",
            "Market apron", "Service alley floor", "West overlook", "East arcade",
            "Arcade threshold", "Market square", "Loading apron", "Loading yard"
        };
        readonly MeshRenderer[] streets = new MeshRenderer[Roads.Length];
        readonly Material[] original = new Material[Roads.Length];
        Mesh strata;
        GameObject air;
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
            if (air) air.SetActive(true);
            BindRoads();
        }
        void OnDisable()
        {
            RestoreRoads();
            if (air) air.SetActive(false);
            bank?.Dispose();
            bank = null;
        }

        // G2 makes the primitive floors in Awake. Crosswalk and lane paint are
        // separate children. Never replace a shared project material in place.
        void BindRoads()
        {
            var route = GetComponentInParent<GrayboxRoute>();
            if (!route) return;
            var forest = route.transform.Find("Forest and Market Street");
            if (!forest) return;
            var anchor = forest.Find("CrossroadsArtAnchor");
            if (!anchor) return;
            if (!asphalt)
            {
                var shader = Resources.Load<Shader>("SignaRainRoadV7");
                if (!shader || !shader.isSupported)
                {
                    Debug.LogWarning("V7 asphalt unavailable. Keeping route materials.", this);
                    return;
                }
                asphalt = new Material(shader) { name = "V7 | Rain asphalt" };
            }
            asphalt.SetVector("_Junction", anchor.position);
            for (int n = 0; n < Roads.Length; n++)
            {
                var floor = forest.Find(Roads[n]);
                if (!floor || !floor.TryGetComponent(out MeshRenderer surface)) continue;
                streets[n] = surface;
                original[n] = surface.sharedMaterial;
                // The existing tint and tiled UV property blocks remain intact.
                surface.sharedMaterial = asphalt;
            }
        }

        void RestoreRoads()
        {
            for (int n = 0; n < streets.Length; n++)
            {
                if (streets[n] && streets[n].sharedMaterial == asphalt)
                    streets[n].sharedMaterial = original[n];
                streets[n] = null;
                original[n] = null;
            }
        }

        // DroneCrossing creates its light after instantiating WorldArt.
        void Start()
        {
            if (!GetComponentInParent<DroneCrossing>()) return;
            initialized = true;
            Grow();
            Color mist = new Color32(188, 205, 211, 255);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            // Keep both sides of the first jump clear. Retain the serialized density control.
            RenderSettings.fogStartDistance = 7.5f;
            RenderSettings.fogEndDistance = 7.5f + 1.72f / Mathf.Max(.002f,density);
            RenderSettings.fogColor = mist;
            if (skyShader)
            {
                sky = new Material(skyShader);
                sky.SetColor("_Mist", mist);
                RenderSettings.skybox = sky;
                BuildBasin(mist);
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(152, 172, 185, 255);
            RenderSettings.ambientEquatorColor = new Color32(110, 129, 140, 255);
            RenderSettings.ambientGroundColor = new Color32(67, 78, 85, 255);
            RenderSettings.reflectionIntensity = .24f;

            // Keep the rooftop material independent of street wear.
            if (deckShader) deck = new Material(deckShader);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root.name == "Prototype Sun" && root.TryGetComponent(out Light sun))
                {
                    sun.transform.rotation = Quaternion.Euler(36, -162, 0);
                    sun.color = new Color32(255, 242, 218, 255);
                    sun.intensity = .78f;
                    sun.shadows = LightShadows.Soft;
                    sun.shadowStrength = .49f;
                }
                else if (deck && (root.name == "Departure" || root.name == "Landing")
                    && root.TryGetComponent(out MeshRenderer surface))
                    surface.sharedMaterial = deck;
            }
        }

        // One depth-tested mesh below the route. Shallow, uneven slices keep
        // fog behind opaque piers without asking the camera for a depth texture.
        void BuildBasin(Color mist)
        {
            const int layers = 9, side = 17;
            var points = new Vector3[layers * side * side];
            var indices = new int[layers * (side - 1) * (side - 1) * 6];
            int k = 0;
            for (int layer = 0; layer < layers; layer++)
            {
                float depth = 8 - layer;
                float height = -5.3f - depth * (1.35f + .18f * depth);
                for (int z = 0; z < side; z++)
                for (int x = 0; x < side; x++)
                {
                    int a = (layer * side + z) * side + x;
                    float drift = Mathf.PerlinNoise(.41f*x + layer*2.7f, .52f*z);
                    points[a] = new Vector3((x-8)*10, height + (drift-.5f)*1.4f, (z-5)*10);
                    if (x == 0 || z == 0) continue;
                    indices[k++] = a-side-1; indices[k++] = a-1; indices[k++] = a;
                    indices[k++] = a-side-1; indices[k++] = a; indices[k++] = a-side;
                }
            }
            strata = new Mesh { name = "Lower city air", vertices = points, triangles = indices };
            strata.UploadMeshData(true);
            basin = new Material(skyShader) { renderQueue = 2980 };
            basin.SetColor("_Mist", mist);
            basin.SetFloat("_Basin", 1);
            air = new GameObject("Valley mist");
            air.transform.SetParent(transform, false);
            air.AddComponent<MeshFilter>().sharedMesh = strata;
            var renderer = air.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = basin;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        void OnDestroy()
        {
            if (asphalt) Destroy(asphalt);
            if (air) Destroy(air);
            if (strata) Destroy(strata);
            if (basin) Destroy(basin);
            if (sky) Destroy(sky);
            if (deck) Destroy(deck);
        }
    }
}
