using UnityEngine;

namespace Signa
{
    sealed class RooftopTransfer
    {
        static readonly Vector3 Offset = new(3.6f, -.14f, 1.35f);
        static readonly Vector3 ReceiverVelocity = new(-5.7f, 0, 3.2f);
        readonly Transform receiver;
        readonly GameObject scanner;

        public Transform Anchor => receiver;
        public bool Receiving { get; private set; }
        public bool IsTracking => scanner.activeSelf;

        public RooftopTransfer(Transform parent, GameObject skin)
        {
            receiver = new GameObject("Second Moving Drone").transform;
            receiver.SetParent(parent, false);
            Object.Instantiate(skin, receiver, false);
            receiver.gameObject.SetActive(false);

            scanner = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            scanner.name = "Exposure Scanner";
            scanner.transform.SetParent(parent, false);
            scanner.transform.localScale = new Vector3(.38f, .18f, .58f);
            scanner.GetComponent<Collider>().enabled = false;
            var paint = new MaterialPropertyBlock();
            paint.SetColor("_Color", new Color(.95f, .18f, .095f));
            scanner.GetComponent<Renderer>().SetPropertyBlock(paint);
            scanner.SetActive(false);
        }

        public void Park(bool show)
        {
            if (show)
                Preview(CityLayout.FirstAnchor, 0f);
            else if (receiver.gameObject.activeSelf && !Receiving)
                receiver.gameObject.SetActive(false);
        }

        public void Preview(Vector3 primary, float seconds)
        {
            float lead = .93f * (1f-Mathf.SmoothStep(0f, 1f, seconds/1.32f));
            receiver.position = primary + Offset + CityLayout.FirstVelocity * lead;
            if (!receiver.gameObject.activeSelf) receiver.gameObject.SetActive(true);
        }

        public void ReceiveFrom(Vector3 primary)
        {
            if (!receiver.gameObject.activeSelf) Preview(primary, 1.32f);
            Receiving = true;
        }

        public void MoveReceiver(float dt)
        {
            if (Receiving)
                receiver.position += ReceiverVelocity * dt;
        }

        public bool IsReachable(Vector3 hand) =>
            Receiving && (receiver.position - hand).sqrMagnitude <= DroneCrossing.LinkReach * DroneCrossing.LinkReach;

        public void Catch() => Receiving = false;

        public Vector3 MoveTowardRoof(float dt)
        {
            Vector3 next = Vector3.MoveTowards(receiver.position, CityLayout.TransferDrop, 5.8f * dt);
            Vector3 velocity = dt > 0 ? (next - receiver.position) / dt : Vector3.zero;
            receiver.position = next;
            return velocity;
        }

        public void Track(bool exposed, Vector3 target, float dt)
        {
            if (!exposed)
            {
                scanner.SetActive(false);
                return;
            }
            if (!scanner.activeSelf)
            {
                scanner.transform.position = target + new Vector3(3.6f, 1.1f, 2.5f);
                scanner.SetActive(true);
            }
            scanner.transform.position = Vector3.MoveTowards(scanner.transform.position,
                target + new Vector3(.6f, .5f, 1.15f), 8f * dt);
        }

        public void Reset()
        {
            Receiving = false;
            receiver.gameObject.SetActive(false);
            scanner.SetActive(false);
        }
    }
}
