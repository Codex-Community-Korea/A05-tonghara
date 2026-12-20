using UnityEngine;

namespace Signa
{
    public static class CityLayout
    {
        public static readonly Vector3 Spawn = new(0, .08f, .2f);
        public static readonly Vector3 Training = new(12, 6, 31);
        public static readonly Vector3 TrainingSize = new(6, .5f, 6);
        public static readonly Vector3 TrainingStop = new(13, 6.08f, 32);
        public static readonly Vector3 FirstAnchor = new(13, 7.7f, 33.5f);
        public static readonly Vector3 FirstVelocity = new(3.6f, 0, 4.8f);
        public static readonly Vector3 DistrictOffset = new(5,0,6);
        public static readonly Vector3 FirstRoof = new Vector3(22,4.5f,43) + DistrictOffset;
        public static readonly Vector3 FirstRoofSize = new(7, .5f, 7);
        public static readonly Vector3 TransferDrop = FirstRoof + Vector3.up*1.74f;
        public static readonly Vector3 Records = District(new Vector3(6, -1.5f, 25));
        public static readonly Vector3 RecordsSize = new(7, .5f, 6);

        // Service and filming routes extend east from the first landing instead of following the approach axis.
        public static Vector3 District(Vector3 local) => FirstRoof + new Vector3(local.z - 11, local.y, local.x);
        public static Vector3 DistrictDirection(Vector3 local) => new(local.z, local.y, local.x);
        public static Vector3 DistrictSize(Vector3 local) => new(local.z, local.y, local.x);

        public static bool OnRoof(Vector3 feet, Vector3 center, Vector3 size, float margin = .31f) =>
            Mathf.Abs(feet.y - center.y) < .31f && Mathf.Abs(feet.x - center.x) <= size.x * .5f + margin &&
            Mathf.Abs(feet.z - center.z) <= size.z * .5f + margin;
    }

    sealed class ForestCityGeometry
    {
        readonly GrayboxRoute route;
        readonly Transform root;

        public ForestCityGeometry(GrayboxRoute route)
        {
            this.route = route;
            root = new GameObject("Forest and Market Street").transform;
            root.SetParent(route.transform, false);
            Shelter();
            Streets();
            Promenade();
            Market();
            Skyline();
        }

