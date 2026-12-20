using System.Collections.Generic;
using UnityEngine;

namespace Signa.Visual
{
    // The relay owns activation in both routes. This actor only poses its own meshes.
    [DisallowMultipleComponent]
    public sealed class RelayWitness : MonoBehaviour
    {
        const double LucidSeconds = 10d;
        static Vector3 Home => CityLayout.District(new Vector3(-4.45f, .018f, 18.59f));
        static Vector3 Passage => CityLayout.District(new Vector3(-6.375f, 1.07f, 17.94f));

        DroneCrossing runner;
        double started;
        Transform feet, coat, head, mask, lamp, upper, lower, palm, index, distal, freeArm;
        readonly List<Object> owned = new List<Object>();

        public bool Watching => feet && Time.timeAsDouble - started >= LucidSeconds;
        public Vector3 WitnessPosition => feet ? feet.position : Home;

        public void Wake(DroneCrossing game)
        {
            if (!game || feet) return;
            runner = game;
            started = Time.timeAsDouble;
            feet = Joint(transform, "Relay listener", Vector3.zero);
            feet.SetPositionAndRotation(Home, Quaternion.Euler(0, 151, 0));
            Dress();
            Pose();
        }

        void LateUpdate()
        {
            if (feet && runner) Pose();
        }

        static float Ease(float t, float a, float b) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        void Pose()
        {
            // No accumulated frame deltas. The public state and red strip change on the same clock.
            bool watching = Watching;
            float t = (float)(Time.timeAsDouble - started);
            float rise = Ease(t, .06f, .76f);
            float turn = Ease(t, .82f, 1.56f);
            float release = Ease(t, (float)LucidSeconds, (float)LucidSeconds + .48f);
            float reach = Ease(t, 1.02f, 1.93f) * (1 - release);
            float breath = watching ? 0 : .006f * Mathf.Sin(t * 2.85f);
            Vector3 visitor = runner.FeetPosition + Vector3.up * 1.55f;
            Vector3 horizontal = visitor - feet.position;
            horizontal.y = 0;
            if (watching && horizontal.sqrMagnitude > .0025f)
                feet.rotation = Quaternion.RotateTowards(feet.rotation, Quaternion.LookRotation(horizontal),
                    195f * Time.deltaTime * release);

            coat.localPosition = new Vector3(0, breath - .032f * (1 - rise), 0);
            coat.localRotation = Quaternion.Euler(5 * (1 - rise), 19 * turn * (1 - release), 0);
            float glance = Ease(t, 3.8f, 4.23f) - Ease(t, 4.84f, 5.32f);
            Vector3 sight = visitor - head.position;
            if (sight.sqrMagnitude < .001f) sight = coat.forward;
            Quaternion look = Quaternion.LookRotation(sight);
            if (!watching)
            {
                Quaternion cue = Quaternion.LookRotation(Passage - head.position);
                look = Quaternion.Slerp(look, cue, Ease(t, .78f, 1.25f) * (1 - glance));
                look = Quaternion.Slerp(coat.rotation * Quaternion.Euler(29, -8, 6), look, rise);
                float nod = Ease(t, 4.26f, 4.47f) - Ease(t, 4.47f, 4.78f);
                look *= Quaternion.Euler(nod * 8, 0, -3 * reach);
            }
            head.rotation = look;
            mask.localPosition = new Vector3(0, .115f + (watching ? 0 : .042f * rise), .114f);
            if (lamp.gameObject.activeSelf != watching) lamp.gameObject.SetActive(watching);

            // Two rigid sleeves, then aim both index joints down the actual slit in the screen.
            Vector3 shoulder = coat.TransformPoint(new Vector3(.231f, 1.366f, .015f));
            Vector3 aim = (Passage - shoulder).normalized;
            Vector3 elbow = shoulder + .298f * Vector3.Slerp(
                coat.rotation * new Vector3(.125f, -1, .02f).normalized,
                (aim + Vector3.down * .17f).normalized, reach);
            Vector3 wrist = elbow + .271f * Vector3.Slerp(
                coat.rotation * new Vector3(.018f, -.92f, .39f).normalized,
                (Passage - elbow).normalized, reach);
            upper.SetPositionAndRotation(shoulder, Quaternion.FromToRotation(Vector3.forward, elbow - shoulder));
            lower.SetPositionAndRotation(elbow, Quaternion.FromToRotation(Vector3.forward, wrist - elbow));
            Vector3 handAim = Vector3.Slerp((wrist - elbow).normalized, (Passage - wrist).normalized, reach);
            palm.SetPositionAndRotation(wrist, Quaternion.LookRotation(handAim, Vector3.up));
            float curl = 1 - Ease(t, 1.25f, 1.79f) * (1 - Ease(t, (float)LucidSeconds, (float)LucidSeconds + .2f));
            index.localRotation = Quaternion.Euler(54 * curl, 0, 0);
            // The index sits 27 mm to one side of the wrist. Correct the final sightline from its knuckle.
            if (reach > 0)
                index.rotation = Quaternion.Slerp(index.rotation, Quaternion.LookRotation(Passage - index.position), reach);
            distal.localRotation = Quaternion.Euler(62 * curl, 0, 0);
            freeArm.localRotation = Quaternion.Euler(-7 - 12 * reach, 0, -7);
        }

