using UnityEngine;

namespace Signa
{
    [RequireComponent(typeof(DroneCrossing))]
    public sealed class GrayboxRoute : MonoBehaviour
    {
        public enum Stage { StartRoom, Courtyard, Approach, FirstCrossing, Relay, SecondCrossing, Notebook, FinalCrossing, Ending }

        public static readonly Vector3 StartSpawn = new(0, 2.08f, -20.6f);
        const float CourtyardEntrance = -19f;
        const float ExitPlane = -9f;
        const float PracticeEntrance = -4.5f;
        static readonly Vector3 RelayCheckpoint = new(0, .08f, 11f);
        static readonly Vector3 RelayMarker = new(0, .45f, 12f);
        static readonly Vector3 SecondAnchor = new(0, 1.7f, 12.5f);
        static readonly Vector3 SecondVelocity = new(3, 0, 6);
        static readonly Vector3 NotebookMarker = new(6, -1.05f, 26f);
        static readonly Vector3 FinalAnchor = new(6, .2f, 27f);
        DroneCrossing crossing;
        GameObject relayMarker;
        GameObject notebookMarker;
        GameObject firstStopLine;
        GameObject relayStopLine;
        GameObject finalStopLine;
        MaterialPropertyBlock grayboxColor;
        GUIStyle routeLabel;
        public bool RadioVisible { get; private set; } = true;

        public Stage CurrentStage { get; private set; }
        public bool CanLink => CurrentStage is Stage.FirstCrossing or Stage.SecondCrossing or Stage.FinalCrossing;
        public bool IsFinalAttempt => CurrentStage == Stage.FinalCrossing;

        void Awake()
        {
            crossing = GetComponent<DroneCrossing>();
            grayboxColor = new MaterialPropertyBlock();
            BuildCourtyard();
            BuildRooftops();
            Box("Distant City Landmark", new Vector3(0, 3, 42), new Vector3(3, 13, 3), false, shade: .38f);
            Box("Graybox Second Landing", new Vector3(6, -1.75f, 25), new Vector3(6, .5f, 7), true);
            relayMarker = Box("Graybox Relay", RelayMarker, new Vector3(.65f, .9f, .65f), false);
            notebookMarker = Box("Graybox Notebook", NotebookMarker, new Vector3(.85f, .25f, .65f), false);
            Physics.SyncTransforms();
        }

        void OnEnable() => crossing.Retried += RestartAtRelay;
        void OnDisable() => crossing.Retried -= RestartAtRelay;

        // Advance after movement so relay and notebook checks use the current grounding result.
        public void Advance(bool interacted)
        {
            if (CurrentStage <= Stage.FirstCrossing)
            {
                float z = crossing.FeetPosition.z;
                if (interacted || z >= CourtyardEntrance) RadioVisible = false;
                if (OnFirstLanding())
                    CurrentStage = Stage.Relay;
                else if (z < CourtyardEntrance)
                    CurrentStage = Stage.StartRoom;
                else if (z < ExitPlane)
                    CurrentStage = Stage.Courtyard;
                else if (z < PracticeEntrance)
                    CurrentStage = Stage.Approach;
                else
                    CurrentStage = Stage.FirstCrossing;
            }
            else if (CurrentStage == Stage.Relay && interacted && Near(RelayMarker, 2f) &&
                     crossing.TrySetDronePath(SecondAnchor, SecondVelocity))
            {
                crossing.SetCheckpoint(RelayCheckpoint);
                relayMarker.transform.localScale = new Vector3(.65f, .35f, .65f);
                CurrentStage = Stage.SecondCrossing;
            }
            else if (CurrentStage == Stage.SecondCrossing && OnSecondLanding())
                CurrentStage = Stage.Notebook;
            else if (CurrentStage == Stage.Notebook && interacted && Near(NotebookMarker, 2f) &&
                     crossing.TrySetDronePath(FinalAnchor, Vector3.zero))
            {
                notebookMarker.transform.localScale = new Vector3(.85f, .1f, .65f);
                crossing.SetFinalArmed(true);
                CurrentStage = Stage.FinalCrossing;
            }
            else if (IsFinalAttempt && crossing.State == DroneCrossing.LinkState.FinalLinked)
                CurrentStage = Stage.Ending;

            bool readyInRange = crossing.State == DroneCrossing.LinkState.Ready && crossing.IsInLinkRange;
            UpdateStopLine(firstStopLine, Stage.FirstCrossing, readyInRange);
            UpdateStopLine(relayStopLine, Stage.SecondCrossing, readyInRange);
            UpdateStopLine(finalStopLine, Stage.FinalCrossing, readyInRange);
        }

