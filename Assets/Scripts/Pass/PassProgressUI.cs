using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Lightweight IMGUI display of one firefighter's PASS: a HUD panel (local player) or a small bar
    /// floating above the head (teammates). Read-only – it never changes gameplay state.
    /// </summary>
    public class PassProgressUI : MonoBehaviour
    {
        public enum Mode { Hud, WorldSpace }

        [SerializeField] PassController pass;
        [SerializeField] HeldObjectHolder holder;
        [SerializeField] BuddyShakeInteraction buddy;
        [SerializeField] Mode mode = Mode.Hud;
        [SerializeField] string displayName = "YOU";
        [SerializeField] float headHeight = 2.2f;
        [SerializeField] bool showControls = true;

        static readonly string[] StateLabels = { "PASS OK", "PASS WARNING – shake it!", "PASS ALARM!  Q / E  alternate!", "PASS RESET" };
        const string Controls =
            "WASD move · Shift sprint · Space jump · Mouse look\n" +
            "Q / E  shake left / right (alternate!)\n" +
            "F  grab item / grab teammate / release\n" +
            "LMB  use held item (hose: spray)\n" +
            "T  trigger PASS manually (again = force reset)";

        GUIStyle _label, _small, _box;
        Texture2D _white;
        Camera _cam;

        void OnGUI()
        {
            if (!pass) return;
            Init();
            if (mode == Mode.Hud) DrawHud(); else DrawWorld();
        }

        void Init()
        {
            if (_label != null) return;
            _white = Texture2D.whiteTexture;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.UpperLeft };
            _box = new GUIStyle(GUI.skin.box);
        }

        Color StateColor()
        {
            switch (pass.State)
            {
                case PassState.Warning: return new Color(1f, 0.8f, 0f);
                case PassState.Alarm: return (Time.time % 0.32f) < 0.16f ? new Color(1f, 0.15f, 0.1f) : new Color(0.6f, 0f, 0f);
                case PassState.Reset: return new Color(0.3f, 1f, 0.5f);
                default: return new Color(0.4f, 0.9f, 0.4f);
            }
        }

        void DrawHud()
        {
            float w = 420f, h = 74f;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 24f, w, h);
            GUI.Box(r, GUIContent.none, _box);
            var c = StateColor();
            _label.normal.textColor = c;
            GUI.Label(new Rect(r.x, r.y + 4f, w, 28f), StateLabels[(int)pass.State], _label);
            Bar(new Rect(r.x + 16f, r.y + 38f, w - 32f, 18f), pass.Progress, c);

            string extra = buddy && buddy.IsEngaged ? $"Holding {buddy.Target.name} – shake to help!" :
                           holder && holder.Held ? $"Holding: {holder.Held.name}   (F drop, LMB use)" :
                           holder && holder.Candidate ? $"F  pick up: {holder.Candidate.name}" : null;
            if (extra != null)
            {
                _small.normal.textColor = Color.white;
                GUI.Label(new Rect(r.x + 16f, r.y - 22f, w, 20f), extra, _small);
            }
            if (showControls)
            {
                _small.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
                GUI.Box(new Rect(10f, 10f, 360f, 92f), GUIContent.none, _box);
                GUI.Label(new Rect(18f, 14f, 350f, 90f), Controls, _small);
            }
        }

        void DrawWorld()
        {
            if (pass.State == PassState.Idle) return;
            if (!_cam) _cam = Camera.main;
            if (!_cam) return;
            Vector3 sp = _cam.WorldToScreenPoint(transform.position + Vector3.up * headHeight);
            if (sp.z < 0f) return;
            float w = 140f;
            var r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y - 30f, w, 30f);
            _small.normal.textColor = StateColor();
            _small.alignment = TextAnchor.UpperCenter;
            GUI.Label(new Rect(r.x - 30f, r.y - 4f, w + 60f, 18f), $"{displayName}: {pass.State}", _small);
            Bar(new Rect(r.x, r.y + 14f, w, 8f), pass.Progress, StateColor());
        }

        void Bar(Rect r, float v, Color c)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(r, _white);
            GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), _white);
            GUI.color = old;
        }

        public void Configure(PassController p, HeldObjectHolder h, BuddyShakeInteraction b, Mode m, string label)
        {
            pass = p; holder = h; buddy = b; mode = m; displayName = label;
        }
    }
}
