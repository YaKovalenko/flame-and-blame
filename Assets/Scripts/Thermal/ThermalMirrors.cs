using System.Collections.Generic;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public class ThermalMirrors
    {
        readonly Dictionary<ThermalReflectionSurface, RenderTexture> _targets = new Dictionary<ThermalReflectionSurface, RenderTexture>();
        readonly Dictionary<ThermalReflectionSurface, Matrix4x4> _vp = new Dictionary<ThermalReflectionSurface, Matrix4x4>();
        readonly HashSet<ThermalReflectionSurface> _active = new HashSet<ThermalReflectionSurface>();

        public int ActiveCount => _active.Count;

        public void BeginFrame() => _active.Clear();
        public bool IsActive(ThermalReflectionSurface s) => _active.Contains(s);
        public Matrix4x4 ViewProjection(ThermalReflectionSurface s) => _vp[s];

        public void Activate(ThermalReflectionSurface s, Matrix4x4 viewProjection)
        {
            _vp[s] = viewProjection;
            _active.Add(s);
        }

        public RenderTexture Target(ThermalReflectionSurface s)
        {
            if (_targets.TryGetValue(s, out var rt) && rt) return rt;
            rt = new RenderTexture(s.resolution, s.resolution, 24, RenderTextureFormat.RHalf) { name = "ThermalMirrorRT", filterMode = FilterMode.Bilinear };
            rt.Create();
            return _targets[s] = rt;
        }

        public void Dispose()
        {
            foreach (var rt in _targets.Values)
                if (rt) { rt.Release(); Object.Destroy(rt); }
            _targets.Clear();
        }
    }
}
