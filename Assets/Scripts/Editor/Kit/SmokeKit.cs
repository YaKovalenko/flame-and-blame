using FlameAndBlame.Smoke;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class SmokeKit
    {
        public static Material Material() => MaterialKit.SoftParticle("Assets/Thermal/M_Smoke.mat");

        public static void SetupPlayerSmoke(GameObject player)
        {
            player.AddComponent<EnvironmentInteractor>();
            player.AddComponent<SmokeVisibility>().Configure(null, HelmetTorch(player.transform));
            player.AddComponent<SmokeDebug>().Configure(player.transform);
        }

        static Light HelmetTorch(Transform player)
        {
            var torch = new GameObject("HelmetTorch").AddComponent<Light>();
            torch.transform.SetParent(player, false);
            torch.transform.localPosition = new Vector3(0f, 1.7f, 0.25f);
            torch.type = LightType.Spot; torch.spotAngle = 40f; torch.range = 12f; torch.intensity = 0f;
            torch.color = new Color(1f, 0.95f, 0.85f);
            torch.enabled = false;
            return torch;
        }

        public static void Machine(Transform parent, string name, Vector3 pos, float rate, bool emitting)
        {
            var machine = SceneKit.Place(ThermalProps.Lpi + "20_Utility/SM_LPI_Util_Boiler_01.prefab", pos, 0f, parent);
            machine.name = name;
            var e = machine.AddComponent<SmokeEmitter>();
            e.rate = rate;
            e.emitting = emitting;
            machine.AddComponent<SmokeMachine>();
        }

        public static SmokeRoom Room(Transform parent, string name, Vector3 center, Vector3 size, float initialSmoke, Material mat)
        {
            var go = SceneKit.Group(name, parent).gameObject;
            go.transform.position = center;
            var r = go.AddComponent<SmokeRoom>();
            r.size = size;
            r.smoke = initialSmoke;
            go.AddComponent<SmokeRoomVisual>().Configure(mat);
            return r;
        }

        public static SmokeOpening Opening(Transform parent, string name, SmokeRoom a, SmokeRoom b, Vector3 pos, float area, MonoBehaviour openable)
        {
            var go = SceneKit.Group(name, parent).gameObject;
            go.transform.position = pos;
            var o = go.AddComponent<SmokeOpening>();
            o.roomA = a; o.roomB = b; o.area = area; o.openable = openable;
            return o;
        }

        public static void Fan(Transform parent, string name, Vector3 pos, float yaw, SmokeOpening target)
        {
            var root = SceneKit.Pivot(name, parent, pos, Quaternion.Euler(0f, yaw, 0f));
            var housing = SceneKit.Primitive(PrimitiveType.Cylinder, "Housing", root, new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 0.2f, 0.9f), MaterialKit.Mat("M_Fan", new Color(0.85f, 0.2f, 0.15f)));
            housing.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var rotor = SceneKit.Primitive(PrimitiveType.Cube, "Rotor", root, new Vector3(0f, 0.55f, 0.12f), new Vector3(0.8f, 0.08f, 0.02f), MaterialKit.Mat("M_FanBlade", new Color(0.15f, 0.15f, 0.15f)), collider: false);
            var f = root.gameObject.AddComponent<SmokeFan>();
            f.opening = target;
            f.rotor = rotor.transform;
        }
    }
}
