using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// Self-guided thermal camera course for the playable demo. Numbered test spots (stations) are shown as markers on
    /// screen; standing near one puts "what to do / what to notice" into the shared MissionGuide card. Nothing is faked:
    /// every station is ordinary thermal bodies, the guide only explains them.
    /// </summary>
    public class ThermalStationGuide : MonoBehaviour
    {
        [System.Serializable]
        public class Station
        {
            public Transform anchor;
            public string title, key, text;
            public float radius = 3.5f;
            [HideInInspector] public bool visited;
        }

        [SerializeField] Transform player;
        [SerializeField] Station[] stations;
        [SerializeField] string intro = "Press C to take out the thermal camera, hold RMB to look through it. " +
                                        "Walk into the burning house: numbered spots show what the camera can (and can't) do.";

        ThermalCameraController _tic;
        GUIStyle _num, _lbl;
        Station _current;

        void OnEnable() { MissionGuide.Override = Step; MissionGuide.ShowIdeas = false; }
        void OnDisable() { if (MissionGuide.Override == (MissionGuide.StepProvider)Step) MissionGuide.Override = null; }

        void Start() { if (player) _tic = player.GetComponent<ThermalCameraController>(); }

        Station Nearest(out float dist)
        {
            Station best = null; dist = float.MaxValue;
            if (!player || stations == null) return null;
            foreach (var s in stations)
            {
                if (!s.anchor) continue;
                Vector3 d = s.anchor.position - player.position; d.y = 0f;
                float m = d.magnitude;
                if (m < dist) { dist = m; best = s; }
            }
            return best;
        }

        bool Step(out string title, out string key, out string text, out Vector3? arrow, out string arrowLabel)
        {
            arrow = null; arrowLabel = null;
            int seen = 0; foreach (var s in stations) if (s.visited) seen++;
            var near = Nearest(out float dist);
            if (near != null && dist <= near.radius)
            {
                near.visited = true;
                _current = near;
                MissionGuide.StepLabel = $"SPOT {System.Array.IndexOf(stations, near) + 1} / {stations.Length}";
                title = near.title; key = near.key; text = near.text;
                return true;
            }
            _current = null;
            MissionGuide.StepLabel = $"THERMAL COURSE · {seen}/{stations.Length} spots seen";
            if (_tic && !_tic.Equipped) { title = "THERMAL CAMERA"; key = "C"; text = intro; return true; }
            title = "FIND THE NUMBERED SPOTS"; key = "RMB";
            text = "Hold RMB to look through the camera. X changes palette, mouse wheel changes range. Walk to an orange number for an explanation.";
            // point to the closest spot not yet seen
            Station next = null; float nd = float.MaxValue;
            foreach (var s in stations)
            {
                if (s.visited || !s.anchor) continue;
                float d = (s.anchor.position - player.position).sqrMagnitude;
                if (d < nd) { nd = d; next = s; }
            }
            if (next != null) { arrow = next.anchor.position; arrowLabel = $"SPOT {System.Array.IndexOf(stations, next) + 1}"; }
            return true;
        }

        // numbered markers over every spot (only when on screen and reasonably close)
        void OnGUI()
        {
            var cam = Camera.main;
            if (!cam || stations == null || ThermalCameraController.LocalAiming) return; // markers off while looking through the camera
            if (_num == null)
            {
                _num = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.black } };
                _lbl = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.UpperCenter, normal = { textColor = Color.white } };
            }
            var old = GUI.color;
            for (int i = 0; i < stations.Length; i++)
            {
                var s = stations[i];
                if (!s.anchor) continue;
                Vector3 w = s.anchor.position + Vector3.up * 2.1f;
                float d = Vector3.Distance(cam.transform.position, w);
                if (d > 22f) continue;
                Vector3 sp = cam.WorldToScreenPoint(w);
                if (sp.z <= 0f) continue;
                float y = Screen.height - sp.y;
                float a = Mathf.Clamp01((22f - d) / 6f) * (s == _current ? 1f : 0.85f);
                float r = s == _current ? 20f : 15f;
                GUI.color = s.visited ? new Color(0.55f, 0.55f, 0.55f, a) : new Color(1f, 0.6f, 0.1f, a);
                GUI.DrawTexture(new Rect(sp.x - r, y - r, r * 2, r * 2), Texture2D.whiteTexture);
                GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new Rect(sp.x - r, y - r, r * 2, r * 2), (i + 1).ToString(), _num);
                if (d < 9f) GUI.Label(new Rect(sp.x - 120, y + r + 2, 240, 20), s.title, _lbl);
            }
            GUI.color = old;
        }

        public void Configure(Transform p, Station[] s) { player = p; stations = s; }
    }
}
