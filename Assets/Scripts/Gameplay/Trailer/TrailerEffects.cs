using System;
using FlameAndBlame.Core;
using FlameAndBlame.Thermal;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FlameAndBlame.Gameplay
{
    public class TrailerEffects
    {
        readonly Camera _cam;
        readonly Transform _fire, _wall;
        ParticleSystem _spray;

        public TrailerEffects(Camera cam, Transform fire, Transform wall)
        {
            _cam = cam;
            _fire = fire;
            _wall = wall;
        }

        public bool Sprays(TrailerShot s) => s.tick == (Action<float>)Spray;

        public void StopSpray() { if (_spray) _spray.Stop(); }

        public void Spray(float dt)
        {
            if (!_spray) _spray = CreateSpray();
            AimSpray();
            if (!_spray.isPlaying) _spray.Play();
            Hose(dt);
        }

        public void Hose(float dt)
        {
            if (_fire && _fire.TryGetComponent(out FireSource fs)) fs.Extinguish(fs.maxHealth * dt * 0.6f);
            foreach (var b in WallBodies()) b.ApplyWater(0.6f * dt, b.transform.position);
        }

        public void ClampWall(float dt)
        {
            foreach (var b in WallBodies())
                if (b.Temperature > 98f) b.SetTemperature(98f);
        }

        ThermalBody[] WallBodies() => _wall ? _wall.GetComponentsInChildren<ThermalBody>() : Array.Empty<ThermalBody>();

        void AimSpray()
        {
            var c = _cam.transform;
            Vector3 from = c.position + c.right * 0.25f - c.up * 0.35f + c.forward * 0.4f;
            Vector3 to = _fire ? _fire.position + Vector3.up * 0.6f : from + c.forward;
            _spray.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from + Vector3.up * 0.4f));
        }

        static ParticleSystem CreateSpray()
        {
            var go = new GameObject("TrailerSpray");
            var ps = go.AddComponent<ParticleSystem>();
            SetupEmission(ps);
            SetupRenderer(go.GetComponent<ParticleSystemRenderer>());
            return ps;
        }

        static void SetupEmission(ParticleSystem ps)
        {
            var main = ps.main;
            main.startSpeed = 14f; main.startLifetime = 0.45f; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = new Color(0.75f, 0.88f, 1f, 0.8f); main.gravityModifier = 0.6f; main.maxParticles = 3000;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 900f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 3f; sh.radius = 0.02f;
        }

        static void SetupRenderer(ParticleSystemRenderer r)
        {
            var fx = Object.FindFirstObjectByType<FxLibrary>();
            r.sharedMaterial = fx && fx.ParticleMaterial ? new Material(fx.ParticleMaterial) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 2.5f; r.velocityScale = 0.04f;
            r.sharedMaterial.color = new Color(0.8f, 0.9f, 1f, 0.85f);
        }
    }
}
