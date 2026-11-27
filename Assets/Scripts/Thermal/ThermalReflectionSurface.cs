using UnityEngine;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// Marks a flat ThermalBody (glass, polished metal) as a planar thermal mirror.
    /// Thermal cameras render a small mirrored thermal view for it and the surface shows
    /// emissivity × own temperature + reflectivity × mirrored scene – so your own warm silhouette shows up in the glass
    /// ("thermal ghost"), moves with you and disappears when you step aside. Deterministic, no ray tracing.
    /// </summary>
    [RequireComponent(typeof(ThermalBody))]
    public class ThermalReflectionSurface : MonoBehaviour
    {
        [Tooltip("Local axis that points out of the reflective face.")]
        public Vector3 localNormal = Vector3.forward;
        [Tooltip("Mirror render target size (pixels).")]
        public int resolution = 128;

        public Vector3 Normal => transform.TransformDirection(localNormal).normalized;
        public Vector3 Point => transform.position;

        /// Reflection matrix across the surface plane.
        public Matrix4x4 ReflectionMatrix
        {
            get
            {
                Vector3 n = Normal;
                float d = -Vector3.Dot(n, Point);
                var m = Matrix4x4.identity;
                m.m00 = 1f - 2f * n.x * n.x; m.m01 = -2f * n.x * n.y; m.m02 = -2f * n.x * n.z; m.m03 = -2f * d * n.x;
                m.m10 = -2f * n.y * n.x; m.m11 = 1f - 2f * n.y * n.y; m.m12 = -2f * n.y * n.z; m.m13 = -2f * d * n.y;
                m.m20 = -2f * n.z * n.x; m.m21 = -2f * n.z * n.y; m.m22 = 1f - 2f * n.z * n.z; m.m23 = -2f * d * n.z;
                return m;
            }
        }

        /// True if a point is on the reflective side.
        public bool InFront(Vector3 p) => Vector3.Dot(p - Point, Normal) > 0.01f;
    }
}
