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
        string location = Path.Combine("Build", "SignaGraybox", "SIGNA.exe");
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
            for (int i = 0; i < 200; i++)
            {
                Vector3 feet = crossing.FeetPosition;
                Vector2 remaining = target - new Vector2(feet.x, feet.z);
                if (remaining.magnitude < .06f) return;
                Step(move: remaining.normalized);
            }
            throw new InvalidOperationException($"Walking to {target} timed out at {crossing.FeetPosition}");
        }

        Require(!route.CanMove && route.CurrentStage == GrayboxRoute.Stage.Radio,
            "start in green zone with radio prompt");
        Step(interact: true);
        Require(route.CanMove, "radio acknowledgement enables movement");

        foreach (int holdSteps in new[] { 130, 150, 180 })
        {
            Step(retry: true);
            Step();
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
        Step(retry: true);
        Require(crossing.FeetPosition == new Vector3(0, .08f, 11), "R returns to active relay");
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
