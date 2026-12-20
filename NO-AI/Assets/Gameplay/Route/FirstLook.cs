using UnityEngine;

namespace Signa
{
    public sealed partial class GrayboxRoute
    {
        enum Memory { None, Crowd, Handoff, Power, Release, Signal, Patrol, Last }
        int seen;
        Memory moment;
        float age, duration;
        Transform head;
        Vector3 portraitLine;
        string thought, gesture;
        public bool InCloseUp => moment!=Memory.None;
        public string CurrentThought => thought;

        // Gameplay time is held only for the actor and perception, never by
        // changing the engine clock. Falling, linking and pursuit have priority.
        internal void Notice(QuietStreet street)
        {
            if(InCloseUp || !crossing.IsGrounded || crossing.State!=DroneCrossing.LinkState.Ready ||
               (crossing.Sky && crossing.Sky.Flying) || (street && (street.Pursuit || street.Alarm>.01f)))return;
            Vector3 p=crossing.FeetPosition;
            switch(CurrentStage)
            {
                case Stage.Courtyard when p.x < -11.1f && p.x > -14.45f && p.z>17.1f:
                    Remember(Memory.Crowd,"발소리가 멎으면 나도 멈춰야 했지. 한 발만 늦어도 들켜.","WASD   함께 걷고 멈추기",2.82f);
                    break;
                case Stage.FirstCrossing:
                    Remember(Memory.Handoff,"경고가 뜨면 줄을 놓고, 바로 다음 드론을 잡는 거였지.","E   눌러서 타기     놓았다 다시 눌러 환승",3.10f);
                    break;
                case Stage.Relay when MaintenanceAccess && !district.Prepared:
                    Remember(Memory.Power,"맞다. 전력함에 가까이 가면 전원이 켜졌지.","금빛 선을 따라 전력함으로",2.52f);
                    break;
                case Stage.Relay when MaintenanceAccess && district.Prepared && !district.Unlocked &&
                        !district.NearLatch && Vector3.Distance(p,MaintenanceDistrict.LatchPosition)<3.28f:
                    Remember(Memory.Release,"레버는 초록불이 켜질 때 놓는 거였지.","E   누르다가 초록 구간에 놓기",2.52f);
                    break;
                case Stage.Relay when district.Unlocked && p.z<CityLayout.FirstRoof.z-3.75f:
                    Remember(Memory.Signal,"차폐벽 뒤에 중계기가 있었지. 거기서 신호를 보내자.","F   중계기 복구",2.72f);
                    break;
                case Stage.FinalCrossing:
                    Remember(Memory.Last,"이번엔 놓으면 안 돼. 2초만 더 버티자.","E   2초 동안 계속 누르기",2.48f);
                    break;
                default:
                    if(CurrentStage!=Stage.Relay && CurrentStage!=Stage.Intersection && CurrentStage!=Stage.StartRoom && crossing.Sky &&
                        crossing.Sky.CanAimAtPatrol && !crossing.RoutePriority)
                        Remember(Memory.Patrol,"하늘색 원 위의 드론… 바라보고 줄을 쏘면 됐지.","드론을 조준하고 E   매달리기",2.84f);
                    break;
            }
        }

        void Remember(Memory key,string line,string action,float seconds)
        {
            int bit=1<<(int)key;
            if((seen&bit)!=0)return;
            if(!head)head=crossing.Hand.parent.Find("Traveller/Coat/Head");
            if(!head)return;
            Vector3 eye=head.TransformPoint(new Vector3(0,.13f,.075f));
            Vector3 forward=Vector3.ProjectOnPlane(head.forward,Vector3.up).normalized;
            if(forward.sqrMagnitude<.1f)return;
            float best=-1;
            foreach(float angle in new[]{-28f,28f,-12f,12f,-47f,47f}){
                var d=Quaternion.Euler(0,angle,0)*forward;
                Vector3 ray=d+Vector3.up*.075f;
                float space=Physics.SphereCast(eye,.075f,ray,out var hit,1.21f,Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController) ? hit.distance : 1.21f;
                if(space>best){best=space;portraitLine=d;}
            }
            // A tight corner is never a reason to put the camera through a face.
            if(best<1f)return;
            seen|=bit;
            moment=key;age=0;duration=seconds;thought=line;gesture=action;
            captionUntil=messageUntil=0;
        }

        internal bool Reflect(float delta,bool skip,bool reset)
        {
            if(!InCloseUp)return false;
            if(reset){moment=Memory.None;return false;}
            age+=delta;
            if(skip || age>=duration)moment=Memory.None;
            return true;
        }

        internal void FaceCamera(Camera lens)
        {
            if(!InCloseUp || !head || !lens)return;
            // Matched cuts avoid sweeping the orbit through walls. The regular
            // follow camera keeps its own yaw, pitch and collision history.
            float t=Mathf.SmoothStep(0f,1f,age/duration);
            Vector3 centre=head.TransformPoint(new Vector3(0,.116f,.064f))-Vector3.up*.048f;
            var line=Quaternion.AngleAxis(4f*t,Vector3.up)*portraitLine;
            Vector3 eye=centre+line*Mathf.Lerp(.99f,.885f,t)+Vector3.up*(.074f-.018f*t);
            lens.nearClipPlane=.055f;
            lens.fieldOfView=Mathf.Lerp(35.5f,34f,t);
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(centre-eye,Vector3.up));
        }
    }
}
