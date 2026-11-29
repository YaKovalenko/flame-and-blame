using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class ThermalProps
    {
        public const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";
        public const string Radiator = "20_Utility/SM_LPI_Util_ColumnRad_01.prefab";
        public const string Saucepan = "10_Kitchenware/SM_LPI_Ware_Saucepan_01.prefab";
        public const string Mug = "10_Kitchenware/SM_LPI_Ware_Mug_01.prefab";
        public const string Kettle = "10_Kitchenware/SM_LPI_Ware_Kettle_01.prefab";

        public static Material Gray => MaterialKit.Mat("M_CalibGray", new Color(0.55f, 0.55f, 0.55f));
        public static Material Red => MaterialKit.Mat("M_CalibRed", new Color(0.85f, 0.1f, 0.1f));
        public static Material Blue => MaterialKit.Mat("M_CalibBlue", new Color(0.1f, 0.2f, 0.85f));
        public static Material MatteBlack => MaterialKit.Mat("M_CalibMatteBlack", new Color(0.12f, 0.12f, 0.12f));
        public static Material Metal => MaterialKit.Mat("M_PolishedMetal", new Color(0.8f, 0.82f, 0.85f));
        public static Material LabWall => MaterialKit.Mat("M_LabWall", new Color(0.8f, 0.78f, 0.72f));
        public static Material Cushion => MaterialKit.Mat("M_Cushion", new Color(0.55f, 0.15f, 0.15f));
        public static Material Pizza => MaterialKit.Mat("M_Pizza", new Color(0.85f, 0.55f, 0.2f));

        public static ThermalBody Hot(GameObject go, ThermalMaterialProfile profile, float temp, float internalTemp = -273f)
        {
            go.isStatic = false;
            return ThermalSetup.AddBody(go, profile, temp, internalTemp);
        }

        public static GameObject Slab(Transform parent, string name, Vector3 local, Vector3 size, Material mat, bool collider = true)
        {
            var go = SceneKit.Box(name, Vector3.zero, size, mat, parent, collider);
            go.transform.localPosition = local;
            go.isStatic = false;
            return go;
        }

        public static ThermalBody Cube(Transform parent, string name, Vector3 local, Material mat, float temp, float size) =>
            Hot(Slab(parent, name, local + Vector3.up * size / 2f, Vector3.one * size, mat), ThermalSetup.MattePaint, temp, temp);

        public static ThermalBody Ball(Transform parent, string name, Vector3 local, float diameter, Material mat, ThermalMaterialProfile profile, float temp) =>
            Hot(SceneKit.Primitive(PrimitiveType.Sphere, name, parent, local + Vector3.up * diameter / 2f, Vector3.one * diameter, mat), profile, temp, temp);

        public static GameObject Reflector(GameObject go, ThermalMaterialProfile profile, Vector3 normal)
        {
            Hot(go, profile, 20f);
            go.AddComponent<ThermalReflectionSurface>().localNormal = normal;
            return go;
        }

        public static GameObject Item(string prefab, Transform parent, Vector3 pos, float yaw, string name, ThermalMaterialProfile profile, float temp, float internalTemp = -273f)
        {
            var go = SceneKit.Place(Lpi + prefab, pos, yaw, parent);
            if (name != null) go.name = name;
            Hot(go, profile, temp, internalTemp);
            return go;
        }

        public static GameObject Heater(Transform parent, Vector3 pos, float yaw, float temp, float power = 0f, float radius = 0f)
        {
            var go = Item(Radiator, parent, pos, yaw, null, ThermalSetup.PaintedMetal, temp, temp);
            if (power > 0f) Emit(go, power, radius, temp);
            return go;
        }

        public static void Emit(GameObject go, float power, float radius, float core)
        {
            var e = go.AddComponent<ThermalEmitter>();
            e.power = power; e.radius = radius; e.coreTemperature = core; e.occlusion = false;
        }

        public static Transform PanelGrid(Transform parent, string name, Vector3 origin, float depth, Material wall)
        {
            var panels = SceneKit.Group(name, parent);
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 3; y++)
                    Hot(SceneKit.Box($"WallPanel_{x}_{y}", origin + new Vector3(x, y, 0f), new Vector3(1f, 1f, depth), wall, panels), ThermalSetup.Wall, 20f);
            return panels;
        }

        public static void Cushions(Transform parent, Vector3 warm, Vector3 cold, Vector3 size)
        {
            Hot(Slab(parent, "Cushion_Warm", warm, size, Cushion, false), ThermalSetup.Fabric, 31f, 31f);
            Hot(Slab(parent, "Cushion_Cold", cold, size, Cushion, false), ThermalSetup.Fabric, 20f);
        }
    }
}
