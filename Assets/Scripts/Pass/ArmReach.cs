using UnityEngine;

namespace FlameAndBlame.Pass
{
    [DefaultExecutionOrder(105)]
    public class ArmReach : MonoBehaviour
    {
        [SerializeField] HeldObjectHolder holder;
        [SerializeField] BuddyShakeInteraction buddy;
        [SerializeField] Transform upperArmL, forearmL, handL, upperArmR, forearmR, handR;
        [SerializeField] float handSpread = 0.17f;
        [SerializeField] float blendSpeed = 8f;

        float _w;
        Vector3 _grip;

        bool Holding => holder && holder.Held;
        bool Grabbing => buddy && buddy.IsEngaged;

        void LateUpdate()
        {
            _w = Mathf.MoveTowards(_w, Holding || Grabbing ? 1f : 0f, Time.deltaTime * blendSpeed);
            if (_w <= 0.001f) return;
            UpdateGrip();
            Vector3 side = transform.right * handSpread;
            Reach(upperArmL, forearmL, handL, _grip - side);
            Reach(upperArmR, forearmR, handR, _grip + side);
        }

        void UpdateGrip()
        {
            if (Grabbing) _grip = buddy.Target.transform.position + Vector3.up * 1.35f;
            else if (Holding) _grip = HeldGrip(holder.Held);
        }

        static Vector3 HeldGrip(Grabbable held)
        {
            var grip = held.transform.TransformPoint(held.gripPoint);
            var b = held.Body;
            return b && (grip - b.worldCenterOfMass).sqrMagnitude > 1f ? b.worldCenterOfMass : grip;
        }

        void Reach(Transform upper, Transform fore, Transform hand, Vector3 target)
        {
            if (!upper || !fore || !hand) return;
            Aim(upper, fore.position, target, _w);
            Aim(fore, hand.position, target, _w);
        }

        static void Aim(Transform bone, Vector3 childPos, Vector3 target, float w)
        {
            Vector3 from = childPos - bone.position, to = target - bone.position;
            if (from.sqrMagnitude < 1e-6f || to.sqrMagnitude < 1e-6f) return;
            bone.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), w) * bone.rotation;
        }

        public void Configure(HeldObjectHolder h, BuddyShakeInteraction b, Transform uL, Transform fL, Transform hL, Transform uR, Transform fR, Transform hR)
        {
            holder = h; buddy = b; upperArmL = uL; forearmL = fL; handL = hL; upperArmR = uR; forearmR = fR; handR = hR;
        }
    }
}
