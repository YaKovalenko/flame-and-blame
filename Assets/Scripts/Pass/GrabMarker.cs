using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.Pass
{
    public class GrabMarker
    {
        readonly Transform _marker;

        public GrabMarker(string owner, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = $"{owner}_GrabMarker";
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.localScale = Vector3.one * 0.14f;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (material) r.sharedMaterial = material;
            _marker = go.transform;
            go.SetActive(false);
        }

        public void Show(Grabbable candidate)
        {
            bool on = candidate != null;
            if (_marker.gameObject.activeSelf != on) _marker.gameObject.SetActive(on);
            if (!on) return;
            var b = candidate.GetComponentInChildren<Renderer>().bounds;
            _marker.position = new Vector3(b.center.x, b.max.y + 0.35f + Mathf.Sin(Time.time * 5f) * 0.07f, b.center.z);
        }

        public void Destroy() { if (_marker) Object.Destroy(_marker.gameObject); }
    }
}