        void UpdateStopLine(GameObject line, Stage stage, bool readyInRange)
        {
            bool active = CurrentStage == stage;
            line.SetActive(active);
            if (!active) return;
            var color = readyInRange && !crossing.MustReleaseLinkKey
                ? new Color(.24f, .85f, .68f)
                : new Color(.95f, .63f, .2f);
            grayboxColor.SetColor("_Color", color);
            line.GetComponent<Renderer>().SetPropertyBlock(grayboxColor);
        }

        void RestartAtRelay()
        {
            if (CurrentStage < Stage.SecondCrossing)
            {
                CurrentStage = Stage.StartRoom;
                return;
            }
            crossing.SetFinalArmed(false);
            crossing.TrySetDronePath(SecondAnchor, SecondVelocity);
            notebookMarker.transform.localScale = new Vector3(.85f, .25f, .65f);
            CurrentStage = Stage.SecondCrossing;
        }

        bool OnFirstLanding()
        {
            Vector3 feet = crossing.FeetPosition;
            return crossing.IsGrounded && Mathf.Abs(feet.y) < .3f &&
                Mathf.Abs(feet.x) < 3.3f && feet.z >= 7.7f && feet.z <= 14.3f;
        }

        bool OnSecondLanding()
        {
            Vector3 feet = crossing.FeetPosition;
            return crossing.IsGrounded && Mathf.Abs(feet.y + 1.5f) < .3f &&
                Mathf.Abs(feet.x - 6) < 3.3f && feet.z >= 21.2f && feet.z <= 28.8f;
        }

        bool Near(Vector3 marker, float radius) =>
            crossing.IsGrounded && Vector3.Distance(crossing.FeetPosition, marker) <= radius;

