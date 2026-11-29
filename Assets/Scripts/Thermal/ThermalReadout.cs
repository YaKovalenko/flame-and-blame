using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public class ThermalReadout
    {
        float _next;

        public string Text { get; private set; } = "— —";
        public float Spot { get; private set; } = float.NaN;

        public void Update(ThermalCameraRenderer sensor)
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.25f;
            float c = sensor.CenterTemperature;
            bool valid = sensor.ReadbackSupported && !float.IsNaN(c) && c > -15f;
            Spot = valid ? c : float.NaN;
            Text = !sensor.ReadbackSupported ? "n/a" : valid ? Mathf.RoundToInt(c) + "°C" : "— —";
        }
    }
}
