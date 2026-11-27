using System.Linq;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Adds the thermal layer to an already built scene, generically:
    /// fires (FireSource) → emitter + hot core, firefighters (PassController) → warm bodies,
    /// sprayers (HoseNozzle) → cooling sources, local player (PassInputAdapter) → handheld thermal camera.
    /// Also creates the shared assets (profiles, materials) on first use.
    /// </summary>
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
        public static ThermalMaterialProfile Storage => Profile("DenseStorage", 0.95f, 4f, 0.03f);          // crates/canisters keep heat
        public static ThermalMaterialProfile PaintedMetal => Profile("PaintedMetal", 0.9f, 2f, 0.05f);      // radiator
        public static ThermalMaterialProfile PolishedMetal => Profile("PolishedMetal", 0.12f, 2f, 0.05f, reflectivity: 0.85f);
        public static ThermalMaterialProfile Glass => Profile("Glass", 0.45f, 1.5f, 0.04f, reflectivity: 0.55f);
        public static ThermalMaterialProfile Insulation => Profile("Insulation", 0.95f, 3f, 0.02f, conductivity: 0.35f);
        public static ThermalMaterialProfile Wall => Profile("Wall", 0.95f, 4f, 0.015f, conductivity: 0.3f);
        public static ThermalMaterialProfile Gear => Profile("TurnoutGear", 0.95f, 1.2f, 0.15f, wetBonus: 1.5f, waterCooling: 25f);
        public static ThermalMaterialProfile Fabric => Profile("Fabric", 0.95f, 1.2f, 0.05f);
        public static ThermalMaterialProfile FireCore => Profile("FireCore", 1f, 3f, 0.02f, waterCooling: 30f);

        static Material SurfaceMaterial()
        {
            System.IO.Directory.CreateDirectory(Dir);
            const string path = Dir + "M_ThermalSurface.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("Hidden/FlameAndBlame/ThermalSurface")); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        static Material DisplayMaterial()
        {
            const string path = Dir + "M_ThermalDisplay.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) { m = new Material(Shader.Find("FlameAndBlame/ThermalDisplay")); AssetDatabase.CreateAsset(m, path); }
            return m;
        }

        static Material SteamMaterial()
        {
            const string path = Dir + "M_Steam.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.5f));
                m.SetFloat("_Surface", 1f); // transparent
                m.renderQueue = 3000;
                AssetDatabase.CreateAsset(m, path);
            }
            return m;
        }

        /// Generic hook-up of everything thermal in the open scene.
        public static void Apply(float ambient = 20f)
        {
            if (!Object.FindFirstObjectByType<ThermalSimulation>())
            {
                var sim = new GameObject("ThermalSimulation").AddComponent<ThermalSimulation>();
                sim.Configure(SteamMaterial());
                var so = new SerializedObject(sim);
                so.FindProperty("ambientTemperature").floatValue = ambient;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (var fire in Object.FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                AddFireThermal(fire);

            foreach (var pass in Object.FindObjectsByType<PassController>(FindObjectsSortMode.None))
                if (!pass.GetComponent<ThermalBody>()) AddBody(pass.gameObject, Gear, 31f, internalTemp: 31f);

            foreach (var nozzle in Object.FindObjectsByType<HoseNozzle>(FindObjectsSortMode.None))
            {
                if (nozzle.GetComponent<ThermalCoolingSource>()) continue;
                var muzzle = nozzle.transform.Find("Muzzle");
                bool hose = nozzle.name.Contains("Hose");
                nozzle.gameObject.AddComponent<ThermalCoolingSource>().Configure(muzzle, hose ? 9f : 5.5f, hose ? 1.5f : 0.9f);
                if (!nozzle.GetComponent<ThermalBody>()) AddBody(nozzle.gameObject, Default, ambient);
            }

            foreach (var input in Object.FindObjectsByType<PassInputAdapter>(FindObjectsSortMode.None))
                if (!input.GetComponent<ThermalCameraController>()) AddThermalCamera(input.gameObject, startEquipped: true);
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

        public static void AddFireThermal(FireSource fire)
        {
            var go = fire.gameObject;
            if (go.GetComponent<ThermalEmitter>()) return;
            var body = AddBody(go, FireCore, 400f);
            body.renderers = new Renderer[0]; // flames are particles; the thermal core is the proxy
            body.autoCollectRenderers = false;
            body.proxyMesh = Resources.GetBuiltinResource<Mesh>("Capsule.fbx");
            body.proxyOffset = new Vector3(0f, 0.6f, 0f);
            body.proxyScale = new Vector3(0.6f, 0.6f, 0.6f);
            var e = go.AddComponent<ThermalEmitter>();
            e.fire = fire;
            e.power = 45f;
            e.radius = 3.5f;
            e.coreTemperature = 650f;
        }

        /// Handheld TIC: sensor + placeholder device with a live screen, held at the chest.
        public static ThermalCameraController AddThermalCamera(GameObject player, bool startEquipped)
        {
            var chest = player.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "spine.003");

            var sensorGo = new GameObject("ThermalSensor");
            sensorGo.transform.SetParent(player.transform, false);
            var sensor = sensorGo.AddComponent<ThermalCameraRenderer>();
            sensor.Configure(SurfaceMaterial(), new Vector2Int(256, 192));

            var device = GameObject.CreatePrimitive(PrimitiveType.Cube);
            device.name = "ThermalCamera_Device";
            Object.DestroyImmediate(device.GetComponent<Collider>());
            device.transform.SetParent(player.transform, false);
            device.AddComponent<ThermalIgnore>();
            var body = device.transform;
            var housing = device.GetComponent<Renderer>();
            housing.sharedMaterial = PassShakeDemoBuilder.Mat("M_TIC_Housing", new Color(0.12f, 0.12f, 0.12f));
            housing.shadowCastingMode = ShadowCastingMode.Off;
            device.transform.localScale = new Vector3(0.16f, 0.12f, 0.07f);

            var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "Screen";
            Object.DestroyImmediate(screen.GetComponent<Collider>());
            screen.transform.SetParent(body, false);
            screen.transform.localPosition = new Vector3(0f, 0.02f, -0.51f);  // back face, towards the user/camera
            screen.transform.localRotation = Quaternion.identity;               // quad faces -Z = towards the holder
            screen.transform.localScale = new Vector3(0.85f, 0.8f, 1f);
            var sr = screen.GetComponent<Renderer>();
            sr.shadowCastingMode = ShadowCastingMode.Off;

            var ctrl = player.AddComponent<ThermalCameraController>();
            ctrl.Configure(sensor, body, sr, DisplayMaterial(), chest, startEquipped);
            return ctrl;
        }
    }
}
