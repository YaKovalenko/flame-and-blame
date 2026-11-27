using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Body contacts: on every shake, the swinging shoulder/arm sweeps a small volume on the swing side.
    /// Bodies inside get a clamped impulse at the contact point (so tall furniture can tip) or a custom
    /// IShakeReactive response. Only what the arm actually touches is affected.
    /// </summary>
    public class ShakeInteraction : MonoBehaviour
    {
        [SerializeField] FirefighterShakeMotor motor;
        [SerializeField] HeldObjectHolder holder;
        [Tooltip("Height of the swinging shoulder/arm above the character root.")]
        [SerializeField] float contactHeight = 1.15f;
        [Tooltip("Sideways reach of the arm from the body centre.")]
        [SerializeField] float reach = 0.55f;
        [SerializeField] float contactRadius = 0.45f;
        [Tooltip("Impulse (N·s) at strength 1.")]
        [SerializeField] float contactImpulse = 5f;
        [Tooltip("Upper clamp on the resulting velocity change of a contacted body (m/s).")]
        [SerializeField] float maxVelocityChange = 2.5f;
        [SerializeField] LayerMask mask = ~0;

        readonly Collider[] _hits = new Collider[64];

        void OnEnable() => motor.Shaken += OnShaken;
        void OnDisable() => motor.Shaken -= OnShaken;

        void OnShaken(in ShakeEvent e)
        {
            Vector3 dir = transform.right * (float)e.Side;
            Vector3 center = transform.position + Vector3.up * contactHeight + dir * reach;
            int n = Physics.OverlapSphereNonAlloc(center, contactRadius, _hits, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var rb = _hits[i].attachedRigidbody;
                if (!rb || rb.isKinematic || rb.transform.IsChildOf(transform)) continue;
                if (holder && holder.Held && rb == holder.Held.Body) continue;

                Vector3 point = _hits[i].ClosestPoint(center);
                var ctx = new ShakeContext(transform, dir, e.Strength, point, false);
                if (rb.TryGetComponent(out IShakeReactive reactive)) { reactive.OnShake(ctx); continue; }

                float impulse = Mathf.Min(contactImpulse * e.Strength, maxVelocityChange * rb.mass);
                rb.AddForceAtPosition(dir * impulse, point, ForceMode.Impulse);
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * contactHeight + transform.right * reach, contactRadius);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * contactHeight - transform.right * reach, contactRadius);
        }

        public void Configure(FirefighterShakeMotor m, HeldObjectHolder h) { motor = m; holder = h; }
    }
}