        void Shelter()
        {
            Floor("Log shelter floor", 0, 0, .2f, 8, 7, .43f);
            Box("Shelter back", new Vector3(0, 1.25f, -3.3f), new Vector3(8, 2.5f, .45f), true, .32f);
            Box("Shelter west", new Vector3(-3.9f, 1.25f, .2f), new Vector3(.4f, 2.5f, 7), true, .35f);
            Box("Shelter east", new Vector3(3.9f, 1.25f, .2f), new Vector3(.4f, 2.5f, 7), true, .35f);
            Box("Shelter roof", new Vector3(0, 2.75f, .2f), new Vector3(8.4f, .35f, 7.4f), true, .36f);
            for (int i = 0; i < 5; i++)
            {
                Box("Log end west", new Vector3(-2.73f, .27f + i * .47f, 3.55f), new Vector3(2.42f, .42f, .45f), true, .29f + i * .022f);
                Box("Log end east", new Vector3(2.73f, .27f + i * .47f, 3.55f), new Vector3(2.42f, .42f, .45f), true, .29f + i * .022f);
            }
            route.SetTint(Box("Log bench", new Vector3(2.65f, .28f, 1.7f), new Vector3(1.55f, .56f, .48f), false, .5f),
                new Color(.52f, .36f, .2f));
            route.SetTint(Box("Stacked firewood", new Vector3(-2.6f, .42f, 5.7f), new Vector3(.9f, .84f, .8f), false, .4f),
                new Color(.48f, .33f, .22f));
            ForestFloor("Shelter clearing", 0, 4.55f, 8, 2.2f);
            ForestFloor("Trail left bend", -1.42f, 7.1f, 6.85f, 3.1f);
            ForestFloor("Trail behind retaining wall", -3, 11.6f, 3.22f, 7.1f);
            ForestFloor("Trail approach", -3, 15.4f, 3.3f, 1.2f);
            // Continuous soil below the tree line and the two trail shoulders.
            // The original walls still limit access to the clearing and path.
            var soil = Floor("Forest understory", -2.5f, -.08f, 2.1f, 32, 27.8f, .26f);
            route.SetTint(soil, new Color(.19f, .22f, .16f));
            Box("Clearing west brush edge", new Vector3(-3.9f, .8f, 4.52f), new Vector3(.26f, 1.6f, 2.2f), true, .39f);
            Box("Clearing east brush edge", new Vector3(3.9f, .8f, 4.52f), new Vector3(.26f, 1.6f, 2.2f), true, .39f);
            Box("Clearing north brush edge", new Vector3(2.9f, .8f, 5.53f), new Vector3(2.0f, 1.6f, .25f), true, .39f);
            Box("Trail bend west edge", new Vector3(-4.76f, .8f, 6.1f), new Vector3(.24f, 1.6f, 1.25f), true, .39f);
            // A walkable side loop rejoins the original trail before the junction.
            ForestFloor("Forest glade west", -7.305f, 10.55f, 5.39f, 8f);
            Box("Glade south", new Vector3(-7.32f, .8f, 6.63f), new Vector3(5.36f, 1.6f, .22f), true, .42f);
            Box("Glade north", new Vector3(-7.32f, .8f, 14.45f), new Vector3(5.36f, 1.6f, .22f), true, .42f);
            Box("Forest retaining wall west", new Vector3(-9.85f, 1.03f, 10.55f), new Vector3(.35f, 2.06f, 8), true, .42f);
            Box("Forest retaining wall east", new Vector3(-1.35f, 1.36f, 11.75f), new Vector3(.35f, 2.72f, 7.5f), true, .47f);
            Box("Forest bend boundary", new Vector3(1.7f, .95f, 7), new Vector3(.32f, 1.9f, 3.1f), true, .37f);
            Box("Trail face at bend", new Vector3(.2f, .92f, 8.67f), new Vector3(2.82f, 1.84f, .35f), true, .37f);
            for (int i = 0; i < 9; i++)
            {
                float z = 2.3f + i * 1.43f;
                Tree(i < 3 ? -6.6f - (i % 2) * 1.8f : -9.25f, z, 3.5f + i % 3);
                Tree(4.4f + (i % 3) * 1.55f, z - 1.4f, 4 + i % 4);
            }
            // R2 refuge art and the locked-window camera resolve these anchors by name.
            Transform refugeAnchors = new GameObject("Graybox Courtyard").transform;
            refugeAnchors.SetParent(route.transform, false);
            GrayboxRoute.AddReference(refugeAnchors, "WindowAnchor", new Vector3(3.57f, 1.46f, 1.1f),
                Quaternion.Euler(0, -90, 0));
            GrayboxRoute.AddReference(refugeAnchors, "WestPlanterAnchor", new Vector3(-3.12f, 0, 4.5f), Quaternion.identity);
            GrayboxRoute.AddReference(refugeAnchors, "EastPlanterAnchor", new Vector3(3.0f, 0, 4.5f), Quaternion.identity);
            GrayboxRoute.AddReference(refugeAnchors, "GateAnchor", new Vector3(-3, 0, 15.43f), Quaternion.identity);
            GrayboxRoute.AddReference(root, "LogShelterArtAnchor", new Vector3(0, 0, .2f), Quaternion.identity);
            GrayboxRoute.AddReference(root, "LogBenchAnchor", new Vector3(2.65f, 0, 1.7f), Quaternion.identity);
            GrayboxRoute.AddReference(root, "ForestRetainingWallAnchor", new Vector3(-1.35f, 0, 11.75f), Quaternion.identity);
        }

        void Streets()
        {
            GrayboxRoute.ApplyUrbanSurface(Floor("East-west cross street", .5f, 0, 19.0f, 23.2f, 6.1f, .55f),
                route.pavementArt, 8, 2);
            GrayboxRoute.ApplyUrbanSurface(Floor("North street arm", -3, 0, 25.73f, 6.05f, 7.38f, .52f),
                route.pavementArt, 2, 5);
            GrayboxRoute.ApplyUrbanSurface(Floor("South street arm", -3, -.006f, 15.47f, 6.05f, 1.18f, .52f),
                route.pavementArt, 2, 1);
            Box("West dead end shutter", new Vector3(-10.9f, 1.6f, 19), new Vector3(.35f, 3.2f, 6), true, .36f);
            Box("North closed road barriers", new Vector3(-3, .82f, 29.1f), new Vector3(6.1f, 1.64f, .37f), true, .43f);
            Box("South street retaining wall", new Vector3(4.3f, .83f, 16.0f), new Vector3(13.15f, 1.66f, .34f), true, .47f);
            Box("South west curb wall", new Vector3(-7.9f, .94f, 16.0f), new Vector3(6.3f, 1.88f, .32f), true, .44f);
            for (int i = 0; i < 10; i++)
                Box("Cross-street light paint", new Vector3(-9.6f + i * 1.92f, .016f, 19.1f), new Vector3(1.05f, .026f, .09f), false, .79f);
            for (int i = 0; i < 5; i++)
                Box("Intersection crossing stripe", new Vector3(-5.5f + i * 1.18f, .02f, 20.8f), new Vector3(.53f, .028f, 1.48f), false, .83f);
            route.MakeSign("CLOSED  /  MARKET WEST", new Vector3(-10.65f, 2.18f, 19), root);
            GrayboxRoute.AddReference(root, "CrossroadsArtAnchor", new Vector3(-3, 0, 19), Quaternion.identity);
            route.PlaceUrbanProp(route.streetLampArt, "CC0 Crossroads street lamp", new Vector3(.2f, 0, 18.1f), 15, 3.25f, root);
            route.PlaceUrbanProp(route.roadBarrierArt, "CC0 Closed road barrier", new Vector3(-3, 0, 28.48f), 0, .83f, root);
        }

