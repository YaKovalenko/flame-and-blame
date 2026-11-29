using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Pass
{
    public class PassProgressUI : MonoBehaviour
    {
        public enum Mode { Hud, WorldSpace }

        static readonly string[] StateLabels = { "PASS OK", "PASS WARNING · shake it off", "PASS ALARM · alternate Q / E", "RESET ✓" };

        [SerializeField] PassController pass;
        [SerializeField] HeldObjectHolder holder;
        [SerializeField] BuddyShakeInteraction buddy;
        [SerializeField] Mode mode = Mode.Hud;
        [SerializeField] string displayName = "YOU";
        [SerializeField] float headHeight = 2.2f;

        GUIStyle _label;
        Camera _cam;

        void OnGUI()
        {
            if (!pass || pass.State == PassState.Idle) return;
            if (_label == null) _label = new GUIStyle(GUI.skin.label) { fontSize = 17, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            if (mode == Mode.Hud) DrawHud();
            else DrawWorld();
        }

        Color StateColor()
        {
            if (pass.State == PassState.Warning) return new Color(1f, 0.8f, 0f);
            if (pass.State == PassState.Reset) return new Color(0.3f, 1f, 0.5f);
            if (pass.State != PassState.Alarm) return new Color(0.4f, 0.9f, 0.4f);
            return Time.time % 0.32f < 0.16f ? new Color(1f, 0.15f, 0.1f) : new Color(0.6f, 0f, 0f);
        }

        void DrawHud()
        {
            const float w = 360f, h = 52f;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height - h - 30f, w, h);
            HudStyle.Panel(r, StateColor());
            GUI.Label(new Rect(r.x, r.y + 2f, w, 24f), StateLabels[(int)pass.State], _label);
            HudStyle.Bar(new Rect(r.x + 16f, r.y + 30f, w - 32f, 12f), pass.Progress, StateColor());
        }

        void DrawWorld()
        {
            if (pass.Progress <= 0.01f || ViewState.ThermalAiming) return;
            if (!_cam) _cam = Camera.main;
            if (!_cam) return;
            Vector3 sp = _cam.WorldToScreenPoint(transform.position + Vector3.up * headHeight);
            if (sp.z >= 0f) HudStyle.Bar(new Rect(sp.x - 70f, Screen.height - sp.y - 16f, 140f, 8f), pass.Progress, StateColor());
        }

        void LateUpdate()
        {
            if (mode != Mode.Hud || !pass) return;
            if (buddy && buddy.IsEngaged) HudStyle.OfferPrompt(60, "Q / E", "shake your buddy   ·   F let go", HudStyle.Warn);
            else if (holder && holder.Held) OfferDrop(holder.Held);
            else if (holder && holder.Candidate) HudStyle.OfferPrompt(30, "F", "pick up " + Pretty(holder.Candidate.name));
        }

        static void OfferDrop(Grabbable held)
        {
            bool hose = held.GetComponent<HoseNozzle>();
            HudStyle.OfferPrompt(40, hose ? "LMB" : "F", hose ? "spray   ·   F drop" : "drop " + Pretty(held.name));
        }

        static string Pretty(string n)
        {
            int i = n.IndexOf('(');
            return (i > 0 ? n.Substring(0, i) : n).Replace('_', ' ').Trim().ToLowerInvariant();
        }

        public void Configure(PassController p, HeldObjectHolder h, BuddyShakeInteraction b, Mode m, string label)
        {
            pass = p; holder = h; buddy = b; mode = m; displayName = label;
        }
    }
}
