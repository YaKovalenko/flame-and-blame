using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// Shared look for the IMGUI HUD: dark translucent panels, accent colours, keycap labels.
    public static class HudStyle
    {
        public static readonly Color Accent = new Color(1f, 0.55f, 0.1f);
        public static readonly Color Good = new Color(0.35f, 1f, 0.5f);
        public static readonly Color Warn = new Color(1f, 0.85f, 0.2f);
        public static readonly Color Bad = new Color(1f, 0.25f, 0.2f);

        static Texture2D _panel, _key, _white;
        static GUIStyle _title, _body, _keyStyle, _small, _big;

        public static GUIStyle Title => Init()._title;
        public static GUIStyle Body => Init()._body;
        public static GUIStyle Small => Init()._small;
        public static GUIStyle Big => Init()._big;
        public static GUIStyle Key => Init()._keyStyle;

        sealed class Dummy { public GUIStyle _title, _body, _keyStyle, _small, _big; }
        static Dummy _d;

        static Dummy Init()
        {
            if (_d != null && _panel) return _d;
            _panel = Solid(new Color(0.05f, 0.06f, 0.08f, 0.78f));
            _key = Solid(new Color(0.95f, 0.95f, 0.95f, 0.95f));
            _white = Texture2D.whiteTexture;
            _d = new Dummy
            {
                _title = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, normal = { textColor = Accent } },
                _body = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, richText = true, normal = { textColor = Color.white } },
                _small = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true, richText = true, normal = { textColor = new Color(1f, 1f, 1f, 0.75f) } },
                _big = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, richText = true, normal = { textColor = Color.white } },
                _keyStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.black, background = _key } },
            };
            return _d;
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, c); t.Apply();
            return t;
        }

        public static void Panel(Rect r, Color? accent = null)
        {
            Init();
            GUI.DrawTexture(r, _panel);
            var old = GUI.color;
            GUI.color = accent ?? Accent;
            GUI.DrawTexture(new Rect(r.x, r.y, 4, r.height), _white);
            GUI.color = old;
        }

        public static void Bar(Rect r, float v, Color c)
        {
            Init();
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.6f); GUI.DrawTexture(r, _white);
            GUI.color = c; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), _white);
            GUI.color = old;
        }

        /// Draws "[KEY] text" and returns the width used.
        public static float KeyHint(float x, float y, string key, string text)
        {
            Init();
            float kw = Mathf.Max(22f, 10f + key.Length * 9f);
            GUI.Label(new Rect(x, y, kw, 20), key, _d._keyStyle);
            var size = _d._small.CalcSize(new GUIContent(text));
            GUI.Label(new Rect(x + kw + 6, y + 1, size.x + 4, 20), text, _d._small);
            return kw + 6 + size.x + 16;
        }

        // ------------------------------------------------------------------ single context prompt
        // Every system offers its prompt every frame; only the highest priority one is drawn (bottom centre).
        static int _promptFrame = -1, _bestPriority;
        static string _bestKey, _bestText;
        static Color _bestColor;

        /// Offer "[key] text" for this frame. Higher priority wins (alarm 100 > carrying 50 > pick-up 30 > door 20).
        public static void OfferPrompt(int priority, string key, string text, Color? color = null)
        {
            if (_promptFrame != Time.frameCount) { _promptFrame = Time.frameCount; _bestPriority = int.MinValue; _bestText = null; }
            if (priority <= _bestPriority) return;
            _bestPriority = priority; _bestKey = key; _bestText = text; _bestColor = color ?? Color.white;
        }

        /// Draws the winning prompt; call once per frame from the HUD owner (MissionGuide) during Repaint.
        public static void DrawPrompt(float bottomOffset)
        {
            if (_promptFrame != Time.frameCount && _promptFrame != Time.frameCount - 1) return;
            if (string.IsNullOrEmpty(_bestText)) return;
            if (Thermal.ThermalCameraController.LocalAiming && _bestPriority < 60) return; // looking through the TIC: only urgent prompts
            Init();
            var content = new GUIContent(_bestText);
            float tw = _d._body.CalcSize(content).x;
            float kw = string.IsNullOrEmpty(_bestKey) ? 0f : Mathf.Max(26f, 12f + _bestKey.Length * 9f);
            float w = tw + kw + 34f, h = 34f;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height - bottomOffset - h, w, h);
            Panel(r, _bestColor);
            float x = r.x + 14f;
            if (kw > 0f) { GUI.Label(new Rect(x, r.y + 7f, kw, 20f), _bestKey, _d._keyStyle); x += kw + 8f; }
            var old = GUI.color; GUI.color = _bestColor;
            GUI.Label(new Rect(x, r.y + 6f, tw + 4f, 24f), _bestText, _d._body);
            GUI.color = old;
        }

        /// Screen-edge arrow pointing at a world position (hidden when it is on screen).
        public static void EdgeArrow(Camera cam, Vector3 world, string label, Color c)
        {
            if (!cam) return;
            Init();
            Vector3 sp = cam.WorldToScreenPoint(world);
            bool behind = sp.z < 0f;
            if (behind) sp = -sp;
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var p = new Vector2(sp.x, Screen.height - sp.y);
            bool onScreen = !behind && p.x > 40 && p.x < Screen.width - 40 && p.y > 40 && p.y < Screen.height - 40;
            Vector2 dir = (p - center).normalized;
            if (onScreen)
            {
                var old = GUI.color; GUI.color = c;
                GUI.Label(new Rect(p.x - 60, p.y - 34, 120, 20), "▼ " + label, _d._title);
                GUI.color = old;
                return;
            }
            float m = 60f;
            float tx = dir.x != 0 ? ((dir.x > 0 ? Screen.width - m : m) - center.x) / dir.x : float.MaxValue;
            float ty = dir.y != 0 ? ((dir.y > 0 ? Screen.height - m : m) - center.y) / dir.y : float.MaxValue;
            Vector2 edge = center + dir * Mathf.Min(Mathf.Abs(tx), Mathf.Abs(ty));
            var matrix = GUI.matrix;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(ang, edge);
            var o = GUI.color; GUI.color = c;
            var bg = GUI.color; GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(new Rect(edge.x - 26, edge.y - 26, 52, 52), _panel);
            GUI.color = bg;
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.12f;
            GUIUtility.ScaleAroundPivot(new Vector2(pulse, pulse), edge);
            GUI.Label(new Rect(edge.x - 20, edge.y - 20, 40, 40), "➤", _d._big);
            GUI.matrix = matrix;
            GUI.Label(new Rect(edge.x - 70 - dir.x * 50, edge.y + 18 - dir.y * 40, 140, 20), label, _d._title);
            GUI.color = o;
        }
    }
}
