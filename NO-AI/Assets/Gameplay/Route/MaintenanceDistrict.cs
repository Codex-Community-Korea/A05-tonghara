using UnityEngine;

namespace Signa
{
    sealed class MaintenanceDistrict
    {
        public enum Preparation { None, Tools, Power }

        static readonly Vector3 LatchLocal = new(0, .45f, 15.8f);
        public static readonly Vector3 LatchPosition = CityLayout.District(LatchLocal);
        public static readonly Vector3 FirstRelayPosition = CityLayout.District(new Vector3(-5.05f, .45f, 19.35f));
        public static readonly Vector3 FirstRelayCheckpoint = CityLayout.District(new Vector3(-5.45f, .08f, 19.25f));
        static readonly Vector3 ToolLocal = new(-5.7f, -.56f, 11.7f);
        internal static readonly Vector3 ToolStation = CityLayout.District(ToolLocal);
        static readonly Vector3 PowerLocal = new(11.55f, 1.23f, 12.65f);
        internal static readonly Vector3 PowerStation = CityLayout.District(PowerLocal);
        static readonly Vector3[] FilmingLocal =
        {
            new(8.85f, -1.42f, 23.8f),
            new(13, -2.42f, 25),
            new(9.7f, -1.42f, 27.5f)
        };

        public static readonly Vector3[] FilmingCheckpoints = System.Array.ConvertAll(FilmingLocal, CityLayout.District);

        readonly GrayboxRoute route;
        readonly Transform root;
        readonly GameObject[] terminals;
        readonly GameObject latch;
        readonly GameObject tools;
        readonly GameObject power;
        readonly GameObject shortcut;
        float hold;
        bool holding;

        public bool Unlocked { get; private set; }
        public bool NearLatch { get; private set; }
        public float LatchProgress => Mathf.Clamp01(hold / 1.25f);
        public bool LatchWindow => hold >= .65f && hold <= 1.05f;
        public bool MissedLatch { get; private set; }
        public bool ToolsReady { get; private set; }
        public bool PowerReady { get; private set; }
        public bool Prepared => ToolsReady && PowerReady;

