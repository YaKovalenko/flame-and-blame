using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Pass
{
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
        [SerializeField] float extinguishRate = 45f;
        [SerializeField] float pushForce = 60f;
        [SerializeField] LayerMask mask = ~0;

        [Header("Recoil")]
        [SerializeField] float nozzleRecoil = 25f;
        [SerializeField] float holderRecoil = 0.6f;

        [Header("Hose")]
        [SerializeField] float maxLength = 22f;
        [SerializeField] float tetherForce = 300f;
        [SerializeField] int lineSegments = 16;
        [SerializeField] float sag = 0.6f;

        readonly Collider[] _hits = new Collider[64];
        Grabbable _grab;
        HoseLine _line;
        bool _using;

        public bool IsSpraying => _using && _grab.IsHeld;

        void Awake()
        {
            _grab = GetComponent<Grabbable>();
            if (hoseLine) _line = new HoseLine(hoseLine, lineSegments, sag, maxLength);
        }

        public void SetUsing(bool usingNow)
        {
            _using = usingNow;
            if (!spray) return;
            if (!IsSpraying) spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            else if (!spray.isPlaying) spray.Play();
        }

        void FixedUpdate()
        {
            if (hoseOrigin) Tether(_grab.Body);
            if (!IsSpraying) { if (spray && spray.isPlaying && !_using) spray.Stop(); return; }
            Spray(_grab.Body, muzzle.position, muzzle.forward);
        }

        void Tether(Rigidbody body)
        {
            Vector3 toOrigin = hoseOrigin.position - body.position;
            float over = toOrigin.magnitude - maxLength;
            if (over > 0f) body.AddForce(toOrigin.normalized * Mathf.Min(over * tetherForce, tetherForce * 3f));
        }

        void Spray(Rigidbody body, Vector3 origin, Vector3 dir)
        {
            body.AddForceAtPosition(-dir * nozzleRecoil, origin);
            if (_grab.Holder.TryGetComponent(out CharacterImpulseReceiver r)) r.AddImpulse(-dir * (holderRecoil * Time.fixedDeltaTime));
            float dist = PushHit(body, origin, dir);
            Extinguish(origin, origin + dir * dist);
        }

        float PushHit(Rigidbody body, Vector3 origin, Vector3 dir)
        {
            if (!Physics.SphereCast(origin, streamRadius * 0.5f, dir, out RaycastHit hit, range, mask, QueryTriggerInteraction.Ignore)) return range;
            var rb = hit.rigidbody;
            if (rb && !rb.isKinematic && rb != body) rb.AddForceAtPosition(dir * pushForce, hit.point);
            return hit.distance;
        }

        void Extinguish(Vector3 a, Vector3 b)
        {
            int n = Physics.OverlapCapsuleNonAlloc(a, b, streamRadius, _hits, mask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var fire = _hits[i].GetComponentInParent<FireSource>();
                if (fire) fire.Extinguish(extinguishRate * Time.fixedDeltaTime);
            }
        }

        void LateUpdate()
        {
            if (_line != null && hoseOrigin) _line.Draw(hoseOrigin.position, transform.position);
        }

        public void Configure(Transform muzzleT, Transform origin, ParticleSystem ps, LineRenderer line,
            float sprayRange = 9f, float extinguishPerSecond = 45f, float push = 60f, float recoilNozzle = 25f, float recoilHolder = 0.6f)
        {
            muzzle = muzzleT; hoseOrigin = origin; spray = ps; hoseLine = line;
            range = sprayRange; extinguishRate = extinguishPerSecond; pushForce = push; nozzleRecoil = recoilNozzle; holderRecoil = recoilHolder;
        }
    }
}
