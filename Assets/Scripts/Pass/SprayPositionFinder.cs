using UnityEngine;
using UnityEngine.AI;

namespace FlameAndBlame.Pass
{
    public static class SprayPositionFinder
    {
        public static bool Find(Vector3 fire, Transform fireRoot, Vector3 from, float standoff, int attempt, out Vector3 spot)
        {
            spot = default;
            foreach (float radius in new[] { Mathf.Min(standoff, 2.6f), 1.6f })
                if (Ring(fire, fireRoot, from, radius, attempt, out spot)) return true;
            return false;
        }

        static bool Ring(Vector3 fire, Transform fireRoot, Vector3 from, float radius, int attempt, out Vector3 spot)
        {
            spot = default;
            float best = float.MaxValue;
            for (int i = 0; i < 12; i++)
            {
                if (!Candidate(fire + Offset(i, attempt) * radius, fire, fireRoot, out var p)) continue;
                float d = BuddyNavigator.Flat(p - from).magnitude + (attempt > 0 ? Random.value : 0f);
                if (d < best) { best = d; spot = p; }
            }
            return best < float.MaxValue;
        }

        static Vector3 Offset(int i, int attempt)
        {
            float a = (i * 30f + attempt * 47f) * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        static bool Candidate(Vector3 c, Vector3 fire, Transform fireRoot, out Vector3 p)
        {
            p = default;
            if (!NavMesh.SamplePosition(c, out var hit, 0.5f, NavMesh.AllAreas)) return false;
            p = hit.position;
            return ClearShot(p + Vector3.up * 1.1f, fire + Vector3.up, fireRoot);
        }

        static bool ClearShot(Vector3 eye, Vector3 target, Transform fireRoot)
        {
            if (!Physics.Linecast(eye, target, out RaycastHit block, ~0, QueryTriggerInteraction.Ignore)) return true;
            return block.transform.IsChildOf(fireRoot) || block.distance >= Vector3.Distance(eye, target) - 0.6f;
        }
    }
}
