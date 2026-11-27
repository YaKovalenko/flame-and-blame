using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// A Rigidbody that can be picked up by a HeldObjectHolder. The joint settings decide how it
    /// follows the hands; mass does the rest (heavy items lag and swing slower, light items flail).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Grabbable : MonoBehaviour, IShakeReactive
    {
        [Header("Hold")]
        [Tooltip("Grip point in local space.")]
        public Vector3 gripPoint;
        [Tooltip("Rotation relative to the hand socket while held.")]
        public Vector3 holdEuler;
        [Tooltip("Positional drive spring of the hold joint.")]
        public float followSpring = 900f;
        public float followDamper = 40f;
        [Tooltip("Rotational drive – low values let the object swing freely.")]
        public float rotationSpring = 60f;
        public float rotationDamper = 3f;
        [Tooltip("Max force the hands can exert (N).")]
        public float maxHoldForce = 600f;
        [Tooltip("Joint breaks (object is dropped) above this force. Infinity = never.")]
        public float breakForce = 1400f;

        [Header("Shake reaction")]
        [Tooltip("Impulse (N·s) per shake at strength 1, applied at the grip.")]
        public float shakeImpulse = 6f;
        [SerializeField] float maxSpeed = 10f;
        [SerializeField] float maxAngularSpeed = 18f;

        public Rigidbody Body { get; private set; }
        public HeldObjectHolder Holder { get; internal set; }
        public bool IsHeld => Holder != null;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.maxAngularVelocity = maxAngularSpeed;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        public void OnShake(in ShakeContext c)
        {
            if (!c.Attached) { Body.AddForceAtPosition(Vector3.ClampMagnitude(c.Direction * c.Strength * shakeImpulse, shakeImpulse), c.Point, ForceMode.Impulse); return; }
            // swing: push the far end of the item, so it rotates around the grip
            Vector3 farEnd = Body.worldCenterOfMass + (Body.worldCenterOfMass - transform.TransformPoint(gripPoint));
            Body.AddForceAtPosition(c.Direction * (c.Strength * shakeImpulse), farEnd, ForceMode.Impulse);
        }

        void FixedUpdate()
        {
            if (!IsHeld) return;
            if (Body.linearVelocity.sqrMagnitude > maxSpeed * maxSpeed)
                Body.linearVelocity = Body.linearVelocity.normalized * maxSpeed;
        }

        void OnJointBreak(float force)
        {
            if (Holder) Holder.NotifyJointBroken(this);
        }
    }
}
