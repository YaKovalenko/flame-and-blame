using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Automatic PASS triggers for a CharacterController character. Each trigger is independently configurable.
    /// Uses PassController.AutoTrigger, which respects the reset cooldown.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PassTriggerSensor : MonoBehaviour
    {
        [SerializeField] PassController pass;

        [Header("Inactivity")]
        [SerializeField] bool inactivityEnabled;
        [SerializeField] float inactivityTime = 20f;
        [Tooltip("Horizontal speed below which the character counts as motionless (ignores jitter).")]
        [SerializeField] float motionThreshold = 0.15f;

        [Header("Running into walls / objects")]
        [SerializeField] bool impactEnabled = true;
        [Tooltip("Speed into a surface (m/s) that triggers a Warning.")]
        [SerializeField] float impactSpeed = 4.8f;

        [Header("Hard landing")]
        [SerializeField] bool fallEnabled = true;
        [Tooltip("Vertical landing speed (m/s) that triggers the Alarm directly.")]
        [SerializeField] float fallSpeed = 9f;

        [Header("Hit by flying objects")]
        [SerializeField] bool hitEnabled = true;
        [Tooltip("Incoming momentum (kg·m/s) that triggers a Warning.")]
        [SerializeField] float hitMomentum = 25f;
        [SerializeField] float hitRadius = 0.6f;

        CharacterController _cc;
        HeldObjectHolder _holder;
        float _stillTime;
        float _prevVy;
        bool _wasGrounded = true;
        float _impactBlockUntil;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            TryGetComponent(out _holder);
            if (hitEnabled) CreateHitTrigger();
        }

        void Update()
        {
            Vector3 v = _cc.velocity;

            if (inactivityEnabled)
            {
                v.y = 0f;
                _stillTime = v.magnitude < motionThreshold && !pass.IsActive ? _stillTime + Time.deltaTime : 0f;
                if (_stillTime >= inactivityTime) { _stillTime = 0f; Debug.Log($"[PASS trigger] {name}: inactivity"); pass.AutoTrigger(false); }
            }

            bool grounded = _cc.isGrounded;
            if (fallEnabled && grounded && !_wasGrounded && -_prevVy >= fallSpeed) { Debug.Log($"[PASS trigger] {name}: hard landing {-_prevVy:0.0} m/s"); pass.AutoTrigger(true); }
            _wasGrounded = grounded;
            _prevVy = _cc.velocity.y;
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!impactEnabled || Time.time < _impactBlockUntil || hit.normal.y > 0.5f) return;
            float into = Vector3.Dot(_cc.velocity, -hit.normal);
            if (into < impactSpeed) return;
            _impactBlockUntil = Time.time + 1f;
            Debug.Log($"[PASS trigger] {name}: impact {into:0.0} m/s into {hit.collider.name}"); pass.AutoTrigger(false);
        }

        void CreateHitTrigger()
        {
            var go = new GameObject("PassHitSensor");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 1.1f;
            go.layer = gameObject.layer;
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = hitRadius;
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            go.AddComponent<PassHitRelay>().Init(this);
        }

        internal void OnBodyEntered(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (!rb || rb.isKinematic || rb.transform.IsChildOf(transform)) return;
            if (_holder && _holder.Held && _holder.Held.Body == rb) return;
            // only what flies AT us counts – walking into a standing object is not a hit
            Vector3 toMe = (transform.position + Vector3.up - rb.worldCenterOfMass).normalized;
            float incoming = Mathf.Max(0f, Vector3.Dot(rb.linearVelocity, toMe));
            if (incoming * rb.mass >= hitMomentum) { Debug.Log($"[PASS trigger] {name}: hit by {rb.name} ({incoming * rb.mass:0} kg·m/s)"); pass.AutoTrigger(false); }
        }

        public void Configure(PassController p, bool inactivity)
        {
            pass = p;
            inactivityEnabled = inactivity;
        }
    }

}
