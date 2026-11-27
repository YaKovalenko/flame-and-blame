using System.Collections.Generic;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// Steps all registered ThermalBodies and ThermalEmitters at a fixed interval (default 10 Hz).
    /// Bodies/emitters register themselves on enable – no scene searches. One instance per scene.
    /// Also owns a tiny pooled steam particle system for water-on-hot-surface feedback.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class ThermalSimulation : MonoBehaviour
    {
        [SerializeField] float ambientTemperature = 20f;
        [Tooltip("Seconds between simulation steps.")]
        [SerializeField] float interval = 0.1f;
        [SerializeField] Material steamMaterial;

        static readonly List<ThermalBody> _bodies = new List<ThermalBody>();
        static readonly List<ThermalEmitter> _emitters = new List<ThermalEmitter>();
        static ThermalSimulation _active;
        static float _ambient = 20f;

        float _acc;
        ParticleSystem _steam;

        public static float Ambient => _ambient;
        public static IReadOnlyList<ThermalBody> Bodies => _bodies;
        public static IReadOnlyList<ThermalEmitter> Emitters => _emitters;

        public static void Register(ThermalBody b) { if (!_bodies.Contains(b)) _bodies.Add(b); }
        public static void Unregister(ThermalBody b) => _bodies.Remove(b);
        public static void Register(ThermalEmitter e) { if (!_emitters.Contains(e)) _emitters.Add(e); }
        public static void Unregister(ThermalEmitter e) => _emitters.Remove(e);

        void OnEnable()
        {
            _active = this;
            _ambient = ambientTemperature;
        }

        void OnDisable() { if (_active == this) _active = null; }

        void Update()
        {
            _ambient = ambientTemperature;
            _acc += Time.deltaTime;
            if (_acc < interval) return;
            float dt = Mathf.Min(_acc, 0.5f);
            _acc = 0f;

            for (int i = 0; i < _emitters.Count; i++) _emitters[i].Emit(dt);
            for (int i = _bodies.Count - 1; i >= 0; i--) _bodies[i].Step(dt, _ambient);
        }

        /// Raised when water hits a surface hotter than 100 °C (point, 0..1 strength). Smoke/aerosol systems listen.
        public static event System.Action<Vector3, float> SteamEmitted;

        public static void EmitSteam(Vector3 point, float strength)
        {
            SteamEmitted?.Invoke(point, strength);
            if (!_active) return;
            _active.SpawnSteam(point, strength);
        }

        void SpawnSteam(Vector3 point, float strength)
        {
            if (!_steam) _steam = CreateSteam();
            var p = new ParticleSystem.EmitParams { position = point, applyShapeToPosition = true };
            _steam.Emit(p, 1 + Mathf.RoundToInt(strength * 4f));
        }

        ParticleSystem CreateSteam()
        {
            var go = new GameObject("ThermalSteam");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startColor = new Color(1f, 1f, 1f, 0.45f);
            main.gravityModifier = -0.15f;
            main.maxParticles = 400;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.15f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime; size.enabled = true; size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
            if (steamMaterial) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = steamMaterial;
            return ps;
        }

        public void Configure(Material steam) => steamMaterial = steam;
    }
}
