using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public enum FxType { Dust, Splash, Confetti, Sparks, Puff, Embers }

    /// <summary>
    /// One pooled ParticleSystem per effect type, emitted with EmitParams – no instantiation during play.
    /// Lives once per scene; gameplay calls Fx.Burst(...). Missing library = effects silently skipped.
    /// </summary>
    public class FxLibrary : MonoBehaviour
    {
        [SerializeField] Material particleMaterial;
        static FxLibrary _instance;
        ParticleSystem[] _systems;

        void OnEnable() => _instance = this;
        void OnDisable() { if (_instance == this) _instance = null; }

        public static void Burst(FxType type, Vector3 pos, Vector3 dir, int count, Color? color = null)
        {
            if (!_instance) return;
            _instance.Emit(type, pos, dir, count, color);
        }

        void Emit(FxType type, Vector3 pos, Vector3 dir, int count, Color? color)
        {
            if (_systems == null) _systems = new ParticleSystem[6];
            int i = (int)type;
            if (!_systems[i]) _systems[i] = Create(type);
            var ps = _systems[i];
            var p = new ParticleSystem.EmitParams { position = pos, applyShapeToPosition = true };
            if (color.HasValue) p.startColor = color.Value;
            if (dir.sqrMagnitude > 0.0001f)
            {
                var sh = ps.shape;
                sh.rotation = Quaternion.LookRotation(dir).eulerAngles;
            }
            ps.Emit(p, count);
        }

        ParticleSystem Create(FxType type)
        {
            var go = new GameObject("FX_" + type);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 500;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape;
            var col = ps.colorOverLifetime; col.enabled = true;
            var size = ps.sizeOverLifetime; size.enabled = true;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = particleMaterial;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            switch (type)
            {
                case FxType.Dust:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
                    main.startColor = new Color(0.75f, 0.7f, 0.62f, 0.7f);
                    main.gravityModifier = -0.05f;
                    sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.25f; sh.rotation = new Vector3(-90, 0, 0);
                    Fade(col); size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.6f));
                    break;
                case FxType.Splash:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
                    main.startColor = new Color(0.75f, 0.88f, 1f, 0.9f);
                    main.gravityModifier = 1.2f;
                    sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 55f; sh.radius = 0.05f;
                    Fade(col); size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1f, 1, 0.4f));
                    break;
                case FxType.Confetti:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.5f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 8f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.3f, 0.3f), new Color(0.3f, 0.6f, 1f));
                    main.gravityModifier = 0.6f;
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
                    sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35f; sh.radius = 0.3f; sh.rotation = new Vector3(-90, 0, 0);
                    var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-8f, 8f);
                    Fade(col);
                    break;
                case FxType.Sparks:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.3f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.06f);
                    main.startColor = new Color(1f, 1f, 1f, 0.9f);
                    sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 25f; sh.radius = 0.05f;
                    r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.08f; r.lengthScale = 2f;
                    Fade(col);
                    break;
                case FxType.Puff:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
                    main.startColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
                    main.gravityModifier = -0.1f;
                    sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
                    Fade(col); size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
                    break;
                case FxType.Embers:
                    main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2.2f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.8f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.85f, 0.3f));
                    main.gravityModifier = -0.25f;
                    sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = 0.5f; sh.rotation = new Vector3(-90, 0, 0);
                    var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.8f;
                    Fade(col);
                    break;
            }
            return ps;
        }

        static void Fade(ParticleSystem.ColorOverLifetimeModule col)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }

        public void Configure(Material m) => particleMaterial = m;
        public Material ParticleMaterial => particleMaterial;
    }

    /// Shortcut used by gameplay code.
    public static class Fx
    {
        public static void Burst(FxType t, Vector3 pos, Vector3 dir, int count, Color? c = null) => FxLibrary.Burst(t, pos, dir, count, c);
    }
}