        public MaintenanceDistrict(GrayboxRoute route, bool filming)
        {
            this.route = route;
            root = new GameObject("Maintenance District").transform;
            root.SetParent(route.transform, false);

            // Both routes join behind RELAY without placing collision on either landing roof.
            Level("West service alley", -5.5f, -1, 11.9f, 3.1f, 5.9f);
            Steps("West entrance stairs", new Vector3(-3f, 0, 10.6f), Vector3.left, 0, -1, 5, 1.8f);
            Steps("West return stairs", new Vector3(-4.725f, -1, 14.8f), Vector3.forward, -1, 0, 5, 4.65f);
            Level("East maintenance deck", 8.4f, .8f, 11.9f, 9.2f, 5.9f);
            Steps("East entrance stairs", new Vector3(3f, 0, 10.6f), Vector3.right, 0, .8f, 4, 1.8f);
            Steps("East return stairs", new Vector3(7.7f, .8f, 14.8f), Vector3.forward, .8f, 0, 4, 10.6f);
            // Fit the two service aprons to the main roof. Keep the entrance
            // steps, the timed latch and the diagonal approach unobstructed.
            foreach (var strip in new[] {new Vector2(9.325f, .75f), new Vector2(13f, 3f)})
            {
                Level("Tool deck sill", -3.725f, -1, strip.x, .45f, strip.y);
                Level("Power deck sill", 3.65f, 0, strip.x, .3f, strip.y);
            }
            // Grates between the two widened flights, the roof and the hinge.
            // The guards and closed shortcut still require the two service stops.
            Level("Tool deck sill", -2.525f, -.008f, 14.65f, 2.85f, .30f);
            Level("Power deck sill", 2.45f, -.008f, 14.65f, 2.70f, .30f);
            Level("Maintenance junction", 3, 0, 17.05f, 19.8f, 1.8f);
            Level("Latch shelf", 0, 0, 15.8f, 4.8f, 2f);
            Level("Relay return bridge", 0, 0, 14.43f, 2.2f, 1.08f);
            // The unlocked gate also clears a shoulder-width margin for the
            // diagonal flight to Records at low render rates.
            shortcut = Block("Relay shortcut gate", new Vector3(.48f, .75f, 14.83f), new Vector3(3.16f, 1.5f, .16f), true, .35f);
            Block("Left latch shelf guard", new Vector3(-2.525f, .75f, 14.83f), new Vector3(2.85f, 1.5f, .16f), true, .38f);
            Block("Right latch shelf guard", new Vector3(2.93f, .75f, 14.83f), new Vector3(1.74f, 1.5f, .16f), true, .38f);
            Block("Stopped fan", new Vector3(0, 2.2f, 16.55f), new Vector3(2.4f, 1.1f, .35f), false, .28f);
            Block("West alley pipe", new Vector3(-6.9f, -.55f, 11.8f), new Vector3(.28f, .28f, 4.9f), false, .38f);
            Block("East rail", new Vector3(12.9f, 1.28f, 11.9f), new Vector3(.14f, .95f, 5.7f), true, .35f);
            tools = Block("Tool locker", ToolLocal, new Vector3(.95f, .88f, .65f), false, .3f);
            power = Block("Manual power panel", PowerLocal, new Vector3(.7f, .86f, .55f), false, .3f);
            Sign("TOOLS", ToolLocal + new Vector3(0, .62f, -.35f));
            Sign("POWER", PowerLocal + new Vector3(0, .62f, -.3f));
            if (route.PlaceUrbanProp(route.powerCabinetArt, "CC0 Manual power cabinet", PowerStation - Vector3.up * .43f, 90, .92f, root))
                power.GetComponent<Renderer>().enabled = false;
            latch = Block("Manual latch", LatchLocal, new Vector3(.65f, .9f, .55f), false, .34f);
            Sign("SERVICE  /  FAN", new Vector3(0, 2.25f, 16.32f));
            Level("Relay alcove floor", -5.35f, 0, 19.1f, 3.25f, 2.75f);
            Block("Relay alcove screen", new Vector3(-4.80f, 1.03f, 17.94f), new Vector3(2.22f, 2.06f, .25f), true, .31f);
            Block("Relay alcove west wall", new Vector3(-6.93f, 1.03f, 19.18f), new Vector3(.18f, 2.06f, 2.5f), true, .37f);
            Block("Relay alcove east wall", new Vector3(-3.83f, 1.03f, 19.18f), new Vector3(.18f, 2.06f, 2.5f), true, .36f);
            Block("Relay alcove end wall", new Vector3(-5.35f, 1.03f, 20.38f), new Vector3(3.25f, 2.06f, .18f), true, .36f);
            Sign("RELAY", new Vector3(-5.2f, 1.65f, 20.26f));


            // One continuous slab between the arrival hall and the stairs.
            // The footprint matches the roof, including both outer shoulders.
            var centre = CityLayout.Records + new Vector3(0,-.14f,3 + CityLayout.Gallery*.5f);
            route.Box("Records gallery", centre, new Vector3(7,.28f,CityLayout.Gallery), true, root,.48f);
            Level("Records top landing", 9.5f, -1.5f, 23.7f, 1.1f, 2.1f);
            Steps("Records service stairs", new Vector3(9.95f, -1.5f, 23.7f), Vector3.right, -1.5f, -2.5f, 5, 1.9f);
            // Fill only the internal slot between the landing and the lower
            // alley. The open sides of the building remain real fall boundaries.
            Level("Records access deck", 10.15f, -2.5f, 25.175f, 2.3f, 1.05f);
            Level("Records drain cover", 10.90f, -2.5f, 26, .8f, .7f);
            Level("Records middle cover", 10.90f, -2.5f, 28.38f, .8f, .71f);
            Level("Records alley", 12.8f, -2.5f, 26.55f, 3f, 7.5f);
            Level("Return rooftop landing", 9.7f, -1.5f, 28.85f, 1.6f, 6.3f);
            Steps("Short return stairs", new Vector3(11.9f, -2.5f, 27.1f), Vector3.left, -2.5f, -1.5f, 5, 1.8f);
            Steps("Street-end return stairs", new Vector3(11.9f, -2.5f, 29.65f), Vector3.left, -2.5f, -1.5f, 5, 1.8f);
            if (!route.PlaceUrbanProp(route.streetLampArt, "CC0 Records alley lamp", CityLayout.District(new Vector3(13.8f, -2.5f, 25.1f)), 90, 2.7f, root))
                Block("Alley lamp", new Vector3(13.8f, -1.15f, 25.1f), new Vector3(.16f, 2.7f, .16f), false, .88f);
            Block("Return ventilation tower", new Vector3(10.1f, -.25f, 30.65f), new Vector3(.65f, 2.5f, .65f), true, .3f);

            if (!filming)
            {
                // Service panel on the far side of the tower, with two short bars and a long one.
                var panel = new Vector3(10.1f, -.55f, 31f);
                Block("Echo receiver", panel, new Vector3(.58f,.68f,.09f), false,.15f);
                for (int i=0; i<3; i++)
                    Block("Echo code", panel + new Vector3((i-1)*.15f,0,.055f),
                        new Vector3(.08f,i==2 ? .42f : .14f,.03f),false,.97f);
                return;
            }
            terminals = new GameObject[FilmingCheckpoints.Length];
            for (int i = 0; i < terminals.Length; i++)
                terminals[i] = Block($"Relay {i + 2}", FilmingLocal[i] + Vector3.up * .35f,
                    new Vector3(.58f, .72f, .58f), false, .34f);
        }

