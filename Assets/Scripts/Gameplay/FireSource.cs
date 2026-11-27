using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// A single burning spot. Prototype hook: call Extinguish() from a hose/extinguisher to put it out.
    /// </summary>
    public class FireSource : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float health = 100f;
        public bool IsBurning => health > 0f;

        public void Extinguish(float amount)
        {
            if (!IsBurning) return;
            health = Mathf.Max(0f, health - amount);
            float k = health / maxHealth;
            transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, k); // shrinks, but stays hittable
            if (k > 0f) return;
            foreach (var ps in GetComponentsInChildren<ParticleSystem>())
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
        }
    }
}
