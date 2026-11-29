using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.EditorTools
{
    public static class PassShakeDemoBuilder
    {
        const string ScenePath = "Assets/Scenes/PassShakeDemo.unity";
        const string J = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";
        const string Vfx = "Assets/Assets/VFXPACK_FIRE_WALLCOEUR/Prefab/";
        const string BoxPrefab = Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab";
        const string ChairPrefab = Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab";
        const float HalfX = 18f, HalfZ = 7f, WallH = 3f;

        [MenuItem("Tools/Flame And Blame/Build PASS SHAKE Demo")]
        public static void Build()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildNoPrompt();
        }

        public static void BuildNoPrompt()
        {
            var scene = SceneKit.NewScene();
            Lighting();
            var level = new GameObject("Level").transform;
            BuildRoom(level);
            var controller = FirefighterAnimator.Build();
            var player = FirefighterFactory.CreatePlayer(new Vector3(-14f, 0.05f, 0f), 90f, controller);
            BuildZones(level, controller);
            SceneKit.Save(scene, ScenePath, player, "PassDemo");
        }

        static void BuildZones(Transform level, AnimatorController controller)
        {
            BuildPhysicsZone(level);
            BuildFireZone(level, controller);
            Labels(level);
        }

        static void Lighting()
        {
            var sun = Object.FindFirstObjectByType<Light>();
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            sun.intensity = 1.1f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
        }

        static void BuildPhysicsZone(Transform level)
        {
            var props = SceneKit.Group("Props_ZoneB", level);
            GrabbableProps(props);
            PropKit.Dyn(ChairPrefab, new Vector3(-3f, 0, -2.5f), 6f, props, yaw: 30);
            PropKit.Dyn(Lpi + "13_Lighting/SM_LPI_Light_Floor_01.prefab", new Vector3(-1.5f, 0, -3.2f), 5f, props);
            PropKit.Dyn(Lpi + "05_Tables/SM_LPI_Table_Side_01.prefab", new Vector3(0f, 0, -2.6f), 10f, props);
            PropKit.Dyn(Lpi + "06_Storage/SM_LPI_Storage_Bookcase_01.prefab", new Vector3(3.8f, 0, -5.9f), 35f, props);
            StackCrates(props, new Vector3(2f, 0.01f, -2.8f), 4);
        }

        static void GrabbableProps(Transform props)
        {
            PropKit.Grab(BoxPrefab, new Vector3(-3.5f, 0, 2.5f), 3f, props, "Box (3 kg)");
            PropKit.Grab(Lpi + "20_Utility/SM_LPI_Util_Bucket_01.prefab", new Vector3(-2.2f, 0, 2.8f), 2f, props, "Bucket (2 kg)");
            PropKit.Grab(Lpi + "20_Utility/SM_LPI_Util_Toolbox_01.prefab", new Vector3(-1f, 0, 2.6f), 6f, props, "Toolbox (6 kg)");
            HoseFactory.AddExtinguisherSpray(PropKit.Grab(Lpi + "20_Utility/SM_LPI_Util_Extinguisher_01.prefab", new Vector3(0.3f, 0, 2.9f), 8f, props, "Extinguisher (8 kg)"));
            PropKit.Grab(J + "Equipment/Canister.prefab", new Vector3(1.6f, 0, 2.7f), 16f, props, "Canister (16 kg)", 0.5f);
            PropKit.Grab(J + "Equipment/Axe.prefab", new Vector3(2.9f, 0.4f, 2.6f), 3f, props, "Axe (3 kg)", 0.9f, lying: true);
        }

        static void StackCrates(Transform parent, Vector3 basePos, int count)
        {
            float top = basePos.y;
            for (int i = 0; i < count; i++)
                top = SceneKit.GetBounds(PropKit.Dyn(Lpi + "20_Utility/SM_LPI_Util_Crate_01.prefab", new Vector3(basePos.x, top + 0.005f, basePos.z), 3f, parent)).max.y;
        }

        static void BuildFireZone(Transform level, AnimatorController controller)
        {
            var zoneC = SceneKit.Group("ZoneC", level);
            Fires(SceneKit.Group("Fires", zoneC));
            PropKit.Dyn(BoxPrefab, new Vector3(13.5f, 0, 1.8f), 3f, zoneC);
            PropKit.Dyn(BoxPrefab, new Vector3(13.8f, 0, -1.6f), 3f, zoneC, yaw: 20);
            PropKit.Dyn(ChairPrefab, new Vector3(12.5f, 0, -3.5f), 6f, zoneC, yaw: -60);
            HoseFactory.CreateHose(zoneC, new Vector3(7.2f, 0, -5.6f), new Vector3(8.6f, 0.15f, -4.6f));
            FirefighterFactory.CreateBuddy(new Vector3(10.5f, 0.05f, 3.2f), -120f, controller);
        }

        static void Fires(Transform fires)
        {
            FireFactory.AddFire(Vfx + "VFX_Fire.prefab", new Vector3(16f, 0, 4f), fires, 100f);
            FireFactory.AddFire(Vfx + "VFX_Fire.prefab", new Vector3(16.5f, 0, 0f), fires, 100f);
            FireFactory.AddFire(Vfx + "VFX_GroundFire_Circle.prefab", new Vector3(15.5f, 0, -4f), fires, 80f);
        }

        static void BuildRoom(Transform level)
        {
            Box("Floor", new Vector3(0, -0.1f, 0), new Vector3(HalfX * 2 + 0.6f, 0.2f, HalfZ * 2 + 0.6f), MaterialKit.Mat("M_Floor", new Color(0.55f, 0.53f, 0.5f)), level);
            ZoneMats(level);
            var wall = MaterialKit.Mat("M_Wall", new Color(0.82f, 0.78f, 0.7f));
            OuterWalls(level, wall);
            foreach (float x in new[] { -6f, 6f }) Divider(level, wall, x);
            Deco(SceneKit.Group("Deco", level));
        }

        static void Box(string n, Vector3 pos, Vector3 size, Material mat, Transform parent, bool collider = true) => SceneKit.Box(n, pos, size, mat, parent, collider);

        static void ZoneMats(Transform level)
        {
            var mats = new[] { MaterialKit.Mat("M_ZoneA", new Color(0.35f, 0.55f, 0.75f)), MaterialKit.Mat("M_ZoneB", new Color(0.55f, 0.7f, 0.4f)), MaterialKit.Mat("M_ZoneC", new Color(0.75f, 0.45f, 0.35f)) };
            for (int i = 0; i < 3; i++)
                Box($"ZoneMat_{(char)('A' + i)}", new Vector3(-12f + i * 12f, 0.005f, 0), new Vector3(11f, 0.01f, HalfZ * 2 - 1f), mats[i], level, collider: false);
        }

        static void OuterWalls(Transform level, Material wall)
        {
            Box("Wall_N", new Vector3(0, WallH / 2, HalfZ), new Vector3(HalfX * 2, WallH, 0.3f), wall, level);
            Box("Wall_S", new Vector3(0, WallH / 2, -HalfZ), new Vector3(HalfX * 2, WallH, 0.3f), wall, level);
            Box("Wall_W", new Vector3(-HalfX, WallH / 2, 0), new Vector3(0.3f, WallH, HalfZ * 2), wall, level);
            Box("Wall_E", new Vector3(HalfX, WallH / 2, 0), new Vector3(0.3f, WallH, HalfZ * 2), wall, level);
        }

        static void Divider(Transform level, Material wall, float x)
        {
            float seg = HalfZ - 1.5f;
            Box("Divider", new Vector3(x, WallH * 0.35f, 1.5f + seg / 2), new Vector3(0.3f, WallH * 0.7f, seg), wall, level);
            Box("Divider", new Vector3(x, WallH * 0.35f, -1.5f - seg / 2), new Vector3(0.3f, WallH * 0.7f, seg), wall, level);
        }

        static void Deco(Transform deco)
        {
            SceneKit.Place(Lpi + "20_Utility/SM_LPI_Util_ShelfRack_01.prefab", new Vector3(-16.8f, 0, 5.8f), 90, deco);
            SceneKit.Place(Lpi + "20_Utility/SM_LPI_Util_Workbench_01.prefab", new Vector3(-10f, 0, 6.2f), 180, deco);
            SceneKit.Place(Lpi + "15_Plants/SM_LPI_Plant_Monstera_01.prefab", new Vector3(-7f, 0, -6.2f), 0, deco);
            SceneKit.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_01.prefab", new Vector3(11f, 0, 6.1f), 180, deco);
            SceneKit.Place(Lpi + "05_Tables/SM_LPI_Table_Coffee_01.prefab", new Vector3(11f, 0, 4.7f), 0, deco);
            SceneKit.Place(Lpi + "16_Textiles/SM_LPI_Text_RugRect_01.prefab", new Vector3(12f, 0.01f, 0f), 90, deco);
        }

        static void Labels(Transform level)
        {
            SceneKit.Label("ZONE A · BASIC TRAINING\nT = trigger PASS   Q / E = shake (alternate!)", new Vector3(-12f, 2.4f, 6.7f), level);
            SceneKit.Label("ZONE B · PHYSICS\nF = grab · shake while holding · bump the crates", new Vector3(0f, 2.4f, 6.7f), level);
            SceneKit.Label("ZONE C · FIREFIGHTING CHAOS\nGrab the nozzle (F), hold LMB to spray.\nYour buddy's PASS is beeping: F on him + Q/E", new Vector3(12f, 2.6f, -6.7f), level, 180f);
        }
    }
}
