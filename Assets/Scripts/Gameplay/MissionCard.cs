using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public static class MissionCard
    {
        const float X = 18, Y = 18, W = 400;

        static readonly string[] Ideas =
        {
            "Hold a hot canister in front of your buddy's thermal camera. Ghost or friend?",
            "Spray your teammate: their thermal glow fades. Hide-and-seek, firefighter edition.",
            "Drop a THERMAL PING (MMB while aiming) so your buddy knows where the heat is… or isn't.",
            "Stand in front of glass with the TIC raised. Is someone trapped behind it? (It's you.)",
            "PASS beeping? Dance it off with Q/E – or let a friend shake you by the shoulders (F).",
            "Switch palettes (X). Black-hot makes everyone look like a ninja.",
            "A warm silhouette in the smoke is not always a person. Mannequins love radiators.",
            "Leave something hot by the exit as a thermal breadcrumb for the way back.",
            "Wheel = range. LOW (10–45°C) makes people pop, HIGH shows what's about to ignite.",
        };

        static readonly (string key, string what)[] Controls =
        {
            ("WASD", "move"), ("Shift", "sprint"), ("Space", "jump"), ("F", "grab / drop / grab teammate"),
            ("LMB", "spray held hose / extinguisher"), ("G", "doors, windows, fan"), ("C", "thermal camera"),
            ("RMB", "raise thermal camera"), ("X", "palette"), ("Wheel", "temperature range"),
            ("MMB", "heat ping (while aiming)"), ("Q / E", "shake (alternate!)"), ("T", "trigger PASS (test)"),
            ("N", "skip demo step"), ("F1", "restart demo"),
        };

        public static float Draw(string header, GuideStep step, bool alarm)
        {
            Color accent = alarm ? (Time.time % 0.5f < 0.25f ? HudStyle.Bad : HudStyle.Warn) : HudStyle.Accent;
            float textH = HudStyle.Small.CalcHeight(new GUIContent(step.Text), W - 28);
            HudStyle.Panel(new Rect(X, Y, W, 58 + textH), accent);
            DrawHeader(header);
            DrawTitle(step, alarm ? accent : Color.white);
            GUI.Label(new Rect(X + 16, Y + 50, W - 28, textH + 4), step.Text, HudStyle.Small);
            return Y + 58 + textH;
        }

        static void DrawHeader(string header)
        {
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, 0.6f);
            GUI.Label(new Rect(X + 16, Y + 6, W - 90, 18), header, HudStyle.Small);
            GUI.Label(new Rect(X + W - 86, Y + 6, 80, 18), "H  controls", HudStyle.Small);
            GUI.color = old;
        }

        static void DrawTitle(GuideStep step, Color color)
        {
            var old = GUI.color;
            GUI.color = color;
            float tx = X + 16;
            if (!string.IsNullOrEmpty(step.Key)) tx += HudStyle.KeyHint(tx, Y + 27, step.Key, "") - 10;
            GUI.Label(new Rect(tx, Y + 24, W - (tx - X) - 10, 26), "<b>" + step.Title + "</b>", HudStyle.Body);
            GUI.color = old;
        }

        public static void DrawIdea(float y)
        {
            HudStyle.Panel(new Rect(X, y, W, 40), HudStyle.Warn);
            GUI.Label(new Rect(X + 16, y + 4, W - 28, 36), "<b>TRY:</b> " + Ideas[Mathf.FloorToInt(Time.time / 9f) % Ideas.Length], HudStyle.Small);
        }

        public static void DrawControls()
        {
            float w = 330, h = 24 + Controls.Length * 22, x = (Screen.width - w) * 0.5f, y = (Screen.height - h) * 0.5f;
            HudStyle.Panel(new Rect(x, y, w, h));
            GUI.Label(new Rect(x + 16, y + 4, w, 20), "CONTROLS  (H to close)", HudStyle.Title);
            for (int i = 0; i < Controls.Length; i++)
                HudStyle.KeyHint(x + 16, y + 26 + i * 22, Controls[i].key, Controls[i].what);
        }
    }
}
