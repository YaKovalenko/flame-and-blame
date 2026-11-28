using System.Collections.Generic;
using FlameAndBlame.Pass;
using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    [RequireComponent(typeof(HoseNozzle))]
    public class ThermalCoolingSource : MonoBehaviour
    {
        [SerializeField] Transform muzzle;
        [SerializeField] float range = 9f;
        [SerializeField] float streamRadius = 0.4f;
        [SerializeField] float waterPerSecond = 1.2f;
        [SerializeField] LayerMask mask = ~0;

        HoseNozzle _nozzle;
        readonly Collider[] _hits = new Collider[64];
        readonly HashSet<ThermalBody> _touched = new HashSet<ThermalBody>();

        void Awake() => _nozzle = GetComponent<HoseNozzle>();

        void FixedUpdate()
        {
            if (!_nozzle.IsSpraying || !muzzle) return;
            Vector3 o = muzzle.position, end = o + muzzle.forward * StreamLength(o);
            int n = Physics.OverlapCapsuleNonAlloc(o, end, streamRadius, _hits, mask, QueryTriggerInteraction.Collide);
            _touched.Clear();
            for (int i = 0; i < n; i++) Cool(_hits[i], Vector3.Lerp(o, end, 0.9f));
        }

        float StreamLength(Vector3 o)
        {
            bool hit = Physics.SphereCast(o, streamRadius * 0.5f, muzzle.forward, out RaycastHit h, range, mask, QueryTriggerInteraction.Ignore);
            return hit ? h.distance + 0.2f : range;
        }

        void Cool(Collider c, Vector3 aim)
        {
            var b = c.GetComponentInParent<ThermalBody>();
            if (!b || b.transform == transform || !_touched.Add(b)) return;
            b.ApplyWater(waterPerSecond * Time.fixedDeltaTime, c.ClosestPoint(aim));
        }

        public void Configure(Transform m, float sprayRange, float water) { muzzle = m; range = sprayRange; waterPerSecond = water; }
    }
}
