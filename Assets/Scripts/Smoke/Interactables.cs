using System.Collections.Generic;
using UnityEngine;

namespace FlameAndBlame.Smoke
{
    public interface IInteractable
    {
        Vector3 InteractPoint { get; }
        string Prompt { get; }
        void Interact(GameObject who);
    }

    public static class Interactables
    {
        const float FacingWeight = 0.8f;

        static readonly List<IInteractable> All = new List<IInteractable>();

        public static void Add(IInteractable i) { if (!All.Contains(i)) All.Add(i); }
        public static void Remove(IInteractable i) => All.Remove(i);

        public static IInteractable Nearest(Vector3 from, Vector3 forward, float range)
        {
            IInteractable best = null;
            float bestScore = float.MaxValue;
            foreach (var it in All)
            {
                float score = Score(it, from, forward, range);
                if (score < bestScore) { bestScore = score; best = it; }
            }
            return best;
        }

        static float Score(IInteractable it, Vector3 from, Vector3 forward, float range)
        {
            if (it == null || (it is Object o && !o)) return float.MaxValue;
            Vector3 to = it.InteractPoint - from;
            to.y = 0f;
            float d = to.magnitude;
            return d > range ? float.MaxValue : d - Vector3.Dot(forward, to.normalized) * FacingWeight;
        }
    }
}
