using UnityEngine;
using UnityEngine.Rendering;
using Curve = UnityEngine.ParticleSystem.MinMaxCurve;
using Shape = UnityEngine.ParticleSystemShapeType;

namespace FlameAndBlame.Gameplay
{
    public static class FxPresets
    {
        static readonly Vector3 Up = new Vector3(-90, 0, 0);

        public static void Base(ParticleSystem ps, Material material)
        {
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 500;
            var em = ps.emission; em.enabled = false;
            var size = ps.sizeOverLifetime; size.enabled = true;
            Fade(ps);
            Renderer(ps, material);
        }

        static void Renderer(ParticleSystem ps, Material material)
        {
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        public static void Apply(FxType type, ParticleSystem ps)
        {
            switch (type)
            {
                case FxType.Dust: Dust(ps); break;
                case FxType.Splash: Splash(ps); break;
                case FxType.Confetti: Confetti(ps); break;
                case FxType.Sparks: Sparks(ps); break;
                case FxType.Puff: Puff(ps); break;
                case FxType.Embers: Embers(ps); break;
            }
        }

        static void Dust(ParticleSystem ps)
        {
            Main(ps, new Curve(0.4f, 0.8f), new Curve(0.8f, 2f), new Curve(0.15f, 0.35f), new Color(0.75f, 0.7f, 0.62f, 0.7f), -0.05f);
            Emitter(ps, Shape.Circle, 0.25f, 0f, Up);
            Grow(ps, 0.6f, 1.6f);
        }

        static void Splash(ParticleSystem ps)
        {
            Main(ps, new Curve(0.3f, 0.6f), new Curve(1.5f, 3.5f), new Curve(0.05f, 0.14f), new Color(0.75f, 0.88f, 1f, 0.9f), 1.2f);
            Emitter(ps, Shape.Cone, 0.05f, 55f, Vector3.zero);
            Grow(ps, 1f, 0.4f);
        }

        static void Confetti(ParticleSystem ps)
        {
            Main(ps, new Curve(1.5f, 2.5f), new Curve(4f, 8f), new Curve(0.06f, 0.14f), new ParticleSystem.MinMaxGradient(new Color(1f, 0.3f, 0.3f), new Color(0.3f, 0.6f, 1f)), 0.6f);
            var main = ps.main; main.startRotation = new Curve(0f, 6.28f);
            Emitter(ps, Shape.Cone, 0.3f, 35f, Up);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new Curve(-8f, 8f);
        }

        static void Sparks(ParticleSystem ps)
        {
            Main(ps, new Curve(0.15f, 0.3f), new Curve(3f, 6f), new Curve(0.03f, 0.06f), new Color(1f, 1f, 1f, 0.9f), 0f);
            Emitter(ps, Shape.Cone, 0.05f, 25f, Vector3.zero);
            var r = ps.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.08f; r.lengthScale = 2f;
        }

        static void Puff(ParticleSystem ps)
        {
            Main(ps, new Curve(0.8f, 1.4f), new Curve(0.3f, 1f), new Curve(0.4f, 0.9f), new Color(0.6f, 0.6f, 0.6f, 0.6f), -0.1f);
            Emitter(ps, Shape.Sphere, 0.3f, 0f, Vector3.zero);
            Grow(ps, 0.6f, 1.8f);
        }

        static void Embers(ParticleSystem ps)
        {
            Main(ps, new Curve(1f, 2.2f), new Curve(0.5f, 1.8f), new Curve(0.03f, 0.07f), new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f), new Color(1f, 0.85f, 0.3f)), -0.25f);
            Emitter(ps, Shape.Circle, 0.5f, 0f, Up);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.8f;
        }

        static void Main(ParticleSystem ps, Curve life, Curve speed, Curve size, ParticleSystem.MinMaxGradient color, float gravity)
        {
            var main = ps.main;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.gravityModifier = gravity;
        }

        static void Emitter(ParticleSystem ps, Shape type, float radius, float angle, Vector3 rotation)
        {
            var sh = ps.shape;
            sh.shapeType = type;
            sh.radius = radius;
            sh.angle = angle > 0f ? angle : sh.angle;
            sh.rotation = rotation;
        }

        static void Grow(ParticleSystem ps, float from, float to)
        {
            var size = ps.sizeOverLifetime;
            size.size = new Curve(1f, AnimationCurve.Linear(0, from, 1, to));
        }

        static void Fade(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
        }
    }
}
