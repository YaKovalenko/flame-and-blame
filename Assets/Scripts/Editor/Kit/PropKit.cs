using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class PropKit
    {
        public static GameObject Dyn(string path, Vector3 pos, float mass, Transform parent, float yaw = 0f, float fit = 0f, bool stackOnY = false, bool lying = false)
        {
            var go = SceneKit.Place(path, Vector3.zero, yaw, parent);
            SceneKit.Unpack(go);
            if (fit > 0f) SceneKit.FitSize(go, fit);
            if (lying) go.transform.Rotate(90f, 0, 0, Space.World);
            SceneKit.StripColliders(go);
            SetOnFloor(go, pos);
            FitCollider(go);
            AddBody(go, mass);
            return go;
        }

        static void SetOnFloor(GameObject go, Vector3 pos)
        {
            var b = SceneKit.GetBounds(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
        }

        public static void FitCollider(GameObject go)
        {
            var b = SceneKit.GetBounds(go);
            var bc = go.AddComponent<BoxCollider>();
            bc.center = go.transform.InverseTransformPoint(b.center);
            Vector3 ls = go.transform.lossyScale;
            Vector3 size = Quaternion.Inverse(go.transform.rotation) * b.size;
            bc.size = new Vector3(Mathf.Abs(size.x / ls.x), Mathf.Abs(size.y / ls.y), Mathf.Abs(size.z / ls.z));
        }

        static void AddBody(GameObject go, float mass)
        {
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            go.AddComponent<RespawnBelow>();
        }

        public static GameObject Grab(string path, Vector3 pos, float mass, Transform parent, string displayName, float fit = 0f, bool lying = false)
        {
            var go = Dyn(path, pos, mass, parent, fit: fit, lying: lying);
            go.name = displayName;
            Tune(go.AddComponent<Grabbable>(), go.GetComponent<Rigidbody>(), mass);
            return go;
        }

        static void Tune(Grabbable g, Rigidbody rb, float mass)
        {
            g.gripPoint = g.transform.InverseTransformPoint(rb.worldCenterOfMass + Vector3.up * 0.1f);
            g.followSpring = 700f + mass * 60f;
            g.followDamper = 25f + mass * 2f;
            g.rotationSpring = 15f + mass * 4f;
            g.rotationDamper = 1f + mass * 0.2f;
            g.maxHoldForce = 400f + mass * 40f;
            g.breakForce = 900f + mass * 70f;
            g.shakeImpulse = 3f + mass * 0.4f;
        }
    }
}
