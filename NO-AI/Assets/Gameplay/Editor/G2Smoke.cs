using System;
using System.Collections;
using System.IO;
using System.Linq;
using Signa;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class G2Smoke
{
    const string Pending = "Signa.G2Smoke.Pending";
    const string Filming = "Signa.G2Smoke.Filming";
    const string MainScene = "Assets/Scenes/Main.unity";

    public static void Run() => Begin(true);
    public static void RunPublic() => Begin(false);

    static void Begin(bool filming)
    {
        EditorSceneManager.OpenScene(MainScene);
        var route = UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>();
        Require(route.IsPublicDemo, "Main Inspector defaults to Public");
        if (filming) SetFilming(route);
        SessionState.SetBool(Pending, true);
        SessionState.SetBool(Filming, filming);
        EditorApplication.EnterPlaymode();
    }

    static void SetFilming(GrayboxRoute route)
    {
        var inspector = new SerializedObject(route);
        inspector.FindProperty("playMode").enumValueIndex = (int)GrayboxRoute.SessionMode.Filming;
        inspector.ApplyModifiedPropertiesWithoutUndo();
    }

    public static void BuildWindows() => Build(MainScene, "SignaCityAction", "SIGNA-City-Action.exe");

    public static void BuildFilmingWindows()
    {
        string temporaryScene = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/Main-Filming-Build.unity");
        var scene = EditorSceneManager.OpenScene(MainScene);
        SetFilming(UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>());
        if (!EditorSceneManager.SaveScene(scene, temporaryScene, true))
            throw new IOException("Could not save the temporary filming scene");
        try
        {
            Build(temporaryScene, "SignaCityFilmAction", "SIGNA-City-Film-Action.exe", exit: false);
        }
        finally
        {
            EditorSceneManager.OpenScene(MainScene);
            AssetDatabase.DeleteAsset(temporaryScene);
        }
        EditorApplication.Exit(0);
    }

    static void Build(string scene, string folder, string executable, bool exit = true)
    {
        string location = Path.Combine("Build", folder, executable);
        Directory.CreateDirectory(Path.GetDirectoryName(location));
        BuildReport report = BuildPipeline.BuildPlayer(
            new[] { scene }, location,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"G2 BUILD {report.summary.result} {Path.GetFullPath(location)}");
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Build failed: {report.summary.result}");
        if (exit) EditorApplication.Exit(0);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Verify()
    {
        if (!SessionState.GetBool(Pending, false)) return;
        SessionState.EraseBool(Pending);
        bool filming = SessionState.GetBool(Filming, false);
        if (!filming)
        {
            UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>().StartCoroutine(VerifyPublicAfterStart());
            return;
        }
        Finish(() => RunRoute(true));
    }

    static IEnumerator VerifyPublicAfterStart()
    {
        yield return null;
        yield return null;
        Finish(() =>
        {
            var route = UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>();
            var radio = route.GetComponentInChildren<RouteRadio>();
            Require(radio.CurrentClip && radio.CurrentClip.name == "Opening" && radio.IsVoicePlaying,
                "Korean opening voice starts without input");
            AudioSource[] channels = route.GetComponentsInChildren<AudioSource>();
            AudioSource ambient = channels.Single(source => source.clip && source.clip.name == "AirWell");
            AudioSource breath = channels.Single(source => source.clip && source.clip.name == "Breath841");
            Require(ambient.volume < .1f && breath.mute && !breath.isPlaying,
                "opening ducks V7 ambience and keeps the notebook breath hidden");
            RunRoute(false);
        });
    }

    static void Finish(Action test)
    {
        try
        {
            test();
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    static void RunRoute(bool filming)
    {
        var route = UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>();
        var crossing = route.GetComponent<DroneCrossing>();
        Require(route.IsPublicDemo != filming, "requested Inspector mode is active");
        foreach (string clip in new[] { "Opening", "Maintenance", "Confirmed", "Crossing" })
            Require(Resources.Load<AudioClip>("SignaRadio/" + clip)?.length > 1,
                $"Korean radio clip {clip} is included");
        var outline = crossing.GetComponentInChildren<LinkRangeOutline>();
        outline.Refresh();
        Require(!outline.IsVisible, "range outline hidden at the safe spawn");
        Transform rooftops = route.transform.Find("Graybox Rooftops");
        Collider[] visualColliders = rooftops.GetComponentsInChildren<Collider>(true);
        Require(visualColliders.Length > 0 && Array.TrueForAll(visualColliders, collider => !collider.enabled),
            "building bodies, roof edges, stop lines and street have no collision");
        Require(rooftops.Find("Training Building/TrainingRoofArtAnchor") &&
            rooftops.Find("Relay Building/RelayRoofArtAnchor") &&
            rooftops.Find("Records Building/RecordsRoofArtAnchor"), "V1 roof anchors exist");
        const float dt = .01f;

        void Step(bool held = false, Vector2 move = default, bool interact = false, bool retry = false,
            bool replay = false)
        {
            crossing.Tick(move, false, held, retry, dt);
            route.Advance(interact, held, replay, dt);
        }

        void Hold(int steps)
        {
            for (int i = 0; i < steps; i++) Step(held: true);
        }

        void Release(int steps)
        {
            for (int i = 0; i < steps; i++) Step();
        }

        void WalkTo(Vector2 target, bool held = false)
        {
            for (int i = 0; i < 600; i++)
            {
                Vector3 feet = crossing.FeetPosition;
                Vector2 remaining = target - new Vector2(feet.x, feet.z);
                if (remaining.magnitude < .06f) return;
                Step(held: held, move: remaining.normalized);
            }
            throw new InvalidOperationException($"Walking to {target} timed out at {crossing.FeetPosition}");
        }

        void FallsBackTo(Vector3 checkpoint, Vector2 direction, int relayCount)
        {
            bool falling = false;
            for (int i = 0; i < 280; i++)
            {
                Step(move: direction);
                falling |= crossing.FeetPosition.y < checkpoint.y - .5f;
                if (falling && crossing.FeetPosition == checkpoint)
                {
                    Require(route.RelaysActivated == relayCount, $"fall returns to relay {relayCount} with progress intact");
                    return;
                }
            }
            throw new InvalidOperationException($"Fall did not recover at relay {relayCount}: {crossing.FeetPosition}");
        }

        Require(!route.CanLink && route.RadioVisible &&
            route.CurrentStage == GrayboxRoute.Stage.StartRoom &&
            crossing.FeetPosition == GrayboxRoute.StartSpawn,
            $"spawn in separate safe start room with a radio prompt ({route.CurrentStage}, {crossing.FeetPosition})");
        Require(!crossing.ScannerTracking && !crossing.HandoffInRange, "safe room has no scanner or transfer interaction");
        Vector3 trainingView = new(0, 3.1f, -2);
        Vector3 toRelay = new Vector3(-5.05f, .45f, 19.35f) - trainingView;
        Require(Physics.Raycast(trainingView, toRelay.normalized, out RaycastHit relayScreen, toRelay.magnitude) &&
            relayScreen.collider.name == "Relay alcove screen", "the first relay is screened from the training roof");
        Step(interact: true);
        Require(!route.RadioVisible && !route.CanLink, "radio acknowledgement leaves room safe");
        Step(replay: true);
        Require(route.GetComponentInChildren<RouteRadio>().CurrentClip.name == "Opening",
            "T replay starts the same Korean opening clip");
        WalkTo(new Vector2(0, -15));
        Require(route.CurrentStage == GrayboxRoute.Stage.Courtyard && crossing.IsGrounded && !route.CanLink,
            "walk from start room into the enclosed courtyard");
        WalkTo(new Vector2(5.4f, -15));
        for (int i = 0; i < 100; i++) Step(held: true, move: Vector2.right);
        Require(crossing.FeetPosition.x < 6 && crossing.IsGrounded &&
            crossing.State == DroneCrossing.LinkState.Ready && crossing.Progress == 0,
            "courtyard wall blocks walking off while E cannot link");
        WalkTo(new Vector2(3.5f, -10));
        for (int i = 0; i < 70; i++) Step(move: Vector2.up);
        Require(crossing.FeetPosition.z < -9 && crossing.IsGrounded,
            "front wall keeps the courtyard enclosed beside the gate");
        WalkTo(new Vector2(0, -10));
        WalkTo(new Vector2(0, -7));
        Require(route.CurrentStage == GrayboxRoute.Stage.Approach && crossing.IsGrounded && !route.CanLink,
            "signed exit leads to a protected approach with links disabled");
        outline.Refresh();
        Require(!outline.IsVisible, "range outline hidden in the protected approach");
        for (int i = 0; i < 132; i++) Step(held: true, move: Vector2.up);
        Require(route.CurrentStage == GrayboxRoute.Stage.FirstCrossing && crossing.IsGrounded &&
            crossing.IsInLinkRange && crossing.State == DroneCrossing.LinkState.Ready &&
            crossing.MustReleaseLinkKey, "W with premature E reaches the stop line without auto-linking");
        Step();
        Step(held: true);
        Require(crossing.State == DroneCrossing.LinkState.Linked, "fresh E connects at the stop line");
        outline.Refresh();
        Require(!outline.IsVisible, "range outline hidden during flight");
        Step(held: true, retry: true);
        for (int i = 0; i < 472; i++) Step(held: true, move: Vector2.up);
        Require(crossing.IsInLinkRange && crossing.State == DroneCrossing.LinkState.Ready &&
            crossing.MustReleaseLinkKey, "holding E through R and the walk back requires release");
        outline.Refresh();
        float height = crossing.DroneAnchor.position.y - (2 + crossing.StandingHandHeight);
        float expectedRadius = Mathf.Sqrt(DroneCrossing.LinkReach * DroneCrossing.LinkReach - height * height);
        Require(outline.IsVisible && Mathf.Abs(outline.HorizontalRadius - expectedRadius) < .001f,
            "training outline projects the hand-to-anchor distance onto the roof");
        Require(outline.GetComponent<Collider>() == null, "range outline has no collision");
        Require(Array.TrueForAll(outline.GetComponent<MeshFilter>().sharedMesh.vertices, point =>
            point.x >= -2.5f && point.x <= 2.5f && point.z >= -4.5f && point.z <= .5f),
            "training outline is clipped to the roof bounds");
        WalkTo(new Vector2(0, -2.35f));
        Require(!crossing.IsInLinkRange, "standing just beyond the projected circle is out of range");
        WalkTo(new Vector2(0, -1.95f));
        Require(crossing.IsInLinkRange, "standing just inside the projected circle is in range");

        foreach (int holdSteps in new[] { 130, 150, 180 })
        {
            Step(retry: true);
            Require(crossing.FeetPosition == GrayboxRoute.StartSpawn && !route.RadioVisible,
                "retry before the relay returns to the start without repeating radio");
            WalkTo(new Vector2(0, -2));
            Hold(holdSteps);
            var progressAtRelease = crossing.Progress;
            Release(105);
            bool landed = crossing.IsGrounded && crossing.FeetPosition.z > 7.7f;
            Debug.Log($"G2 FIRST {holdSteps * .01:F2}s progress={progressAtRelease:P1} landed={landed} feet={crossing.FeetPosition}");
            Require(landed, $"first crossing lands after {holdSteps * .01:F2}s release");
        }

        Require(!crossing.HasTransferred && route.RelaysActivated == 0,
            "direct practice landing keeps the transfer objective open");
        Step(retry: true);
        WalkTo(new Vector2(0, -2));
        Hold(152);
        Require(crossing.ScannerTracking, "sustained first link exposure starts scanner pursuit");
        Step();
        Require(!crossing.ScannerTracking && crossing.State == DroneCrossing.LinkState.Released &&
            !crossing.IsGrounded, "release retains flight and ends exposure pursuit");
        for (int i = 0; i < 45 && !crossing.HandoffInRange; i++) Step(held: true);
        Require(crossing.HandoffInRange && crossing.State == DroneCrossing.LinkState.Released,
            "early E does not automatically catch the moving receiver");
        Step();
        Step(held: true);
        Require(crossing.HasTransferred && crossing.State == DroneCrossing.LinkState.Linked && !crossing.IsGrounded,
            "fresh E catches the moving second drone in flight");
        Hold(30);
        Release(105);
        Require(crossing.HasTransferred && crossing.IsGrounded && route.CurrentStage == GrayboxRoute.Stage.Relay,
            "transfer release lands on the relay rooftop");

        Require(route.CurrentStage == GrayboxRoute.Stage.Relay && route.RelaysActivated == 0,
            "first landing opens maintenance exploration without activating the relay");

        void EnterRelayRoom()
        {
            WalkTo(new Vector2(-6.35f, 17.1f));
            WalkTo(new Vector2(-6.35f, 19.2f));
            WalkTo(new Vector2(-5.45f, 19.25f));
        }

        void ExitRelayRoom(bool held = false)
        {
            WalkTo(new Vector2(-6.35f, 19.2f), held);
            WalkTo(new Vector2(-6.35f, 17.1f), held);
            WalkTo(new Vector2(0, 17.1f), held);
        }

        void ReachSecondDrone(bool held = false)
        {
            ExitRelayRoom(held);
            WalkTo(new Vector2(0, 11), held);
        }

        Vector3 firstCheckpoint = new(-5.45f, .08f, 19.25f);
        WalkTo(new Vector2(0, 10.6f));
        WalkTo(new Vector2(-5.5f, 10.6f));
        Require(crossing.FeetPosition.y < -.7f && crossing.IsGrounded, "west stairs lead to the low alley");
        WalkTo(new Vector2(-5.7f, 11.7f));
        Step(interact: true);
        Require(route.ServiceToolsReady && !route.ServicePowerReady, "low alley tool locker is a separate preparation");
        WalkTo(new Vector2(-5.5f, 11.7f));
        WalkTo(new Vector2(-5.5f, 17));
        EnterRelayRoom();
        Step(interact: true);
        Require(route.RelaysActivated == 0 && !route.ServiceLatchOpen, "screened first relay stays locked with only tools");
        ExitRelayRoom();
        WalkTo(new Vector2(0, 15.8f));
        Hold(80);
        Release(1);
        Require(!route.ServiceLatchOpen, "latch cannot open without manual power");
        WalkTo(new Vector2(0, 17.1f));
        WalkTo(new Vector2(5.4f, 17.1f));
        WalkTo(new Vector2(5.55f, 12.65f));
        Require(crossing.FeetPosition.y > .65f && crossing.IsGrounded, "east maintenance deck reaches the same junction");
        Step(interact: true);
        Require(route.ServiceToolsReady && route.ServicePowerReady, "high deck panel supplies manual power");
        WalkTo(new Vector2(5.4f, 17.1f));
        WalkTo(new Vector2(0, 17.1f));
        WalkTo(new Vector2(0, 15.8f));
        Hold(25);
        Release(1);
        Require(!route.ServiceLatchOpen && route.RelaysActivated == 0, "early latch release fails");
        Hold(82);
        Release(1);
        Require(route.ServiceLatchOpen, "timed retry immediately opens the service latch");
        WalkTo(new Vector2(0, 17.1f));
        EnterRelayRoom();
        Step(interact: true);
        if (!filming)
        {
            Require(route.CurrentStage == GrayboxRoute.Stage.PublicComplete && route.RelaysActivated == 1 &&
                !route.CanLink && !route.IsFinalAttempt, "public demo ends at the first relay without the reveal");
            Step(retry: true);
            Step(interact: true);
            Require(route.RelaysActivated == 1 && route.CurrentStage == GrayboxRoute.Stage.PublicComplete,
                "public completion is not repeated on retry or interaction");
            return;
        }
        Require(route.CurrentStage == GrayboxRoute.Stage.SecondCrossing, "F activates relay checkpoint");
        Step(held: true, retry: true);
        Require(crossing.FeetPosition == firstCheckpoint && crossing.MustReleaseLinkKey,
            "R with E held retains the fresh-input requirement at relay one");
        ReachSecondDrone(held: true);
        Require(crossing.IsInLinkRange && crossing.State == DroneCrossing.LinkState.Ready &&
            crossing.MustReleaseLinkKey, "relay retry does not link while E remains held");
        Step();
        Hold(20);
        Release(170);
        Require(route.CurrentStage == GrayboxRoute.Stage.SecondCrossing,
            "early release onto maintenance geometry cannot finish the second crossing");
        Step(retry: true);
        ExitRelayRoom();
        FallsBackTo(firstCheckpoint, Vector2.up, 1);
        ReachSecondDrone();
        Hold(201);
        Require(crossing.State == DroneCrossing.LinkState.Recalled, "second crossing overhold recalls");
        Step(retry: true);

        ReachSecondDrone();
        Step();
        outline.Refresh();
        Require(outline.IsVisible && outline.HorizontalRadius > 2, "relay rooftop uses its own link outline");
        Hold(125);
        Require(crossing.Velocity.x > 0 && crossing.Velocity.z > 0, "second E link flies diagonally");
        Release(95);
        Require(route.CurrentStage == GrayboxRoute.Stage.DistrictRelays, "release lands at records platform");
        WalkTo(new Vector2(6, 26));
        Step(interact: true);
        Require(route.RelaysActivated == 1 && !route.CanLink, "notebook and final link stay locked after one relay");
        WalkTo(new Vector2(9.7f, 27.5f));
        Step(interact: true);
        Require(route.RelaysActivated == 1, "interacting with relay four out of order has no effect");
        WalkTo(new Vector2(8.6f, 27.5f));
        WalkTo(new Vector2(4.5f, 23.8f));
        Step(interact: true);
        Require(route.RelaysActivated == 2, "records relay activates second");
        Step(retry: true);
        Require(crossing.FeetPosition == new Vector3(4.5f, -1.42f, 23.8f), "R returns to the records relay");
        FallsBackTo(new Vector3(4.5f, -1.42f, 23.8f), Vector2.down, 2);
        WalkTo(new Vector2(9.55f, 23.7f));
        WalkTo(new Vector2(13, 23.7f));
        WalkTo(new Vector2(13, 25));
        Step(interact: true);
        Require(route.RelaysActivated == 3, "alley lamp relay activates third");
        Step(retry: true);
        Require(crossing.FeetPosition == new Vector3(13, -2.42f, 25), "R returns to the alley relay");
        FallsBackTo(new Vector3(13, -2.42f, 25), Vector2.right, 3);
        WalkTo(new Vector2(13, 27.1f));
        WalkTo(new Vector2(9.7f, 27.1f));
        Require(crossing.FeetPosition.y > -1.7f, "short stairs reach the rooftop junction");
        WalkTo(new Vector2(9.7f, 29.65f));
        WalkTo(new Vector2(13, 29.65f));
        Require(crossing.FeetPosition.y < -2.25f, "street-end stairs connect the same junction to the alley");
        WalkTo(new Vector2(9.7f, 29.65f));
        WalkTo(new Vector2(9.7f, 27.5f));
        Step(interact: true);
        Require(route.RelaysActivated == 4 && route.CurrentStage == GrayboxRoute.Stage.Notebook,
            "fourth relay unlocks the notebook");
        FallsBackTo(new Vector3(9.7f, -1.42f, 27.5f), Vector2.up, 4);

        void ArmNotebook()
        {
            WalkTo(new Vector2(6, 26));
            Step(interact: true);
            Require(route.IsFinalAttempt, "F confirms notebook and arms final link");
        }

        ArmNotebook();
        outline.Refresh();
        Require(outline.IsVisible && outline.HorizontalRadius > 2, "records rooftop uses its own link outline");
        Hold(100);
        Release(75);
        Require(route.IsFinalAttempt && crossing.State == DroneCrossing.LinkState.Ready,
            "early final release permits another attempt");
        Step(retry: true);
        Require(route.CurrentStage == GrayboxRoute.Stage.Notebook && route.RelaysActivated == 4,
            "R preserves four relays and clears final authorization");
        ArmNotebook();
        Hold(199);
        Require(crossing.State == DroneCrossing.LinkState.Linked, "final remains linked before 2 s");
        Hold(2);
        Require(route.CurrentStage == GrayboxRoute.Stage.Ending &&
                crossing.State == DroneCrossing.LinkState.FinalLinked &&
                crossing.Progress == 1, "final 2 s reaches H-0842 ending");
    }

    static void Require(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        Debug.Log("G2 PASS " + label);
    }
}