        static Transform Joint(Transform parent, string label, Vector3 position)
        {
            Transform joint = new GameObject(label).transform;
            joint.SetParent(parent, false);
            joint.localPosition = position;
            return joint;
        }

        Material Cloth(string label, Color tint, float gloss = .16f)
        {
            var m = new Material(Shader.Find("Standard")) { color = tint, name = label };
            m.SetFloat("_Glossiness", gloss);
            owned.Add(m);
            return m;
        }

        // Combine details of one colour per rigid joint. There are no primitive colliders.
        sealed class Cut
        {
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<int> faces = new List<int>();

            public void Ring(Vector3 centre, Vector3 radius, int sides, bool first, float fold = 0)
            {
                int start = vertices.Count;
                for (int i = 0; i < sides; ++i)
                {
                    float a = 2 * Mathf.PI * i / sides;
                    float pleat = 1 + fold * Mathf.Sin(a * 8);
                    vertices.Add(centre + new Vector3(Mathf.Sin(a) * radius.x, 0, Mathf.Cos(a) * radius.z) * pleat);
                    if (first) continue;
                    int k = start + i, l = start + (i + 1) % sides;
                    faces.Add(k - sides); faces.Add(l - sides); faces.Add(k);
                    faces.Add(k); faces.Add(l - sides); faces.Add(l);
                }
            }

            public Cut Oval(Vector3 centre, float x, float y, float z, int n = 12)
            {
                for (int j = 0; j <= n / 2; j++)
                {
                    float angle = Mathf.PI * (2f * j / n - .5f);
                    Ring(centre + Vector3.up * (y * Mathf.Sin(angle)),
                        new Vector3(x, 0, z) * Mathf.Max(.002f, Mathf.Cos(angle)), n, j == 0);
                }
                return this;
            }

            public Mesh Sew(string label)
            {
                var m = new Mesh { name = label };
                m.SetVertices(vertices);
                m.SetTriangles(faces, 0);
                m.RecalculateNormals();
                vertices.Clear();
                faces.Clear();
                return m;
            }
        }

        void Fit(Transform joint, string label, Material finish, Cut cut)
        {
            var mesh = cut.Sew(label);
            owned.Add(mesh);
            var piece = Joint(joint, label, Vector3.zero).gameObject;
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            piece.AddComponent<MeshRenderer>().sharedMaterial = finish;
        }

