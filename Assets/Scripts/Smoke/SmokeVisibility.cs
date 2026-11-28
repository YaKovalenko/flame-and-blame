using UnityEngine;

namespace FlameAndBlame.Smoke
{
    public class SmokeVisibility : MonoBehaviour
    {
        [SerializeField] Transform viewer;
        [SerializeField] Light torch;
        [SerializeField] float torchOnAbove = 0.1f;
        [SerializeField] Color smokeFog = new Color(0.33f, 0.32f, 0.31f);
        [SerializeField] Color steamFog = new Color(0.85f, 0.87f, 0.9f);
        [SerializeField] float edgeSoftness = 1.25f;
        [SerializeField] float fadeSpeed = 1.2f;
        [SerializeField] float maxFogDensity = 0.45f;

        readonly FogSnapshot _saved = new FogSnapshot();
        float _smoke, _steam;

        public float Visibility5m { get; private set; } = 1f;

        void OnEnable() => _saved.Capture();
        void OnDisable() => _saved.Restore();

        void LateUpdate()
        {
            SampleRooms(ViewPoint(), out float sTarget, out float wTarget);
            float k = 1f - Mathf.Exp(-Time.deltaTime * fadeSpeed);
            _smoke = Mathf.Lerp(_smoke, sTarget, k);
            _steam = Mathf.Lerp(_steam, wTarget, k);
            ApplyFog(Extinction());
            UpdateTorch();
        }

        Vector3 ViewPoint()
        {
            var cam = Camera.main;
            if (cam) return cam.transform.position;
            return viewer ? viewer.position : transform.position + Vector3.up * 1.6f;
        }

        void SampleRooms(Vector3 p, out float smoke, out float steam)
        {
            smoke = steam = 0f;
            if (!SmokeSimulation.Active) return;
            foreach (var r in SmokeSimulation.Rooms)
            {
                float inside = Inside(r, p);
                smoke = Mathf.Max(smoke, r ? r.SmokeVisual * inside : 0f);
                steam = Mathf.Max(steam, r ? r.SteamVisual * inside : 0f);
            }
        }

        float Inside(SmokeRoom r, Vector3 p)
        {
            if (!r) return 0f;
            var b = r.Bounds;
            b.Expand(edgeSoftness * 2f);
            if (!b.Contains(p)) return 0f;
            Vector3 d = Vector3.Min(p - b.min, b.max - p);
            return Mathf.Clamp01(Mathf.Min(d.x, d.z) / (edgeSoftness * 2f));
        }

        float Extinction()
        {
            var sim = SmokeSimulation.Active;
            float sigma = sim ? Mathf.Min(maxFogDensity, _smoke * sim.smokeVisible + _steam * sim.steamVisible) : 0f;
            Visibility5m = Mathf.Exp(-sigma * 5f);
            return sigma;
        }

        void ApplyFog(float sigma)
        {
            if (sigma < 0.01f) { _saved.Restore(); return; }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = sigma;
            float total = _smoke + _steam;
            RenderSettings.fogColor = Color.Lerp(smokeFog, steamFog, total > 0f ? _steam / total : 0f);
        }

        void UpdateTorch()
        {
            if (!torch) return;
            float target = _smoke + _steam > torchOnAbove ? 2.5f : 0f;
            torch.intensity = Mathf.MoveTowards(torch.intensity, target, Time.deltaTime * 4f);
            torch.enabled = torch.intensity > 0.01f;
        }

        public void Configure(Transform head, Light t) { viewer = head; torch = t; }
    }
}
