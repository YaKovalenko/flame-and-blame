using UnityEngine;

namespace FlameAndBlame.Smoke
{
    /// <summary>
    /// Camera-local visibility layer driven by the smoke field at the viewer: exponential fog with
    /// fogDensity = σ_visible × concentration, i.e. exactly the same Beer–Lambert model as SmokeSimulation.Transmittance.
    /// Also turns on the helmet torch in smoke (beams get more noticeable as the room fills).
    /// Restores the scene's original fog when the air is clear.
    /// </summary>
    public class SmokeVisibility : MonoBehaviour
    {
        [Tooltip("Where visibility is sampled (player head). Defaults to this transform + 1.6 m.")]
        [SerializeField] Transform viewer;
        [SerializeField] Light torch;
        [SerializeField] float torchOnAbove = 0.1f;
        [SerializeField] Color smokeFog = new Color(0.33f, 0.32f, 0.31f);
        [SerializeField] Color steamFog = new Color(0.85f, 0.87f, 0.9f);
        [Tooltip("Metres over which smoke fades in when entering a room.")]
        [SerializeField] float edgeSoftness = 1.25f;
        [Tooltip("How fast the view adapts (1/s). Lower = softer.")]
        [SerializeField] float fadeSpeed = 1.2f;
        [Tooltip("Cap on the fog density so something is always visible within a few metres.")]
        [SerializeField] float maxFogDensity = 0.45f;

        bool _savedFog;
        FogMode _mode;
        Color _color;
        float _density, _start, _end;
        float _s, _w;

        /// Current visible-light transmittance over 5 m from the viewer (0..1), for UI/debug.
        public float Visibility5m { get; private set; } = 1f;

        void OnEnable()
        {
            _savedFog = RenderSettings.fog; _mode = RenderSettings.fogMode; _color = RenderSettings.fogColor;
            _density = RenderSettings.fogDensity; _start = RenderSettings.fogStartDistance; _end = RenderSettings.fogEndDistance;
        }

        void OnDisable() => Restore();

        void Restore()
        {
            RenderSettings.fog = _savedFog; RenderSettings.fogMode = _mode; RenderSettings.fogColor = _color;
            RenderSettings.fogDensity = _density; RenderSettings.fogStartDistance = _start; RenderSettings.fogEndDistance = _end;
        }

        void LateUpdate()
        {
            var sim = SmokeSimulation.Active;
            // sample at the camera (third person: while the camera is outside you see your firefighter walk into the smoke),
            // with a soft edge: density ramps up over the first metres inside a room instead of switching on at the threshold
            var cam = Camera.main;
            Vector3 p = cam ? cam.transform.position : (viewer ? viewer.position : transform.position + Vector3.up * 1.6f);
            float sTarget = 0f, wTarget = 0f;
            if (sim)
                foreach (var r in SmokeSimulation.Rooms)
                {
                    if (!r) continue;
                    var b = r.Bounds;
                    b.Expand(edgeSoftness * 2f);                                  // start fading in slightly before the doorway
                    if (!b.Contains(p)) continue;
                    Vector3 d = Vector3.Min(p - b.min, b.max - p);                // distance to the nearest face
                    float inside = Mathf.Clamp01(Mathf.Min(d.x, d.z) / (edgeSoftness * 2f));
                    sTarget = Mathf.Max(sTarget, r.SmokeVisual * inside);
                    wTarget = Mathf.Max(wTarget, r.SteamVisual * inside);
                }
            float k = 1f - Mathf.Exp(-Time.deltaTime * fadeSpeed);
            _s = Mathf.Lerp(_s, sTarget, k);
            _w = Mathf.Lerp(_w, wTarget, k);

            float sigma = sim ? Mathf.Min(maxFogDensity, _s * sim.smokeVisible + _w * sim.steamVisible) : 0f;
            Visibility5m = Mathf.Exp(-sigma * 5f);

            if (sigma < 0.01f) Restore();
            else
            {
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogDensity = sigma;
                float tot = _s + _w;
                RenderSettings.fogColor = Color.Lerp(smokeFog, steamFog, tot > 0f ? _w / tot : 0f);
            }

            if (torch)
            {
                float target = (_s + _w) > torchOnAbove ? 2.5f : 0f;
                torch.intensity = Mathf.MoveTowards(torch.intensity, target, Time.deltaTime * 4f);
                torch.enabled = torch.intensity > 0.01f;
            }
        }

        public void Configure(Transform head, Light t) { viewer = head; torch = t; }
    }
}
