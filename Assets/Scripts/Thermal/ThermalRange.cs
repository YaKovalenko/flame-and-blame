using UnityEngine;
using RangeMode = FlameAndBlame.Thermal.ThermalCameraController.RangeMode;

namespace FlameAndBlame.Thermal
{
    public class ThermalRange
    {
        const float Floor = -20f;

        readonly float _highMax, _lowMax, _lowTrigger;

        public RangeMode Mode { get; private set; } = RangeMode.Auto;
        public bool LowSensitivity { get; private set; }
        public float Min { get; private set; } = 15f;
        public float Max { get; private set; } = 40f;
        public float ManualLo { get; private set; } = 20f;
        public float ManualHi { get; private set; } = 40f;

        public ThermalRange(float highMax, float lowMax, float lowTrigger)
        {
            _highMax = highMax;
            _lowMax = lowMax;
            _lowTrigger = lowTrigger;
        }

        public void Step(int by) => Mode = (RangeMode)(((int)Mode + by) % 4);
        public void Set(RangeMode m) => Mode = m;

        public void SetManual(float lo, float hi)
        {
            ManualLo = Mathf.Min(lo, hi - 2f);
            ManualHi = Mathf.Max(hi, lo + 2f);
            Mode = RangeMode.Manual;
        }

        public void Update(ThermalCameraRenderer sensor, bool fireMode, float shift, float span, float dt)
        {
            UpdateSensitivity(sensor);
            ApplyManualKeys(shift, span, dt);
            Target(sensor, fireMode, out float lo, out float hi);
            float k = 1f - Mathf.Exp(-dt * 4f);
            Min = Mathf.Lerp(Min, lo, k);
            Max = Mathf.Lerp(Max, hi, k);
        }

        void UpdateSensitivity(ThermalCameraRenderer sensor)
        {
            if (Mode != RangeMode.Auto || !sensor.HasSceneStats) { LowSensitivity = Mode == RangeMode.LowSens; return; }
            if (!LowSensitivity && sensor.HotFraction > _lowTrigger) LowSensitivity = true;
            else if (LowSensitivity && sensor.HotFraction < _lowTrigger * 0.5f) LowSensitivity = false;
        }

        void ApplyManualKeys(float shift, float span, float dt)
        {
            if (Mathf.Abs(shift) < 0.1f && Mathf.Abs(span) < 0.1f) return;
            if (Mode != RangeMode.Manual) SetManual(Mathf.Round(Min), Mathf.Round(Max));
            float d = shift * 8f * dt, w = span * 12f * dt;
            ManualLo = Mathf.Clamp(ManualLo + d - w, Floor, 1000f);
            ManualHi = Mathf.Clamp(ManualHi + d + w, ManualLo + 2f, 1200f);
        }

        void Target(ThermalCameraRenderer sensor, bool fireMode, out float lo, out float hi)
        {
            float sMin = sensor.HasSceneStats ? sensor.SceneMin : 10f, sMax = sensor.HasSceneStats ? sensor.SceneMax : 40f;
            lo = Mode == RangeMode.Manual ? ManualLo : Mathf.Max(Floor, sMin);
            hi = Mode == RangeMode.Manual ? ManualHi : Mode == RangeMode.HighSens ? _highMax : Mode == RangeMode.LowSens ? _lowMax : AutoMax(fireMode, lo, sMin, sMax);
        }

        float AutoMax(bool fireMode, float lo, float sMin, float sMax)
        {
            if (!fireMode) return Mathf.Max(sMax, sMin + 15f);
            return LowSensitivity ? _lowMax : Mathf.Clamp(sMax, lo + 15f, _highMax);
        }
    }
}
