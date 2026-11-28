using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.EditorTools
{
    public static class ThermalDemoBuilder
    {
        const string ScenePath = "Assets/Scenes/ThermalDemo.unity";
        const string Lpi = ThermalProps.Lpi;
        const string J = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        const string Crate = Lpi + "20_Utility/SM_LPI_Util_Crate_01.prefab";
        const float HalfX = 18f, HalfZ = 7f, WallH = 3f;

        [MenuItem("Tools/Flame And Blame/Build Thermal Camera Demo")]
        public static void Build()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildNoPrompt();
        }

        public static void BuildNoPrompt()
        {
            var scene = SceneKit.NewScene();
            Lighting();
            var level = new GameObject("Level").transform;
            var controller = FirefighterAnimator.Build();
            BuildShell(level, MaterialKit.Mat("M_Wall", new Color(0.82f, 0.78f, 0.7f)));
            var player = FirefighterFactory.CreatePlayer(new Vector3(-15f, 0.05f, -3f), 90f, controller);
            BuildAreas(level, controller);
            ThermalSetup.Apply();
            SceneKit.Save(scene, ScenePath, player, "ThermalDemo");
        }

        static void Lighting()
        {
            var sun = Object.FindFirstObjectByType<Light>();
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            sun.intensity = 0.9f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.4f, 0.45f);
        }

        static void BuildAreas(Transform level, AnimatorController controller)
        {
            BuildAreaA(SceneKit.Group("Area_A_Basics", level));
            BuildAreaB(SceneKit.Group("Area_B_Smoke", level), controller);
            BuildAreaC(SceneKit.Group("Area_C_Chaos", level), controller);
            Labels(level);
        }

        static void BuildShell(Transform level, Material wall)
        {
            SceneKit.Box("Floor", new Vector3(0, -0.1f, 1f), new Vector3(HalfX * 2 + 0.6f, 0.2f, HalfZ * 2 + 4f), MaterialKit.Mat("M_Floor", new Color(0.55f, 0.53f, 0.5f)), level);
            SceneKit.Box("Wall_S", new Vector3(0, WallH / 2, -HalfZ), new Vector3(HalfX * 2, WallH, 0.3f), wall, level);
            SceneKit.Box("Wall_W", new Vector3(-HalfX, WallH / 2, 0), new Vector3(0.3f, WallH, HalfZ * 2), wall, level);
            SceneKit.Box("Wall_E", new Vector3(HalfX, WallH / 2, 0), new Vector3(0.3f, WallH, HalfZ * 2), wall, level);
            SceneKit.Box("Wall_N_West", new Vector3((-HalfX - 1f) / 2f, WallH / 2, HalfZ), new Vector3(HalfX - 1f, WallH, 0.3f), wall, level);
            SceneKit.Box("Wall_N_East", new Vector3((HalfX + 3f) / 2f, WallH / 2, HalfZ), new Vector3(HalfX - 3f, WallH, 0.3f), wall, level);
            ThermalProps.PanelGrid(level, "HeatedWall_Panels", new Vector3(-0.5f, 0.5f, HalfZ), 0.3f, wall);
            foreach (float x in new[] { -6f, 6f }) Divider(level, wall, x);
            Closet(SceneKit.Group("Closet", level), wall);
        }

        static void Divider(Transform level, Material wall, float x)
        {
            float seg = HalfZ - 1.5f;
            SceneKit.Box("Divider", new Vector3(x, WallH / 2, 1.5f + seg / 2), new Vector3(0.3f, WallH, seg), wall, level);
            SceneKit.Box("Divider", new Vector3(x, WallH / 2, -1.5f - seg / 2), new Vector3(0.3f, WallH, seg), wall, level);
        }

        static void Closet(Transform closet, Material wall)
        {
            SceneKit.Box("Closet_W", new Vector3(-1.2f, WallH / 2, 8.5f), new Vector3(0.3f, WallH, 3f), wall, closet);
            SceneKit.Box("Closet_E", new Vector3(3.2f, WallH / 2, 8.5f), new Vector3(0.3f, WallH, 3f), wall, closet);
            SceneKit.Box("Closet_N", new Vector3(1f, WallH / 2, 10f), new Vector3(4.6f, WallH, 0.3f), wall, closet);
            SceneKit.Box("Closet_Roof", new Vector3(1f, WallH + 0.1f, 8.5f), new Vector3(4.6f, 0.2f, 3.2f), wall, closet);
            FireFactory.AddFire(FireFactory.Vfx + "VFX_Fire.prefab", new Vector3(1.3f, 0f, 8.1f), closet, 400f);
        }

        static void BuildAreaA(Transform a)
        {
            ThermalSetup.AddBody(PropKit.Grab(Crate, new Vector3(-12f, 0.01f, 3f), 4f, a, "Crate"), ThermalSetup.Storage, 75f);
            ThermalSetup.AddBody(PropKit.Grab(Crate, new Vector3(-10.5f, 0.01f, 3f), 4f, a, "Crate "), ThermalSetup.Storage, 20f);
            var oven = ThermalProps.Item("09_Appliances/SM_LPI_Appl_Oven_01.prefab", a, new Vector3(-8f, 0f, 6.3f), 180f, null, ThermalSetup.PaintedMetal, 160f);
            ThermalProps.Emit(oven, 25f, 1.6f, 170f);
            HoseFactory.AddExtinguisherSpray(PropKit.Grab(Lpi + "20_Utility/SM_LPI_Util_Extinguisher_01.prefab", new Vector3(-13.5f, 0.01f, -5.5f), 8f, a, "Extinguisher"));
            SceneKit.Place(Lpi + "20_Utility/SM_LPI_Util_ShelfRack_01.prefab", new Vector3(-16.8f, 0f, 5.8f), 90f, a);
        }

        static void BuildAreaB(Transform b, AnimatorController controller)
        {
            var person = FirefighterFactory.Puppet(b, "Person", new Vector3(3.6f, 0f, 5.2f), 200f, controller, "FirefighterBrown", 1.75f);
            ThermalSetup.AddBody(person, ThermalSetup.Gear, 33f, internalTemp: 33f);
            ThermalProps.Heater(b, new Vector3(-4.5f, 0f, 6.7f), 180f, 55f);
            ThermalProps.Reflector(SceneKit.Box("GlassPanel", new Vector3(-2.5f, 1.15f, -3.6f), new Vector3(2.4f, 2.3f, 0.06f), MaterialKit.Glass(), b), ThermalSetup.Glass, Vector3.forward);
            Furniture(b);
            var smoke = SceneKit.Group("Smoke", b);
            for (int i = 0; i < 6; i++)
                SceneKit.Place(FireFactory.Vfx + (i % 3 == 0 ? "VFX_BlackSmoke.prefab" : "VFX_Smoke.prefab"), new Vector3(-4.5f + i % 3 * 4f, 0.6f + i / 3 * 0.8f, -2.5f + i / 3 * 5f), 0f, smoke);
        }

        static void Furniture(Transform b)
        {
            SceneKit.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_01.prefab", new Vector3(3.4f, 0f, 3.9f), 0f, b);
            SceneKit.Place(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(-2.5f, 0f, -5.4f), 0f, b);
            SceneKit.Place(Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab", new Vector3(0.5f, 0f, -1.8f), 40f, b);
            SceneKit.Place(Lpi + "05_Tables/SM_LPI_Table_Side_01.prefab", new Vector3(-0.8f, 0f, 2.5f), 0f, b);
            SceneKit.Place(Lpi + "06_Storage/SM_LPI_Storage_Bookcase_02.prefab", new Vector3(5.2f, 0f, -5f), -90f, b);
        }

        static void BuildAreaC(Transform c, AnimatorController controller)
        {
            FirefighterFactory.CreateBuddy(new Vector3(10f, 0.05f, 3.5f), -120f, controller);
            HoseFactory.CreateHose(c, new Vector3(7.2f, 0f, -5.6f), new Vector3(8.6f, 0.15f, -4.6f));
            var fires = SceneKit.Group("Fires", c);
            FireFactory.AddFire(FireFactory.Vfx + "VFX_Fire.prefab", new Vector3(16f, 0f, 3.6f), fires, 100f);
            IgnitingSofa(c, fires);
            ThermalSetup.AddBody(PropKit.Grab(J + "Equipment/Canister.prefab", new Vector3(12f, 0.01f, -3f), 10f, c, "Canister", 0.5f), ThermalSetup.Storage, 95f);
            var mirror = SceneKit.Box("PolishedMetalPanel", new Vector3(HalfX - 0.2f, 1.2f, -2.5f), new Vector3(2.4f, 2.2f, 0.05f), MaterialKit.Mat("M_PolishedMetal", new Color(0.75f, 0.77f, 0.8f)), c);
            mirror.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            ThermalProps.Reflector(mirror, ThermalSetup.PolishedMetal, Vector3.forward);
        }

        static void IgnitingSofa(Transform c, Transform fires)
        {
            var sofa = SceneKit.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_02.prefab", new Vector3(13.4f, 0f, 5.9f), 180f, c);
            var body = ThermalSetup.AddBody(sofa, ThermalSetup.Fabric, 20f);
            body.ignitionTemperature = 110f;
            FireFactory.AddFire(FireFactory.Vfx + "VFX_Fire.prefab", sofa.transform.position + Vector3.up * 0.3f, fires, 80f);
            var fire = fires.GetChild(fires.childCount - 1).gameObject;
            fire.name = "Fire_Sofa (ignites)";
            fire.SetActive(false);
            body.fireOnIgnite = fire;
        }

        static void Labels(Transform level)
        {
            SceneKit.Label("A · THERMAL BASICS\nC = thermal camera · RMB raise · X palette · wheel range\nTwo identical crates. Oven heats, extinguisher cools.", new Vector3(-12f, 2.4f, 6.8f), level);
            SceneKit.Label("B · SEARCH THROUGH SMOKE\nWhat is warm in here? Check before you trust it.", new Vector3(-3.5f, 2.6f, -6.8f), level, 180f);
            SceneKit.Label("C · COOPERATIVE CHAOS\nHose (F + LMB) · hot canister · buddy · polished metal", new Vector3(12f, 2.4f, 6.8f), level);
        }
    }
}
