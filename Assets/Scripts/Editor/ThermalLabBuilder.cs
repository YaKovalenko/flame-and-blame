using FlameAndBlame.Gameplay;
using FlameAndBlame.Player;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.EditorTools
{
    public static class ThermalLabBuilder
    {
        public const string ScenePath = "Assets/Scenes/ThermalLab.unity";
        const string Lpi = ThermalProps.Lpi;
        const string J = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        const string Fire = FireFactory.Vfx + "VFX_Fire.prefab";
        const float X0 = -25f, X1 = 25f, Z = 8f, H = 3f, Gap = 1.3f;
        static readonly float[] Dividers = { -15f, -5f, 5f, 15f };

        class CalibRefs
        {
            public ThermalSelfTest test;
            public Transform view, wallPoint, glassPoint;
            public ThermalBody red, blue, hot, cold, matte, metal, hidden, glassed, movable;
        }

        struct SmokeRefs { public Transform hose, searchPoint, smokeA, smokeB; }

        [MenuItem("Tools/Flame And Blame/Build Thermal Lab")]
        public static void Build()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildNoPrompt();
        }

        public static void BuildNoPrompt()
        {
            var scene = SceneKit.NewScene();
            var sun = Lighting();
            var ctrl = FirefighterAnimator.Build();
            var lvl = new GameObject("ThermalLab").transform;
            BuildShell(lvl, ThermalProps.LabWall);
            new GameObject("SmokeSimulation").AddComponent<SmokeSimulation>();
            var player = FirefighterFactory.CreatePlayer(new Vector3(-20f, 0.05f, -5.5f), 0f, ctrl);
            BuildZones(lvl, ctrl, sun, player);
            SceneKit.Save(scene, ScenePath, player, "ThermalLab");
        }

        static Light Lighting()
        {
            var sun = Object.FindFirstObjectByType<Light>();
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.intensity = 1f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
            return sun;
        }

        static void BuildZones(Transform lvl, AnimatorController ctrl, Light sun, GameObject player)
        {
            var a = BuildCalibration(SceneKit.Group("Zone_A_Calibration", lvl));
            var b = BuildSmokeRoom(SceneKit.Group("Zone_B_SmokeSearch", lvl), ctrl);
            BuildReflections(SceneKit.Group("Zone_C_Reflections", lvl), ctrl);
            BuildHiddenFire(SceneKit.Group("Zone_D_HiddenFire", lvl), ThermalProps.LabWall);
            BuildRangeTest(SceneKit.Group("Zone_E_RangeTest", lvl), ctrl, ThermalProps.LabWall);
            Wire(lvl, player, a, b, sun);
        }

        static void Wire(Transform lvl, GameObject player, CalibRefs a, SmokeRefs b, Light sun)
        {
            ThermalSetup.Apply();
            SmokeKit.SetupPlayerSmoke(player);
            var zone = RescueZoneFactory.Create(lvl, new Vector3(-23f, 0.02f, -6f), 3f);
            SceneKit.Label("RESCUE ZONE", new Vector3(-23f, 2.2f, -4.4f), lvl);
            DemoPolish.Apply(player, zone, b.hose, b.searchPoint, "THERMAL LAB");
            new GameObject("ThermalLabGuide").AddComponent<ThermalLabGuide>().Configure(player.transform, Zones(), zone);
            a.test.Configure(ThermalSetup.SurfaceMaterial(), a.view, a.red, a.blue, a.hot, a.cold, a.matte, a.metal, a.hidden, a.glassed, a.movable,
                a.wallPoint, a.glassPoint, sun, b.smokeA, b.smokeB);
        }

        static ThermalLabGuide.Zone[] Zones() => new[]
        {
            new ThermalLabGuide.Zone { xMin = -99, xMax = -15, title = "CALIBRATION", key = "RMB",
                text = "Red & blue box are both 25 °C – same in thermal. Gray boxes: 80 °C vs 5 °C. Matte vs polished metal: both 40 °C. Heat behind wall/glass stays hidden. F8 = self-test." },
            new ThermalLabGuide.Zone { xMin = -15, xMax = -5, title = "SMOKE SEARCH", key = "RMB",
                text = "Find the person in the smoke and carry them to the green zone. Not everything warm is human. Water (hose/extinguisher) cools – careful with your clues." },
            new ThermalLabGuide.Zone { xMin = -5, xMax = 5, title = "REFLECTIONS", key = "RMB",
                text = "Glass and polished metal are opaque to LWIR – but they reflect heat. Someone behind the glass door? Move and watch the silhouette move." },
            new ThermalLabGuide.Zone { xMin = 5, xMax = 15, title = "HIDDEN FIRE", key = "G",
                text = "A warm patch on the wall = heat behind it. Find the access door (G), put the fire out, watch the wall cool down." },
            new ThermalLabGuide.Zone { xMin = 15, xMax = 99, title = "RANGE TEST", key = "WHEEL",
                text = "Look at the dummy, then open the furnace (G). AUTO range stretches – cool objects lose contrast. Wheel → MANUAL, [ ] and - = to set the window." },
        };

        static void BuildShell(Transform lvl, Material wall)
        {
            SceneKit.Box("Floor", new Vector3(0f, -0.1f, 0f), new Vector3(X1 - X0 + 0.6f, 0.2f, Z * 2 + 0.6f), MaterialKit.Mat("M_LabFloor", new Color(0.42f, 0.42f, 0.44f)), lvl);
            SceneKit.Box("Wall_N", new Vector3(0f, H / 2, Z), new Vector3(X1 - X0, H, 0.3f), wall, lvl);
            SceneKit.Box("Wall_S", new Vector3(0f, H / 2, -Z), new Vector3(X1 - X0, H, 0.3f), wall, lvl);
            SceneKit.Box("Wall_W", new Vector3(X0, H / 2, 0f), new Vector3(0.3f, H, Z * 2), wall, lvl);
            SceneKit.Box("Wall_E", new Vector3(X1, H / 2, 0f), new Vector3(0.3f, H, Z * 2), wall, lvl);
            foreach (float x in Dividers) Divider(lvl, wall, x);
            SceneKit.Box("Ceiling_B", new Vector3(-10f, H + 0.1f, 0f), new Vector3(10f, 0.2f, Z * 2), wall, lvl);
        }

        static void Divider(Transform lvl, Material wall, float x)
        {
            float seg = Z - Gap / 2f;
            SceneKit.Box("Divider", new Vector3(x, H / 2, Gap / 2f + seg / 2f), new Vector3(0.3f, H, seg), wall, lvl);
            SceneKit.Box("Divider", new Vector3(x, H / 2, -Gap / 2f - seg / 2f), new Vector3(0.3f, H, seg), wall, lvl);
            SceneKit.Box("Lintel", new Vector3(x, (2.2f + H) / 2f, 0f), new Vector3(0.3f, H - 2.2f, Gap), wall, lvl);
        }

        static CalibRefs BuildCalibration(Transform a)
        {
            var c = new CalibRefs();
            CalibCubes(a, c);
            c.matte = ThermalProps.Ball(a, "E_Matte_40C", new Vector3(-24f, 0, 2f), 0.9f, ThermalProps.MatteBlack, ThermalSetup.MattePaint, 40f);
            c.metal = ThermalProps.Ball(a, "F_PolishedMetal_40C", new Vector3(-22.6f, 0, 2f), 0.9f, ThermalProps.Metal, ThermalSetup.PolishedMetal, 40f);
            Shields(a, c);
            SelfTestPoints(a, c);
            CalibLabels(a);
            return c;
        }

        static void CalibCubes(Transform a, CalibRefs c)
        {
            c.red = ThermalProps.Cube(a, "A_Red_25C", new Vector3(-24f, 0, 5f), ThermalProps.Red, 25f, 0.8f);
            c.blue = ThermalProps.Cube(a, "B_Blue_25C", new Vector3(-22.8f, 0, 5f), ThermalProps.Blue, 25f, 0.8f);
            c.hot = ThermalProps.Cube(a, "C_Gray_80C", new Vector3(-21.6f, 0, 5f), ThermalProps.Gray, 80f, 0.8f);
            c.cold = ThermalProps.Cube(a, "D_Gray_5C", new Vector3(-20.4f, 0, 5f), ThermalProps.Gray, 5f, 0.8f);
        }

        static void Shields(Transform a, CalibRefs c)
        {
            c.hidden = ThermalProps.Cube(a, "G_Hot_120C_BehindWall", new Vector3(-18.4f, 0, 3f), ThermalProps.Gray, 120f, 0.6f);
            SceneKit.Box("G_Wall", new Vector3(-18.4f, 0.7f, 1.9f), new Vector3(1.2f, 1.4f, 0.2f), ThermalProps.LabWall, a);
            c.glassed = ThermalProps.Cube(a, "H_Hot_120C_BehindGlass", new Vector3(-16.6f, 0, 3f), ThermalProps.Gray, 120f, 0.6f);
            ThermalProps.Hot(SceneKit.Box("H_Glass", new Vector3(-16.6f, 0.7f, 1.9f), new Vector3(1.2f, 1.4f, 0.04f), MaterialKit.Glass(), a), ThermalSetup.Glass, 20f);
            c.movable = ThermalSetup.AddBody(PropKit.Grab(Lpi + "20_Utility/SM_LPI_Util_Crate_01.prefab", new Vector3(-21f, 0.01f, -0.5f), 4f, a, "I_Crate_60C"), ThermalSetup.Storage, 60f);
        }

        static void SelfTestPoints(Transform a, CalibRefs c)
        {
            c.view = SceneKit.Point("SelfTest_Viewpoint", a, new Vector3(-20.5f, 1.6f, -4.5f));
            c.view.LookAt(new Vector3(-20.5f, 0.6f, 3.5f));
            c.wallPoint = SceneKit.Point("SelfTest_WallPoint", a, new Vector3(-18.4f, 0.3f, 1.8f));
            c.glassPoint = SceneKit.Point("SelfTest_GlassPoint", a, new Vector3(-16.6f, 0.3f, 1.88f));
            c.test = new GameObject("ThermalSelfTest").AddComponent<ThermalSelfTest>();
        }

        static void CalibLabels(Transform a)
        {
            SceneKit.Label("A · CALIBRATION   (F8 self-test)", new Vector3(-20f, 2.5f, 7.7f), a);
            SceneKit.Label("25°C      25°C      80°C       5°C", new Vector3(-22.2f, 1.2f, 5.6f), a);
            SceneKit.Label("40°C matte  40°C metal", new Vector3(-23.3f, 1.3f, 1.4f), a);
            SceneKit.Label("120°C behind wall   120°C behind glass", new Vector3(-17.5f, 1.7f, 1.6f), a);
        }

        static SmokeRefs BuildSmokeRoom(Transform b, AnimatorController ctrl)
        {
            SmokeRooms(b);
            SmokeKit.Machine(b, "SmokeMachine", new Vector3(-6f, 0f, -7.3f), 2.5f, true);
            Suspects(b, ctrl);
            HotProps(b);
            HoseFactory.AddExtinguisherSpray(PropKit.Grab(Lpi + "20_Utility/SM_LPI_Util_Extinguisher_01.prefab", new Vector3(-16.2f, 0.01f, -2.2f), 8f, b, "Extinguisher"));
            HoseFactory.CreateHose(b, new Vector3(-17.5f, 0f, -7.2f), new Vector3(-16.6f, 0.15f, -3.4f));
            SceneKit.Label("B · SMOKE SEARCH", new Vector3(-10f, 2.5f, -7.7f), b, 180f);
            return SmokePoints(b);
        }

        static SmokeRefs SmokePoints(Transform b) => new SmokeRefs
        {
            hose = GameObject.Find("HoseNozzle")?.transform,
            searchPoint = SceneKit.Point("SearchArea", b, new Vector3(-10f, 1f, 0f)),
            smokeA = SceneKit.Point("SmokeTest_A", b, new Vector3(-14f, 1.5f, 0f)),
            smokeB = SceneKit.Point("SmokeTest_B", b, new Vector3(-6f, 1.5f, 0f)),
        };

        static void SmokeRooms(Transform b)
        {
            var mat = SmokeKit.Material();
            var room = SmokeKit.Room(b, "Smoke_RoomB", new Vector3(-10f, H / 2, 0f), new Vector3(9.7f, H, Z * 2 - 0.3f), 1.4f, mat);
            var outside = SmokeKit.Room(b, "Smoke_Hall", new Vector3(10f, H / 2, 0f), new Vector3(29.7f, H, Z * 2 - 0.3f), 0f, mat);
            outside.smokeLeak = 0.15f;
            Object.DestroyImmediate(outside.GetComponent<SmokeRoomVisual>());
            var doorAB = DoorKit.Door(b, "Door_A_B", new Vector3(-15f, 0f, -Gap / 2f), 0f, false);
            SmokeKit.Opening(b, "Open_A_B", room, null, new Vector3(-15f, 1.1f, 0f), 2.6f, doorAB);
            SmokeKit.Opening(b, "Open_B_C", room, outside, new Vector3(-5f, 1.1f, 0f), 2.6f, null).fixedOpenFraction = 0.25f;
        }

        static void Suspects(Transform b, AnimatorController ctrl)
        {
            PersonFactory.Person(b, "Civilian", new Vector3(-7.2f, 0f, 6.2f), 200f, ctrl, true, 34f, 34f, RescueTarget.Kind.Civilian, "CIVILIAN");
            SceneKit.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_01.prefab", new Vector3(-7.5f, 0f, 4.6f), 0f, b);
            ThermalProps.Heater(b, new Vector3(-13.2f, 0f, 7.6f), 180f, 65f, 7f, 1.6f);
            PersonFactory.Person(b, "Mannequin", new Vector3(-13.2f, 0f, 6.6f), 160f, null, false, 22f, -273f, RescueTarget.Kind.Mannequin, "MANNEQUIN");
        }

        static void HotProps(Transform b)
        {
            ThermalSetup.AddBody(PropKit.Grab(J + "Equipment/Canister.prefab", new Vector3(-11f, 0.01f, -3.5f), 10f, b, "Canister_Hot", 0.5f), ThermalSetup.Storage, 85f);
            ThermalSetup.AddBody(PropKit.Grab(Lpi + ThermalProps.Saucepan, new Vector3(-8.5f, 0.01f, -1.5f), 2f, b, "Saucepan_Hot"), ThermalSetup.PaintedMetal, 160f);
            PropKit.Dyn(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(-12f, 0.01f, 1.5f), 3f, b);
            SceneKit.Place(Lpi + "06_Storage/SM_LPI_Storage_Bookcase_02.prefab", new Vector3(-5.6f, 0f, -4f), -90f, b);
        }

        static void BuildReflections(Transform c, AnimatorController ctrl)
        {
            ThermalProps.Reflector(SceneKit.Box("PolishedMetalPanel", new Vector3(0f, 1.3f, Z - 0.2f), new Vector3(3f, 2.2f, 0.05f), ThermalProps.Metal, c), ThermalSetup.PolishedMetal, Vector3.back);
            GlassDoor(c);
            PatrolFirefighter(c, ctrl);
            SceneKit.Label("C · REFLECTIONS", new Vector3(0f, 2.5f, -7.7f), c, 180f);
        }

        static void GlassDoor(Transform c)
        {
            var pane = DoorKit.Door(c, "GlassDoor_C_D", new Vector3(5f, 0f, -Gap / 2f), 0f, false).transform.Find("Panel");
            pane.GetComponent<Renderer>().sharedMaterial = MaterialKit.Glass();
            pane.localScale = new Vector3(1.2f, 2.2f, 0.04f);
            ThermalSetup.AddBody(pane.gameObject, ThermalSetup.Glass, 20f);
            pane.gameObject.AddComponent<ThermalReflectionSurface>().localNormal = pane.InverseTransformDirection(Vector3.left).normalized;
        }

        static void PatrolFirefighter(Transform c, AnimatorController ctrl)
        {
            var ff = FirefighterFactory.Puppet(c, "Firefighter_Patrol", new Vector3(-3f, 0.05f, 3.5f), 90f, ctrl);
            var cc = ff.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.93f, 0);
            var drv = ff.AddComponent<FirefighterAnimatorDriver>();
            drv.animator = ff.GetComponentInChildren<Animator>(); drv.characterController = cc;
            var pat = ff.AddComponent<Patrol>();
            pat.a = new Vector3(-3.5f, 0f, 3.5f); pat.b = new Vector3(3f, 0f, 2.5f);
            ThermalSetup.AutoRegions(ThermalSetup.AddBody(ff, ThermalSetup.Gear, 31f, internalTemp: 31f));
        }

        static void BuildHiddenFire(Transform d, Material wall)
        {
            ThermalProps.PanelGrid(d, "Closet_FrontPanels", new Vector3(8.5f, 0.5f, 4.6f), 0.25f, wall);
            ClosetWalls(d, wall, 8f, 12f, 4.6f);
            FireFactory.AddFire(Fire, new Vector3(9.3f, 0f, 6.1f), d, 300f);
            SceneKit.Label("D · HIDDEN FIRE", new Vector3(10f, 2.5f, -7.7f), d, 180f);
        }

        static void ClosetWalls(Transform d, Material wall, float x0, float x1, float z)
        {
            float door0 = z + 0.6f, door1 = door0 + 1.3f;
            SceneKit.Box("Closet_W", new Vector3(x0, H / 2, (z + Z) / 2f), new Vector3(0.25f, H, Z - z), wall, d);
            SceneKit.Box("Closet_E_a", new Vector3(x1, H / 2, (z + door0) / 2f), new Vector3(0.25f, H, door0 - z), wall, d);
            SceneKit.Box("Closet_E_b", new Vector3(x1, H / 2, (door1 + Z) / 2f), new Vector3(0.25f, H, Z - door1), wall, d);
            SceneKit.Box("Closet_E_lintel", new Vector3(x1, (2.2f + H) / 2f, (door0 + door1) / 2f), new Vector3(0.25f, H - 2.2f, 1.3f), wall, d);
            SceneKit.Box("Closet_Roof", new Vector3((x0 + x1) / 2f, H + 0.05f, (z + Z) / 2f), new Vector3(x1 - x0 + 0.3f, 0.1f, Z - z + 0.3f), wall, d);
            DoorKit.Door(d, "Closet_Door", new Vector3(x1, 0f, door0), 0f, false);
        }

        static void BuildRangeTest(Transform e, AnimatorController ctrl, Material wall)
        {
            PersonFactory.Person(e, "TrainingDummy", new Vector3(19f, 0f, 4.5f), 180f, ctrl, true, 33f, 33f, RescueTarget.Kind.Object, "TRAINING DUMMY");
            SceneKit.Place(Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab", new Vector3(17.5f, 0f, 3.5f), 30f, e);
            SceneKit.Place(Lpi + "05_Tables/SM_LPI_Table_Side_01.prefab", new Vector3(20.5f, 0f, 3.2f), 0f, e);
            SceneKit.Place(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(16.5f, 0f, 6.5f), 0f, e);
            Niche(e, wall);
            FireFactory.AddFire(Fire, new Vector3(23.55f, 0f, 6.6f), e, 500f);
            SceneKit.Label("E · RANGE TEST", new Vector3(20f, 2.5f, -7.7f), e, 180f);
        }

        static void Niche(Transform e, Material wall)
        {
            const float nx0 = 22f, nx1 = 25f, nz0 = 5f, gx0 = 22.9f, gx1 = 24.2f;
            SceneKit.Box("Niche_Front_a", new Vector3((nx0 + gx0) / 2f, H / 2, nz0), new Vector3(gx0 - nx0, H, 0.25f), wall, e);
            SceneKit.Box("Niche_Front_b", new Vector3((gx1 + nx1) / 2f, H / 2, nz0), new Vector3(nx1 - gx1, H, 0.25f), wall, e);
            SceneKit.Box("Niche_Front_lintel", new Vector3((gx0 + gx1) / 2f, (2.2f + H) / 2f, nz0), new Vector3(gx1 - gx0, H - 2.2f, 0.25f), wall, e);
            SceneKit.Box("Niche_W", new Vector3(nx0, H / 2, (nz0 + Z) / 2f), new Vector3(0.25f, H, Z - nz0), wall, e);
            SceneKit.Box("Niche_Roof", new Vector3((nx0 + nx1) / 2f, H + 0.05f, (nz0 + Z) / 2f), new Vector3(nx1 - nx0 + 0.3f, 0.1f, Z - nz0 + 0.3f), wall, e);
            DoorKit.Door(e, "Furnace_Door", new Vector3(gx0, 0f, nz0), 90f, false);
        }
    }
}
