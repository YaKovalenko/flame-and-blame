using System;
using Unity.Collections;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public class ThermalFrameStats
    {
        public const float HotThreshold = 150f;
        public const int Bins = 128;

        readonly Vector2Int _res;
        readonly float _sky;
        readonly int[] _hist = new int[Bins];

        public float Center { get; private set; } = float.NaN;
        public float SceneMin { get; private set; } = 15f;
        public float SceneMax { get; private set; } = 40f;
        public bool HasSceneStats { get; private set; }
        public float HotFraction { get; private set; }
        public float RawMin { get; private set; }
        public float RawMax { get; private set; }
        public float[] Curve { get; } = new float[Bins];

        public ThermalFrameStats(Vector2Int res, float skyTemperature)
        {
            _res = res;
            _sky = skyTemperature + 0.5f;
        }

        bool Valid(float t) => t > _sky;

        public bool Analyse(NativeArray<float> d)
        {
            Center = SpotMax(d);
            HotFraction = Hot(d, out float min, out float max);
            if (min > max) return false;
            RawMin = min;
            RawMax = max;
            UpdateRange(d, min, max);
            BuildCurve(d);
            return true;
        }

        float SpotMax(NativeArray<float> d)
        {
            int w = _res.x, h = _res.y;
            float spot = float.MinValue;
            for (int sy = -4; sy <= 4; sy++)
                for (int sx = -4; sx <= 4; sx++)
                    spot = Mathf.Max(spot, d[(h / 2 + sy) * w + w / 2 + sx]);
            return spot;
        }

        float Hot(NativeArray<float> d, out float min, out float max)
        {
            min = float.MaxValue; max = float.MinValue;
            int hot = 0, valid = 0;
            for (int i = 0; i < d.Length; i += 2)
                if (Valid(d[i])) Count(d[i], ref hot, ref valid, ref min, ref max);
            return valid > 0 ? hot / (float)valid : 0f;
        }

        static void Count(float t, ref int hot, ref int valid, ref float min, ref float max)
        {
            valid++;
            if (t >= HotThreshold) hot++;
            min = Mathf.Min(min, t);
            max = Mathf.Max(max, t);
        }

        void UpdateRange(NativeArray<float> d, float min, float max)
        {
            float hi0 = Mathf.Max(max, min + 1f);
            int count = Histogram(d, min, hi0);
            Percentiles(count, out int pLo, out int pHi);
            float lo = Mathf.Min(min + (hi0 - min) * pLo / (Bins - 1f), ThermalSimulation.Ambient - 4f);
            float hi = Mathf.Max(min + (hi0 - min) * (pHi + 1) / (Bins - 1f), lo + 20f);
            Settle(lo, hi);
        }

        void Settle(float lo, float hi)
        {
            if (HasSceneStats && Mathf.Abs(hi - SceneMax) < (SceneMax - SceneMin) * 0.08f) hi = SceneMax;
            if (HasSceneStats && Mathf.Abs(lo - SceneMin) < 1.5f) lo = SceneMin;
            SceneMin = lo;
            SceneMax = hi;
            HasSceneStats = true;
        }

        int Histogram(NativeArray<float> d, float lo, float hi)
        {
            Array.Clear(_hist, 0, Bins);
            int n = 0;
            for (int i = 0; i < d.Length; i += 2)
            {
                if (!Valid(d[i])) continue;
                _hist[Mathf.Clamp((int)((d[i] - lo) / (hi - lo) * (Bins - 1)), 0, Bins - 1)]++;
                n++;
            }
            return n;
        }

        void Percentiles(int count, out int lo, out int hi)
        {
            lo = -1; hi = Bins - 1;
            int acc = 0;
            for (int b = 0; b < Bins; b++)
            {
                acc += _hist[b];
                if (lo < 0 && acc >= count * 0.01f) lo = b;
                if (acc >= count * 0.99f) { hi = b; break; }
            }
            lo = Mathf.Max(0, lo);
        }

        int ClipHistogram(int count)
        {
            int clip = Mathf.Max(1, Mathf.CeilToInt(count / (float)Bins * 4f));
            int total = 0;
            for (int b = 0; b < Bins; b++) total += _hist[b] = Mathf.Min(_hist[b], clip);
            return total;
        }

        void BuildCurve(NativeArray<float> d)
        {
            int total = ClipHistogram(Histogram(d, SceneMin, SceneMax));
            int acc = 0;
            for (int b = 0; b < Bins; b++)
            {
                acc += _hist[b];
                Curve[b] = Mathf.Lerp(b / (Bins - 1f), acc / (float)Mathf.Max(1, total), 0.75f);
            }
        }
    }
}