        // Close the gaps between the two street arms and the service ramp.
        // Heights match the old collision surfaces. Leave the roof gap intact.
        void Promenade()
        {
            void Pave(string label, float left, float right, float near, float far)
            {
                var slab = Floor(label, (left+right)*.5f, 0, (near+far)*.5f,
                    right-left, far-near, .52f);
                GrayboxRoute.ApplyUrbanSurface(slab, route.pavementArt, 3, 3);
            }
            void Rail(string label, float x, float z, float w, float d)
            {
                var rail = Box(label, new Vector3(x, .57f, z), new Vector3(w, 1.14f, d), true, .34f);
                route.SetTint(rail, new Color(.21f,.26f,.28f));
            }
            Pave("West overlook", -11.1f, -6.025f, 22.05f, 29.42f);
            Pave("East arcade", .025f, 3.9f, 22.05f, 29.42f);
            Pave("Arcade threshold", 3.9f, 4.4f, 22.05f, 23.05f);
            Pave("Market square", 12.1f, 22, 15.95f, 20.61f);
            Pave("Loading apron", 16, 22, 20.61f, 21.4f);
            Pave("Loading yard", 17.75f, 22, 21.4f, 29.45f);
            Rail("West overlook rail", -8.55f, 29.1f, 5.1f, .2f);
            Rail("East arcade rail", 1.96f, 29.1f, 3.92f, .2f);
            Rail("West parapet", -10.92f, 25.68f, .2f, 7.52f);
            Rail("Loading parapet", 21.86f, 22.72f, .2f, 13.5f);
            Rail("Yard north rail", 19.45f, 29.32f, 5.1f, .2f);
            Rail("Market south curb", 16.4f, 16.04f, 11.2f, .18f);
        }

        void Market()
        {
            Floor("Market apron", 10.2f, .012f, 22.05f, 11.6f, 2.88f, .61f);
            // The void under the exterior stair used to extend down into the skybox.
            GrayboxRoute.ApplyUrbanSurface(Floor("Covered loading bay", 10.0225f, 0, 25.735f,
                3.245f, 4.53f, .37f), route.pavementArt, 2, 3);
            GrayboxRoute.ApplyUrbanSurface(Box("Bay end", new Vector3(10.025f, 2.66f, 27.94f),
                new Vector3(3.25f, 5.32f, .16f), true, .34f), route.brickArt, 2, 3);
            Floor("Service alley floor", 16.0f, 0, 26.3f, 3.5f, 9.8f, .45f);
            GrayboxRoute.ApplyUrbanSurface(Box("Market left block", new Vector3(6.15f, 2.7f, 27.3f),
                new Vector3(4.5f, 5.4f, 8.5f), true, .46f), route.brickArt, 3, 2);
            Box("Market right block", new Vector3(13.12f, 2.7f, 27.5f), new Vector3(2.95f, 5.4f, 8.8f), true, .54f);
            Box("Left loading shutter", new Vector3(6.85f, 1.26f, 22.99f), new Vector3(2.6f, 2.52f, .19f), false, .28f);
            Box("Right service shutter", new Vector3(13, 1.44f, 23.02f), new Vector3(2, 2.88f, .18f), false, .29f);
            Box("Market awning", new Vector3(6.4f, 3.12f, 22.55f), new Vector3(4.1f, .24f, 1.2f), false, .35f);
            for (int i = 0; i < 8; i++)
            {
                Box("Shutter ribs", new Vector3(6.85f, .35f + i * .27f, 22.86f), new Vector3(2.59f, .035f, .06f), false, .61f);
                Box("Exterior stair treads", new Vector3(6.1f + i * .53f, .12f + i * .38f, 21.85f),
                    new Vector3(.25f, .085f, 1.95f), false, .39f);
                Box("Loading pipes", new Vector3(14.63f, .3f + i * .45f, 27.6f), new Vector3(.22f, .17f, 3.4f), false, .40f);
            }

            Ramp("Exterior steel stair lower", new Vector3(6, 0, 21.55f), new Vector3(10.3f, 2.8f, 21.55f), 2.15f);
            Floor("Exterior stair turning landing", 10.91f, 2.8f, 21.95f, 1.6f, 2.15f, .54f);
            Ramp("Exterior steel stair upper", new Vector3(10.03f, 2.8f, 22.65f), new Vector3(10.03f, 6, 27.28f), 3.23f);
            Floor("Exterior stair roof threshold", 10.03f, 6, 27.75f, 3.23f, 1.0f, .46f);

            Ramp("Alley service ramp", new Vector3(16.17f, 0, 29.45f), new Vector3(16.17f, 2.95f, 33.8f), 3.15f);
            Floor("Alley turning landing", 16.17f, 2.95f, 34.63f, 3.15f, 1.68f, .48f);
            Ramp("Service stair upper", new Vector3(15.5f, 2.95f, 34.4f), new Vector3(11.1f, 6, 34.4f), 2.05f);
            Floor("Service roof threshold", 10.62f, 6, 34.45f, 1.15f, 1.8f, .45f);
            Box("Alley dead end loading gate", new Vector3(17.65f, .85f, 24.1f), new Vector3(.24f, 1.7f, 4.2f), true, .4f);
            // Protect the exposed edges of both landings without blocking the approach.
            Box("Outer landing curb", new Vector3(11.66f, 3.31f, 21.79f),
                new Vector3(.1f, 1.02f, 1.74f), true, .32f);
            Box("Service landing curb", new Vector3(16.2f, 3.44f, 35.4f),
                new Vector3(3.17f, .98f, .12f), true, .31f);
            route.MakeSign("STAIRS", new Vector3(7.2f, 2.4f, 22.75f), root);
            route.MakeSign("SERVICE ALLEY", new Vector3(15.65f, 2.13f, 23.15f), root);
            GrayboxRoute.AddReference(root, "MarketEntranceArtAnchor", new Vector3(7, 0, 22.95f), Quaternion.identity);
            route.PlaceUrbanProp(route.airconArt, "CC0 Market exterior air conditioner", new Vector3(14.8f, 3.6f, 26.3f),
                90, .66f, root);
        }

