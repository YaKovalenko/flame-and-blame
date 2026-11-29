using UnityEngine;

namespace FlameAndBlame.Smoke
{
    public class FogSnapshot
    {
        bool _fog;
        FogMode _mode;
        Color _color;
        float _density, _start, _end;

        public void Capture()
        {
            _fog = RenderSettings.fog;
            _mode = RenderSettings.fogMode;
            _color = RenderSettings.fogColor;
            _density = RenderSettings.fogDensity;
            _start = RenderSettings.fogStartDistance;
            _end = RenderSettings.fogEndDistance;
        }

        public void Restore()
        {
            RenderSettings.fog = _fog;
            RenderSettings.fogMode = _mode;
            RenderSettings.fogColor = _color;
            RenderSettings.fogDensity = _density;
            RenderSettings.fogStartDistance = _start;
            RenderSettings.fogEndDistance = _end;
        }
    }
}
