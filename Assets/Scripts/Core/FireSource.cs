using UnityEngine;

namespace FlameAndBlame.Core
{
    public class FireSource : MonoBehaviour
    {
        public float maxHealth = 100f;
        public float health = 100f;

        public bool IsBurning => health > 0f;
        public float Intensity01 => health / Mathf.Max(1f, maxHealth);

        public void Extinguish(float amount)
        {
            if (!IsBurning) return;
            health = Mathf.Max(0f, health - amount);
            transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, Intensity01);
            if (!IsBurning) GoOut();
        }

        void GoOut()
        {
            foreach (var ps in GetComponentsInChildren<ParticleSystem>())
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
        }
    }
}
