using System.Collections.Generic;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public class ThermalEnvironment
    {
        public struct Entry
        {
            public Renderer Renderer;
            public int Submeshes;
            public float Offset;
            public float Emissivity;
        }

        const float RefreshSeconds = 3f;

        readonly float _variation;
        readonly List<Entry> _entries = new List<Entry>();
        float _next = float.MinValue;

        public ThermalEnvironment(float variation) { _variation = variation; }

        public IReadOnlyList<Entry> Entries
        {
            get
            {
                if (Time.unscaledTime >= _next) Gather();
                return _entries;
            }
        }

        void Gather()
        {
            _next = Time.unscaledTime + RefreshSeconds;
            _entries.Clear();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                if (IsScenery(r)) _entries.Add(Describe(r));
        }

        static bool IsScenery(Renderer r)
        {
            if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) return false;
            if (r.GetComponentInParent<ThermalBody>() || r.GetComponentInParent<ThermalIgnore>()) return false;
            return !r.GetComponent<TextMesh>();
        }

        Entry Describe(Renderer r)
        {
            bool glass = r.sharedMaterial && r.sharedMaterial.renderQueue >= 2500;
            float offset = glass ? 0f : (Hash(r.bounds.center) - 0.5f) * 2f * _variation;
            return new Entry { Renderer = r, Submeshes = ThermalCameraRenderer.SubmeshCount(r), Offset = offset, Emissivity = glass ? 0.85f : 0.95f };
        }

        static float Hash(Vector3 c)
        {
            float h = Mathf.Sin(c.x * 12.9898f + c.y * 78.233f + c.z * 37.719f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }
    }
}