        void BuildCourtyard()
        {
            Transform root = new GameObject("Graybox Courtyard").transform;
            root.SetParent(transform, false);
            Box("Start Room Floor", new Vector3(0, 1.75f, -20.75f), new Vector3(4.4f, .5f, 3.6f), true, root, .38f);
            Box("Start Room Back Wall", new Vector3(0, 3.5f, -22.5f), new Vector3(4.4f, 3, .4f), true, root);
            Box("Start Room West Wall", new Vector3(-2.2f, 3.5f, -20.75f), new Vector3(.4f, 3, 3.5f), true, root);
            Box("Start Room East Wall", new Vector3(2.2f, 3.5f, -20.75f), new Vector3(.4f, 3, 3.5f), true, root);
            Box("Courtyard Floor", new Vector3(0, 1.75f, -14), new Vector3(12, .5f, 10), true, root, .5f);
            Box("Courtyard South West Wall", new Vector3(-3.8f, 3.5f, CourtyardEntrance), new Vector3(4.4f, 3, .4f), true, root);
            Box("Courtyard South East Wall", new Vector3(3.8f, 3.5f, CourtyardEntrance), new Vector3(4.4f, 3, .4f), true, root);
            Box("West Wall", new Vector3(-6, 3.5f, -14), new Vector3(.4f, 3, 10), true, root);
            Box("Window Wall", new Vector3(6, 3.5f, -14), new Vector3(.4f, 3, 10), true, root);
            Box("Window Recess Marker", new Vector3(5.76f, 3.8f, -15), new Vector3(.09f, 1.5f, 3), false, root, .25f);
            Box("Window Ledge", new Vector3(5.45f, 3f, -15), new Vector3(.8f, .12f, 3.2f), false, root);
            Box("West Planter Marker", new Vector3(-4, 2.25f, -14), new Vector3(1.4f, .5f, 2.2f), false, root, .32f);
            Box("East Planter Marker", new Vector3(4, 2.25f, -12), new Vector3(1.4f, .5f, 2.2f), false, root, .32f);
            Box("West Exit Wall", new Vector3(-3.8f, 3.5f, ExitPlane), new Vector3(4.4f, 3, .4f), true, root);
            Box("East Exit Wall", new Vector3(3.8f, 3.5f, ExitPlane), new Vector3(4.4f, 3, .4f), true, root);
            Box("Exit Header", new Vector3(0, 4.7f, ExitPlane), new Vector3(3.2f, .6f, .4f), true, root, .28f);
            Box("Protected Approach Floor", new Vector3(0, 1.75f, -6.75f), new Vector3(3.2f, .5f, 4.6f), true, root, .44f);
            Box("Approach West Rail", new Vector3(-1.6f, 3.5f, -6.75f), new Vector3(.25f, 3, 4.6f), true, root);
            Box("Approach East Rail", new Vector3(1.6f, 3.5f, -6.75f), new Vector3(.25f, 3, 4.6f), true, root);
            AddReference(root, "WindowAnchor", new Vector3(5.7f, 3.8f, -15), Quaternion.Euler(0, -90, 0));
            AddReference(root, "WestPlanterAnchor", new Vector3(-4, 2, -14), Quaternion.identity);
            AddReference(root, "EastPlanterAnchor", new Vector3(4, 2, -12), Quaternion.identity);
            AddReference(root, "GateAnchor", new Vector3(0, 2, ExitPlane), Quaternion.identity);

            var sign = new GameObject("Practice Exit Sign").AddComponent<TextMesh>();
            sign.transform.SetParent(root, false);
            sign.transform.position = new Vector3(0, 4.68f, -9.23f);
            sign.anchor = TextAnchor.MiddleCenter;
            sign.fontSize = 48;
            sign.characterSize = .08f;
            sign.color = Color.white;
            sign.text = "EXIT  /  TRAINING";
        }

        void BuildRooftops()
        {
            Transform root = new GameObject("Graybox Rooftops").transform;
            root.SetParent(transform, false);
            Box("Street Below", new Vector3(2, -10.15f, 11), new Vector3(30, .3f, 41), false, root, .28f);
            for (int i = 0; i < 6; i++)
                Box("Alley Stripe", new Vector3(0, -9.98f, 2 + i * 5), new Vector3(.14f, .03f, 1.5f), false, root, .52f);

            Rooftop(root, "Training", new Vector3(0, 2, -2), new Vector2(5, 5), .50f);
            Rooftop(root, "Relay", new Vector3(0, 0, 11), new Vector2(6, 6), .64f);
            Rooftop(root, "Records", new Vector3(6, -1.5f, 25), new Vector2(6, 7), .55f);
            firstStopLine = Box("Training Link Stop Line", new Vector3(0, 2.014f, -1.7f),
                new Vector3(2.4f, .025f, .16f), false, root, .7f);
            relayStopLine = Box("Relay Link Stop Line", new Vector3(0, .014f, 11f),
                new Vector3(2.4f, .025f, .16f), false, root, .7f);
            finalStopLine = Box("Records Link Stop Line", new Vector3(6, -1.486f, 26f),
                new Vector3(2.4f, .025f, .16f), false, root, .7f);
            firstStopLine.SetActive(false);
            relayStopLine.SetActive(false);
            finalStopLine.SetActive(false);
        }

