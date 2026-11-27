using FlameAndBlame.Gameplay;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// Heat source (fire, hob, hot equipment). Heats ThermalBodies within its radius with a quadratic falloff
    /// and keeps its own ThermalBody (if any) at coreTemperature × intensity.
    /// If occluded, heat stops at the first solid surface – that surface warms up instead (hidden-fire hotspots, no X-ray).
    /// Intensity comes from a FireSource when present (health / maxHealth), so extinguishing a fire cools the area.
    /// </summary>
    public class ThermalEmitter : MonoBehaviour
    {
        [Tooltip("°C/s added to a body right at the source (before the body's conductivity and capacity).")]
        public float power = 60f;
        public float radius = 3f;
        [Tooltip("Temperature of the source itself at full intensity.")]
        public float coreTemperature = 650f;
        [Range(0f, 1f)] public float intensity = 1f;
        [Tooltip("Walls between the source and a body block heat (they heat up instead).")]
        public bool occlusion = true;
        public LayerMask occluders = ~0;
        [Tooltip("Optional: drives intensity from the fire's health.")]
        public FireSource fire;

        ThermalBody _self;

        public float Intensity => fire ? (fire.IsBurning ? fire.health / Mathf.Max(1f, fire.maxHealth) : 0f) : intensity;

        void Awake()
        {
            TryGetComponent(out _self);
            if (!fire) TryGetComponent(out fire);
        }

        void OnEnable() => ThermalSimulation.Register(this);
        void OnDisable()
        {
            ThermalSimulation.Unregister(this);
            if (_self) _self.internalTemperature = -273f;
        }

        internal void Emit(float dt)
        {
            float k = Intensity;
            if (_self) _self.internalTemperature = k > 0.01f ? Mathf.Lerp(ThermalSimulation.Ambient, coreTemperature, k) : -273f;
            if (k <= 0.01f) return;

            Vector3 src = transform.position + Vector3.up * 0.5f;
            var bodies = ThermalSimulation.Bodies;
            for (int i = 0; i < bodies.Count; i++)
            {
                var b = bodies[i];
                if (b == _self) continue;
                Vector3 p = b.GetBounds().ClosestPoint(src);
                float d = Vector3.Distance(src, p);
                if (d > radius) continue;
                if (occlusion && d > 0.05f && Physics.Linecast(src, p, out RaycastHit hit, occluders, QueryTriggerInteraction.Ignore))
                {
                    var hitBody = hit.collider.GetComponentInParent<ThermalBody>();
                    if (hitBody != b && hit.distance < d - 0.1f) continue; // something else is in the way
                }
                float f = 1f - d / radius;
                b.AddHeat(power * k * f * f);
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0f, 0.6f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, radius);
        }
    }
}
