using Unity.Collections;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public class ThermalFrameSampler
    {
        readonly Vector2Int _res;
        float[] _last;
        Matrix4x4 _vp;

        public ThermalFrameSampler(Vector2Int res) { _res = res; }

        public void Store(NativeArray<float> data, Matrix4x4 viewProjection)
        {
            if (_last == null || _last.Length != data.Length) _last = new float[data.Length];
            data.CopyTo(_last);
            _vp = viewProjection;
        }

        public float Sample(Vector3 world, bool flipV, int radius)
        {
            if (_last == null || !ToPixel(world, flipV, out int x, out int y)) return float.NaN;
            float best = float.MinValue;
            for (int dy = -radius; dy <= radius; dy++)
                for (int dx = -radius; dx <= radius; dx++)
                    best = Mathf.Max(best, At(x + dx, y + dy));
            return best;
        }

        bool ToPixel(Vector3 world, bool flipV, out int x, out int y)
        {
            x = y = 0;
            Vector4 c = _vp * new Vector4(world.x, world.y, world.z, 1f);
            if (c.w <= 0f) return false;
            float u = c.x / c.w * 0.5f + 0.5f, v = c.y / c.w * 0.5f + 0.5f;
            if (flipV) v = 1f - v;
            if (u < 0f || u > 1f || v < 0f || v > 1f) return false;
            x = (int)(u * _res.x);
            y = (int)(v * _res.y);
            return true;
        }

        float At(int x, int y) => _last[Mathf.Clamp(y, 0, _res.y - 1) * _res.x + Mathf.Clamp(x, 0, _res.x - 1)];
    }
}
