using UnityEngine;

namespace FlameAndBlame.Smoke
{
    /// <summary>
    /// Pooled billboard smoke for one room: a single ParticleSystem with a bounded particle count whose
    /// emission, opacity and drift follow the room's (smoothed) smoke/steam density and airflow.
    /// Nothing is instantiated during play.
    /// </summary>
    [RequireComponent(typeof(SmokeRoom))]
    public class SmokeRoomVisual : MonoBehaviour
    {
        [SerializeField] Material smokeMaterial;
        [SerializeField] int maxParticles = 160;
        [SerializeField] Color smokeColor = new Color(0.32f, 0.31f, 0.3f);
        [SerializeField] Color steamColor = new Color(0.92f, 0.94f, 0.96f);
        [Tooltip("Density at which the room looks completely filled.")]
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
            var main = _ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.02f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var sh = _ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = Vector3.Scale(_room.size, new Vector3(0.9f, 0.75f, 0.9f));
            var col = _ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var rot = _ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
            var vel = _ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = smokeMaterial;
            r.sortMode = ParticleSystemSortMode.Distance;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            _ps.Play();
        }

        void Update()
        {
            float s = _room.SmokeVisual, w = _room.SteamVisual;
            float total = s + w;
            float fill = Mathf.Clamp01(total / fullDensity);

            var em = _ps.emission;
            em.rateOverTime = fill * maxParticles / 6f; // ≈ keeps 'fill × max' alive with ~6 s lifetime

            var main = _ps.main;
            Color c = total > 0.0001f ? Color.Lerp(smokeColor, steamColor, w / total) : smokeColor;
            c.a = Mathf.Lerp(0.15f, 0.55f, fill);
            main.startColor = c;

            var vel = _ps.velocityOverLifetime;
            Vector3 drift = Vector3.ClampMagnitude(_room.Airflow * 0.15f, 1.5f) + Vector3.up * 0.03f;
            vel.x = drift.x; vel.y = drift.y; vel.z = drift.z;
        }

        public void Configure(Material m) => smokeMaterial = m;
    }
}
