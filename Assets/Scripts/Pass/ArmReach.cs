using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Procedural two-bone reach: while something is held (item, nozzle) or a teammate is grabbed, both arms are
    /// rotated towards grip points, on top of the animated + shaking pose. Rig-agnostic (works on the Generic Jucho rig);
    /// replaced/complemented later by Mixamo carry clips on an upper-body layer.
    /// </summary>
    [DefaultExecutionOrder(105)] // after the shake animation (50) and the hand socket update (100)
    public class ArmReach : MonoBehaviour
    {
        [SerializeField] HeldObjectHolder holder;
        [SerializeField] BuddyShakeInteraction buddy;
        [SerializeField] Transform upperArmL, forearmL, handL, upperArmR, forearmR, handR;
        [Tooltip("Half distance between the hands around the grip point (m).")]
        [SerializeField] float handSpread = 0.17f;
        [SerializeField] float blendSpeed = 8f;

        float _w;
        Vector3 _lastGrip;

        void LateUpdate()
        {
            bool holding = holder && holder.Held;
            bool grabbing = buddy && buddy.IsEngaged;
            _w = Mathf.MoveTowards(_w, holding || grabbing ? 1f : 0f, Time.deltaTime * blendSpeed);
            if (_w <= 0.001f) return;

            // blending out after a release: keep reaching towards the last grip point
            if (grabbing)
                _lastGrip = buddy.Target.transform.position + Vector3.up * 1.35f; // teammate's shoulders
            else if (holding)
            {
                var b = holder.Held.Body;
                _lastGrip = holder.Held.transform.TransformPoint(holder.Held.gripPoint);
                if (b && (_lastGrip - b.worldCenterOfMass).sqrMagnitude > 1f) _lastGrip = b.worldCenterOfMass;
            }
            Vector3 grip = _lastGrip;
            Vector3 side = transform.right * handSpread;
            Reach(upperArmL, forearmL, handL, grip - side);
            Reach(upperArmR, forearmR, handR, grip + side);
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
            Quaternion q = Quaternion.FromToRotation(from, to);
            bone.rotation = Quaternion.Slerp(Quaternion.identity, q, w) * bone.rotation;
        }

        public void Configure(HeldObjectHolder h, BuddyShakeInteraction b, Transform uL, Transform fL, Transform hL, Transform uR, Transform fR, Transform hR)
        {
            holder = h; buddy = b; upperArmL = uL; forearmL = fL; handL = hL; upperArmR = uR; forearmR = fR; handR = hR;
        }
    }
}
