using UnityEngine;

namespace Signa
{
    [RequireComponent(typeof(DroneCrossing))]
    public sealed class GrayboxRoute : MonoBehaviour
    {
        public enum Stage { Radio, FirstCrossing, Relay, SecondCrossing, Notebook, FinalCrossing, Ending }

        static readonly Vector3 RelayCheckpoint = new(0, .08f, 11f);
        static readonly Vector3 RelayMarker = new(0, .45f, 12f);
        static readonly Vector3 SecondAnchor = new(0, 1.7f, 12.5f);
        static readonly Vector3 SecondVelocity = new(3, 0, 6);
        static readonly Vector3 NotebookMarker = new(6, -1.05f, 26f);
        static readonly Vector3 FinalAnchor = new(6, .2f, 27f);
        DroneCrossing crossing;
        GameObject relayMarker;
        GameObject notebookMarker;

        public Stage CurrentStage { get; private set; }
        public bool CanMove => CurrentStage != Stage.Radio;
        public bool IsFinalAttempt => CurrentStage == Stage.FinalCrossing;

        void Awake()
        {
            crossing = GetComponent<DroneCrossing>();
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
            if (CurrentStage == Stage.Radio && interacted)
                CurrentStage = Stage.FirstCrossing;
            else if (CurrentStage == Stage.FirstCrossing && OnFirstLanding())
                CurrentStage = Stage.Relay;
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
        }

        void RestartAtRelay()
        {
            if (CurrentStage == Stage.Relay)
                CurrentStage = Stage.FirstCrossing;
            if (CurrentStage < Stage.SecondCrossing) return;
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

        GameObject Box(string label, Vector3 position, Vector3 scale, bool solid)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = label;
            box.transform.SetParent(transform);
            box.transform.SetPositionAndRotation(position, Quaternion.identity);
            box.transform.localScale = scale;
            box.GetComponent<Collider>().enabled = solid;
            return box;
        }

        void OnGUI()
        {
            string message = CurrentStage switch
            {
                Stage.Radio => "RADIO: Green zone safe. Cross to the first relay.  [F] Acknowledge",
                Stage.FirstCrossing => "First crossing: release E over the far platform.",
                Stage.Relay => "Approach the relay box and press F to activate the checkpoint.",
                Stage.SecondCrossing => "Relay online. The next drone flies diagonally to the right.",
                Stage.Notebook => "Approach the notebook box and press F to read H-0841.",
                Stage.FinalCrossing => "H-0841 confirmed. Move to the stationary drone and hold E to complete the link.",
                Stage.Ending => "SIGNAL RETURNED  |  H-0842  |  Green-zone window locked",
                _ => ""
            };
            GUI.Box(new Rect(18, 80, Mathf.Min(640, Screen.width - 36), 42), message);
        }
    }
}
