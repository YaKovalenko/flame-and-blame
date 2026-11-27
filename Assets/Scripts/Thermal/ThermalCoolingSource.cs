using FlameAndBlame.Pass;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// Connects a water/foam sprayer (HoseNozzle) to the thermal simulation: everything along the stream gets
    /// ApplyWater – it cools, gets wet and steams if hot. Teammates, walls, props and fires all use the same rule.
    /// Reads the nozzle's public state only; the PASS/hose code is unchanged.
    /// </summary>
    [RequireComponent(typeof(HoseNozzle))]
    public class ThermalCoolingSource : MonoBehaviour
    {
        [SerializeField] Transform muzzle;
        [SerializeField] float range = 9f;
        [SerializeField] float streamRadius = 0.4f;
        [Tooltip("Water units per second delivered to each body in the stream.")]
        [SerializeField] float waterPerSecond = 1.2f;
        [SerializeField] LayerMask mask = ~0;

        HoseNozzle _nozzle;
        readonly Collider[] _hits = new Collider[64];
        readonly ThermalBody[] _touched = new ThermalBody[32];

        void Awake() => _nozzle = GetComponent<HoseNozzle>();

        void FixedUpdate()
        {
            if (!_nozzle.IsSpraying || !muzzle) return;
            Vector3 o = muzzle.position, dir = muzzle.forward;
            float dist = range;
            if (Physics.SphereCast(o, streamRadius * 0.5f, dir, out RaycastHit hit, range, mask, QueryTriggerInteraction.Ignore))
                dist = hit.distance + 0.2f;

            int n = Physics.OverlapCapsuleNonAlloc(o, o + dir * dist, streamRadius, _hits, mask, QueryTriggerInteraction.Collide);
            int t = 0;
            float amount = waterPerSecond * Time.fixedDeltaTime;
            for (int i = 0; i < n; i++)
            {
                var b = _hits[i].GetComponentInParent<ThermalBody>();
                if (!b || b.transform == transform) continue;
                bool dup = false;
                for (int j = 0; j < t; j++) if (_touched[j] == b) { dup = true; break; }
                if (dup || t >= _touched.Length) continue;
                _touched[t++] = b;
                b.ApplyWater(amount, _hits[i].ClosestPoint(o + dir * dist * 0.9f));
            }
        }

        public void Configure(Transform m, float sprayRange, float water) { muzzle = m; range = sprayRange; waterPerSecond = water; }
    }
}
