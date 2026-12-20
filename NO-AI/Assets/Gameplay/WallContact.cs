using UnityEngine;
namespace Signa {
    // The controller slides the capsule. Carry that change of momentum into the next substep.
    public sealed class WallContact : MonoBehaviour {
        Vector3 incoming;
        public Vector3 Outgoing {get;private set;}
        public float Impact {get;private set;}
        public void Begin(Vector3 velocity){
            incoming=Outgoing=velocity;
            Impact=0;
        }
        void OnControllerColliderHit(ControllerColliderHit hit){
            if(Mathf.Abs(hit.normal.y)>.65f)return;
            Vector3 n=Vector3.ProjectOnPlane(hit.normal,Vector3.up).normalized;
            float closing=-Vector3.Dot(Outgoing,n);
            if(closing<=0)return;
            Impact=Mathf.Max(Impact,-Vector3.Dot(incoming,n));
            Outgoing+=n*closing;
            if(closing>5)Outgoing=Outgoing*.86f+n*Mathf.Min(2,closing*.12f);
        }
    }
}
