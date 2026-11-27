using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// Deterministic shuffle of objects over valid spawn points at scene start (same seed = same layout).
    /// Seed 0 keeps the authored layout. Points must all be reachable – the objective can never become impossible.
    /// </summary>
    public class SeededPlacement : MonoBehaviour
    {
        public int seed;
        public Transform[] objects;
        public Transform[] points;

        void Awake()
        {
            if (seed == 0 || objects == null || points == null || points.Length < objects.Length) return;
            var rng = new System.Random(seed);
            var order = new int[points.Length];
            for (int i = 0; i < order.Length; i++) order[i] = i;
            for (int i = order.Length - 1; i > 0; i--) { int j = rng.Next(i + 1); (order[i], order[j]) = (order[j], order[i]); }
            for (int i = 0; i < objects.Length; i++)
            {
                if (!objects[i]) continue;
                var p = points[order[i]];
                objects[i].SetPositionAndRotation(p.position, p.rotation);
                if (objects[i].TryGetComponent(out Rigidbody rb)) { rb.position = p.position; rb.rotation = p.rotation; }
            }
        }
    }
}