        void Rooftop(Transform root, string name, Vector3 roof, Vector2 size, float shade)
        {
            Transform building = new GameObject($"{name} Building").transform;
            building.SetParent(root, false);
            building.position = roof;
            float height = roof.y + 10f;
            Box($"{name} Body", roof - Vector3.up * (height * .5f + .24f),
                new Vector3(size.x - .1f, height - .48f, size.y - .1f), false, building, shade);
            Box($"{name} Roof Edge", roof - Vector3.up * .24f,
                new Vector3(size.x + .04f, .42f, size.y + .04f), false, building, .28f);
            if (name == "Records")
                Box($"{name} Roof Deck", roof + Vector3.up * .006f,
                    new Vector3(size.x - .04f, .012f, size.y - .04f), false, building, .53f);
            if (name != "Training")
                Box($"{name} Landing Stripe", roof + new Vector3(0, .018f, -.5f * size.y + .28f),
                    new Vector3(size.x * .9f, .012f, .16f), false, building, .95f);
            for (int i = 1; i <= 3; i++)
            {
                float floor = roof.y - i * 1.65f;
                Box("Facade Window Band", new Vector3(roof.x, floor, roof.z - size.y * .5f),
                    new Vector3(size.x * .72f, .44f, .035f), false, building, .22f);
                Box("Side Window Band", new Vector3(roof.x - size.x * .5f, floor, roof.z),
                    new Vector3(.035f, .44f, size.y * .72f), false, building, .22f);
            }
            AddReference(building, $"{name}RoofArtAnchor", roof, Quaternion.identity);
            if (name == "Training") return;
            float signSide = name == "Relay" ? -1.9f : 1.9f;
            Vector3 signPosition = roof + new Vector3(signSide, 1.65f, size.y * .5f - .38f);
            Box($"{name} Sign Back", signPosition, new Vector3(2.55f, .57f, .15f), false, building, .22f);
            var label = new GameObject($"{name} Roof Label").AddComponent<TextMesh>();
            label.transform.SetParent(building, false);
            label.transform.position = signPosition - Vector3.forward * .09f;
            label.anchor = TextAnchor.MiddleCenter;
            label.fontSize = 46;
            label.characterSize = .065f;
            label.text = name.ToUpperInvariant();
            label.color = Color.white;
        }

        static void AddReference(Transform parent, string label, Vector3 position, Quaternion rotation)
        {
            Transform marker = new GameObject(label).transform;
            marker.SetParent(parent, false);
            marker.SetPositionAndRotation(position, rotation);
        }

        GameObject Box(string label, Vector3 position, Vector3 scale, bool solid, Transform parent = null,
            float shade = .67f)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label;
            box.transform.SetParent(parent ? parent : transform);
            box.transform.SetPositionAndRotation(position, Quaternion.identity);
            box.transform.localScale = scale;
            box.GetComponent<Collider>().enabled = solid;
            grayboxColor.SetColor("_Color", new Color(shade, shade, shade));
            box.GetComponent<Renderer>().SetPropertyBlock(grayboxColor);
            return box;
        }

        void OnGUI()
        {
            string message = CurrentStage switch
            {
                Stage.StartRoom => RadioVisible
                    ? "RADIO: Green zone secure. Walk into the courtyard.  [F] Acknowledge"
                    : "Walk into the courtyard ahead.",
                Stage.Courtyard => "Courtyard safe zone. Right-drag to look. Follow EXIT / TRAINING.",
                Stage.Approach => "Protected approach. Continue to the separate practice platform.",
                Stage.FirstCrossing => "Stop when the rooftop line turns green. Hold E, then release toward RELAY.",
                Stage.Relay => "Approach the relay box and press F to activate the checkpoint.",
                Stage.SecondCrossing => "Relay online. Stop at the line. Follow the drone diagonally toward RECORDS.",
                Stage.Notebook => "Approach the notebook box and press F to read H-0841.",
                Stage.FinalCrossing => "H-0841 confirmed. Move to the stationary drone and hold E to complete the link.",
                Stage.Ending => "SIGNAL RETURNED  |  H-0842  |  Green-zone window locked",
                _ => ""
            };
            routeLabel ??= new GUIStyle(GUI.skin.box)
            {
                fontSize = 14,
                wordWrap = true,
                alignment = TextAnchor.MiddleCenter
            };
            GUI.Box(new Rect(18, 80, Mathf.Min(640, Screen.width - 36), 46), message, routeLabel);
        }
    }
}
