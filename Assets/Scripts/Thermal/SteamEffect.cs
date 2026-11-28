using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public class SteamEffect
    {
        readonly ParticleSystem _ps;

        public SteamEffect(Transform parent, Material material)
        {
            var go = new GameObject("ThermalSteam");
            go.transform.SetParent(parent, false);
            _ps = go.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SetupMain();
            SetupModules();
            if (material) go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }

        public void Emit(Vector3 point, float strength)
        {
            var p = new ParticleSystem.EmitParams { position = point, applyShapeToPosition = true };
            _ps.Emit(p, 1 + Mathf.RoundToInt(strength * 4f));
        }

        void SetupMain()
        {
            var main = _ps.main;
            main.playOnAwake = main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startColor = new Color(1f, 1f, 1f, 0.45f);
            SetupMotion(main);
        }

        static void SetupMotion(ParticleSystem.MainModule main)
        {
            main.gravityModifier = -0.15f;
            main.maxParticles = 400;
        }

        void SetupModules()
        {
            var em = _ps.emission; em.enabled = false;
            var sh = _ps.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.15f;
            var col = _ps.colorOverLifetime; col.enabled = true; col.color = Fade();
            var size = _ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 0.6f, 1, 1.8f));
        }

        static Gradient Fade()
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) });
            return g;
        }
    }
}
