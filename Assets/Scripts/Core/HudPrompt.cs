using UnityEngine;

namespace FlameAndBlame.Core
{
    public static class HudPrompt
    {
        const int UrgentPriority = 60;

        static int _frame = -1, _priority;
        static string _key, _text;
        static Color _color;

        public static void Offer(int priority, string key, string text, Color? color = null)
        {
            if (_frame != Time.frameCount) Reset();
            if (priority <= _priority) return;
            _priority = priority;
            _key = key;
            _text = text;
            _color = color ?? Color.white;
        }

        static void Reset()
        {
            _frame = Time.frameCount;
            _priority = int.MinValue;
            _text = null;
        }

        public static void Draw(float bottomOffset)
        {
            if (!HasPrompt()) return;
            float tw = HudStyle.Body.CalcSize(new GUIContent(_text)).x;
            float kw = HudStyle.KeyWidth(_key, 26f);
            float w = tw + kw + 34f;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height - bottomOffset - 34f, w, 34f);
            HudStyle.Panel(r, _color);
            DrawContent(r, kw, tw);
        }

        static bool HasPrompt()
        {
            bool fresh = _frame == Time.frameCount || _frame == Time.frameCount - 1;
            bool hidden = ViewState.ThermalAiming && _priority < UrgentPriority;
            return fresh && !string.IsNullOrEmpty(_text) && !hidden;
        }

        static void DrawContent(Rect r, float kw, float tw)
        {
            float x = r.x + 14f;
            if (kw > 0f) GUI.Label(new Rect(x, r.y + 7f, kw, 20f), _key, HudStyle.Key);
            if (kw > 0f) x += kw + 8f;
            var old = GUI.color;
            GUI.color = _color;
            GUI.Label(new Rect(x, r.y + 6f, tw + 4f, 24f), _text, HudStyle.Body);
            GUI.color = old;
        }
    }
}
