using System.Linq;
using FlameAndBlame.Core;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.EditorTools
{
    public static class ThermalSetup
    {
        const string Dir = "Assets/Thermal/";

        public static ThermalMaterialProfile Profile(string name, float emissivity, float capacity, float cooling,
            float conductivity = 1f, float reflectivity = 0f, float wetBonus = 3f, float waterCooling = 60f)
        {
            System.IO.Directory.CreateDirectory(Dir + "Profiles");
            string path = Dir + "Profiles/TP_" + name + ".asset";
            var p = AssetDatabase.LoadAssetAtPath<ThermalMaterialProfile>(path);
            if (!p) { p = ScriptableObject.CreateInstance<ThermalMaterialProfile>(); AssetDatabase.CreateAsset(p, path); }
            p.emissivity = emissivity; p.heatCapacity = capacity; p.coolingRate = cooling; p.conductivity = conductivity;
            p.reflectivity = reflectivity; p.wetCoolingBonus = wetBonus; p.waterCooling = waterCooling;
            EditorUtility.SetDirty(p);
            return p;
        }

        public static ThermalMaterialProfile Default => Profile("Default", 0.95f, 1.5f, 0.04f);
        public static ThermalMaterialProfile Storage => Profile("DenseStorage", 0.95f, 4f, 0.03f);
        public static ThermalMaterialProfile PaintedMetal => Profile("PaintedMetal", 0.9f, 2f, 0.05f);
        public static ThermalMaterialProfile MattePaint => Profile("MattePaint", 0.94f, 1.5f, 0.04f);
        public static ThermalMaterialProfile Wood => Profile("Wood", 0.90f, 2f, 0.03f, conductivity: 0.6f);
        public static ThermalMaterialProfile Concrete => Profile("Concrete", 0.93f, 5f, 0.012f, conductivity: 0.5f);
        public static ThermalMaterialProfile WetSurface => Profile("WetSurface", 0.96f, 2f, 0.08f, wetBonus: 2f);
        public static ThermalMaterialProfile PolishedMetal => Profile("PolishedMetal", 0.08f, 2f, 0.05f, reflectivity: 0.92f);
        public static ThermalMaterialProfile Glass => Profile("Glass", 0.80f, 1.5f, 0.04f, reflectivity: 0.20f);
        public static ThermalMaterialProfile Insulation => Profile("Insulation", 0.95f, 3f, 0.02f, conductivity: 0.35f);
        public static ThermalMaterialProfile Wall => Profile("Wall", 0.95f, 4f, 0.015f, conductivity: 0.3f);
        public static ThermalMaterialProfile Roof => Profile("Roof", 0.95f, 1.6f, 0.02f, conductivity: 2.2f);
        public static ThermalMaterialProfile Gear => Profile("TurnoutGear", 0.95f, 1.2f, 0.15f, wetBonus: 1.5f, waterCooling: 25f);
        public static ThermalMaterialProfile Fabric => Profile("Fabric", 0.95f, 1.2f, 0.05f);
        public static ThermalMaterialProfile FireCore => Profile("FireCore", 1f, 3f, 0.02f, waterCooling: 30f);

        public static Material SurfaceMaterial() => MaterialKit.LoadOrCreateAt(Dir + "M_ThermalSurface.mat", "Hidden/FlameAndBlame/ThermalSurface");
        static Material DisplayMaterial() => MaterialKit.LoadOrCreateAt(Dir + "M_ThermalDisplay.mat", "FlameAndBlame/ThermalDisplay");

        static Material SteamMaterial()
        {
            const string path = Dir + "M_Steam.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) is Material existing && existing) return existing;
            var m = MaterialKit.LoadOrCreateAt(path, "Universal Render Pipeline/Particles/Unlit");
            m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.5f));
            m.SetFloat("_Surface", 1f);
            m.renderQueue = 3000;
            return m;
        }

        static T[] All<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);

        public static void Apply(float ambient = 20f)
        {
            if (!Object.FindFirstObjectByType<ThermalSimulation>()) CreateSimulation(ambient);
            foreach (var fire in Object.FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None)) AddFireThermal(fire);
            foreach (var pass in All<PassController>())
                if (!pass.GetComponent<ThermalBody>()) AutoRegions(AddBody(pass.gameObject, Gear, 31f, internalTemp: 31f));
            foreach (var nozzle in All<HoseNozzle>()) AddCooling(nozzle, ambient);
            foreach (var input in All<PassInputAdapter>())
                if (!input.GetComponent<ThermalCameraController>()) AddThermalCamera(input.gameObject, startEquipped: true);
        }

        static void CreateSimulation(float ambient)
        {
            var sim = new GameObject("ThermalSimulation").AddComponent<ThermalSimulation>();
            sim.Configure(SteamMaterial());
            SceneKit.SetProperty(sim, "ambientTemperature", ambient);
        }

        static void AddCooling(HoseNozzle nozzle, float ambient)
        {
            if (nozzle.GetComponent<ThermalCoolingSource>()) return;
            bool hose = nozzle.name.Contains("Hose");
            nozzle.gameObject.AddComponent<ThermalCoolingSource>().Configure(nozzle.transform.Find("Muzzle"), hose ? 9f : 5.5f, hose ? 1.5f : 0.9f);
            if (!nozzle.GetComponent<ThermalBody>()) AddBody(nozzle.gameObject, Default, ambient);
        }

        public static ThermalBody AddBody(GameObject go, ThermalMaterialProfile profile, float temperature, float internalTemp = -273f)
        {
            var b = go.GetComponent<ThermalBody>();
            if (!b) b = go.AddComponent<ThermalBody>();
            b.profile = profile;
            b.SetTemperature(temperature);
            b.internalTemperature = internalTemp;
            return b;
        }

        public static void AutoRegions(ThermalBody b)
        {
            var rs = b.GetComponentsInChildren<Renderer>(true).Where(r => (r is MeshRenderer || r is SkinnedMeshRenderer) && !r.GetComponentInParent<ThermalIgnore>()).ToArray();
            b.renderers = rs;
            b.regionOffsets = rs.Select(r => RegionOffset(r.name.ToLowerInvariant())).ToArray();
        }

        static bool Has(string n, params string[] keys) => keys.Any(n.Contains);

        static float RegionOffset(string n)
        {
            if (Has(n, "helmet")) return -5f;
            if (Has(n, "tank", "cylinder", "bottle")) return -7f;
            if (Has(n, "head", "face", "hand", "skin")) return 3f;
            return Has(n, "leg", "pant", "boot") ? -1.5f : 0f;
        }

        public static void AddFireThermal(FireSource fire)
        {
            if (fire.GetComponent<ThermalEmitter>()) return;
            var body = AddBody(fire.gameObject, FireCore, 400f);
            body.renderers = new Renderer[0];
            body.autoCollectRenderers = false;
            body.proxyMesh = Resources.GetBuiltinResource<Mesh>("Capsule.fbx");
            body.proxyOffset = new Vector3(0f, 0.6f, 0f);
            body.proxyScale = new Vector3(0.6f, 0.6f, 0.6f);
            var e = fire.gameObject.AddComponent<ThermalEmitter>();
            e.fire = fire; e.power = 45f; e.radius = 3.5f; e.coreTemperature = 650f;
        }

        public static ThermalCameraController AddThermalCamera(GameObject player, bool startEquipped)
        {
            var chest = player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "spine.003");
            var sensor = new GameObject("ThermalSensor").AddComponent<ThermalCameraRenderer>();
            sensor.transform.SetParent(player.transform, false);
            sensor.Configure(SurfaceMaterial(), new Vector2Int(256, 192));
            var device = CreateDevice(player.transform);
            var ctrl = player.AddComponent<ThermalCameraController>();
            ctrl.Configure(sensor, device, CreateScreen(device), DisplayMaterial(), chest, startEquipped);
            return ctrl;
        }

        static Transform CreateDevice(Transform player)
        {
            var device = SceneKit.Primitive(PrimitiveType.Cube, "ThermalCamera_Device", player, Vector3.zero, new Vector3(0.16f, 0.12f, 0.07f), MaterialKit.Mat("M_TIC_Housing", new Color(0.12f, 0.12f, 0.12f)), collider: false);
            device.AddComponent<ThermalIgnore>();
            device.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            return device.transform;
        }

        static Renderer CreateScreen(Transform device)
        {
            var sr = SceneKit.Primitive(PrimitiveType.Quad, "Screen", device, new Vector3(0f, 0.02f, -0.51f), new Vector3(0.85f, 0.8f, 1f), null, collider: false).GetComponent<Renderer>();
            sr.shadowCastingMode = ShadowCastingMode.Off;
            return sr;
        }
    }
}
