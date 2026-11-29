using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public static class DemoTitleCard
    {
        static GUIStyle _title, _sub;

        static float Top => Screen.height * 0.32f;

        public static void Draw(string title, string subtitle, float alpha)
        {
            EnsureStyles();
            var old = GUI.color;
            Band(Top, 150, 0.55f * alpha);
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.Label(new Rect(0, Top + 18, Screen.width, 64), title, _title);
            GUI.Label(new Rect(0, Top + 88, Screen.width, 40), subtitle, _sub);
            GUI.color = old;
        }

        public static void DrawStats(string stats)
        {
            var old = GUI.color;
            Band(Top + 150, 40, 0.55f);
            GUI.color = Color.white;
            GUI.Label(new Rect(0, Top + 152, Screen.width, 36), stats, _sub);
            GUI.color = old;
        }

        static void Band(float y, float height, float alpha)
        {
            GUI.color = new Color(0, 0, 0, alpha);
            GUI.DrawTexture(new Rect(0, y, Screen.width, height), Texture2D.whiteTexture);
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _sub = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.85f, 0.5f) } };
        }
    }
}
