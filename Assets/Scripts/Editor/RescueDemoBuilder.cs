using System.Linq;
using FlameAndBlame.Core;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.EditorTools
{
    public static class RescueDemoBuilder
    {
        const string ScenePath = "Assets/Scenes/RescueDemo.unity";
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";
        const string J = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        const string BoxPrefab = Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab";
        const float H = 3f, ZHalf = 4f;

        [MenuItem("Tools/Flame And Blame/Build Rescue Demo")]
        public static void Build()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildNoPrompt();
        }

        public static void BuildNoPrompt()
        {
            var scene = SceneKit.NewScene();
            Lighting();
            var ctrl = FirefighterAnimator.Build();
            var level = new GameObject("Building").transform;
            var openAB = BuildShell(level);
            Furnish(level, ctrl, openAB);
            var player = FirefighterFactory.CreatePlayer(new Vector3(-9f, 0.05f, -2.5f), 90f, ctrl);
            Finish(level, player);
            SceneKit.Save(scene, ScenePath, player, "RescueDemo");
        }

        static void Lighting()
        {
            Object.FindFirstObjectByType<Light>().transform.rotation = Quaternion.Euler(50f, -40f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.46f);
        }

        static SmokeOpening BuildShell(Transform level)
        {
            SceneKit.Box("Ground", new Vector3(0f, -0.15f, 0f), new Vector3(60f, 0.3f, 40f), MaterialKit.Mat("M_Grass", new Color(0.36f, 0.5f, 0.28f)), level);
            SceneKit.Box("Floor", new Vector3(5f, -0.05f, 0f), new Vector3(22.4f, 0.1f, ZHalf * 2 + 0.4f), MaterialKit.Mat("M_Floor", new Color(0.5f, 0.48f, 0.46f)), level);
            Walls(level, MaterialKit.Mat("M_Wall", new Color(0.8f, 0.76f, 0.68f)));
            new GameObject("SmokeSimulation").AddComponent<SmokeSimulation>();
            return Connect(level, Rooms(level), Openables(level));
        }

        static void Walls(Transform level, Material wall)
        {
            WallX(level, wall, -6f, 0f, 1.3f);
            WallX(level, wall, 0f, 1.5f, 1.3f);
            WallX(level, wall, 8f, -1.5f, 1.3f);
            WallX(level, wall, 16f, 99f, 0f);
            WallZ(level, wall, ZHalf, -6f, 16f, 12f, 1.6f);
            WallZ(level, wall, -ZHalf, -6f, 16f, 4f, 1.6f);
        }

        static InteractiveDoor[] Openables(Transform level) => new[]
        {
            DoorKit.Door(level, "FrontDoor", new Vector3(-6f, 0f, -0.6f), 0f, startOpen: false),
            DoorKit.Door(level, "Door_A_B", new Vector3(0f, 0f, 0.9f), 0f, startOpen: false),
            DoorKit.Door(level, "Door_B_C", new Vector3(8f, 0f, -2.1f), 0f, startOpen: false),
            DoorKit.Window(level, "Window_C_North", new Vector3(12f, 1.5f, ZHalf)),
            DoorKit.Window(level, "Window_B_South", new Vector3(4f, 1.5f, -ZHalf)),
        };

        static SmokeRoom[] Rooms(Transform level)
        {
            var mat = SmokeKit.Material();
            return new[]
            {
                SmokeKit.Room(level, "Room_A_Entrance", new Vector3(-3f, H / 2, 0f), new Vector3(6f, H, 8f), 0f, mat),
                SmokeKit.Room(level, "Room_B_Search", new Vector3(4f, H / 2, 0f), new Vector3(8f, H, 8f), 1.1f, mat),
                SmokeKit.Room(level, "Room_C_Fire", new Vector3(12f, H / 2, 0f), new Vector3(8f, H, 8f), 0.8f, mat),
            };
        }

        static SmokeOpening Connect(Transform level, SmokeRoom[] r, InteractiveDoor[] o)
        {
            SmokeKit.Opening(level, "Open_Front", r[0], null, new Vector3(-6f, 1.1f, 0f), 2.6f, o[0]);
            var ab = SmokeKit.Opening(level, "Open_A_B", r[0], r[1], new Vector3(0f, 1.1f, 1.5f), 2.6f, o[1]);
            SmokeKit.Opening(level, "Open_B_C", r[1], r[2], new Vector3(8f, 1.1f, -1.5f), 2.6f, o[2]);
            SmokeKit.Opening(level, "Open_WinC", r[2], null, new Vector3(12f, 1.5f, ZHalf), 1.6f, o[3]);
            SmokeKit.Opening(level, "Open_WinB", r[1], null, new Vector3(4f, 1.5f, -ZHalf), 1.6f, o[4]);
            return ab;
        }

        static void Furnish(Transform level, AnimatorController ctrl, SmokeOpening openAB)
        {
            RoomA(SceneKit.Group("RoomA", level), openAB);
            RoomB(SceneKit.Group("RoomB", level), ctrl);
            RoomC(SceneKit.Group("RoomC", level), ctrl);
            CreateZone(level);
        }

        static void RoomA(Transform a, SmokeOpening openAB)
        {
            HoseFactory.AddExtinguisherSpray(PropKit.Grab(Lpi + "20_Utility/SM_LPI_Util_Extinguisher_01.prefab", new Vector3(-5.2f, 0.01f, -3.3f), 8f, a, "Extinguisher"));
            HoseFactory.CreateHose(a, new Vector3(-8f, 0f, -2.5f), new Vector3(-4.8f, 0.15f, -2.2f));
            SmokeKit.Fan(a, "PPV_Fan", new Vector3(-1.6f, 0f, 1.5f), 90f, openAB);
            SceneKit.Place(Lpi + "20_Utility/SM_LPI_Util_ShelfRack_01.prefab", new Vector3(-5.4f, 0f, 3.2f), 90f, a);
            SmokeKit.Machine(a, "SmokeMachine (training)", new Vector3(-0.6f, 0f, -3.4f), 5f, false);
        }

        static void RoomB(Transform b, AnimatorController ctrl)
        {
            ThermalProps.Heater(b, new Vector3(5.5f, 0f, 3.75f), 180f, 60f, 6f, 1.8f);
            var civilian = PersonFactory.Person(b, "Civilian", new Vector3(2.0f, 0f, -2.6f), 30f, ctrl, true, 34f, 34f, RescueTarget.Kind.Civilian, "CIVILIAN");
            var mannequin = PersonFactory.Person(b, "Mannequin", new Vector3(5.6f, 0f, 2.7f), 200f, null, false, 33f, -273f, RescueTarget.Kind.Mannequin, "MANNEQUIN");
            Clutter(b);
            GlassPartition(b);
            Shuffle(b, civilian.transform, mannequin.transform);
        }

        static void Clutter(Transform b)
        {
            var teddy = PropKit.Grab(Lpi + "18_Kids/SM_LPI_Kids_Teddy_01.prefab", new Vector3(4.7f, 0.01f, 3.4f), 0.6f, b, "Teddy");
            ThermalSetup.AddBody(teddy, ThermalSetup.Fabric, 36f);
            var rt = teddy.AddComponent<RescueTarget>(); rt.kind = RescueTarget.Kind.Toy; rt.deliveryName = "TEDDY BEAR";
            ThermalSetup.AddBody(PropKit.Grab(Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab", new Vector3(6.6f, 0.01f, 2.9f), 6f, b, "Chair"), ThermalSetup.Fabric, 35f);
            PropKit.Dyn(BoxPrefab, new Vector3(1.2f, 0.01f, 2.8f), 3f, b);
            PropKit.Dyn(BoxPrefab, new Vector3(3.2f, 0.01f, 0.4f), 3f, b, yaw: 30f);
            SceneKit.Place(Lpi + "06_Storage/SM_LPI_Storage_Bookcase_02.prefab", new Vector3(7.6f, 0f, -2.5f), -90f, b);
            SceneKit.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_01.prefab", new Vector3(2.2f, 0f, -0.9f), 0f, b);
        }

        static void GlassPartition(Transform b)
        {
            var glass = SceneKit.Box("GlassPartition", new Vector3(4.2f, 1.15f, 0.9f), new Vector3(2.4f, 2.3f, 0.06f), MaterialKit.Glass(), b);
            glass.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            ThermalProps.Reflector(glass, ThermalSetup.Glass, Vector3.back);
        }

        static void Shuffle(Transform b, Transform civilian, Transform mannequin)
        {
            var shuffle = SceneKit.Group("SeededPlacement", b).gameObject.AddComponent<SeededPlacement>();
            shuffle.objects = new[] { civilian, mannequin };
            shuffle.points = new[] { new Vector3(2.0f, 0.01f, -2.6f), new Vector3(5.6f, 0.01f, 2.7f), new Vector3(6.8f, 0.01f, -0.5f), new Vector3(1.0f, 0.01f, 3.0f) }
                .Select(p => SceneKit.Pivot("SpawnPoint", b, p, Quaternion.identity)).ToArray();
        }

        static void RoomC(Transform c, AnimatorController ctrl)
        {
            FireFactory.AddFire(FireFactory.Vfx + "VFX_Fire.prefab", new Vector3(14.2f, 0f, 2.4f), SceneKit.Group("Fires", c), 140f);
            ThermalSetup.AddBody(PropKit.Grab(J + "Equipment/Canister.prefab", new Vector3(10.5f, 0.01f, 2.6f), 10f, c, "Canister", 0.5f), ThermalSetup.Storage, 90f);
            ThermalSetup.AddBody(PropKit.Grab(Lpi + "10_Kitchenware/SM_LPI_Ware_Saucepan_01.prefab", new Vector3(13.2f, 0.01f, 1.4f), 2f, c, "Saucepan"), ThermalSetup.PaintedMetal, 180f);
            SceneKit.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_02.prefab", new Vector3(14.5f, 0f, -3.2f), 0f, c);
            FirefighterFactory.CreateBuddy(new Vector3(10.5f, 0.05f, -2.4f), 60f, ctrl);
        }

        static void CreateZone(Transform level) => RescueZoneFactory.Create(level, new Vector3(-11f, 0.02f, 0f), 4f);

        static void Finish(Transform level, GameObject player)
        {
            ThermalSetup.Apply();
            foreach (var fire in Object.FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!fire.GetComponent<SmokeEmitter>()) fire.gameObject.AddComponent<SmokeEmitter>().rate = 7f;
            SmokeKit.SetupPlayerSmoke(player);
            SceneKit.Label("RESCUE ZONE", new Vector3(-11f, 2.2f, 2.2f), level);
            SceneKit.Label("A · ENTRANCE\nC thermal cam · RMB look · F grab · G doors/fan/windows\nPASS: T  Q/E shake", new Vector3(-3f, 2.5f, 3.8f), level);
        }

        static void WallX(Transform parent, Material m, float x, float gapCenter, float gapW)
        {
            float z0 = -ZHalf, z1 = ZHalf, g0 = gapCenter - gapW / 2f, g1 = gapCenter + gapW / 2f;
            if (gapW <= 0f || g0 > z1) { SceneKit.Box("Wall", new Vector3(x, H / 2, 0f), new Vector3(0.25f, H, ZHalf * 2), m, parent); return; }
            SceneKit.Box("Wall", new Vector3(x, H / 2, (z0 + g0) / 2f), new Vector3(0.25f, H, g0 - z0), m, parent);
            SceneKit.Box("Wall", new Vector3(x, H / 2, (g1 + z1) / 2f), new Vector3(0.25f, H, z1 - g1), m, parent);
            SceneKit.Box("Lintel", new Vector3(x, (2.2f + H) / 2f, gapCenter), new Vector3(0.25f, H - 2.2f, gapW), m, parent);
        }

        static void WallZ(Transform parent, Material m, float z, float x0, float x1, float windowX, float windowW)
        {
            float w0 = windowX - windowW / 2f, w1 = windowX + windowW / 2f;
            SceneKit.Box("Wall", new Vector3((x0 + w0) / 2f, H / 2, z), new Vector3(w0 - x0, H, 0.25f), m, parent);
            SceneKit.Box("Wall", new Vector3((w1 + x1) / 2f, H / 2, z), new Vector3(x1 - w1, H, 0.25f), m, parent);
            SceneKit.Box("Sill", new Vector3(windowX, 0.5f, z), new Vector3(windowW, 1.0f, 0.25f), m, parent);
            SceneKit.Box("Head", new Vector3(windowX, 2.5f, z), new Vector3(windowW, 1.0f, 0.25f), m, parent);
        }
    }
}
