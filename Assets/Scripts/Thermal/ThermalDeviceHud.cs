using FlameAndBlame.Core;
using UnityEngine;
using TicMode = FlameAndBlame.Thermal.ThermalCameraController.TicMode;
using RangeMode = FlameAndBlame.Thermal.ThermalCameraController.RangeMode;

namespace FlameAndBlame.Thermal
{
    public class ThermalDeviceHud
    {
        const float Top = 30f, Bottom = 26f, Side = 64f, Pad = 10f;

        public static readonly string[] ModeNames = { "FIRE", "WHITE HOT", "BLACK HOT", "IRONBOW" };
        static readonly string[] ModeHints = { "white = hot · colour = dangerous heat", "bright = hot", "dark = hot", "colour palette (display only)" };

        readonly ThermalCameraController _tic;
        float _battery = 1f;

        public ThermalDeviceHud(ThermalCameraController tic) { _tic = tic; }

        ThermalRange Range => _tic.RangeState;
        ThermalCameraRenderer Sensor => _tic.Sensor;

        public void Tick() => _battery = Mathf.Max(0.12f, _battery - Time.deltaTime / 1800f);

        public void DrawChip()
        {
            var chip = new Rect(Screen.width - 250, Screen.height - 46, 232, 28);
            HudStyle.Panel(chip, new Color(1f, 0.45f, 0.1f));
            GUI.Label(new Rect(chip.x + 12, chip.y + 5, 220, 20), $"TIC  {ModeNames[(int)_tic.Mode]}   ·   RMB to look", ThermalGui.Text);
        }

        public void DrawScreen()
        {
            if (Event.current.type != EventType.Repaint) return;
            var img = ImageRect();
            var bezel = new Rect(img.x - Pad, img.y - Top, img.width + Side + Pad * 2, img.height + Top + Bottom);
            DrawBody(bezel);
            Graphics.DrawTexture(img, Sensor.Texture, _tic.DisplayMaterial);
            DrawStatus(img, bezel);
            DrawSpot(img);
            DrawScale(new Rect(img.xMax + 14, img.y + 20, 16, img.height - 40));
            GUI.Label(new Rect(img.x, img.yMax + 5, img.width + Side, 18), $"{ModeHints[(int)_tic.Mode]}      X palette · wheel range · [ ] - = manual · MMB ping · F3 debug", ThermalGui.Small);
        }

        Rect ImageRect()
        {
            float h = Screen.height * 0.7f, w = h * Sensor.Resolution.x / Sensor.Resolution.y;
            return new Rect((Screen.width - w) * 0.5f - 24f, (Screen.height - h) * 0.45f, w, h);
        }

        static void DrawBody(Rect bezel)
        {
            ThermalGui.Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0, 0, 0, 0.45f));
            ThermalGui.Fill(bezel, new Color(0.09f, 0.09f, 0.1f, 0.97f));
            ThermalGui.Fill(new Rect(bezel.x, bezel.y, bezel.width, 3), new Color(1f, 0.45f, 0.05f, 1f));
        }

        void DrawStatus(Rect img, Rect bezel)
        {
            float y0 = bezel.y + 7f;
            GUI.Label(new Rect(img.x, y0 - 1, 200, 20), ModeNames[(int)_tic.Mode], ThermalGui.Text);
            DrawSensitivity(new Rect(img.x + 110, y0, 74, 17));
            DrawBattery(new Rect(bezel.xMax - 52, y0 + 2, 34, 14));
        }

        void DrawSensitivity(Rect r)
        {
            bool manual = Range.Mode == RangeMode.Manual;
            ThermalGui.Fill(r, manual ? new Color(0.85f, 0.85f, 0.85f) : Range.LowSensitivity ? new Color(1f, 0.6f, 0.1f) : new Color(0.6f, 0.9f, 1f));
            GUI.Label(r, manual ? "MANUAL" : Range.LowSensitivity ? "LO SENS" : "HI SENS", ThermalGui.Badge);
            string detail = Range.Mode == RangeMode.Auto ? "auto" : manual ? $"{Range.ManualLo:0}–{Range.ManualHi:0}°C" : "locked";
            GUI.Label(new Rect(r.xMax + 8, r.y - 1, 160, 20), detail, ThermalGui.Small);
        }

        void DrawBattery(Rect r)
        {
            ThermalGui.Frame(r, 1f, Color.white);
            ThermalGui.Fill(new Rect(r.xMax, r.y + 4, 2, r.height - 8), Color.white);
            var c = _battery > 0.3f ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.3f, 0.2f);
            ThermalGui.Fill(new Rect(r.x + 2, r.y + 2, (r.width - 4) * _battery, r.height - 4), c);
        }

        void DrawSpot(Rect img)
        {
            float cx = img.center.x, cy = img.center.y, s = 22f;
            ThermalGui.Frame(new Rect(cx - s - 1, cy - s - 1, s * 2 + 2, s * 2 + 2), 4f, new Color(0, 0, 0, 0.8f));
            ThermalGui.Frame(new Rect(cx - s, cy - s, s * 2, s * 2), 2f, Color.white);
            ThermalGui.Fill(new Rect(img.x + 8, img.y + 8, 132, 40), new Color(0, 0, 0, 0.5f));
            GUI.Label(new Rect(img.x + 16, img.y + 10, 130, 36), _tic.Readout.Text, ThermalGui.Big);
        }

        void DrawScale(Rect bar)
        {
            GUI.DrawTexture(bar, _tic.Display.ScaleTexture());
            ThermalGui.Frame(bar, 1f, new Color(1, 1, 1, 0.6f));
            GUI.Label(new Rect(bar.xMax + 4, bar.y - 9, 50, 18), Mathf.RoundToInt(Range.Max) + "°", ThermalGui.Small);
            GUI.Label(new Rect(bar.xMax + 4, bar.yMax - 9, 50, 18), Mathf.RoundToInt(Range.Min) + "°", ThermalGui.Small);
            if (_tic.Mode == TicMode.Fire && Range.Max > _tic.Display.Fire.From) DrawColourMark(bar);
            if (!float.IsNaN(_tic.Readout.Spot)) DrawSpotMark(bar);
        }

        float ScaleY(Rect bar, float t) => Mathf.Lerp(bar.yMax, bar.y, Mathf.Clamp01(Mathf.InverseLerp(Range.Min, Range.Max, t)));

        void DrawColourMark(Rect bar)
        {
            float from = _tic.Display.Fire.From, y = ScaleY(bar, from);
            ThermalGui.Fill(new Rect(bar.x - 4, y, bar.width + 8, 1), new Color(1f, 0.85f, 0.2f));
            GUI.Label(new Rect(bar.xMax + 4, y - 9, 50, 18), Mathf.RoundToInt(from) + "°", ThermalGui.Small);
        }

        void DrawSpotMark(Rect bar) => GUI.Label(new Rect(bar.x - 16, ScaleY(bar, _tic.Readout.Spot) - 10, 16, 20), "▶", ThermalGui.Text);
    }
}
