using UnityEngine;

namespace Signa
{
    public sealed partial class DroneCrossing
    {
        public static readonly Vector3 PracticePad = new(1.65f,.08f,19.45f);
        public static readonly Vector3 PracticeLanding = new(10.3f,2.88f,21.72f);
        static readonly Vector3 Dock = new(1.65f,3.02f,19.45f);
        public static readonly Vector3 DrillPad = new(-8.75f,.08f,20.1f);
        public static readonly Vector3 DrillLanding = new(1.6f,.08f,25.55f);
        static readonly Vector3 DrillDock = DrillPad + Vector3.up*2.94f;
        static readonly Vector3 DrillTip = new(-4.2f,2.9f,25.35f);
        static readonly Vector3 DrillCatch = DrillTip + new Vector3(3.6f,1.11f,1.35f);
        Transform trainingDrone, drillDrone;
        bool drill;
        public bool PracticeTransfer { get; private set; }
        public bool IsDrill => drill || AtDrillPad;
        public bool AtDrillPad => drillDrone && drillDrone.position == DrillDock && !training && State == LinkState.Ready &&
            route && route.isActiveAndEnabled && route.CurrentStage == GrayboxRoute.Stage.Intersection &&
            IsGrounded && (FeetPosition-DrillPad).sqrMagnitude <= 1.38f &&
            (Hand.position-DrillDock).sqrMagnitude <= LinkReach*LinkReach;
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
            var course = new GameObject("West training course").transform;
            course.SetParent(transform,false);
            drillDrone = new GameObject("Market Practice Drone").transform;
            drillDrone.SetParent(course,false);
            drillDrone.position = DrillDock;
            Instantiate(droneSkin,drillDrone,false);
        }

        public void PreviewTransfer(bool onRoof)
        {
            if (State != LinkState.Ready || training || handoff == null) return;
            if (AtDrillPad)
            {
                handoff.Anchor.position = DrillCatch;
                if (!handoff.Anchor.gameObject.activeSelf) handoff.Anchor.gameObject.SetActive(true);
            }
            else handoff.Park(onRoof);
        }

        void ResetPractice()
        {
            drill = PracticeTransfer = false;
            if (drillDrone) drillDrone.position = DrillDock;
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

        Vector3 DrillArc(float seconds)
        {
            float t = Mathf.Max(0,seconds-.1f);
            var exit = new Vector3(5.3f,0,1.24f);
            Vector3 p = Hermite(startFeet,DrillTip,Vector3.zero,exit,t/1.4f,1.4f);
            if (seconds < .45f) p.y = Mathf.SmoothStep(startFeet.y,1.75f,t/.35f);
            else if (seconds < .825f) p.y = Mathf.SmoothStep(1.75f,.67f,(seconds-.45f)/.375f);
            else p.y = Mathf.SmoothStep(.67f,DrillTip.y,(seconds-.825f)/.675f);
            float coast = Mathf.Clamp(seconds-1.5f,0,.45f);
            return p + exit*(coast-coast*coast/.9f);
        }

        Vector3 EntryPath(float t) => drill ? DrillArc(t) : PracticeArc(t);

        bool PracticeTick(bool held,float dt,Vector2 input)
        {
            if (!training)
            {
                if (trainingDrone && trainingDrone.position != Dock)
                    trainingDrone.position = Vector3.MoveTowards(trainingDrone.position,Dock,9.5f*dt);
                if (drillDrone && drillDrone.position != DrillDock)
                    drillDrone.position = Vector3.MoveTowards(drillDrone.position,DrillDock,12f*dt);
                if (!held || needsRelease || !(AtPracticePad || AtDrillPad)) return false;
                drill = AtDrillPad;
                training = true;
                climbTime = 0;
                runBlend = 0;
                startFeet = FeetPosition;
                DroneAnchor = drill ? drillDrone : trainingDrone;
                route.BeginPractice(drill);
                SetState(LinkState.Linked);
            }
            if (State == LinkState.Released && drill && !PracticeTransfer && handoff.Receiving)
            {
                handoff.MoveReceiver(dt,Hand.position);
                if (held && !HandoffInRange) needsRelease = true;
                if (held && !needsRelease && HandoffInRange) BeginSwing(true);
            }
            if (State == LinkState.Linked && !held)
            {
                if (drill && !PracticeTransfer)
                {
                    handoff.Anchor.position = DrillCatch + Vector3.right*Mathf.Max(0,FeetPosition.x-DrillTip.x);
                    handoff.ReceiveFrom(DroneAnchor.position);
                }
                crossedWindow = PracticeTransfer ? CanDismount : Progress >= WarningProgress;
                SetState(LinkState.Released);
            }
            if (State == LinkState.Linked)
            {
                if (PracticeTransfer) linkedSeconds += dt;
                else climbTime += dt;
                float age = PracticeTransfer ? (float)linkedSeconds : climbTime;
                Progress = Mathf.Clamp01(age/HoldSeconds);
                if (age >= HoldSeconds)
                {
                    bool loop = drill;
                    Retry();
                    route.ReportPractice(false,false,true,loop,false);
                    return true;
                }
                if (PracticeTransfer)
                {
                    SwingToLanding(input,dt);
                    return true;
                }
                Vector3 feet = EntryPath(climbTime);
                Velocity = (EntryPath(climbTime+.002f)-EntryPath(climbTime-.002f))/.004f;
                float lead = Mathf.Sin(Mathf.PI*Mathf.Clamp01(climbTime/1.57f));
                Vector3 rig = feet+new Vector3(.92f*lead,2.84f+.42f*lead,(drill ? .9f : .26f)*lead);
                DroneAnchor.position = Vector3.Lerp(drill ? DrillDock : Dock,rig,Mathf.SmoothStep(0,1,climbTime/.34f));
                player.Move(feet-FeetPosition);
                return true;
            }
            // Both rehearsal lines fly over real pavement. Misses stay local
            // and never enter the main crossing or unlock the relay.
            Velocity += Vector3.down*(16f*dt);
            player.Move(Velocity*dt);
            if (drill) drillDrone.position = Vector3.MoveTowards(drillDrone.position,DrillDock,12f*dt);
            else trainingDrone.position = Vector3.MoveTowards(trainingDrone.position,Dock,9.5f*dt);
            if (IsGrounded)
            {
                bool landed = drill ? PracticeTransfer && (FeetPosition-DrillLanding).sqrMagnitude<=1.95f :
                    FeetPosition.y > 2.42f && FeetPosition.x > 9.55f &&
                    FeetPosition.z > 20.60f && FeetPosition.z < 22.90f;
                route.ReportPractice(landed,crossedWindow,false,drill,PracticeTransfer);
                if (drill) handoff.Reset();
                drill = training = PracticeTransfer = false;
                needsRelease = held;
                DroneAnchor = primaryAnchor;
                Velocity = Vector3.zero;
                Progress = 0;
                linkedSeconds = 0;
                SetState(LinkState.Ready);
            }
            return true;
        }
    }
}