        void Dress()
        {
            // QuietStreet.Tailor proportions and dye colours, with articulated hands and visor.
            var wool = Cloth("Listener wool", new Color(.16f, .207f, .219f));
            var braid = Cloth("Worn wool", new Color(.29f, .314f, .306f));
            var skin = Cloth("Listener skin", new Color(.48f, .41f, .36f));
            var ink = Cloth("Glove leather", new Color(.069f, .08f, .092f), .34f);
            var red = Cloth("Restored signal", Color.red);
            red.EnableKeyword("_EMISSION");
            red.SetColor("_EmissionColor", new Color(4, .06f, .015f));
            var c = new Cut();
            for (int s = -1; s <= 1; s += 2)
            {
                c.Oval(new Vector3(.115f*s, .33f, .041f*s), .072f, .318f, .074f);
                Vector3 heel = new Vector3(.115f*s, .057f, .055f+.041f*s);
                c.Oval(heel, .075f, .062f, .143f);
                c.Oval(heel - Vector3.up*.04f, .075f, .024f, .144f);
            }
            Fit(feet, "Shoes and gaiters", ink, c);
            coat = Joint(feet, "Tailored coat", Vector3.zero);
            Vector3[] profile = {
                new(.30f,.38f,.19f), new(.275f,.44f,.18f), new(.205f,.99f,.134f),
                new(.23f,1.29f,.155f), new(.255f,1.4f,.135f), new(.122f,1.49f,.114f),
                new(.128f,1.56f,.115f), new(0,1.56f,0)
            };
            for (int i = 0; i < profile.Length; ++i)
            {
                Vector3 r = profile[i];
                c.Ring(Vector3.up * r.y, r, 24, i == 0, .055f * Mathf.Clamp01(1.35f - r.y));
            }
            Fit(coat, "Pleated greatcoat", wool, c);
            c.Oval(new Vector3(0,1.508f,0), .142f,.042f,.126f);
            for (int i = 0; i < 5; ++i)
                c.Oval(new Vector3(-.04f, 1.335f-.086f*i, .147f-.004f*i), .012f,.012f,.009f, 8);
            Fit(coat, "High collar and fasteners", braid, c);

            head = Joint(coat, "Gaze", new Vector3(0,1.53f,0));
            c.Oval(new Vector3(0,.10f,.02f), .098f,.1315f,.104f, 20)
             .Oval(new Vector3(0,.073f,.122f), .014f,.025f,.021f)
             .Oval(new Vector3(0,.035f,.067f), .066f,.054f,.052f);
            for (int s = -1; s <= 1; s += 2)
                c.Oval(new Vector3(.095f*s,.082f,0), .015f,.031f,.021f);
            Fit(head, "Cheeks and profile", skin, c);
            c.Oval(new Vector3(0,.166f,-.021f), .111f,.106f,.116f, 20)
             .Oval(new Vector3(0,.044f,.119f), .022f,.0025f,.003f);
            for (int s = -1; s <= 1; s += 2)
                c.Oval(new Vector3(.039f*s,.112f,.116f), .015f,.0075f,.008f);
            Fit(head, "Hair and waking eyes", ink, c);
            mask = Joint(head, "Lifting visor", Vector3.zero);
            c.Oval(Vector3.zero,.093f,.017f,.018f, 20);
            for (int s = -1; s <= 1; s += 2)
                c.Oval(new Vector3(.087f*s,0,-.054f),.012f,.012f,.063f);
            Fit(mask, "Sight band", ink, c);
            lamp = Joint(mask, "Surveillance", new Vector3(0,0,.018f));
            c.Oval(Vector3.zero,.062f,.0055f,.005f,16);
            for (int s = -1; s <= 1; s += 2)
                c.Oval(new Vector3(.039f*s,0,.001f), .014f,.0085f,.006f);
            Fit(lamp, "Red lenses", red, c);

            freeArm = Joint(coat, "Left shoulder", new Vector3(-.23f,1.367f,0));
            Fit(freeArm, "Resting sleeve", wool, c.Oval(new Vector3(0,-.25f,0),.081f,.315f,.081f));
            c.Oval(new Vector3(0,-.588f,.014f),.046f,.095f,.05f)
             .Oval(new Vector3(.019f,-.595f,.054f),.017f,.048f,.019f);
            Fit(freeArm, "Left glove", ink, c);
            upper = Joint(coat, "Right shoulder", Vector3.zero);
            lower = Joint(coat, "Right elbow", Vector3.zero);
            c.Oval(new Vector3(0,0,.134f),.079f,.084f,.211f,16)
             .Oval(new Vector3(0,0,.287f),.066f,.065f,.079f);
            Fit(upper, "Sleeve", wool, c);
            Fit(lower, "Folded sleeve", wool, c.Oval(new Vector3(0,0,.13f),.071f,.072f,.188f,16));
            Fit(lower, "Turned cuff", braid, c.Oval(new Vector3(0,0,.24f),.061f,.061f,.037f));
            palm = Joint(coat, "Right wrist", Vector3.zero);
            c.Oval(new Vector3(0,0,.043f),.044f,.026f,.061f)
             .Oval(new Vector3(-.042f,-.012f,.061f),.015f,.018f,.038f);
            for (int i = 0; i < 3; ++i)
            {
                float x = -.007f + .019f * i;
                c.Oval(new Vector3(x,-.009f,.094f-.006f*i), .010f,.018f,.025f, 8)
                 .Oval(new Vector3(x,-.029f,.091f-.006f*i), .009f,.014f,.017f, 8);
            }
            Fit(palm, "Thumb and curled fingers", ink, c);
            index = Joint(palm, "Index knuckle", new Vector3(-.027f,0,.079f));
            distal = Joint(index, "Index joint", new Vector3(0,0,.047f));
            Fit(index, "Index", ink, c.Oval(new Vector3(0,0,.022f), .012f,.012f,.033f));
            Fit(distal, "Fingertip", ink, c.Oval(new Vector3(0,0,.023f), .010f,.010f,.03f));
        }

        void OnDestroy()
        {
            if (feet) Destroy(feet.gameObject);
            foreach (var asset in owned) if (asset) Destroy(asset);
        }
    }
}
