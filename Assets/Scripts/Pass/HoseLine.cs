using UnityEngine;

namespace FlameAndBlame.Pass
{
    public class HoseLine
    {
        readonly LineRenderer _line;
        readonly Vector3[] _points;
        readonly float _sag, _maxLength;

        public HoseLine(LineRenderer line, int segments, float sag, float maxLength)
        {
            _line = line;
            _points = new Vector3[segments];
            _sag = sag;
            _maxLength = maxLength;
            line.positionCount = segments;
        }

        public void Draw(Vector3 a, Vector3 b)
        {
            float slack = Mathf.Clamp01(1f - Vector3.Distance(a, b) / _maxLength);
            for (int i = 0; i < _points.Length; i++) _points[i] = Point(a, b, i / (_points.Length - 1f), slack);
            _line.SetPositions(_points);
        }

        Vector3 Point(Vector3 a, Vector3 b, float t, float slack)
        {
            Vector3 p = Vector3.Lerp(a, b, t);
            p.y = Mathf.Max(p.y - Mathf.Sin(t * Mathf.PI) * _sag * (0.3f + slack), 0.05f);
            return p;
        }
    }
}
