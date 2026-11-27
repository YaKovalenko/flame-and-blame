using UnityEngine;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// A heat ping placed by a thermal-camera user: a world marker with the SAMPLED apparent temperature
    /// (the camera's centre-spot reading), visible to everyone in normal vision for a while.
    /// It tells teammates "something reads 37°C here" – never what it is. Pooled by ThermalCameraController.
    /// </summary>
    public class ThermalPing : MonoBehaviour
    {
        [SerializeField] float lifetime = 20f;
        LineRenderer _beam;
        float _until, _temperature;
        string _label;
        Camera _cam;
        GUIStyle _style;

        public bool Active => gameObject.activeSelf;

        void Awake()
        {
            _beam = gameObject.AddComponent<LineRenderer>();
            _beam.positionCount = 2;
            _beam.widthMultiplier = 0.06f;
            _beam.useWorldSpace = true;
            _beam.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { hideFlags = HideFlags.DontSave };
            gameObject.AddComponent<ThermalIgnore>();
        }

        public void Place(Vector3 point, float temperature, string by)
        {
            transform.position = point;
            _temperature = temperature;
            _label = (float.IsNaN(temperature) ? "??" : temperature.ToString("0")) + "°C\n" + by;
            _until = Time.time + lifetime;
            gameObject.SetActive(true);
            Color c = ColorFor(temperature);
            _beam.startColor = c; _beam.endColor = new Color(c.r, c.g, c.b, 0f);
        }

        static Color ColorFor(float t)
        {
            if (float.IsNaN(t)) return Color.white;
            if (t < 30f) return new Color(0.4f, 0.6f, 1f);
            if (t < 45f) return new Color(1f, 0.85f, 0.2f);
            if (t < 100f) return new Color(1f, 0.5f, 0.1f);
            return new Color(1f, 0.15f, 0.1f);
        }

        void Update()
        {
            if (Time.time > _until) { gameObject.SetActive(false); return; }
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.15f;
            _beam.SetPosition(0, transform.position);
            _beam.SetPosition(1, transform.position + Vector3.up * 3f * pulse);
        }

        void OnGUI()
        {
            if (!_cam) _cam = Camera.main;
            if (!_cam) return;
            Vector3 sp = _cam.WorldToScreenPoint(transform.position + Vector3.up * 3.2f);
            if (sp.z < 0) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _style.normal.textColor = ColorFor(_temperature);
            float a = Mathf.Clamp01((_until - Time.time) / 3f);
            var old = GUI.color; GUI.color = new Color(1, 1, 1, a);
            GUI.Label(new Rect(sp.x - 60, Screen.height - sp.y - 20, 120, 40), "◎ " + _label, _style);
            GUI.color = old;
        }
    }
}
