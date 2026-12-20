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
        static readonly int FootId = Shader.PropertyToID("_Contact");
        DroneCrossing crossing;
        Mesh layersMesh;
        Light daylight, fill, rim;
        Material tube;
        Light Accent(string label,Color color,Vector3 angles)
        {
            var light=new GameObject(label).AddComponent<Light>();
            light.transform.SetParent(transform,false);
            light.type=LightType.Directional;
            light.transform.rotation=Quaternion.Euler(angles);
            light.shadows=LightShadows.None;
            light.color=color;
            return light;
        }

        void InstallNeon()
        {
            tube=new Material(Shader.Find("Unlit/Color")){color=new Color(1,.36f,.055f)};
            var mesh=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            void Strip(Vector3 centre,float width,float height,float depth){
                var t=new GameObject("Amber tube").transform;
                t.SetParent(transform,false);
                t.position=centre;
                t.localScale=new Vector3(width,height,depth);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=t.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterial=tube;
                r.shadowCastingMode=ShadowCastingMode.Off;
            }
            foreach(var roof in new[]{CityLayout.Training,CityLayout.FirstRoof,CityLayout.Records}){
                float x=roof==CityLayout.Training?3f:3.5f;
                float z=roof==CityLayout.FirstRoof?3.5f:3f;
                for(int i=-1;i<=1;i+=2){
                    Strip(roof+new Vector3(i*(x+.135f),-.24f,0),.052f,.069f,z*1.65f);
                    Strip(roof+new Vector3(0,-.24f,i*(z+.135f)),x*1.65f,.069f,.052f);
                    Strip(roof+new Vector3(i*(x-.2f),-2.12f,-z-.142f),.078f,2.42f,.058f);
                }
            }
            Strip(new Vector3(6.17f,3.47f,22.61f),4.42f,.068f,.07f);
            Strip(new Vector3(3.62f,3.47f,27.33f),.062f,.068f,8.22f);
            Strip(new Vector3(13.12f,3.48f,22.74f),2.86f,.068f,.07f);
            Strip(new Vector3(14.82f,3.48f,27.52f),.064f,.068f,8.56f);
        }
        float lastExposure = -1, lastWood = -1;
        static readonly int WoodId = Shader.PropertyToID("_Wood");

        void SetDaylight(Vector3 p)
        {
            float open = Mathf.SmoothStep(0,1,Mathf.InverseLerp(9,25,p.z));
            float north = Mathf.SmoothStep(0,1,Mathf.InverseLerp(13,17,p.z));
            float exit = north*Mathf.SmoothStep(0,1,Mathf.InverseLerp(-16,-10.9f,p.x));
            float wood = (1-exit)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(4,7,p.z))
                          *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(21,24,p.z)))
                          *(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(1,4,p.x)))
                          *Mathf.SmoothStep(0,1,Mathf.InverseLerp(-29,-26,p.x));
            if (Mathf.Abs(open-lastExposure)<.001f && Mathf.Abs(wood-lastWood)<.001f) return;
            lastExposure = open;
            lastWood = wood;
            if (scatter) scatter.SetFloat(WoodId,wood);
            if (!daylight) return;
            // The bend opens to the east. Keep the sun direction fixed.
            float clearing = wood*north;
            open *= 1-.78f*wood;
            daylight.color = Color.Lerp(new Color32(250,211,173,255),new Color32(157,194,225,255),open);
            fill.intensity=.115f+.055f*open;
            rim.intensity=.08f+.25f*open;
            daylight.intensity = Mathf.Lerp(.74f,.34f,open)+.075f*clearing;
            daylight.shadowStrength = Mathf.Lerp(.64f,.84f,open)-.045f*wood-.035f*clearing;
        }
        Material scatter;
        GameObject volume;
        ReflectionProbe probe;
        int probeId = -1;
        bool capturePending, samplePending;
        float sampleWeight;
        Vector3 junction;
        bool savedFog;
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
            savedFog = RenderSettings.fog;
            if (volume) volume.SetActive(true);
            if (deck || sky || volume) RenderSettings.fog = !volume;
            BindRoads();
        }
        void OnDisable()
        {
            if (volume) volume.SetActive(false);
            if (initialized) RenderSettings.fog = savedFog;
            if (deck) deck.SetVector(FootId,Vector4.zero);
            if (asphalt)
            {
                asphalt.SetFloat("_Captured",0);
                asphalt.SetTexture("_StreetCube",null);
            }
            if (probe) Destroy(probe.gameObject);
            probe = null;
            probeId = -1;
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
            junction = anchor.position;
            capturePending = samplePending = true;
            sampleWeight = 0;
            asphalt.SetVector("_Junction", junction);
            for (int n = 0; n < Roads.Length; n++)
            {
                var floor = forest.Find(Roads[n]);
                if (!floor || !floor.TryGetComponent(out MeshRenderer surface)) continue;
                streets[n] = surface;
                original[n] = surface.sharedMaterial;
                // The existing tint and tiled UV property blocks remain intact.
                surface.sharedMaterial = asphalt;
            }
            PaintJunction(forest);
            // The forest vista installs the actual light before the first LateUpdate.
            // Read its material once, without changing the V2 mesh or material.
            asphalt.SetVector("_Beacon",Vector4.zero);
        }

        // Keep all 15 source objects in the route. Only replace their rendering
        // after verifying both rows are complete and sit on the expected road.
        readonly MeshRenderer[] paintSources = new MeshRenderer[15];
        bool paintBound;

        bool MeasureRow(Transform forest,string label,int start,int count,out Vector4 row,out float stride)
        {
            row = Vector4.zero;
            stride = 0;
            int seen = 0;
            float left = float.PositiveInfinity, right = float.NegativeInfinity;
            for (int i=0;i<forest.childCount;i++)
            {
                var t = forest.GetChild(i);
                if (t.name != label) continue;
                if (seen>=count || !t.TryGetComponent(out MeshRenderer r) ||
                    !r.enabled || r.forceRenderingOff || !t.gameObject.activeInHierarchy) return false;
                var b = r.bounds;
                if (seen==0) row = new Vector4(0,b.center.z-junction.z,b.extents.x,b.extents.z);
                if (Mathf.Abs(b.center.z-junction.z-row.y)>.005f ||
                    Mathf.Abs(b.extents.x-row.z)>.005f || Mathf.Abs(b.extents.z-row.w)>.005f)
                    return false;
                left = Mathf.Min(left,b.center.x);
                right = Mathf.Max(right,b.center.x);
                paintSources[start+seen++] = r;
            }
            if (seen!=count || right<=left) return false;
            stride = (right-left)/(count-1);
            int slots = 0;
            for (int i=0;i<count;i++)
            {
                float at = (paintSources[start+i].bounds.center.x-left)/stride;
                int index = Mathf.RoundToInt(at);
                if (Mathf.Abs(at-index)>.005f || (slots & (1<<index))!=0) return false;
                slots |= 1<<index;
            }
            row.x = left-junction.x;
            return true;
        }

        void PaintJunction(Transform forest)
        {
            asphalt.SetVector("_Spacing",Vector4.zero);
            if (!streets[0] || !streets[0].enabled || streets[0].forceRenderingOff ||
                !MeasureRow(forest,"Intersection crossing stripe",0,5,out var zebra,out var crossStep) ||
                !MeasureRow(forest,"Cross-street light paint",5,10,out var lane,out var laneStep)) return;
            asphalt.SetVector("_Zebra",zebra);
            asphalt.SetVector("_Lane",lane);
            asphalt.SetVector("_Spacing",new Vector4(crossStep,laneStep,1,0));
            foreach (var paint in paintSources) paint.forceRenderingOff = true;
            paintBound = true;
        }


        void RestoreRoads()
        {
            if (paintBound)
                foreach (var paint in paintSources) if (paint) paint.forceRenderingOff = false;
            paintBound = false;
            System.Array.Clear(paintSources,0,paintSources.Length);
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
            crossing = GetComponentInParent<DroneCrossing>();
            if (!crossing) return;
            initialized = true;
            Grow();
            Color mist = new Color32(83, 108, 128, 255);
            // The same depth test in Editor and player, even if Unity omitted
            // the FOG_LINEAR variants for a scene that starts with fog off.
            var haze = Resources.Load<Shader>("SignaAirV7");
            if (haze && haze.isSupported) BuildAir(haze,mist);
            RenderSettings.fog = !volume;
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
            RenderSettings.ambientSkyColor = new Color32(99, 123, 153, 255);
            RenderSettings.ambientEquatorColor = new Color32(56, 72, 94, 255);
            RenderSettings.ambientGroundColor = new Color32(32, 35, 44, 255);
            RenderSettings.reflectionIntensity = .24f;

            fill=Accent("City | blue fill",new Color(.39f,.63f,1f),new Vector3(27,-58,0));
            rim=Accent("City | amber rim",new Color(1f,.39f,.11f),new Vector3(11,72,0));
            InstallNeon();
            // Keep the rooftop material independent of street wear.
            if (deckShader) deck = new Material(deckShader);
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                if (root.name == "Prototype Sun" && root.TryGetComponent(out Light sun))
                {
                    daylight = sun;
                    RenderSettings.sun=sun;
                    sun.transform.rotation = Quaternion.Euler(32, 167, 0);
                    sun.shadows = LightShadows.Soft;
                    SetDaylight(crossing.FeetPosition);
                }
                else if (deck && (root.name == "Departure" || root.name == "Landing")
                    && root.TryGetComponent(out MeshRenderer surface))
                {
                    surface.sharedMaterial = deck;
                    if (root.name=="Landing") deck.SetFloat("_RelayTop",surface.bounds.max.y);
                }
            }
        }

        // A single indexed draw. Far slices are first so the nearest air is
        // composited last. XY are clip-plane coordinates, UV stores metres.
        void BuildAir(Shader shader, Color mist)
        {
            const int layers = 20, columns = 16, rows = 18;
            var vertices = new Vector3[layers * (columns+1) * (rows+1)];
            var metres = new Vector2[vertices.Length];
            var tris = new int[layers * columns * rows * 6];
            int n = 0, k = 0;
            for (int j = layers-1; j >= 0; j--)
            {
                float a = 5.5f + 2.58f*j + .1584f*j*j;
                float b = 5.5f + 2.58f*(j+1) + .1584f*(j+1)*(j+1);
                for (int y=0; y<=rows; y++)
                for (int x=0; x<=columns; x++)
                {
                    vertices[n] = new Vector3(2f*x/columns-1,2f*y/rows-1,0);
                    metres[n] = new Vector2((a+b)*.5f,b-a);
                    int r = n++;
                    if (x==0 || y==0) continue;
                    int l = r-columns-1;
                    tris[k++] = l-1; tris[k++] = r-1; tris[k++] = r;
                    tris[k++] = l-1; tris[k++] = r; tris[k++] = l;
                }
            }
            layersMesh = new Mesh { name = "V7 | Air depth", vertices = vertices,
                uv = metres, triangles = tris, bounds = new Bounds(Vector3.zero,Vector3.one*500f) };
            layersMesh.UploadMeshData(true);
            scatter = new Material(shader) { name = "V7 | Distance haze" };
            scatter.SetColor("_Horizon",mist);
            scatter.SetFloat("_Density",density);
            volume = new GameObject("V7 | Distance haze");
            volume.transform.SetParent(transform,false);
            volume.AddComponent<MeshFilter>().sharedMesh = layersMesh;
            var renderer = volume.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = scatter;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        // One local LDR capture after the avenue opens. The tiny influence
        // volume keeps unrelated renderers on their existing reflection setup.
        void CaptureStreet(Vector3 origin)
        {
            if (probe || !QualitySettings.realtimeReflectionProbes) return;
            var node = new GameObject("V7 | Junction colours");
            node.transform.SetParent(transform,false);
            node.transform.position = origin + Vector3.up*.36f;
            probe = node.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.size = Vector3.one*.05f;
            probe.resolution = 128;
            probe.hdr = false;
            // Exclude the player passing very close to the probe during the reveal.
            probe.nearClipPlane = 1.65f;
            probe.farClipPlane = 145;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probeId = probe.RenderProbe();
        }

        void LateUpdate()
        {
            if (!crossing) return;
            var feet = crossing.FeetPosition;
            SetDaylight(feet);
            float weight = crossing.IsGrounded && crossing.State == DroneCrossing.LinkState.Ready ? 1 : 0;
            var contact = new Vector4(feet.x,feet.y,feet.z,weight);
            if (deck) deck.SetVector(FootId,contact);
            if (!asphalt) return;
            if (capturePending)
            {
                capturePending = false;
                var vista = transform.Find("Forest | Vista");
                for (int n=0;vista && n<vista.childCount;n++)
                {
                    if (!vista.GetChild(n).TryGetComponent(out MeshRenderer part)) continue;
                    var surface = part.sharedMaterial;
                    if (!surface || surface.shader.name != "Signa/VistaV2") continue;
                    Vector4 hub = surface.GetVector("_RingOrigin");
                    if (hub.y<=junction.y || hub.z<=junction.z) continue;
                    hub.w = 1;
                    asphalt.SetVector("_Beacon",hub);
                    break;
                }
            }
            // At spawn the city is deliberately hidden. Capture the real fronts,
            // not the forest transition colour, then ease the cubemap into view.
            if (samplePending && feet.x>=-10.9f && feet.z>=junction.z-2.15f)
            {
                samplePending = false;
                CaptureStreet(junction);
            }
            asphalt.SetVector(FootId,contact);
            if (!probe) return;
            if (probeId>=0)
            {
                if (!probe.IsFinishedRendering(probeId) || !probe.texture) return;
                asphalt.SetTexture("_StreetCube",probe.texture);
                probeId = -1;
            }
            if (sampleWeight>=1 || !probe.texture) return;
            sampleWeight = Mathf.MoveTowards(sampleWeight,1,Time.deltaTime*4.5f);
            asphalt.SetFloat("_Captured",Mathf.SmoothStep(0,1,sampleWeight));
        }

        // One depth-tested mesh below the route. Shallow, uneven slices keep
        // fog behind opaque piers without asking the camera for a depth texture.
        void BuildBasin(Color mist)
        {
            const int layers = 7, side = 17;
            var points = new Vector3[layers * side * side];
            var indices = new int[layers * (side - 1) * (side - 1) * 6];
            int k = 0;
            for (int layer = 0; layer < layers; layer++)
            {
                float depth = (layers-1-layer)*(8f/(layers-1));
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
            if (volume) Destroy(volume);
            if (scatter) Destroy(scatter);
            if (layersMesh) Destroy(layersMesh);
            if (asphalt) Destroy(asphalt);
            if (air) Destroy(air);
            if (strata) Destroy(strata);
            if (basin) Destroy(basin);
            if (sky) Destroy(sky);
            if (deck) Destroy(deck);
            if (tube) Destroy(tube);
        }
    }
}
