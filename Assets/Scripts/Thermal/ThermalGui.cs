using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public static class ThermalGui
    {
        static GUIStyle _text, _small, _big, _badge;

        public static GUIStyle Text { get { Init(); return _text; } }
        public static GUIStyle Small { get { Init(); return _small; } }
        public static GUIStyle Big { get { Init(); return _big; } }
        public static GUIStyle Badge { get { Init(); return _badge; } }

        static void Init()
        {
            if (_text != null) return;
            _text = Style(13, Color.white, FontStyle.Normal, TextAnchor.UpperLeft);
            _small = Style(12, new Color(1, 1, 1, 0.8f), FontStyle.Normal, TextAnchor.UpperLeft);
            _big = Style(26, Color.white, FontStyle.Bold, TextAnchor.MiddleLeft);
            _badge = Style(12, Color.black, FontStyle.Bold, TextAnchor.MiddleCenter);
        }

        static GUIStyle Style(int size, Color c, FontStyle font, TextAnchor anchor)
        {
            var s = new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = font, alignment = anchor };
            s.normal.textColor = c;
            return s;
        }

        public static void Fill(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        public static void Frame(Rect r, float t, Color c)
        {
            Fill(new Rect(r.x, r.y, r.width, t), c);
            Fill(new Rect(r.x, r.yMax - t, r.width, t), c);
            Fill(new Rect(r.x, r.y, t, r.height), c);
            Fill(new Rect(r.xMax - t, r.y, t, r.height), c);
        }
    }
}
