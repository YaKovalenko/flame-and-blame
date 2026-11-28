using UnityEngine;

namespace FlameAndBlame.Pass
{
    public class ShakeInteraction : MonoBehaviour
    {
        [SerializeField] FirefighterShakeMotor motor;
        [SerializeField] HeldObjectHolder holder;
        [SerializeField] float contactHeight = 1.15f;
        [SerializeField] float reach = 0.55f;
        [SerializeField] float contactRadius = 0.45f;
        [SerializeField] float contactImpulse = 5f;
        [SerializeField] float maxVelocityChange = 2.5f;
        [SerializeField] LayerMask mask = ~0;

        readonly Collider[] _hits = new Collider[64];

        void OnEnable() => motor.Shaken += OnShaken;
        void OnDisable() => motor.Shaken -= OnShaken;

        Vector3 Contact(Vector3 dir) => transform.position + Vector3.up * contactHeight + dir * reach;

        void OnShaken(in ShakeEvent e)
        {
            Vector3 dir = transform.right * (float)e.Side;
            Vector3 center = Contact(dir);
            int n = Physics.OverlapSphereNonAlloc(center, contactRadius, _hits, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
                if (Pushable(_hits[i].attachedRigidbody)) Push(_hits[i], center, dir, e.Strength);
        }

        bool Pushable(Rigidbody rb)
        {
            if (!rb || rb.isKinematic || rb.transform.IsChildOf(transform)) return false;
            return !(holder && holder.Held && rb == holder.Held.Body);
        }

        void Push(Collider hit, Vector3 center, Vector3 dir, float strength)
        {
            var rb = hit.attachedRigidbody;
            Vector3 point = hit.ClosestPoint(center);
            if (rb.TryGetComponent(out IShakeReactive reactive)) { reactive.OnShake(new ShakeContext(transform, dir, strength, point, false)); return; }
            float impulse = Mathf.Min(contactImpulse * strength, maxVelocityChange * rb.mass);
            rb.AddForceAtPosition(dir * impulse, point, ForceMode.Impulse);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(Contact(transform.right), contactRadius);
            Gizmos.DrawWireSphere(Contact(-transform.right), contactRadius);
        }

        public void Configure(FirefighterShakeMotor m, HeldObjectHolder h) { motor = m; holder = h; }
    }
}
