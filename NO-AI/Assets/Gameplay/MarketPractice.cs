using UnityEngine;

namespace Signa
{
    public sealed partial class DroneCrossing
    {
        public static readonly Vector3 PracticePad = new(1.65f,.08f,19.45f);
        public static readonly Vector3 PracticeLanding = new(10.3f,2.88f,21.72f);
        static readonly Vector3 Dock = new(1.65f,3.02f,19.45f);
        Transform trainingDrone;
        Vector3 startFeet;
        float climbTime;
        bool training, crossedWindow;
        public bool OnPracticeFlight => training;
        public bool AtPracticePad => trainingDrone && trainingDrone.position == Dock && !training && State == LinkState.Ready &&
            route && route.isActiveAndEnabled && route.CurrentStage == GrayboxRoute.Stage.Intersection &&
            IsGrounded && (FeetPosition-PracticePad).sqrMagnitude <= 1.38f &&
            (Hand.position-Dock).sqrMagnitude <= LinkReach*LinkReach;

        void CreatePracticeDrone()
        {
            trainingDrone = new GameObject("Market Practice Drone").transform;
            trainingDrone.SetParent(transform,false);
            trainingDrone.position = Dock;
            Instantiate(droneSkin,trainingDrone,false);
        }

        public void PreviewTransfer(bool onRoof)
        {
            if (State == LinkState.Ready && !training) handoff?.Park(onRoof);
        }

        void ResetPractice()
        {
            training = crossedWindow = false;
            climbTime = 0;
            if (trainingDrone) trainingDrone.position = Dock;
        }

        // An optional, low-altitude arc above continuous pavement. Release speed
        // carries the rider from the upswing onto the turning landing.
        Vector3 PracticeArc(float seconds)
        {
            float t = Mathf.Max(0,seconds-.085f);
            float u = Mathf.Clamp01(t/1.415f);
            float u2 = u*u;
            Vector3 crest = new(9.08f,3.38f,21.38f);
            Vector3 tangent = new(5.0f,0,1.37f);
            Vector3 p = Vector3.Lerp(startFeet,crest,u2*(3-2*u)) + tangent*(1.415f*u2*(u-1));
            if (seconds<.44f) p.y = Mathf.SmoothStep(startFeet.y,1.53f,t/.355f);
            else if (seconds<.80f) p.y = Mathf.SmoothStep(1.53f,.67f,(seconds-.44f)/.36f);
            else p.y = Mathf.SmoothStep(.67f,crest.y,(seconds-.80f)/.70f);
            float coast = Mathf.Clamp(seconds-1.50f,0,.44f);
            return p + tangent*(coast-coast*coast/.88f);
        }

        bool PracticeTick(bool held,float dt)
        {
            if (!training)
            {
                if (trainingDrone && trainingDrone.position != Dock)
                    trainingDrone.position = Vector3.MoveTowards(trainingDrone.position,Dock,9.5f*dt);
                if (!held || needsRelease || !AtPracticePad) return false;
                training = true;
                climbTime = 0;
                runBlend = 0;
                startFeet = FeetPosition;
                DroneAnchor = trainingDrone;
                route.BeginPractice();
                SetState(LinkState.Linked);
            }
            if (State == LinkState.Linked && !held)
            {
                crossedWindow = Progress >= WarningProgress;
                SetState(LinkState.Released);
            }
            if (State == LinkState.Linked)
            {
                climbTime += dt;
                Progress = Mathf.Clamp01(climbTime/HoldSeconds);
                if (climbTime >= HoldSeconds)
                {
                    Retry();
                    route.ReportPractice(false,false,true);
                    return true;
                }
                Vector3 feet = PracticeArc(climbTime);
                Velocity = (PracticeArc(climbTime+.002f)-PracticeArc(climbTime-.002f))/.004f;
                float phase = Mathf.Clamp01(climbTime/1.57f);
                float lead = Mathf.Sin(Mathf.PI*phase);
                Vector3 rig = feet+new Vector3(.92f*lead,2.84f+.42f*lead,.26f*lead);
                trainingDrone.position = Vector3.Lerp(Dock,rig,Mathf.SmoothStep(0,1,climbTime/.34f));
                player.Move(feet-FeetPosition);
                return true;
            }
            // A missed practice must never enter the real relay or consume a transfer.
            Velocity += Vector3.down*(16f*dt);
            player.Move(Velocity*dt);
            trainingDrone.position = Vector3.MoveTowards(trainingDrone.position,Dock,9.5f*dt);
            if (IsGrounded)
            {
                bool onStep = FeetPosition.y > 2.42f && FeetPosition.x > 9.55f &&
                    FeetPosition.z > 20.60f && FeetPosition.z < 22.90f;
                route.ReportPractice(onStep,crossedWindow,false);
                training = false;
                needsRelease = held;
                DroneAnchor = primaryAnchor;
                Velocity = Vector3.zero;
                Progress = 0;
                SetState(LinkState.Ready);
            }
            return true;
        }
    }
}
