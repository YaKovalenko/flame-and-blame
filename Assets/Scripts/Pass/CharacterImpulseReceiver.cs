using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Lets gameplay systems nudge a CharacterController-driven character (buddy shoves, hose recoil)
    /// through CharacterController.Move, without touching the movement controller itself.
    /// Velocity is clamped and decays, so it can never run away.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CharacterImpulseReceiver : MonoBehaviour
    {
        [SerializeField] float maxSpeed = 3f;
        [Tooltip("Exponential decay rate per second.")]
        [SerializeField] float drag = 8f;

        CharacterController _cc;
        Vector3 _velocity;

        void Awake() => _cc = GetComponent<CharacterController>();

        /// Adds a horizontal velocity change (m/s).
        public void AddImpulse(Vector3 velocityChange)
        {
            velocityChange.y = 0f;
            _velocity = Vector3.ClampMagnitude(_velocity + velocityChange, maxSpeed);
        }

        void Update()
        {
            if (_velocity.sqrMagnitude < 0.0001f) { _velocity = Vector3.zero; return; }
            if (_cc.enabled) _cc.Move(_velocity * Time.deltaTime);
            _velocity *= Mathf.Exp(-drag * Time.deltaTime);
        }

        void OnDisable() => _velocity = Vector3.zero;
    }
}
