using System.Linq;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public class ThermalBody : MonoBehaviour
    {
        const float MinT = -40f, MaxT = 1200f, NoInternalHeat = -273f;

        public ThermalMaterialProfile profile;

        [Header("State")]
        [SerializeField] float temperature = 20f;
        public float internalTemperature = NoInternalHeat;
        [Range(0f, 1f)] public float wetness;

        [Header("Ignition (optional)")]
        public float ignitionTemperature;
        public GameObject fireOnIgnite;

        [Header("Thermal geometry")]
        public Renderer[] renderers;
        public bool autoCollectRenderers = true;
        public Mesh proxyMesh;
        public Vector3 proxyOffset;
        public Vector3 proxyScale = Vector3.one;
        public float[] regionOffsets;

        float _heatIn;

        public float Temperature => temperature;
        public bool HasInternalHeat => internalTemperature > -100f;
        public float Emissivity => Mathf.Lerp(profile ? profile.emissivity : 0.95f, 0.96f, WetFactor);
        public float Reflectivity => (profile ? profile.reflectivity : 0f) * (1f - WetFactor);
        public ThermalReflectionSurface Reflection { get; private set; }
        public bool Ignited { get; private set; }
        public Matrix4x4 ProxyMatrix => transform.localToWorldMatrix * Matrix4x4.TRS(proxyOffset, Quaternion.identity, proxyScale);
        internal int[] SubmeshCounts { get; private set; }

        float WetFactor => Mathf.Clamp01(wetness * 1.5f);
        float Capacity => profile ? profile.heatCapacity : 1f;

        void Awake()
        {
            if (autoCollectRenderers && (renderers == null || renderers.Length == 0)) renderers = CollectRenderers();
            if (renderers == null) renderers = new Renderer[0];
            Reflection = GetComponent<ThermalReflectionSurface>();
            SubmeshCounts = renderers.Select(ThermalCameraRenderer.SubmeshCount).ToArray();
        }

        Renderer[] CollectRenderers() => GetComponentsInChildren<Renderer>(true).Where(Usable).ToArray();

        static bool Usable(Renderer r) => (r is MeshRenderer || r is SkinnedMeshRenderer) && !r.GetComponentInParent<ThermalIgnore>();

        void OnEnable() => ThermalSimulation.Register(this);
        void OnDisable() => ThermalSimulation.Unregister(this);

        public float RegionTemperature(int i)
        {
            float off = regionOffsets != null && i < regionOffsets.Length ? regionOffsets[i] : 0f;
            float held = HasInternalHeat ? internalTemperature : temperature;
            return temperature + off * Mathf.Clamp01(1f - Mathf.Abs(temperature - held) / 30f);
        }

        public float GetSurfaceTemperature() => temperature;
        public float GetTemperature() => temperature;
        public void SetTemperature(float celsius) => temperature = Mathf.Clamp(celsius, MinT, MaxT);
        public void AddHeat(float amount) => _heatIn += amount * (profile ? profile.conductivity : 1f);
        public void AddEnergy(float degrees) => SetTemperature(temperature + degrees / Capacity);
        public void ApplyCooling(float amount) => _heatIn -= Mathf.Max(0f, amount);

        public void ApplyWater(float amount, Vector3 point)
        {
            if (amount <= 0f) return;
            if (temperature > 100f) ThermalSimulation.EmitSteam(point, Mathf.Clamp01((temperature - 100f) / 300f));
            float cool = amount * (profile ? profile.waterCooling : 60f) / Capacity;
            float floor = Mathf.Min(temperature, ThermalSimulation.Ambient - 2f);
            SetTemperature(Mathf.Max(floor, temperature - cool));
            wetness = Mathf.Min(1f, wetness + amount * 0.5f);
        }

        internal void Step(float dt, float ambient)
        {
            SetTemperature(temperature + RateOfChange(ambient) * dt);
            _heatIn = 0f;
            if (wetness > 0f) Dry(dt, ambient);
            if (CanIgnite()) Ignite();
        }

        float RateOfChange(float ambient)
        {
            float target = HasInternalHeat ? Mathf.Max(ambient, internalTemperature) : ambient;
            float k = (profile ? profile.coolingRate : 0.05f) * (1f + wetness * (profile ? profile.wetCoolingBonus : 3f));
            float rate = ((target - temperature) * k + _heatIn) / Capacity;
            return wetness > 0f && temperature > ambient ? rate - wetness * 0.5f : rate;
        }

        void Dry(float dt, float ambient) => wetness = Mathf.Max(0f, wetness - dt * (0.03f + Mathf.Max(0f, temperature - ambient) * 0.002f));

        bool CanIgnite() => !Ignited && ignitionTemperature > 0f && fireOnIgnite && temperature >= ignitionTemperature && wetness < 0.2f;

        void Ignite()
        {
            Ignited = true;
            fireOnIgnite.SetActive(true);
        }

        public Bounds GetBounds()
        {
            Bounds? b = null;
            foreach (var r in renderers ?? new Renderer[0]) if (r) b = Merge(b, r.bounds);
            if (proxyMesh) b = Merge(b, ProxyBounds());
            return b ?? new Bounds(transform.position, Vector3.zero);
        }

        static Bounds Merge(Bounds? a, Bounds b)
        {
            if (!a.HasValue) return b;
            var m = a.Value;
            m.Encapsulate(b);
            return m;
        }

        Bounds ProxyBounds()
        {
            var size = Vector3.Scale(proxyMesh.bounds.size, Vector3.Scale(proxyScale, transform.lossyScale));
            return new Bounds(ProxyMatrix.MultiplyPoint3x4(proxyMesh.bounds.center), size);
        }
    }
}
