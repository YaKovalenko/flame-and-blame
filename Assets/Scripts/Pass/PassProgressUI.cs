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

        static readonly string[] StateLabels = { "PASS OK", "PASS WARNING · shake it off", "PASS ALARM · alternate Q / E", "RESET ✓" };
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
            // only when the device is doing something – a green "PASS OK" bar all game long is just noise
            if (pass.State == PassState.Idle) return;
            float w = 360f, h = 52f;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 30f, w, h);
            var c = StateColor();
            FlameAndBlame.Gameplay.HudStyle.Panel(r, c);
            _label.normal.textColor = Color.white; // white on the dark panel; the state colour is the accent strip + bar
            _label.fontSize = 17;
            GUI.Label(new Rect(r.x, r.y + 2f, w, 24f), StateLabels[(int)pass.State], _label);
            Bar(new Rect(r.x + 16f, r.y + 30f, w - 32f, 12f), pass.Progress, c);
        }

        /// Context prompts go to the shared single prompt slot.
        void LateUpdate()
        {
            if (mode != Mode.Hud || !pass) return;
            if (buddy && buddy.IsEngaged)
                FlameAndBlame.Gameplay.HudStyle.OfferPrompt(60, "Q / E", "shake your buddy   ·   F let go", FlameAndBlame.Gameplay.HudStyle.Warn);
            else if (holder && holder.Held)
            {
                bool usable = holder.Held.GetComponent<HoseNozzle>();
                FlameAndBlame.Gameplay.HudStyle.OfferPrompt(40, usable ? "LMB" : "F", usable ? "spray   ·   F drop" : "drop " + Pretty(holder.Held.name));
            }
            else if (holder && holder.Candidate)
                FlameAndBlame.Gameplay.HudStyle.OfferPrompt(30, "F", "pick up " + Pretty(holder.Candidate.name));
        }

        static string Pretty(string n)
        {
            int i = n.IndexOf('(');
            n = (i > 0 ? n.Substring(0, i) : n).Replace('_', ' ').Trim();
            return n.ToLowerInvariant();
        }

        void DrawWorld()
        {
            // the "!!" icon above the head already says "alarm"; only show how far the shaking got
            if (pass.State == PassState.Idle || pass.Progress <= 0.01f || FlameAndBlame.Thermal.ThermalCameraController.LocalAiming) return;
            if (!_cam) _cam = Camera.main;
            if (!_cam) return;
            Vector3 sp = _cam.WorldToScreenPoint(transform.position + Vector3.up * headHeight);
            if (sp.z < 0f) return;
            float w = 140f;
            var r = new Rect(sp.x - w * 0.5f, Screen.height - sp.y - 30f, w, 30f);
            _small.normal.textColor = StateColor();
            _small.alignment = TextAnchor.UpperCenter;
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
