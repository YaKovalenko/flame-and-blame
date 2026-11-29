using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public static class ThermalDebugOverlay
    {
        static readonly string[] RangeNames = { "AUTO", "HI SENS", "LO SENS", "MANUAL" };

        public static void Draw(ThermalCameraController tic)
        {
            var cam = Camera.main;
            if (!cam) return;
            foreach (var b in ThermalSimulation.Bodies) Label(cam, b);
            GUI.Label(new Rect(10, Screen.height - 60, 900, 50), Summary(tic), ThermalGui.Text);
        }

        static void Label(Camera cam, ThermalBody b)
        {
            Vector3 p = b.GetBounds().center;
            if ((p - cam.transform.position).sqrMagnitude > 400f) return;
            Vector3 sp = cam.WorldToScreenPoint(p);
            if (sp.z < 0) return;
            string wet = b.wetness > 0.01f ? " wet " + b.wetness.ToString("0.0") : "";
            string text = b.name + "\n" + b.Temperature.ToString("0.0") + "°C e=" + b.Emissivity.ToString("0.00") + wet;
            GUI.Label(new Rect(sp.x - 60, Screen.height - sp.y, 160, 40), text, ThermalGui.Text);
        }

        static string Summary(ThermalCameraController tic)
        {
            var s = tic.Sensor;
            return $"[THERMAL DEBUG] {ThermalDeviceHud.ModeNames[(int)tic.Mode]} · {RangeNames[(int)tic.Range]} {tic.RangeMin:0}–{tic.RangeMax:0}°C " +
                   $"(raw {s.RawMin:0}–{s.RawMax:0}) · RT {s.Resolution.x}x{s.Resolution.y} · mirrors {s.MirrorsActive} · hot {s.HotFraction:P0} · bodies {ThermalSimulation.Bodies.Count}";
        }
    }
}
