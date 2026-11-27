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
            Vector3 p = viewer ? viewer.position : transform.position + Vector3.up * 1.6f;
            var room = sim ? SmokeSimulation.RoomAt(p) : null;
            float k = 1f - Mathf.Exp(-Time.deltaTime * 3f);
            _s = Mathf.Lerp(_s, room ? room.SmokeVisual : 0f, k);
            _w = Mathf.Lerp(_w, room ? room.SteamVisual : 0f, k);

            float sigma = sim ? _s * sim.smokeVisible + _w * sim.steamVisible : 0f;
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