        void Skyline()
        {
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 7; i++)
            {
                float x = side < 0 ? -17 - (i % 3) * 4 : 34 + (i % 3) * 8;
                float z = 15 + i * 12;
                if (side > 0 && i >= 2) x += 14;
                float height = 15 + (i * 7 % 16);
                Box("District skyline mass", new Vector3(x, height * .5f - 9.5f, z),
                    new Vector3(5.5f + i % 3, height, 8 + i % 4), false, .39f + .035f * (i % 3));
            }

            Vector3 ring = new(42, 14, 58);
            for (int i = 0; i < 36; i++)
            {
                float angle = i * Mathf.PI / 18;
                var section = Box("Ring landmark segment",
                    ring + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 5.7f,
                    new Vector3(1.07f, .67f, .84f), false, .78f);
                section.transform.rotation = Quaternion.Euler(0, 0, i * 10 + 90);
            }
            Box("West ring support", ring + new Vector3(-5.3f, -9.8f, .6f), new Vector3(.75f, 18, .9f), false, .46f);
            Box("East ring support", ring + new Vector3(5.3f, -9.8f, .6f), new Vector3(.75f, 18, .9f), false, .46f);
        }

        void Ramp(string label, Vector3 low, Vector3 high, float width)
        {
            Vector3 slope = high - low;
            Quaternion rotation = Quaternion.LookRotation(slope, Vector3.up);
            const float thickness = .23f;
            GameObject ramp = Box(label, (low + high) * .5f - rotation * Vector3.up * (thickness * .5f),
                new Vector3(width, thickness, slope.magnitude + .04f), true, .57f);
            ramp.transform.rotation = rotation;
        }

        void ForestFloor(string label, float x, float z, float width, float depth) =>
            route.SetTint(Floor(label, x, 0, z, width, depth, .48f), new Color(.37f, .54f, .35f));

        void Tree(float x, float z, float height)
        {
            var trunk = Box("Forest trunk", new Vector3(x, height * .44f, z), new Vector3(.49f, height * .9f, .51f), false, .44f);
            GrayboxRoute.ApplyUrbanSurface(trunk, route.cedarArt, 1, 3);
            route.SetTint(Box("Forest canopy", new Vector3(x, height, z), new Vector3(2.15f, 2.35f, 2.03f), false, .48f),
                new Color(.22f, .4f, .29f));
        }

        GameObject Floor(string label, float x, float top, float z, float width, float depth, float shade) =>
            Box(label, new Vector3(x, top - .18f, z), new Vector3(width, .36f, depth), true, shade);

        GameObject Box(string label, Vector3 position, Vector3 size, bool solid, float shade) =>
            route.Box(label, position, size, solid, root, shade);
    }
}
