using UnityEngine;

namespace Signa
{
    public sealed partial class DroneCrossing
    {
        // Integrate steering in the plane normal to the crossing. Releasing
        // inherits the swing tangent, including the small lateral component.
        Vector3 catchFeet, catchSpeed, catchRig, arcSide;
        float swayOffset, swaySpeed;
        public bool CanDismount => (HasTransferred || PracticeTransfer) &&
            State == LinkState.Linked && linkedSeconds >= 1.03;

        void BeginSwing(bool rehearsal)
        {
            handoff.Catch();
            DroneAnchor = handoff.Anchor;
            catchFeet = FeetPosition;
            catchSpeed = Velocity;
            catchRig = DroneAnchor.position;
            arcSide = Vector3.Cross(Vector3.up,(rehearsal ? DrillLanding : CityLayout.FirstRoof)-catchFeet).normalized;
            swayOffset = swaySpeed = 0;
            if (rehearsal) PracticeTransfer = true;
            else HasTransferred = true;
            linkedSeconds = 0;
            Progress = 0;
            SetState(LinkState.Linked);
        }

        static Vector3 Hermite(Vector3 a, Vector3 b, Vector3 va, Vector3 vb, float u, float duration)
        {
            u = Mathf.Clamp01(u);
            float q = 1f-u;
            return Vector3.LerpUnclamped(a,b,u*u*(3f-2f*u)) + (va*q - vb*u)*(u*q*duration);
        }

        // A free fall through the hook's travel time, a low swing in open air,
        // then a fast rise BEFORE the leading edge of the next building.
        Vector3 ReceiverPath(float t)
        {
            bool drill = PracticeTransfer;
            Vector3 target = drill ? DrillLanding + Vector3.up*.71f : CityLayout.TransferDrop - Vector3.up*1.15f;
            const float seat = .12f, low = .59f, coast = 1.23f;
            Vector3 fall = catchSpeed*seat + Vector3.down*(8f*seat*seat);
            if (t < seat) return catchFeet + catchSpeed*t + Vector3.down*(8f*t*t);
            Vector3 start = catchFeet + fall;
            Vector3 entry = catchSpeed - Vector3.up*(16f*seat);
            Vector3 delta = Vector3.ProjectOnPlane(target-start,Vector3.up);
            float dist = delta.magnitude;
            Vector3 forward = delta.normalized;
            float lead = drill ? dist*.32f : Mathf.Clamp(dist*.24f,1.28f,2.22f);
            Vector3 trough = start + forward*lead;
            if (!drill)
            {
                trough.x = Mathf.Min(trough.x,CityLayout.FirstRoof.x-5.3f);
                trough.z = Mathf.Min(trough.z,CityLayout.FirstRoof.z-4.99f);
            }
            trough.y = drill ? .64f : Mathf.Clamp(start.y-1.94f,3.43f,4.25f);
            Vector3 racing = forward * (drill ? 6.9f : 8.9f);
            if (t < low)
                return Hermite(start,trough,entry,racing,(t-seat)/(low-seat),low-seat);
            Vector3 p = Hermite(trough,target,racing,Vector3.zero,(t-low)/(coast-low),coast-low);
            const float crest = .91f;
            float lift = drill ? 1.95f : target.y+.78f;
            p.y = t<crest ? Mathf.SmoothStep(trough.y,lift,(t-low)/(crest-low))
                          : Mathf.SmoothStep(lift,target.y,(t-crest)/(coast-crest));
            return p;
        }

        void SwingToLanding(Vector2 input,float dt)
        {
            float t=(float)linkedSeconds;
            float lean=Vector3.Dot(arcSide,Vector3.ClampMagnitude(new Vector3(input.x,0,input.y),1f));
            float shape=Mathf.SmoothStep(0,1,(t-.12f)/.3f)*(1f-Mathf.SmoothStep(0,1,(t-.82f)/.4f));
            float previous=swayOffset;
            swayOffset=Mathf.SmoothDamp(swayOffset,lean*shape*.73f,ref swaySpeed,.135f,6f,dt);
            Vector3 feet=ReceiverPath(t) + arcSide*swayOffset;
            Velocity=(ReceiverPath(t+.002f)-ReceiverPath(t-.002f))/.004f;
            if (dt>.0001f) Velocity += arcSide*((swayOffset-previous)/dt);
            float angle=Mathf.Sin(Mathf.PI*Mathf.Clamp01((t-.09f)/1.14f));
            Vector3 forward=Vector3.Cross(arcSide,Vector3.up);
            float lead=angle*Mathf.Cos((t-.09f)*Mathf.PI/1.14f)*1.68f;
            Vector3 hook=feet + Vector3.up*(1.83f+1.34f*angle) + forward*lead;
            DroneAnchor.position=Vector3.Lerp(catchRig,hook,Mathf.SmoothStep(0,1,t/.315f));
            player.Move(feet-FeetPosition);
        }
    }
}
