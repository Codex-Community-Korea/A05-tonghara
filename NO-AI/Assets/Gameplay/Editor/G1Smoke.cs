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
            crossing.GetComponent<GrayboxRoute>().enabled = false;
            crossing.SetCheckpoint(CityLayout.TrainingStop);
            crossing.Retry();
            Require(crossing.Hand && crossing.DroneAnchor &&
                crossing.DroneAnchor.Find("DroneSkin(Clone)"), "scene anchors and skin");
            Require(crossing.HoldSeconds == 2f, "Main Inspector default is 2 s");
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
                Mathf.Approximately(crossing.Velocity.z, CityLayout.FirstVelocity.z), "release inherits drone velocity");
            Tick(true, 48);
            Require(crossing.Hand.position.z > releaseZ + 2f &&
                crossing.State == DroneCrossing.LinkState.Released && !crossing.IsGrounded,
                "standard first drone cannot coast all the way across the extended gap");
            crossing.Retry();
            Require(crossing.TrySetDronePath(CityLayout.FirstAnchor, new Vector3(7f,0,7.75f)),
                "configure an isolated long-range test flight");
            Tick(false); Tick(true,96); Tick(false); Tick(true,48);
            Require(crossing.State == DroneCrossing.LinkState.Ready &&
                CityLayout.OnRoof(crossing.FeetPosition, CityLayout.FirstRoof, CityLayout.FirstRoofSize),
                $"lands on the far platform after release ({crossing.State}, {crossing.Hand.position})");

            crossing.Retry();
            Tick(false);
            Require(crossing.TrySetDronePath(CityLayout.FirstAnchor, CityLayout.FirstVelocity),
                "restore production speed for the missed landing check");
            Tick(true, 16);
            Tick(false, 90);
            Require(crossing.State == DroneCrossing.LinkState.Ready &&
                crossing.FeetPosition == CityLayout.TrainingStop, "missed landing automatically retries");

            Vector3 finalCheckpoint = CityLayout.TrainingStop + Vector3.right;
            crossing.SetCheckpoint(finalCheckpoint);
            crossing.Retry();
            Require(crossing.FeetPosition == finalCheckpoint, "retry uses route checkpoint");
            Vector3 finalAnchor = finalCheckpoint + Vector3.up * 1.65f;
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

            var inspector = new SerializedObject(crossing);
            inspector.FindProperty("holdSeconds").floatValue = 1.25f;
            inspector.ApplyModifiedPropertiesWithoutUndo();
            foreach (bool armed in new[] { false, true })
            {
                crossing.Retry();
                crossing.SetFinalArmed(armed);
                Tick(false);
                Tick(true, 40);
                Require(crossing.State == DroneCrossing.LinkState.Linked &&
                    crossing.Progress == .5f, $"1.25 s override halfway, final armed={armed}");
                Tick(true, 39);
                Require(crossing.State == DroneCrossing.LinkState.Linked &&
                    crossing.Progress < 1f, $"1.25 s override just before threshold, final armed={armed}");
                Tick(true);
                var expected = armed ? DroneCrossing.LinkState.FinalLinked : DroneCrossing.LinkState.Recalled;
                Require(crossing.State == expected && crossing.Progress == 1f,
                    $"1.25 s override ends as {expected}");
            }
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
