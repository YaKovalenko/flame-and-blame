using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public readonly struct ThermalView
    {
        public readonly Vector3 Position;
        public readonly Matrix4x4 View;
        public readonly Matrix4x4 Projection;

        public ThermalView(Vector3 position, Quaternion rotation, float fov, float aspect, float near, float far)
        {
            Position = position;
            View = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(position, rotation, Vector3.one).inverse;
            Projection = Matrix4x4.Perspective(fov, aspect, near, far);
        }

        public Matrix4x4 ViewProjection => Projection * View;
    }
}
