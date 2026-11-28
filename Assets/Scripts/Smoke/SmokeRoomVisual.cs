using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.Smoke
{
    [RequireComponent(typeof(SmokeRoom))]
    public class SmokeRoomVisual : MonoBehaviour
    {
        [SerializeField] Material smokeMaterial;
        [SerializeField] int maxParticles = 160;
        [SerializeField] Color smokeColor = new Color(0.32f, 0.31f, 0.3f);
        [SerializeField] Color steamColor = new Color(0.92f, 0.94f, 0.96f);
        [SerializeField] float fullDensity = 1.5f;

        SmokeRoom _room;
        ParticleSystem _ps;

        void Awake()
        {
            _room = GetComponent<SmokeRoom>();
            var go = new GameObject("SmokeParticles");
            go.transform.SetParent(transform, false);
            _ps = go.AddComponent<ParticleSystem>();
            _ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            SetupMain();
            SetupModules();
            SetupRenderer(go.GetComponent<ParticleSystemRenderer>());
            _ps.Play();
        }

        void SetupMain()
        {
            var main = _ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
        }

        void SetupModules()
        {
            var sh = _ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = Vector3.Scale(_room.size, new Vector3(0.9f, 0.75f, 0.9f));
            var col = _ps.colorOverLifetime;
            col.enabled = true;
            col.color = FadeInOut();
            var rot = _ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            var vel = _ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        }

        static Gradient FadeInOut()
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            return g;
        }

        void SetupRenderer(ParticleSystemRenderer r)
        {
            r.sharedMaterial = smokeMaterial;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        void Update()
        {
            float total = _room.SmokeVisual + _room.SteamVisual;
            float fill = Mathf.Clamp01(total / fullDensity);
            var em = _ps.emission;
            em.rateOverTime = fill * maxParticles / 6f;
            var main = _ps.main;
            main.startColor = TintFor(total, fill);
            UpdateDrift();
        }

        Color TintFor(float total, float fill)
        {
            Color c = total > 0.0001f ? Color.Lerp(smokeColor, steamColor, _room.SteamVisual / total) : smokeColor;
            c.a = Mathf.Lerp(0.15f, 0.55f, fill);
            return c;
        }

        void UpdateDrift()
        {
            var vel = _ps.velocityOverLifetime;
            Vector3 drift = Vector3.ClampMagnitude(_room.Airflow * 0.15f, 1.5f) + Vector3.up * 0.03f;
            vel.x = drift.x; vel.y = drift.y; vel.z = drift.z;
        }

        public void Configure(Material m) => smokeMaterial = m;
    }
}
