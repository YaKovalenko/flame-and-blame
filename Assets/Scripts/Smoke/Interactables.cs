using System.Collections.Generic;
using UnityEngine;

namespace FlameAndBlame.Smoke
{
    /// Something a firefighter can toggle with the environment-interact key (doors, windows, fans, smoke machine).
    public interface IInteractable
    {
        Vector3 InteractPoint { get; }
        string Prompt { get; }
        void Interact(GameObject who);
    }

    /// Static registry so interactors don't search the scene or run physics queries.
    public static class Interactables
    {
        static readonly List<IInteractable> _all = new List<IInteractable>();
        public static void Add(IInteractable i) { if (!_all.Contains(i)) _all.Add(i); }
        public static void Remove(IInteractable i) => _all.Remove(i);

        public static IInteractable Nearest(Vector3 from, Vector3 forward, float range)
        {
            IInteractable best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < _all.Count; i++)
            {
                var it = _all[i];
                if (it == null || (it is Object o && !o)) continue;
                Vector3 to = it.InteractPoint - from; to.y = 0f;
                float d = to.magnitude;
                if (d > range) continue;
                float facing = Vector3.Dot(forward, to.normalized); // prefer things in front
                float score = d - facing * 0.8f;
                if (score < bestScore) { bestScore = score; best = it; }
            }
            return best;
        }
    }
}
