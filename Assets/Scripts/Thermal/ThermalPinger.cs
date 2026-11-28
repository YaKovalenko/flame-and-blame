using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public class ThermalPinger
    {
        const float Reach = 60f;

        readonly ThermalPing[] _pool = new ThermalPing[6];
        int _next;

        public bool Ping(ThermalCameraRenderer sensor, string by)
        {
            Vector3 dir = sensor.Rotation * Vector3.forward;
            if (!Physics.Raycast(sensor.Position, dir, out RaycastHit hit, Reach, ~0, QueryTriggerInteraction.Ignore)) return false;
            Next().Place(hit.point, sensor.CenterTemperature, by);
            return true;
        }

        ThermalPing Next()
        {
            var p = _pool[_next];
            if (!p) p = _pool[_next] = new GameObject("ThermalPing").AddComponent<ThermalPing>();
            _next = (_next + 1) % _pool.Length;
            return p;
        }
    }
}
