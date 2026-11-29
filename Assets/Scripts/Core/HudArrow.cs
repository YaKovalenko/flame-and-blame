using UnityEngine;

namespace FlameAndBlame.Core
{
    public static class HudArrow
    {
        const float Margin = 40f, EdgeInset = 60f;

        public static void Draw(Camera cam, Vector3 world, string label, Color c)
        {
            if (!cam) return;
            Vector3 sp = cam.WorldToScreenPoint(world);
            bool behind = sp.z < 0f;
            if (behind) sp = -sp;
            var p = new Vector2(sp.x, Screen.height - sp.y);
            if (!behind && OnScreen(p)) DrawMarker(p, label, c);
            else DrawEdge(p, label, c);
        }

        static bool OnScreen(Vector2 p) => p.x > Margin && p.x < Screen.width - Margin && p.y > Margin && p.y < Screen.height - Margin;

        static void DrawMarker(Vector2 p, string label, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.Label(new Rect(p.x - 60, p.y - 34, 120, 20), "▼ " + label, HudStyle.Title);
            GUI.color = old;
        }

        static void DrawEdge(Vector2 p, string label, Color c)
        {
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 dir = (p - center).normalized;
            Vector2 edge = EdgePoint(center, dir);
            var matrix = GUI.matrix;
            var old = GUI.color;
            DrawPointer(edge, dir, c);
            GUI.matrix = matrix;
            GUI.Label(new Rect(edge.x - 70 - dir.x * 50, edge.y + 18 - dir.y * 40, 140, 20), label, HudStyle.Title);
            GUI.color = old;
        }

        static Vector2 EdgePoint(Vector2 center, Vector2 dir)
        {
            float tx = dir.x != 0 ? ((dir.x > 0 ? Screen.width - EdgeInset : EdgeInset) - center.x) / dir.x : float.MaxValue;
            float ty = dir.y != 0 ? ((dir.y > 0 ? Screen.height - EdgeInset : EdgeInset) - center.y) / dir.y : float.MaxValue;
            return center + dir * Mathf.Min(Mathf.Abs(tx), Mathf.Abs(ty));
        }

        static void DrawPointer(Vector2 edge, Vector2 dir, Color c)
        {
            GUIUtility.RotateAroundPivot(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, edge);
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(new Rect(edge.x - 26, edge.y - 26, 52, 52), HudStyle.PanelTexture);
            GUI.color = c;
            float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.12f;
            GUIUtility.ScaleAroundPivot(new Vector2(pulse, pulse), edge);
            GUI.Label(new Rect(edge.x - 20, edge.y - 20, 40, 40), "➤", HudStyle.Big);
        }
    }
}
