using System;
using Signa;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class G1Smoke
{
    const string Pending = "Signa.G1Smoke.Pending";

    public static void Run()
    {
        if (!Application.isBatchMode)
            throw new InvalidOperationException("Run G1Smoke in batch mode.");
        EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
        SessionState.SetBool(Pending, true);
        EditorApplication.EnterPlaymode();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Verify()
    {
        if (!SessionState.GetBool(Pending, false)) return;
        SessionState.EraseBool(Pending);
        try
        {
            DroneCrossing crossing = UnityEngine.Object.FindAnyObjectByType<DroneCrossing>();
            Require(crossing.Hand && crossing.DroneAnchor &&
                crossing.DroneAnchor.Find("DroneSkin(Clone)"), "scene anchors and skin");
            const float dt = 1f / 64f;
            void Tick(bool held, int steps = 1)
            {
                for (int i = 0; i < steps; i++)
                    crossing.Tick(Vector2.zero, false, held, false, dt);
            }

            Tick(false);
            Tick(true, 127);
            Require(crossing.State == DroneCrossing.LinkState.Linked &&
                crossing.Progress < 1f, "still linked at 127/64 s");
            Tick(true);
            Require(crossing.State == DroneCrossing.LinkState.Recalled &&
                crossing.Progress == 1f, "recalled at exactly 2 s");

            crossing.Tick(Vector2.zero, false, true, true, dt);
            Require(crossing.Progress == 0f && crossing.Velocity == Vector3.zero,
                "retry clears progress and motion");
            Tick(true);
            Require(crossing.State == DroneCrossing.LinkState.Ready,
                "retry waits for key release");
            Tick(false);
            Tick(true, 96);
            float releaseZ = crossing.Hand.position.z;
            Tick(false);
            Require(crossing.State == DroneCrossing.LinkState.Released &&
                crossing.Velocity.z == 6f, "release inherits drone velocity");
            Tick(true, 48);
            Require(crossing.Hand.position.z > releaseZ + 2f &&
                crossing.State == DroneCrossing.LinkState.Ready &&
                Mathf.Abs(crossing.Hand.position.y - 1.25f) < .1f,
                $"lands on the far platform after release ({crossing.State}, {crossing.Hand.position})");

            crossing.Retry();
            Tick(false);
            Tick(true, 16);
            Tick(false, 90);
            Require(crossing.State == DroneCrossing.LinkState.Ready &&
                crossing.Hand.position.z == -2f, "missed landing automatically retries");

            crossing.SetCheckpoint(new Vector3(0, 2, -1));
            crossing.Retry();
            Require(crossing.Hand.position.z == -1f, "retry uses route checkpoint");
            Vector3 finalAnchor = new(0, 3.7f, -1);
            Require(crossing.TrySetDronePath(finalAnchor, Vector3.zero),
                "route configures a stationary final anchor");
            crossing.SetFinalArmed(true);
            Tick(false);
            Tick(true);
            Require(!crossing.TrySetDronePath(Vector3.zero, Vector3.zero),
                "active link keeps its configured path");
            Tick(true, 127);
            Require(crossing.State == DroneCrossing.LinkState.FinalLinked &&
                crossing.DroneAnchor.position == finalAnchor,
                "armed final link completes at 2 s");
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    static void Require(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
        Debug.Log("G1 PASS " + label);
    }
}
