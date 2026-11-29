using FlameAndBlame.Core;
using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public static class TrailerOverlay
    {
        static readonly string[] ModeLabel = { "FIRE MODE", "WHITE HOT", "BLACK HOT", "IRONBOW" };
        static readonly string[] RangeLabel = { "AUTO RANGE", "HIGH SENS", "LOW SENS", "MANUAL" };

        static float W => Screen.width;
        static float H => Screen.height;
        static float Bar => H * 0.1f;

        public static void DrawCard(TrailerView v)
        {
            var s = v.Shot;
            var old = GUI.color;
            float a = Mathf.Clamp01(v.T / 0.6f) * Mathf.Clamp01((s.dur - v.T) / 0.6f + (v.Last ? 1f : 0f));
            TrailerArt.Backdrop(W, H, a);
            a = CardTitle(s, v.T, a);
            TrailerArt.Hazard(new Rect(W * 0.5f - 260, H * 0.5f + 6, 520, 12), a);
            if (!string.IsNullOrEmpty(s.body) && (!v.HideCaptions || s.punch || v.Last)) CardBody(s.body, a);
            if (s.punch && v.T < 0.35f) TrailerArt.Fill(new Rect(0, 0, W, H), new Color(1f, 0.6f, 0.2f, (0.35f - v.T) * 1.6f));
            GUI.color = old;
        }

        static float CardTitle(TrailerShot s, float t, float a)
        {
            var m0 = GUI.matrix;
            if (s.punch) { Punch(t); a = 1f; }
            TrailerArt.FireText(new Rect(0, H * 0.5f - 110, W, 110), s.title, TrailerStyles.Card, a);
            GUI.matrix = m0;
            return a;
        }

        static void Punch(float t)
        {
            float k = Mathf.Clamp01(t / 0.22f);
            float sc = Mathf.Lerp(2.6f, 1f, 1f - (1f - k) * (1f - k)) + Mathf.Sin(Mathf.Clamp01((t - 0.22f) / 0.3f) * Mathf.PI) * 0.06f;
            GUIUtility.ScaleAroundPivot(new Vector2(sc, sc), new Vector2(W * 0.5f, H * 0.5f - 55));
        }

        static void CardBody(string body, float a)
        {
            GUI.color = new Color(1f, 0.85f, 0.55f, a);
            GUI.Label(new Rect(W * 0.15f, H * 0.5f + 30, W * 0.7f, 120), body, TrailerStyles.CardSub);
        }

        public static void DrawShot(TrailerView v, ThermalCameraController tic)
        {
            var s = v.Shot;
            var old = GUI.color;
            if (s.full && tic && tic.Equipped && tic.Sensor && tic.Sensor.Texture) TrailerThermalView.Draw(s, v.T, tic);
            Letterbox();
            if (s.cut && v.T < 0.45f) TrailerArt.Fill(new Rect(0, 0, W, H), new Color(0, 0, 0, 1f - v.T / 0.45f));
            GUI.color = old;
            TopBar(v, tic);
            if (!string.IsNullOrEmpty(s.chapter) && v.T < 2.4f) ChapterStrip(s.chapter, v.T, old);
            if (!v.HideCaptions) Captions(s, v.T, old);
        }

        static void Letterbox()
        {
            TrailerArt.Fill(new Rect(0, 0, W, Bar), Color.black);
            GUI.DrawTexture(new Rect(0, H - Bar, W, Bar), Texture2D.whiteTexture);
        }

        static void TopBar(TrailerView v, ThermalCameraController tic)
        {
            if (v.Chapter != null) GUI.Label(new Rect(24, Bar * 0.5f - 12, 600, 24), v.Chapter, TrailerStyles.Chapter);
            if (!TrailerFrameRecorder.Active) GUI.Label(new Rect(0, Bar * 0.5f - 10, W - 24, 20), "SPACE skip · R replay · H text", TrailerStyles.Hint);
            if (v.Shot.thermal && tic && tic.Equipped) ModeChip(new Rect(W * 0.5f - 170, Bar * 0.5f - 17, 340, 34), tic);
        }

        static void ModeChip(Rect r, ThermalCameraController tic)
        {
            HudStyle.Panel(r, HudStyle.Accent);
            string range = tic.Range == ThermalCameraController.RangeMode.Manual ? $"MANUAL {tic.RangeMin:0}–{tic.RangeMax:0} °C" : tic.LowSensitivity ? "AUTO · LOW SENS" : RangeLabel[(int)tic.Range];
            GUI.Label(r, ModeLabel[(int)tic.Mode] + "   ·   " + range, TrailerStyles.ChapterCentered);
        }

        static void ChapterStrip(string chapter, float t, Color restore)
        {
            float a = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((2.4f - t) / 0.4f);
            float slide = (1f - Mathf.Clamp01(t / 0.3f)) * W * 0.3f;
            var strip = new Rect(-20 + slide, H * 0.40f, W + 40, 120);
            TrailerArt.Fill(strip, new Color(0.05f, 0.02f, 0.01f, 0.82f * a));
            TrailerArt.Hazard(new Rect(strip.x, strip.y - 10, strip.width, 10), a);
            TrailerArt.Hazard(new Rect(strip.x, strip.yMax, strip.width, 10), a);
            TrailerArt.FireText(new Rect(slide, strip.y + 10, W, 100), chapter, TrailerStyles.Card, a);
            GUI.color = restore;
        }

        static void Captions(TrailerShot s, float t, Color restore)
        {
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01((t - 0.3f) / 0.25f));
            GUI.Label(new Rect(0, H - Bar - 4, W, 40), s.title, TrailerStyles.Title);
            int n = Mathf.Clamp(Mathf.FloorToInt((t - 0.7f) * 45f), 0, s.body.Length);
            GUI.Label(new Rect(W * 0.1f, H - Bar + 30, W * 0.8f, Bar - 34), s.body.Substring(0, n), TrailerStyles.Body);
            GUI.color = restore;
        }
    }
}
