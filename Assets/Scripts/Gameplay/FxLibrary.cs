using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public enum FxType { Dust, Splash, Confetti, Sparks, Puff, Embers }

    public class FxLibrary : MonoBehaviour
    {
        [SerializeField] Material particleMaterial;
        static FxLibrary _instance;
        readonly ParticleSystem[] _systems = new ParticleSystem[System.Enum.GetValues(typeof(FxType)).Length];

        public Material ParticleMaterial => particleMaterial;

        void OnEnable() => _instance = this;
        void OnDisable() { if (_instance == this) _instance = null; }

        public static void Burst(FxType type, Vector3 pos, Vector3 dir, int count, Color? color = null)
        {
            if (_instance) _instance.Emit(type, pos, dir, count, color);
        }

        void Emit(FxType type, Vector3 pos, Vector3 dir, int count, Color? color)
        {
            var ps = SystemFor(type);
            var p = new ParticleSystem.EmitParams { position = pos, applyShapeToPosition = true };
            if (color.HasValue) p.startColor = color.Value;
            if (dir.sqrMagnitude > 0.0001f) { var sh = ps.shape; sh.rotation = Quaternion.LookRotation(dir).eulerAngles; }
            ps.Emit(p, count);
        }

        ParticleSystem SystemFor(FxType type)
        {
            int i = (int)type;
            if (!_systems[i]) _systems[i] = Create(type);
            return _systems[i];
        }

        ParticleSystem Create(FxType type)
        {
            var go = new GameObject("FX_" + type);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            FxPresets.Base(ps, particleMaterial);
            FxPresets.Apply(type, ps);
            return ps;
        }

        public void Configure(Material m) => particleMaterial = m;
    }
}
