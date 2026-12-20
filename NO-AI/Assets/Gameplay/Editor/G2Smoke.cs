using System;
using System.IO;
using Signa;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class G2Smoke
{
    const string Pending = "Signa.G2Smoke.Pending";

    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        SessionState.SetBool(Pending, true);
        EditorApplication.EnterPlaymode();
    }

    public static void BuildWindows()
    {
        string location = Path.Combine("Build", "SignaRooftops", "SIGNA-Rooftops.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(location));
        BuildReport report = BuildPipeline.BuildPlayer(
            new[] { "Assets/Scenes/Main.unity" }, location,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log($"G2 BUILD {report.summary.result} {Path.GetFullPath(location)}");
        EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Verify()
    {
        if (!SessionState.GetBool(Pending, false)) return;
        SessionState.EraseBool(Pending);
        try
        {
            RunRoute();
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    static void RunRoute()
    {
        var route = UnityEngine.Object.FindAnyObjectByType<GrayboxRoute>();
        var crossing = route.GetComponent<DroneCrossing>();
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

        void Step(bool held = false, Vector2 move = default, bool interact = false, bool retry = false)
        {
            crossing.Tick(move, false, held, retry, dt);
            route.Advance(interact);
        }

        void Hold(int steps)
        {
            for (int i = 0; i < steps; i++) Step(held: true);
        }

        void Release(int steps)
        {
            for (int i = 0; i < steps; i++) Step();
        }

        void WalkTo(Vector2 target)
        {
            for (int i = 0; i < 600; i++)
            {
                Vector3 feet = crossing.FeetPosition;
                Vector2 remaining = target - new Vector2(feet.x, feet.z);
                if (remaining.magnitude < .06f) return;
                Step(move: remaining.normalized);
            }
            throw new InvalidOperationException($"Walking to {target} timed out at {crossing.FeetPosition}");
        }

        Require(!route.CanLink && route.RadioVisible &&
            route.CurrentStage == GrayboxRoute.Stage.StartRoom &&
            crossing.FeetPosition == GrayboxRoute.StartSpawn,
            $"spawn in separate safe start room with a radio prompt ({route.CurrentStage}, {crossing.FeetPosition})");
        Step(interact: true);
        Require(!route.RadioVisible && !route.CanLink, "radio acknowledgement leaves room safe");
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

        Require(route.CurrentStage == GrayboxRoute.Stage.Relay, "first landing exposes relay");
        WalkTo(new Vector2(0, 12));
        Step(interact: true);
        Require(route.CurrentStage == GrayboxRoute.Stage.SecondCrossing, "F activates relay checkpoint");
        Step(held: true, retry: true);
        Require(crossing.FeetPosition == new Vector3(0, .08f, 11), "R returns to active relay");
        Step(held: true);
        Require(crossing.IsInLinkRange && crossing.State == DroneCrossing.LinkState.Ready &&
            crossing.MustReleaseLinkKey, "relay retry does not link while E remains held");
        Step();
        Hold(20);
        Release(170);
        Require(crossing.FeetPosition.z == 11 && route.CurrentStage == GrayboxRoute.Stage.SecondCrossing,
            "missed second landing recovers at relay");
        Step();
        Hold(201);
        Require(crossing.State == DroneCrossing.LinkState.Recalled, "second crossing overhold recalls");
        Step(retry: true);

        void ReachNotebook()
        {
            Step();
            Hold(125);
            Require(crossing.Velocity.x > 0 && crossing.Velocity.z > 0, "second E link flies diagonally");
            Release(95);
            Require(route.CurrentStage == GrayboxRoute.Stage.Notebook, "release lands at notebook platform");
            WalkTo(new Vector2(6, 26));
            Step(interact: true);
            Require(route.IsFinalAttempt, "F confirms notebook and arms final link");
        }

        ReachNotebook();
        Hold(100);
        Release(75);
        Require(route.IsFinalAttempt && crossing.State == DroneCrossing.LinkState.Ready,
            "early final release permits another attempt");
        Step(retry: true);
        Require(route.CurrentStage == GrayboxRoute.Stage.SecondCrossing, "R clears final authorization at relay");
        ReachNotebook();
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
