using UnityEngine;

namespace FlameAndBlame.Smoke
{
    /// <summary>
    /// Positive-pressure fan. One airflow value drives everything: forced flow through the target opening
    /// (smoke transport), particle drift (via room airflow) and a bounded push on light Rigidbodies in its jet.
    /// Pointing it the wrong way is a perfectly valid way to fill a teammate's corridor with smoke.
    /// </summary>
    public class SmokeFan : MonoBehaviour, IInteractable
    {
        public SmokeOpening opening;
        [Tooltip("Volumetric flow (m³/s). Sign is decided by the fan's facing relative to the opening.")]
        public float flow = 6f;
        public bool running;
        [Header("Jet on props")]
        public float jetLength = 4f;
        public float jetRadius = 0.8f;
        [Tooltip("Max acceleration given to props (m/s²); only bodies lighter than maxMass are affected.")]
        public float maxAcceleration = 6f;
        public float maxMass = 5f;
        public Transform rotor;

        readonly Collider[] _hits = new Collider[32];
        float _spin;

        public Vector3 InteractPoint => transform.position;
        public string Prompt => running ? "stop fan" : "start fan";

        void OnEnable() { SmokeSimulation.Register(this); Interactables.Add(this); }
        void OnDisable() { SmokeSimulation.Unregister(this); Interactables.Remove(this); }

        public void Interact(GameObject who) => running = !running;

        /// Called by the simulation each tick: adds signed flow A→B depending on which way the fan blows.
        internal void ApplyToOpening()
        {
            if (!running || !opening || !opening.roomA) return;
            Vector3 aToOpening = opening.transform.position - opening.roomA.transform.position;
            float sign = Vector3.Dot(transform.forward, aToOpening) >= 0f ? 1f : -1f;
            opening.ForcedFlow += sign * flow;
        }

        void FixedUpdate()
        {
            if (!running) return;
            Vector3 a = transform.position, b = a + transform.forward * jetLength;
            int n = Physics.OverlapCapsuleNonAlloc(a, b, jetRadius, _hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = _hits[i].attachedRigidbody;
                if (!rb || rb.isKinematic || rb.mass > maxMass) continue;
                float along = Vector3.Dot(rb.worldCenterOfMass - a, transform.forward);
                float falloff = Mathf.Clamp01(1f - along / jetLength);
                rb.AddForce(transform.forward * (maxAcceleration * falloff), ForceMode.Acceleration);
            }
        }

        void Update()
        {
            _spin = Mathf.MoveTowards(_spin, running ? 1200f : 0f, Time.deltaTime * 900f);
            if (rotor) rotor.Rotate(0f, 0f, _spin * Time.deltaTime, Space.Self);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, transform.position + transform.forward * jetLength);
        }
    }
}