        public void ReadLatch(bool held, float dt, Vector3 feet, bool grounded)
        {
            NearLatch = grounded && Vector3.Distance(feet, LatchPosition) <= 1.45f;
            if (Unlocked || !Prepared) return;
            if (!NearLatch)
            {
                ResetInput();
                return;
            }
            if (held)
            {
                if (!holding) MissedLatch = false;
                holding = true;
                hold += dt;
            }
            else if (holding)
            {
                Unlocked = LatchWindow;
                MissedLatch = !Unlocked;
                ResetInput();
                if (Unlocked) latch.transform.localScale = new Vector3(.65f, .4f, .55f);
            }
        }

        internal bool AtPower(Vector3 feet) => Vector3.Distance(feet, PowerStation) <= 1.35f;

        public Preparation Prepare(Vector3 feet, bool grounded)
        {
            if (!grounded) return Preparation.None;
            if (!ToolsReady && Vector3.Distance(feet, ToolStation) <= 1.35f)
            {
                ToolsReady = true;
                tools.transform.localScale = new Vector3(.95f, .38f, .65f);
                return Preparation.Tools;
            }
            if (!PowerReady && AtPower(feet))
            {
                // The cabinet has its own service kit. The original lower
                // locker still works for players exploring the old alley.
                ToolsReady = true;
                PowerReady = true;
                power.transform.localScale = new Vector3(.7f, .58f, .55f);
                return Preparation.Power;
            }
            return Preparation.None;
        }

        public void OpenShortcut() => shortcut.SetActive(false);

        public bool TryActivate(int activeCount, Vector3 feet, bool grounded)
        {
            int index = activeCount - 1;
            if (!grounded || index < 0 || index >= FilmingCheckpoints.Length ||
                Vector3.Distance(feet, FilmingCheckpoints[index]) > 1.25f)
                return false;
            terminals[index].transform.localScale = new Vector3(.58f, .34f, .58f);
            return true;
        }

        public void ResetInput()
        {
            hold = 0;
            holding = false;
        }

        void Level(string name, float x, float top, float z, float width, float length) =>
            Block(name, new Vector3(x, top - .14f, z), new Vector3(width, .28f, length), true, .48f);

        void Steps(string name, Vector3 start, Vector3 direction, float from, float to, int count, float width)
        {
            const float run = .34f;
            for (int i = 0; i < count; i++)
            {
                Vector3 position = start + direction * (run * (i + .5f));
                float top = Mathf.Lerp(from, to, (i + 1f) / count);
                Level(name, position.x, top, position.z,
                    direction.x == 0 ? width : run + .035f, direction.z == 0 ? width : run + .035f);
            }
        }

        void Sign(string text, Vector3 position) => route.MakeSign(text, CityLayout.District(position), root, 90);

        GameObject Block(string name, Vector3 position, Vector3 size, bool solid, float shade) =>
            route.Box(name, CityLayout.District(position), CityLayout.DistrictSize(size), solid, root, shade);
    }
}
