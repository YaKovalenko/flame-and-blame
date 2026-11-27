using UnityEngine;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// Temperature state of one object (°C) plus the renderers/proxy shapes that show it to thermal cameras.
    /// Simulation steps come from ThermalSimulation at a fixed interval; nothing here runs per frame.
    /// </summary>
    public class ThermalBody : MonoBehaviour
    {
        public ThermalMaterialProfile profile;

        [Header("State")]
        [SerializeField] float temperature = 20f;
        [Tooltip("Temperature the object maintains by itself (body heat, radiator, hob). Disabled when < -100.")]
        public float internalTemperature = -273f;
        [Range(0f, 1f)] public float wetness;

        [Header("Ignition (optional)")]
        [Tooltip("When > 0 and reached, 'fireOnIgnite' is activated.")]
        public float ignitionTemperature;
        public GameObject fireOnIgnite;

        [Header("Thermal geometry")]
        [Tooltip("Renderers drawn with this body's temperature. Empty = all child MeshRenderers/SkinnedMeshRenderers.")]
        public Renderer[] renderers;
        [Tooltip("Fill 'renderers' with child mesh renderers when it is empty.")]
        public bool autoCollectRenderers = true;
        [Tooltip("Optional invisible shape only thermal cameras see (fire core, hot gas).")]
        public Mesh proxyMesh;
        public Vector3 proxyOffset;
        public Vector3 proxyScale = Vector3.one;

        const float MinT = -40f, MaxT = 1200f;
        float _heatIn;

        public float Temperature => temperature;
        public bool HasInternalHeat => internalTemperature > -100f;
        /// Effective emissivity: a water film (ε≈0.96) covers the surface – wet polished metal shows its real temperature.
        public float Emissivity => Mathf.Lerp(profile ? profile.emissivity : 0.95f, 0.96f, Mathf.Clamp01(wetness * 1.5f));
        public float Reflectivity => (profile ? profile.reflectivity : 0f) * (1f - Mathf.Clamp01(wetness * 1.5f));

        [Tooltip("Per-renderer surface temperature offsets (°C), aligned with 'renderers': exposed skin, helmet, SCBA cylinder. " +
                 "Simplified surface regions; they ride on the body temperature and its heating/cooling.")]
        public float[] regionOffsets;

        /// Surface temperature of one region (renderer index).
        public float RegionTemperature(int i)
        {
            float off = regionOffsets != null && i < regionOffsets.Length ? regionOffsets[i] : 0f;
            // offsets fade when the whole body is pushed far from its rest temperature (e.g. soaked or scorched)
            return temperature + off * Mathf.Clamp01(1f - Mathf.Abs(temperature - (HasInternalHeat ? internalTemperature : temperature)) / 30f);
        }

        public float GetSurfaceTemperature() => temperature;
        public ThermalReflectionSurface Reflection { get; private set; }
        public bool Ignited { get; private set; }
        internal int[] SubmeshCounts { get; private set; }

        void Awake()
        {
            if (autoCollectRenderers && (renderers == null || renderers.Length == 0))
            {
                var all = GetComponentsInChildren<Renderer>(true);
                int n = 0;
                foreach (var r in all) if (Usable(r)) n++;
                renderers = new Renderer[n];
                n = 0;
                foreach (var r in all) if (Usable(r)) renderers[n++] = r;
            }
            Reflection = GetComponent<ThermalReflectionSurface>();
            if (renderers == null) renderers = new Renderer[0];
            SubmeshCounts = new int[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) SubmeshCounts[i] = ThermalCameraRenderer.SubmeshCount(renderers[i]);
        }

        static bool Usable(Renderer r) =>
            (r is MeshRenderer || r is SkinnedMeshRenderer) && !r.GetComponentInParent<ThermalIgnore>();

        void OnEnable() => ThermalSimulation.Register(this);
        void OnDisable() => ThermalSimulation.Unregister(this);

        // ------------------------------------------------------------ API

        public float GetTemperature() => temperature;
        public void SetTemperature(float celsius) => temperature = Mathf.Clamp(celsius, MinT, MaxT);

        /// Heat input for the current simulation step (°C/s at capacity 1). Called by emitters.
        public void AddHeat(float amount) => _heatIn += amount * (profile ? profile.conductivity : 1f);

        /// Instant temperature change (°C at capacity 1), e.g. touching a hot/cold item.
        public void AddEnergy(float degrees) => SetTemperature(temperature + degrees / Capacity);

        /// Cooling input for the current step (°C/s at capacity 1), e.g. a cold draft or a cooling plate.
        public void ApplyCooling(float amount) => _heatIn -= Mathf.Max(0f, amount);

        /// Water hitting the surface: cools, wets, and makes steam when hot. amount ≈ litres-ish per call.
        public void ApplyWater(float amount, Vector3 point)
        {
            if (amount <= 0f) return;
            float cool = amount * (profile ? profile.waterCooling : 60f) / Capacity;
            if (temperature > 100f) ThermalSimulation.EmitSteam(point, Mathf.Clamp01((temperature - 100f) / 300f));
            float floor = Mathf.Min(temperature, ThermalSimulation.Ambient - 2f); // water can't make it colder than itself
            SetTemperature(Mathf.Max(floor, temperature - cool));
            wetness = Mathf.Min(1f, wetness + amount * 0.5f);
        }

        float Capacity => profile ? profile.heatCapacity : 1f;

        /// One simulation step. Frame-rate independent (dt = simulation interval).
        internal void Step(float dt, float ambient)
        {
            float target = HasInternalHeat ? Mathf.Max(ambient, internalTemperature) : ambient;
            float k = (profile ? profile.coolingRate : 0.05f) * (1f + wetness * (profile ? profile.wetCoolingBonus : 3f));
            float dT = ((target - temperature) * k + _heatIn) / Capacity;
            // evaporation keeps wet hot surfaces a bit cooler
            if (wetness > 0f && temperature > ambient) dT -= wetness * 0.5f;
            SetTemperature(temperature + dT * dt);
            _heatIn = 0f;

            if (wetness > 0f) wetness = Mathf.Max(0f, wetness - dt * (0.03f + Mathf.Max(0f, temperature - ambient) * 0.002f));

            if (!Ignited && ignitionTemperature > 0f && fireOnIgnite && temperature >= ignitionTemperature && wetness < 0.2f)
            {
                Ignited = true;
                fireOnIgnite.SetActive(true);
            }
        }

        public Matrix4x4 ProxyMatrix => transform.localToWorldMatrix * Matrix4x4.TRS(proxyOffset, Quaternion.identity, proxyScale);

        public Bounds GetBounds()
        {
            bool any = false;
            var b = new Bounds(transform.position, Vector3.zero);
            if (renderers != null)
                foreach (var r in renderers)
                {
                    if (!r) continue;
                    if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                }
            if (proxyMesh)
            {
                var pb = new Bounds(ProxyMatrix.MultiplyPoint3x4(proxyMesh.bounds.center), Vector3.Scale(proxyMesh.bounds.size, Vector3.Scale(proxyScale, transform.lossyScale)));
                if (!any) b = pb; else b.Encapsulate(pb);
            }
            return b;
        }
    }
}
