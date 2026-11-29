using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public static class TutorialPanel
    {
        static GUIStyle _title, _text, _small, _key;

        public static void Draw(GuideStep step, int done, int total, float alpha)
        {
            EnsureStyles();
            var old = GUI.color;
            var r = Frame();
            GUI.color = new Color(1, 1, 1, alpha);
            HudStyle.Panel(r, HudStyle.Accent);
            GUI.Label(new Rect(r.x + 22, r.y + 10, 300, 20), done < total ? $"QUICK TUTORIAL · {done + 1} / {total}" : "QUICK TUTORIAL", _small);
            DrawPips(r, done, total, alpha);
            DrawBody(r, step);
            GUI.color = old;
        }

        static Rect Frame()
        {
            float w = Mathf.Min(760f, Screen.width - 40f), h = 150f;
            return new Rect((Screen.width - w) * 0.5f, Screen.height - h - 34f, w, h);
        }

        static void DrawPips(Rect r, int done, int total, float alpha)
        {
            for (int i = 0; i < total; i++)
            {
                GUI.color = new Color(1, 1, 1, alpha) * PipColor(i, done);
                GUI.DrawTexture(new Rect(r.xMax - 22 - (total - i) * 22, r.y + 16, 16, 6), Texture2D.whiteTexture);
            }
            GUI.color = new Color(1, 1, 1, alpha);
        }

        static Color PipColor(int i, int done) => i < done ? HudStyle.Good : i == done ? HudStyle.Accent : new Color(1, 1, 1, 0.25f);

        static void DrawBody(Rect r, GuideStep step)
        {
            float tx = r.x + 22;
            if (!string.IsNullOrEmpty(step.Key)) tx = DrawKey(new Rect(tx, r.y + 40, Mathf.Max(54, step.Key.Length * 15 + 20), 38), step.Key);
            GUI.Label(new Rect(tx, r.y + 40, r.xMax - tx - 20, 38), step.Title, _title);
            GUI.Label(new Rect(r.x + 22, r.y + 88, r.width - 44, r.height - 92), step.Text, _text);
        }

        static float DrawKey(Rect r, string key)
        {
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.Label(r, key, _key);
            return r.xMax + 16;
        }

        static void EnsureStyles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
            _text = new GUIStyle(GUI.skin.label) { fontSize = 17, wordWrap = true, alignment = TextAnchor.UpperLeft, normal = { textColor = new Color(1, 1, 1, 0.9f) } };
            _small = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = new Color(1, 1, 1, 0.55f) } };
            _key = new GUIStyle(_title) { alignment = TextAnchor.MiddleCenter, fontSize = 20, normal = { textColor = Color.black } };
        }
    }
}
