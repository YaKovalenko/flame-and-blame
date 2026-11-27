using FlameAndBlame.Gameplay;
using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Hose nozzle held through the regular grab joint. The spray follows the nozzle's physical orientation,
    /// which follows the hands, which follow the (shaking) body – so shaking sweeps the stream.
    /// Water extinguishes FireSources, pushes Rigidbodies and pushes back on the nozzle and its holder (recoil).
    /// The hose has a limited length measured from its origin – pulling too far yanks the nozzle.
    /// </summary>
    [RequireComponent(typeof(Grabbable))]
    public class HoseNozzle : MonoBehaviour, IHeldUsable
    {
        [SerializeField] Transform muzzle;
        [SerializeField] Transform hoseOrigin;
        [SerializeField] ParticleSystem spray;
        [SerializeField] LineRenderer hoseLine;

        [Header("Water")]
        [SerializeField] float range = 9f;
        [SerializeField] float streamRadius = 0.35f;
        [Tooltip("Fire health removed per second.")]
        [SerializeField] float extinguishRate = 45f;
        [Tooltip("Force (N) applied to Rigidbodies hit by the stream.")]
        [SerializeField] float pushForce = 60f;
        [SerializeField] LayerMask mask = ~0;

        [Header("Recoil")]
        [Tooltip("Force (N) pushing the nozzle backwards while spraying.")]
        [SerializeField] float nozzleRecoil = 25f;
        [Tooltip("Backward velocity change (m/s per second) applied to the holder.")]
        [SerializeField] float holderRecoil = 0.6f;

        [Header("Hose")]
        [SerializeField] float maxLength = 22f;
        [SerializeField] float tetherForce = 300f;
        [SerializeField] int lineSegments = 16;
        [SerializeField] float sag = 0.6f;

        Grabbable _grab;
        bool _using;
        readonly Collider[] _hits = new Collider[64];
        Vector3[] _linePoints;

        public bool IsSpraying => _using && _grab.IsHeld;

        void Awake()
        {
            _grab = GetComponent<Grabbable>();
            _linePoints = new Vector3[lineSegments];
            if (hoseLine) hoseLine.positionCount = lineSegments;
        }

        public void SetUsing(bool usingNow)
        {
            _using = usingNow;
            if (!spray) return;
            if (IsSpraying) { if (!spray.isPlaying) spray.Play(); }
            else spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        void FixedUpdate()
        {
            var body = _grab.Body;

            // hose tether
            if (hoseOrigin)
            {
                Vector3 toOrigin = hoseOrigin.position - body.position;
                float over = toOrigin.magnitude - maxLength;
                if (over > 0f) body.AddForce(toOrigin.normalized * Mathf.Min(over * tetherForce, tetherForce * 3f));
            }

            if (!IsSpraying) { if (spray && spray.isPlaying && !_using) spray.Stop(); return; }
            if (!_grab.IsHeld) { SetUsing(false); return; }

            Vector3 origin = muzzle.position, dir = muzzle.forward;
            body.AddForceAtPosition(-dir * nozzleRecoil, origin);
            if (_grab.Holder.TryGetComponent(out CharacterImpulseReceiver r)) r.AddImpulse(-dir * (holderRecoil * Time.fixedDeltaTime));

            float dist = range;
            if (Physics.SphereCast(origin, streamRadius * 0.5f, dir, out RaycastHit hit, range, mask, QueryTriggerInteraction.Ignore))
            {
                dist = hit.distance;
                var rb = hit.rigidbody;
                if (rb && !rb.isKinematic && rb != body) rb.AddForceAtPosition(dir * pushForce, hit.point);
            }

            // fires are triggers: collect them along the unobstructed part of the stream
            int n = Physics.OverlapCapsuleNonAlloc(origin, origin + dir * dist, streamRadius, _hits, mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var fire = _hits[i].GetComponentInParent<FireSource>();
                if (fire) fire.Extinguish(extinguishRate * Time.fixedDeltaTime);
            }
        }

        void LateUpdate()
        {
            if (!hoseLine || !hoseOrigin) return;
            Vector3 a = hoseOrigin.position, b = transform.position;
            float slack = Mathf.Clamp01(1f - Vector3.Distance(a, b) / maxLength);
            for (int i = 0; i < lineSegments; i++)
            {
                float t = i / (lineSegments - 1f);
                Vector3 p = Vector3.Lerp(a, b, t);
                p.y -= Mathf.Sin(t * Mathf.PI) * sag * (0.3f + slack);
                p.y = Mathf.Max(p.y, 0.05f);
                _linePoints[i] = p;
            }
            hoseLine.SetPositions(_linePoints);
        }

        public void Configure(Transform muzzleT, Transform origin, ParticleSystem ps, LineRenderer line,
            float sprayRange = 9f, float extinguishPerSecond = 45f, float push = 60f, float recoilNozzle = 25f, float recoilHolder = 0.6f)
        {
            muzzle = muzzleT; hoseOrigin = origin; spray = ps; hoseLine = line;
            range = sprayRange; extinguishRate = extinguishPerSecond; pushForce = push; nozzleRecoil = recoilNozzle; holderRecoil = recoilHolder;
        }
    }
}
