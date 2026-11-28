using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class FireFactory
    {
        public const string Vfx = "Assets/Assets/VFXPACK_FIRE_WALLCOEUR/Prefab/";

        public static void AddFire(string vfxPath, Vector3 pos, Transform parent, float hp)
        {
            var root = new GameObject("Fire");
            root.transform.SetParent(parent);
            root.transform.position = pos;
            SceneKit.TryPlace(vfxPath, pos, 0f, root.transform);
            var fs = root.AddComponent<FireSource>();
            fs.maxHealth = fs.health = hp;
            AddTrigger(root);
            AddLight(root.transform);
        }

        static void AddTrigger(GameObject root)
        {
            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.2f;
            trigger.center = Vector3.up;
        }

        static void AddLight(Transform root)
        {
            var l = new GameObject("FireLight").AddComponent<Light>();
            l.transform.SetParent(root, false);
            l.transform.localPosition = Vector3.up * 1.2f;
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.2f);
            l.range = 7f;
            l.intensity = 4f;
        }
    }
}
