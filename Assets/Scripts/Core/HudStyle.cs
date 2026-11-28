using UnityEngine;

namespace FlameAndBlame.Core
{
    public static class HudStyle
    {
        public static readonly Color Accent = new Color(1f, 0.55f, 0.1f);
        public static readonly Color Good = new Color(0.35f, 1f, 0.5f);
        public static readonly Color Warn = new Color(1f, 0.85f, 0.2f);
        public static readonly Color Bad = new Color(1f, 0.25f, 0.2f);

        static Texture2D _panel, _key;
        static GUIStyle _title, _body, _small, _big, _keyStyle;

        public static GUIStyle Title { get { Init(); return _title; } }
        public static GUIStyle Body { get { Init(); return _body; } }
        public static GUIStyle Small { get { Init(); return _small; } }
        public static GUIStyle Big { get { Init(); return _big; } }
        public static GUIStyle Key { get { Init(); return _keyStyle; } }
        public static Texture2D PanelTexture { get { Init(); return _panel; } }

        static void Init()
        {
            if (_title != null && _panel) return;
            _panel = Solid(new Color(0.05f, 0.06f, 0.08f, 0.78f));
            _key = Solid(new Color(0.95f, 0.95f, 0.95f, 0.95f));
            CreateStyles();
        }

        static void CreateStyles()
        {
            _title = Label(15, Accent, true);
            _body = Label(15, Color.white, false, true);
            _small = Label(12, new Color(1f, 1f, 1f, 0.75f), false, true);
            _big = new GUIStyle(Label(30, Color.white, true)) { alignment = TextAnchor.MiddleCenter };
            _keyStyle = new GUIStyle(Label(13, Color.black, true)) { alignment = TextAnchor.MiddleCenter };
            _keyStyle.normal.background = _key;
        }

        static GUIStyle Label(int size, Color color, bool bold, bool wrap = false)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, wordWrap = wrap, richText = true };
            s.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            s.normal.textColor = color;
            return s;
        }

        static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        public static void Panel(Rect r, Color? accent = null)
        {
            GUI.DrawTexture(r, PanelTexture);
            Fill(new Rect(r.x, r.y, 4, r.height), accent ?? Accent);
        }

        public static void Bar(Rect r, float v, Color c)
        {
            Fill(r, new Color(0, 0, 0, 0.6f));
            Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), c);
        }

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static float KeyHint(float x, float y, string key, string text)
        {
            float kw = KeyWidth(key, 22f);
            GUI.Label(new Rect(x, y, kw, 20), key, Key);
            var size = Small.CalcSize(new GUIContent(text));
            GUI.Label(new Rect(x + kw + 6, y + 1, size.x + 4, 20), text, Small);
            return kw + 6 + size.x + 16;
        }

        public static float KeyWidth(string key, float min) => string.IsNullOrEmpty(key) ? 0f : Mathf.Max(min, 10f + key.Length * 9f);

        public static void OfferPrompt(int priority, string key, string text, Color? color = null) => HudPrompt.Offer(priority, key, text, color);

        public static void DrawPrompt(float bottomOffset) => HudPrompt.Draw(bottomOffset);

        public static void EdgeArrow(Camera cam, Vector3 world, string label, Color c) => HudArrow.Draw(cam, world, label, c);
    }
}
