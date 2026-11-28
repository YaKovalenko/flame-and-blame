using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Smoke
{
    public class SmokeEmitter : MonoBehaviour
    {
        [Tooltip("Smoke units per second at full intensity (room concentration rises by rate/volume).")]
        public float rate = 6f;
        [Tooltip("Fuel factor: wood ≈ 1, plastics/foam > 1.")]
        public float fuelMultiplier = 1f;
        public FireSource fire;
        [Tooltip("Manual emitters only.")]
        public bool emitting = true;

        public float CurrentRate => rate * fuelMultiplier * (fire ? (fire.IsBurning ? fire.health / Mathf.Max(1f, fire.maxHealth) : 0f) : (emitting ? 1f : 0f));

        void Awake() { if (!fire) TryGetComponent(out fire); }
        void OnEnable() => SmokeSimulation.Register(this);
        void OnDisable() => SmokeSimulation.Unregister(this);

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.3f, 0.3f, 0.8f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up, 0.3f + (Application.isPlaying ? CurrentRate * 0.05f : 0.2f));
        }
    }
}
