using UnityEngine;

namespace FlameAndBlame.Pass
{
    public class GrabScanner
    {
        readonly float _radius;
        readonly LayerMask _mask;
        readonly Collider[] _hits = new Collider[128];

        public GrabScanner(float radius, LayerMask mask)
        {
            _radius = radius;
            _mask = mask;
        }

        public Grabbable Nearest(Vector3 center)
        {
            int n = Physics.OverlapSphereNonAlloc(center, _radius, _hits, _mask, QueryTriggerInteraction.Ignore);
            Grabbable best = null;
            float bestD = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float d = Distance(_hits[i].attachedRigidbody, center, out var g);
                if (d < bestD) { bestD = d; best = g; }
            }
            return best;
        }

        static float Distance(Rigidbody rb, Vector3 center, out Grabbable g)
        {
            g = null;
            if (!rb || !rb.TryGetComponent(out g) || g.IsHeld) return float.MaxValue;
            Vector3 to = rb.worldCenterOfMass - center;
            to.y *= 0.5f;
            return to.sqrMagnitude;
        }
    }
}
