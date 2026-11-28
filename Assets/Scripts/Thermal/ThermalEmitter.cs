using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public class ThermalEmitter : MonoBehaviour
    {
        const float Off = -273f;

        public float power = 60f;
        public float radius = 3f;
        public float coreTemperature = 650f;
        [Range(0f, 1f)] public float intensity = 1f;
        public bool occlusion = true;
        public LayerMask occluders = ~0;
        public FireSource fire;

        ThermalBody _self;

        public float Intensity => fire ? (fire.IsBurning ? fire.Intensity01 : 0f) : intensity;
        Vector3 Source => transform.position + Vector3.up * 0.5f;

        void Awake()
        {
            TryGetComponent(out _self);
            if (!fire) TryGetComponent(out fire);
        }

        void OnEnable() => ThermalSimulation.Register(this);

        void OnDisable()
        {
            ThermalSimulation.Unregister(this);
            if (_self) _self.internalTemperature = Off;
        }

        internal void Emit(float dt)
        {
            float k = Intensity;
            if (_self) _self.internalTemperature = k > 0.01f ? Mathf.Lerp(ThermalSimulation.Ambient, coreTemperature, k) : Off;
            if (k <= 0.01f) return;
            foreach (var b in ThermalSimulation.Bodies)
                if (b != _self) Heat(b, k);
        }

        void Heat(ThermalBody b, float k)
        {
            Vector3 p = b.GetBounds().ClosestPoint(Source);
            float d = Vector3.Distance(Source, p);
            if (d > radius || Blocked(b, p, d)) return;
            float f = 1f - d / radius;
            b.AddHeat(power * k * f * f);
        }

        bool Blocked(ThermalBody b, Vector3 p, float d)
        {
            if (!occlusion || d <= 0.05f) return false;
            if (!Physics.Linecast(Source, p, out RaycastHit hit, occluders, QueryTriggerInteraction.Ignore)) return false;
            return hit.collider.GetComponentInParent<ThermalBody>() != b && hit.distance < d - 0.1f;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0f, 0.6f);
            Gizmos.DrawWireSphere(Source, radius);
        }
    }
}
