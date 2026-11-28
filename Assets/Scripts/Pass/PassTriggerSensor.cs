using UnityEngine;

namespace FlameAndBlame.Pass
{
    [RequireComponent(typeof(CharacterController))]
    public class PassTriggerSensor : MonoBehaviour
    {
        [SerializeField] PassController pass;

        [Header("Inactivity")]
        [SerializeField] bool inactivityEnabled;
        [SerializeField] float inactivityTime = 20f;
        [SerializeField] float motionThreshold = 0.15f;

        [Header("Running into walls / objects")]
        [SerializeField] bool impactEnabled = true;
        [SerializeField] float impactSpeed = 4.8f;

        [Header("Hard landing")]
        [SerializeField] bool fallEnabled = true;
        [SerializeField] float fallSpeed = 9f;

        [Header("Hit by flying objects")]
        [SerializeField] bool hitEnabled = true;
        [SerializeField] float hitMomentum = 25f;
        [SerializeField] float hitRadius = 0.6f;

        CharacterController _cc;
        HeldObjectHolder _holder;
        float _stillTime, _prevVy, _impactBlockUntil;
        bool _wasGrounded = true;

        void Awake()
        {
            _cc = GetComponent<CharacterController>();
            TryGetComponent(out _holder);
            if (hitEnabled) CreateHitTrigger();
        }

        void Update()
        {
            if (inactivityEnabled) TrackInactivity();
            bool grounded = _cc.isGrounded;
            if (fallEnabled && grounded && !_wasGrounded && -_prevVy >= fallSpeed) Trigger($"hard landing {-_prevVy:0.0} m/s", true);
            _wasGrounded = grounded;
            _prevVy = _cc.velocity.y;
        }

        void TrackInactivity()
        {
            Vector3 v = _cc.velocity;
            v.y = 0f;
            _stillTime = v.magnitude < motionThreshold && !pass.IsActive ? _stillTime + Time.deltaTime : 0f;
            if (_stillTime < inactivityTime) return;
            _stillTime = 0f;
            Trigger("inactivity", false);
        }

        void Trigger(string reason, bool alarm)
        {
            Debug.Log($"[PASS trigger] {name}: {reason}");
            pass.AutoTrigger(alarm);
        }

        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (!impactEnabled || Time.time < _impactBlockUntil || hit.normal.y > 0.5f) return;
            float into = Vector3.Dot(_cc.velocity, -hit.normal);
            if (into < impactSpeed) return;
            _impactBlockUntil = Time.time + 1f;
            Trigger($"impact {into:0.0} m/s into {hit.collider.name}", false);
        }

        void CreateHitTrigger()
        {
            var go = new GameObject("PassHitSensor") { layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 1.1f;
            var col = go.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = hitRadius;
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<PassHitRelay>().Init(this);
        }

        internal void OnBodyEntered(Collider other)
        {
            var rb = other.attachedRigidbody;
            if (!rb || rb.isKinematic || rb.transform.IsChildOf(transform) || IsHeld(rb)) return;
            Vector3 toMe = (transform.position + Vector3.up - rb.worldCenterOfMass).normalized;
            float momentum = Mathf.Max(0f, Vector3.Dot(rb.linearVelocity, toMe)) * rb.mass;
            if (momentum >= hitMomentum) Trigger($"hit by {rb.name} ({momentum:0} kg·m/s)", false);
        }

        bool IsHeld(Rigidbody rb) => _holder && _holder.Held && _holder.Held.Body == rb;

        public void Configure(PassController p, bool inactivity)
        {
            pass = p;
            inactivityEnabled = inactivity;
        }
    }
}
