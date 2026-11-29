using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public static class TrailerThermalView
    {
        static float W => Screen.width;
        static float H => Screen.height;

        public static void Draw(TrailerShot s, float t, ThermalCameraController tic)
        {
            float w = s.wipe ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 0.15f) / 0.8f)) : 1f;
            if (w <= 0f) return;
            if (Event.current.type == EventType.Repaint) Blit(tic, w);
            var old = GUI.color;
            if (w < 1f) WipeEdge(w);
            Reticle();
            float c = tic.Sensor.CenterTemperature;
            if (!float.IsNaN(c) && w >= 1f) GUI.Label(new Rect(40, H * 0.9f - 96, 400, 80), Mathf.RoundToInt(c) + " °C", TrailerStyles.BigTemp);
            GUI.color = old;
        }

        static void Blit(ThermalCameraController tic, float w)
        {
            float srcH = Mathf.Clamp01(4f / 3f / (W / H));
            Graphics.DrawTexture(new Rect(0, 0, W * w, H), tic.Sensor.Texture, new Rect(0f, (1f - srcH) * 0.5f, w, srcH), 0, 0, 0, 0, tic.DisplayMaterial);
        }

        static void WipeEdge(float w)
        {
            TrailerArt.Fill(new Rect(W * w - 3, 0, 6, H), new Color(1f, 0.6f, 0.15f, 0.9f));
            TrailerArt.Fill(new Rect(W * w - 40, 0, 40, H), new Color(1f, 0.6f, 0.15f, 0.25f));
        }

        static void Reticle()
        {
            GUI.color = Color.white;
            float cx = W * 0.5f, cy = H * 0.5f, b = 26f;
            foreach (var r in new[] { new Rect(cx - b, cy - b, b * 2, 2), new Rect(cx - b, cy + b - 2, b * 2, 2), new Rect(cx - b, cy - b, 2, b * 2), new Rect(cx + b - 2, cy - b, 2, b * 2) })
                GUI.DrawTexture(r, Texture2D.whiteTexture);
        }
    }
}
