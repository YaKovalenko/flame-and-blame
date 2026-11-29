using FlameAndBlame.Smoke;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class DoorKit
    {
        public static InteractiveDoor Door(Transform parent, string name, Vector3 hinge, float yaw, bool startOpen)
        {
            var pivot = SceneKit.Pivot(name, parent, hinge, Quaternion.Euler(0f, yaw - 90f, 0f));
            SceneKit.Primitive(PrimitiveType.Cube, "Panel", pivot, new Vector3(0.6f, 1.1f, 0f), new Vector3(1.2f, 2.2f, 0.06f), MaterialKit.Mat("M_Door", new Color(0.45f, 0.3f, 0.2f)));
            var d = Openable(pivot, name);
            d.kind = InteractiveDoor.Kind.Hinged;
            d.openAmount = -100f;
            d.startOpen = startOpen;
            return d;
        }

        public static InteractiveDoor Window(Transform parent, string name, Vector3 center)
        {
            var pivot = SceneKit.Pivot(name, parent, center, Quaternion.identity);
            SceneKit.Primitive(PrimitiveType.Cube, "Sash", pivot, Vector3.zero, new Vector3(1.6f, 1.0f, 0.05f), MaterialKit.Glass());
            ThermalSetup.AddBody(pivot.gameObject, ThermalSetup.Glass, 20f);
            var d = Openable(pivot, name);
            d.kind = InteractiveDoor.Kind.Sliding;
            d.openAmount = 1.55f;
            d.speed = 1.2f;
            return d;
        }

        static InteractiveDoor Openable(Transform pivot, string name)
        {
            pivot.gameObject.AddComponent<Rigidbody>();
            var d = pivot.gameObject.AddComponent<InteractiveDoor>();
            d.label = name.Replace('_', ' ');
            return d;
        }
    }
}
