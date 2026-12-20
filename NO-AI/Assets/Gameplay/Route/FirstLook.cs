using UnityEngine;

namespace Signa
{
    public sealed partial class GrayboxRoute
    {
        enum Memory { None, Crowd, Handoff, Power, Release, Signal, Patrol, Last, Awakening }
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
                    Remember(Memory.Crowd,"다들 멈추면 같이 멈춰요. 안 그러면 들켜요.","WASD   함께 걷고 멈추기",2.82f);
                    break;
                case Stage.FirstCrossing:
                    Remember(Memory.Handoff,"경고가 뜨면 줄을 놓으세요. 다음 드론이 닿으면 다시 잡아요.","E   눌러서 타기     놓았다 다시 눌러 환승",3.10f);
                    break;
                case Stage.Relay when MaintenanceAccess && !district.Prepared:
                    Remember(Memory.Power,"위층에 빛나는 전력함이 보여요? 가까이 가세요.","금빛 선을 따라 전력함으로",2.52f);
                    break;
                case Stage.Relay when MaintenanceAccess && district.Prepared && !district.Unlocked &&
                        !district.NearLatch && Vector3.Distance(p,MaintenanceDistrict.LatchPosition)<3.28f:
                    Remember(Memory.Release,"환풍기 아래 레버를 당겨요. 초록불이 켜지면 놓으세요.","E   누르다가 초록 구간에 놓기",2.52f);
                    break;
                case Stage.Relay when district.Unlocked && p.z<CityLayout.FirstRoof.z-3.75f:
                    Remember(Memory.Signal,"차폐벽 뒤에 중계기가 있어요. 거기서 신호를 보내 주세요.","F   중계기 복구",2.72f);
                    break;
                case Stage.FinalCrossing:
                    Remember(Memory.Last,"이번엔 줄을 놓지 마세요. 두 박자만 더 버텨요.","E   2초 동안 계속 누르기",2.48f);
                    break;
                default:
                    if(!PatrolLeg && CurrentStage!=Stage.DistrictRelays && CurrentStage!=Stage.Relay && CurrentStage!=Stage.Intersection && CurrentStage!=Stage.StartRoom && crossing.Sky &&
                        crossing.Sky.CanAimAtPatrol && !crossing.RoutePriority)
                        Remember(Memory.Patrol,"하늘색 원 위를 보세요. 드론을 조준하고 줄을 쏘세요.","드론을 조준하고 E   매달리기",2.84f);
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
            moment=key;age=0;duration=seconds;thought="IRIS MAIA  ·  "+line;gesture=action;
            introIndex=introKeys.Length;
            duration=Mathf.Max(duration,radio.Broadcast(key.ToString()));
            captionUntil=messageUntil=0;
        }

        QuietStreet listeners;
        int speaker;
        void WakeMarket()
        {
            listeners=crossing.GetComponent<QuietStreet>();
            if(!listeners){ReplayRadio();return;}
            moment=Memory.Awakening;
            age=0;duration=8.85f;speaker=0;
            thought="RELAY  01  ·  "+Confirmation;
            gesture="시장";
            captionUntil=messageUntil=0;
            listeners.ShowAwakening(0);
            radio.Broadcast("Confirmed");
        }

        internal bool Reflect(float delta,bool skip,bool reset,bool replay=false)
        {
            if(!InCloseUp)return false;
            bool market=moment==Memory.Awakening;
            age+=delta;
            if(reset || skip || age>=duration){
                moment=Memory.None;
                radio.StopVoice();
                if(market){
                    listeners.EndBlackoutCut(age);
                    if(!reset)ReplayRadio();
                }
                return !reset;
            }
            if(market){
                listeners.ShowAwakening(age);
                int next=age>=5.12f ? 2 : age>=2.32f ? 1 : 0;
                if(next!=speaker){
                    speaker=next;
                    thought=speaker==1 ? "시민  ·  여기 어디야?" : "시민  ·  저 계단으로 가요. 빨리!";
                    gesture="시장";
                    radio.Broadcast(speaker==1 ? "CitizenA" : "CitizenB");
                }
            }
            else if(replay){ age=0; radio.Broadcast(moment.ToString()); }
            return true;
        }

        void MarketCamera(Camera lens)
        {
            var actor=listeners.ListenerHead(speaker==2 ? 0 : 2);
            var focus=actor.position+Vector3.up*(speaker==0 ? -.17f : .025f);
            float t=Mathf.Clamp01((age-(speaker==2?5.12f:0))/3.6f);
            var direction=Quaternion.AngleAxis(Mathf.Lerp(-14,8,t),Vector3.up)*actor.parent.forward;
            var offset=direction*(speaker==0 ? 3.1f-age*.45f : 1.09f-.17f*t)+Vector3.up*.13f;
            if(Physics.SphereCast(focus,.08f,offset.normalized,out var hit,offset.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                offset=offset.normalized*Mathf.Max(.52f,hit.distance-.12f);
            lens.nearClipPlane=.055f;
            lens.fieldOfView=speaker==0?46:38;
            lens.transform.SetPositionAndRotation(focus+offset,Quaternion.LookRotation(-offset,Vector3.up));
        }

        internal void FaceCamera(Camera lens)
        {
            if(!InCloseUp || !lens)return;
            if(moment==Memory.Awakening){MarketCamera(lens);return;}
            if(!head)return;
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
