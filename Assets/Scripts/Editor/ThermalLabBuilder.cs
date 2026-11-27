using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using P = FlameAndBlame.EditorTools.PassShakeDemoBuilder;
using R = FlameAndBlame.EditorTools.RescueDemoBuilder;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Tools > Flame And Blame > Build Thermal Lab
    /// Assets/Scenes/ThermalLab.unity – one building, five zones, six thermal demonstrations, one shared system:
    ///   A  Calibration     red/blue 25 °C, gray 80/5 °C, matte vs polished metal 40 °C, heat behind wall / glass,
    ///                      movable hot crate, self-test (F8)
    ///   B  Smoke search    smoke room: civilian (real target), mannequin warming by a radiator, hot canister clue,
    ///                      water tools at the door → demos 1, 3, 5
    ///   C  Reflections     polished metal panel + glass door, patrolling firefighter → demo 2
    ///   D  Hidden fire     closet fire heating a panelled wall, access door on the side → demo 4
    ///   E  Range test      warm dummy, ambient furniture, furnace behind a door → demo 6
    /// </summary>
    public static class ThermalLabBuilder
    {
        public const string ScenePath = "Assets/Scenes/ThermalLab.unity";
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";
        const string J = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        const string Vfx = "Assets/Assets/VFXPACK_FIRE_WALLCOEUR/Prefab/";
        const float X0 = -25f, X1 = 25f, Z = 8f, H = 3f, Gap = 1.3f;
        static readonly float[] Dividers = { -15f, -5f, 5f, 15f };

        [MenuItem("Tools/Flame And Blame/Build Thermal Lab")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildNoPrompt();
        }

        public static void BuildNoPrompt()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Object.DestroyImmediate(GameObject.Find("Main Camera"));
            var sun = Object.FindFirstObjectByType<Light>();
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            sun.intensity = 1f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);

            var ctrl = FirefighterFPSceneBuilder.BuildAnimatorController();
            var lvl = new GameObject("ThermalLab").transform;
            var wallMat = P.Mat("M_LabWall", new Color(0.8f, 0.78f, 0.72f));
            BuildShell(lvl, wallMat);

            // shared systems: thermal sim + smoke sim (created by ThermalSetup / here)
            new GameObject("SmokeSimulation").AddComponent<SmokeSimulation>();

            var player = P.CreatePlayer(new Vector3(-20f, 0.05f, -5.5f), 0f, ctrl);

            var a = BuildCalibration(P.Group("Zone_A_Calibration", lvl), sun);
            var b = BuildSmokeRoom(P.Group("Zone_B_SmokeSearch", lvl), ctrl);
            BuildReflections(P.Group("Zone_C_Reflections", lvl), ctrl, wallMat);
            BuildHiddenFire(P.Group("Zone_D_HiddenFire", lvl), wallMat);
            BuildRangeTest(P.Group("Zone_E_RangeTest", lvl), ctrl, wallMat);

            ThermalSetup.Apply();
            R.SetupPlayerSmoke(player);

            // rescue zone in A (by the entrance), water tools by the B door
            var zoneVis = P.Box("RescueZone", new Vector3(-23f, 0.02f, -6f), new Vector3(3f, 0.04f, 3f), P.Mat("M_RescueZone", new Color(0.2f, 0.75f, 0.3f)), lvl);
            Object.DestroyImmediate(zoneVis.GetComponent<Collider>());
            var trig = new GameObject("RescueZoneTrigger");
            trig.transform.SetParent(lvl);
            trig.transform.position = new Vector3(-23f, 1f, -6f);
            trig.AddComponent<BoxCollider>().size = new Vector3(3f, 2f, 3f);
            var zone = trig.AddComponent<RescueZone>();
            P.Label("RESCUE ZONE", new Vector3(-23f, 2.2f, -4.4f), lvl);

            DemoPolish.Apply(player, zone, b.hose, b.searchPoint, "THERMAL LAB");
            var guide = new GameObject("ThermalLabGuide").AddComponent<ThermalLabGuide>();
            guide.Configure(player.transform, Zones(), zone);

            a.test.Configure(ThermalSetup.SurfaceMaterial(), a.view, a.red, a.blue, a.hot, a.cold, a.matte, a.metal, a.hidden, a.glassed, a.movable,
                a.wallPoint, a.glassPoint, sun, b.smokeA, b.smokeB);

            EditorSceneManager.SaveScene(scene, ScenePath);
            FirefighterFPSceneBuilder.AddToBuildSettings(ScenePath);
            Selection.activeGameObject = player;
            Debug.Log($"[ThermalLab] Scene created: {ScenePath}");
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

        // ====================================================================== shell

        static void BuildShell(Transform lvl, Material wall)
        {
            P.Box("Floor", new Vector3(0f, -0.1f, 0f), new Vector3(X1 - X0 + 0.6f, 0.2f, Z * 2 + 0.6f), P.Mat("M_LabFloor", new Color(0.42f, 0.42f, 0.44f)), lvl);
            P.Box("Wall_N", new Vector3(0f, H / 2, Z), new Vector3(X1 - X0, H, 0.3f), wall, lvl);
            P.Box("Wall_S", new Vector3(0f, H / 2, -Z), new Vector3(X1 - X0, H, 0.3f), wall, lvl);
            P.Box("Wall_W", new Vector3(X0, H / 2, 0f), new Vector3(0.3f, H, Z * 2), wall, lvl);
            P.Box("Wall_E", new Vector3(X1, H / 2, 0f), new Vector3(0.3f, H, Z * 2), wall, lvl);
            foreach (float x in Dividers)
            {
                float seg = Z - Gap / 2f;
                P.Box("Divider", new Vector3(x, H / 2, Gap / 2f + seg / 2f), new Vector3(0.3f, H, seg), wall, lvl);
                P.Box("Divider", new Vector3(x, H / 2, -Gap / 2f - seg / 2f), new Vector3(0.3f, H, seg), wall, lvl);
                P.Box("Lintel", new Vector3(x, (2.2f + H) / 2f, 0f), new Vector3(0.3f, H - 2.2f, Gap), wall, lvl);
            }
            // ceiling over B only (smoke room), so the rest stays bright for recording
            P.Box("Ceiling_B", new Vector3(-10f, H + 0.1f, 0f), new Vector3(10f, 0.2f, Z * 2), wall, lvl);
        }

        // ====================================================================== A: calibration

        struct CalibRefs
        {
            public ThermalSelfTest test; public Transform view, wallPoint, glassPoint;
            public ThermalBody red, blue, hot, cold, matte, metal, hidden, glassed, movable;
        }

        static CalibRefs BuildCalibration(Transform a, Light sun)
        {
            var c = new CalibRefs();
            var gray = P.Mat("M_CalibGray", new Color(0.55f, 0.55f, 0.55f));
            ThermalBody Cube(string n, Vector3 p, Material m, ThermalMaterialProfile prof, float t, float size = 0.8f)
            {
                var go = P.Box(n, p + Vector3.up * size / 2f, Vector3.one * size, m, a);
                go.isStatic = false;
                return ThermalSetup.AddBody(go, prof, t, internalTemp: t); // held at its test temperature
            }
            c.red = Cube("A_Red_25C", new Vector3(-24f, 0, 5f), P.Mat("M_CalibRed", new Color(0.85f, 0.1f, 0.1f)), ThermalSetup.MattePaint, 25f);
            c.blue = Cube("B_Blue_25C", new Vector3(-22.8f, 0, 5f), P.Mat("M_CalibBlue", new Color(0.1f, 0.2f, 0.85f)), ThermalSetup.MattePaint, 25f);
            c.hot = Cube("C_Gray_80C", new Vector3(-21.6f, 0, 5f), gray, ThermalSetup.MattePaint, 80f);
            c.cold = Cube("D_Gray_5C", new Vector3(-20.4f, 0, 5f), gray, ThermalSetup.MattePaint, 5f);

            ThermalBody Ball(string n, Vector3 p, Material m, ThermalMaterialProfile prof)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = n; go.transform.SetParent(a); go.transform.position = p + Vector3.up * 0.45f; go.transform.localScale = Vector3.one * 0.9f;
                go.GetComponent<Renderer>().sharedMaterial = m;
                return ThermalSetup.AddBody(go, prof, 40f, internalTemp: 40f);
            }
            c.matte = Ball("E_Matte_40C", new Vector3(-24f, 0, 2f), P.Mat("M_CalibMatteBlack", new Color(0.12f, 0.12f, 0.12f)), ThermalSetup.MattePaint);
            c.metal = Ball("F_PolishedMetal_40C", new Vector3(-22.6f, 0, 2f), P.Mat("M_PolishedMetal", new Color(0.8f, 0.82f, 0.85f)), ThermalSetup.PolishedMetal);

            c.hidden = Cube("G_Hot_120C_BehindWall", new Vector3(-18.4f, 0, 3f), gray, ThermalSetup.MattePaint, 120f, 0.6f);
            P.Box("G_Wall", new Vector3(-18.4f, 0.7f, 1.9f), new Vector3(1.2f, 1.4f, 0.2f), P.Mat("M_LabWall", new Color(0.8f, 0.78f, 0.72f)), a);
            c.glassed = Cube("H_Hot_120C_BehindGlass", new Vector3(-16.6f, 0, 3f), gray, ThermalSetup.MattePaint, 120f, 0.6f);
            var pane = P.Box("H_Glass", new Vector3(-16.6f, 0.7f, 1.9f), new Vector3(1.2f, 1.4f, 0.04f), R.GlassMaterial(), a);
            pane.isStatic = false;
            ThermalSetup.AddBody(pane, ThermalSetup.Glass, 20f);

            var crate = P.Grab(Lpi + "20_Utility/SM_LPI_Util_Crate_01.prefab", new Vector3(-21f, 0.01f, -0.5f), 4f, a, "I_Crate_60C");
            c.movable = ThermalSetup.AddBody(crate, ThermalSetup.Storage, 60f);

            Transform Pt(string n, Vector3 p) { var t = new GameObject(n).transform; t.SetParent(a); t.position = p; return t; }
            c.view = Pt("SelfTest_Viewpoint", new Vector3(-20.5f, 1.6f, -4.5f));
            c.view.LookAt(new Vector3(-20.5f, 0.6f, 3.5f));
            c.wallPoint = Pt("SelfTest_WallPoint", new Vector3(-18.4f, 0.3f, 1.8f));   // where G would be seen
            c.glassPoint = Pt("SelfTest_GlassPoint", new Vector3(-16.6f, 0.3f, 1.88f)); // where H would be seen
            c.test = new GameObject("ThermalSelfTest").AddComponent<ThermalSelfTest>();

            P.Label("A · CALIBRATION   (F8 self-test)", new Vector3(-20f, 2.5f, 7.7f), a);
            P.Label("25°C      25°C      80°C       5°C", new Vector3(-22.2f, 1.2f, 5.6f), a);
            P.Label("40°C matte  40°C metal", new Vector3(-23.3f, 1.3f, 1.4f), a);
            P.Label("120°C behind wall   120°C behind glass", new Vector3(-17.5f, 1.7f, 1.6f), a);
            return c;
        }

        // ====================================================================== B: smoke search (demos 1, 3, 5)

        struct SmokeRefs { public Transform hose, searchPoint, smokeA, smokeB; }

        static SmokeRefs BuildSmokeRoom(Transform b, UnityEditor.Animations.AnimatorController ctrl)
        {
            var s = new SmokeRefs();
            var smokeMat = R.SmokeMaterial();
            var room = R.Room(b, "Smoke_RoomB", new Vector3(-10f, H / 2, 0f), new Vector3(9.7f, H, Z * 2 - 0.3f), 1.4f, smokeMat);
            var outside = R.Room(b, "Smoke_Hall", new Vector3(10f, H / 2, 0f), new Vector3(29.7f, H, Z * 2 - 0.3f), 0f, smokeMat);
            outside.smokeLeak = 0.15f; // the big open hall vents quickly (no visual clutter elsewhere)
            Object.DestroyImmediate(outside.GetComponent<SmokeRoomVisual>());
            var doorAB = R.Door(b, "Door_A_B", new Vector3(-15f, 0f, -Gap / 2f), 0f, false);
            R.Opening(b, "Open_A_B", room, null, new Vector3(-15f, 1.1f, 0f), 2.6f, doorAB);       // to A (vents out)
            R.Opening(b, "Open_B_C", room, outside, new Vector3(-5f, 1.1f, 0f), 2.6f, null).fixedOpenFraction = 0.25f;
            var machine = P.Place(Lpi + "20_Utility/SM_LPI_Util_Boiler_01.prefab", new Vector3(-6f, 0f, -7.3f), 0f, b);
            machine.name = "SmokeMachine";
            var me = machine.AddComponent<SmokeEmitter>(); me.rate = 2.5f; me.emitting = true;
            machine.AddComponent<SmokeMachine>();

            // the real person, sitting behind a sofa in the far corner
            R.Person(b, "Civilian", new Vector3(-7.2f, 0f, 6.2f), 200f, ctrl, true, 34f, 34f, RescueTarget.Kind.Civilian, "CIVILIAN");
            P.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_01.prefab", new Vector3(-7.5f, 0f, 4.6f), 0f, b);

            // mannequin by a radiator: starts at room temperature and warms up naturally (radiator emitter)
            var rad = P.Place(Lpi + "20_Utility/SM_LPI_Util_ColumnRad_01.prefab", new Vector3(-13.2f, 0f, 7.6f), 180f, b);
            ThermalSetup.AddBody(rad, ThermalSetup.PaintedMetal, 65f, internalTemp: 65f);
            var re = rad.AddComponent<ThermalEmitter>(); re.power = 7f; re.radius = 1.6f; re.coreTemperature = 65f; re.occlusion = false;
            R.Person(b, "Mannequin", new Vector3(-13.2f, 0f, 6.6f), 160f, null, false, 22f, -273f, RescueTarget.Kind.Mannequin, "MANNEQUIN");

            // thermal clues: a hot canister and a hot pot (> 100 °C → steam when sprayed)
            var can = P.Grab(J + "Equipment/Canister.prefab", new Vector3(-11f, 0.01f, -3.5f), 10f, b, "Canister_Hot", 0.5f);
            ThermalSetup.AddBody(can, ThermalSetup.Storage, 85f);
            var pan = P.Grab(Lpi + "10_Kitchenware/SM_LPI_Ware_Saucepan_01.prefab", new Vector3(-8.5f, 0.01f, -1.5f), 2f, b, "Saucepan_Hot");
            ThermalSetup.AddBody(pan, ThermalSetup.PaintedMetal, 160f);
            P.Dyn(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(-12f, 0.01f, 1.5f), 3f, b);
            P.Place(Lpi + "06_Storage/SM_LPI_Storage_Bookcase_02.prefab", new Vector3(-5.6f, 0f, -4f), -90f, b);

            // water tools in A by the door
            P.AddExtinguisherSpray(P.Grab(Lpi + "20_Utility/SM_LPI_Util_Extinguisher_01.prefab", new Vector3(-16.2f, 0.01f, -2.2f), 8f, b, "Extinguisher"));
            P.CreateHose(b, new Vector3(-17.5f, 0f, -7.2f), new Vector3(-16.6f, 0.15f, -3.4f));
            s.hose = GameObject.Find("HoseNozzle")?.transform;

            Transform Pt(string n, Vector3 p) { var t = new GameObject(n).transform; t.SetParent(b); t.position = p; return t; }
            s.searchPoint = Pt("SearchArea", new Vector3(-10f, 1f, 0f));
            s.smokeA = Pt("SmokeTest_A", new Vector3(-14f, 1.5f, 0f));
            s.smokeB = Pt("SmokeTest_B", new Vector3(-6f, 1.5f, 0f));
            P.Label("B · SMOKE SEARCH", new Vector3(-10f, 2.5f, -7.7f), b, 180f);
            return s;
        }

        // ====================================================================== C: reflections (demo 2)

        static void BuildReflections(Transform c, UnityEditor.Animations.AnimatorController ctrl, Material wall)
        {
            // polished stainless panel on the north wall
            var panel = P.Box("PolishedMetalPanel", new Vector3(0f, 1.3f, Z - 0.2f), new Vector3(3f, 2.2f, 0.05f), P.Mat("M_PolishedMetal", new Color(0.8f, 0.82f, 0.85f)), c);
            panel.isStatic = false;
            ThermalSetup.AddBody(panel, ThermalSetup.PolishedMetal, 20f);
            panel.AddComponent<ThermalReflectionSurface>().localNormal = Vector3.back; // faces the room (-Z)

            // glass door into D – what you see in it is mostly reflected heat, not what's behind
            var door = R.Door(c, "GlassDoor_C_D", new Vector3(5f, 0f, -Gap / 2f), 0f, false);
            var pane = door.transform.Find("Panel");
            pane.GetComponent<Renderer>().sharedMaterial = R.GlassMaterial();
            pane.localScale = new Vector3(1.2f, 2.2f, 0.04f);
            ThermalSetup.AddBody(pane.gameObject, ThermalSetup.Glass, 20f);
            var refl = pane.gameObject.AddComponent<ThermalReflectionSurface>();
            refl.localNormal = pane.InverseTransformDirection(Vector3.left).normalized; // faces zone C

            // a firefighter pacing in front of the panel and the door
            var ff = new GameObject("Firefighter_Patrol");
            ff.transform.SetParent(c);
            ff.transform.SetPositionAndRotation(new Vector3(-3f, 0.05f, 3.5f), Quaternion.Euler(0, 90, 0));
            var cc = ff.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.93f, 0);
            var model = P.Place(J + "Character/FirefighterOrange.prefab", ff.transform.position, 90f, ff.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            P.StripColliders(model);
            P.FitSize(model, 1.8f);
            var mb = FirefighterFPSceneBuilder.GetBounds(model);
            model.transform.position += Vector3.up * (0.05f - mb.min.y);
            var anim = model.GetComponentInChildren<Animator>();
            if (!anim) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl; anim.applyRootMotion = false;
            var drv = ff.AddComponent<FlameAndBlame.Player.FirefighterAnimatorDriver>();
            drv.animator = anim; drv.characterController = cc;
            var pat = ff.AddComponent<Patrol>();
            pat.a = new Vector3(-3.5f, 0f, 3.5f); pat.b = new Vector3(3f, 0f, 2.5f);
            ThermalSetup.AutoRegions(ThermalSetup.AddBody(ff, ThermalSetup.Gear, 31f, internalTemp: 31f));

            P.Label("C · REFLECTIONS", new Vector3(0f, 2.5f, -7.7f), c, 180f);
        }

        // ====================================================================== D: hidden fire (demo 4)

        static void BuildHiddenFire(Transform d, Material wall)
        {
            // closet x 8..12, z 4.6..8, front = panelled wall (thermal bodies → localized hotspot)
            const float cx0 = 8f, cx1 = 12f, cz = 4.6f;
            var panels = P.Group("Closet_FrontPanels", d);
            for (int ix = 0; ix < 4; ix++)
                for (int iy = 0; iy < 3; iy++)
                {
                    var p = P.Box($"WallPanel_{ix}_{iy}", new Vector3(cx0 + 0.5f + ix, 0.5f + iy, cz), new Vector3(1f, 1f, 0.25f), wall, panels);
                    p.isStatic = false;
                    ThermalSetup.AddBody(p, ThermalSetup.Wall, 20f);
                }
            P.Box("Closet_W", new Vector3(cx0, H / 2, (cz + Z) / 2f), new Vector3(0.25f, H, Z - cz), wall, d);
            // east side wall with an access door
            float doorZ0 = cz + 0.6f, doorZ1 = doorZ0 + 1.3f;
            P.Box("Closet_E_a", new Vector3(cx1, H / 2, (cz + doorZ0) / 2f), new Vector3(0.25f, H, doorZ0 - cz), wall, d);
            P.Box("Closet_E_b", new Vector3(cx1, H / 2, (doorZ1 + Z) / 2f), new Vector3(0.25f, H, Z - doorZ1), wall, d);
            P.Box("Closet_E_lintel", new Vector3(cx1, (2.2f + H) / 2f, (doorZ0 + doorZ1) / 2f), new Vector3(0.25f, H - 2.2f, 1.3f), wall, d);
            P.Box("Closet_Roof", new Vector3((cx0 + cx1) / 2f, H + 0.05f, (cz + Z) / 2f), new Vector3(cx1 - cx0 + 0.3f, 0.1f, Z - cz + 0.3f), wall, d);
            R.Door(d, "Closet_Door", new Vector3(cx1, 0f, doorZ0), 0f, false);
            FirefighterPrototypeSceneBuilder.AddFire(Vfx + "VFX_Fire.prefab", new Vector3(9.3f, 0f, 6.1f), d, 300f);
            P.Label("D · HIDDEN FIRE", new Vector3(10f, 2.5f, -7.7f), d, 180f);
        }

        // ====================================================================== E: range test (demo 6)

        static void BuildRangeTest(Transform e, UnityEditor.Animations.AnimatorController ctrl, Material wall)
        {
            R.Person(e, "TrainingDummy", new Vector3(19f, 0f, 4.5f), 180f, ctrl, true, 33f, 33f, RescueTarget.Kind.Object, "TRAINING DUMMY");
            P.Place(Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab", new Vector3(17.5f, 0f, 3.5f), 30f, e);
            P.Place(Lpi + "05_Tables/SM_LPI_Table_Side_01.prefab", new Vector3(20.5f, 0f, 3.2f), 0f, e);
            P.Place(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(16.5f, 0f, 6.5f), 0f, e);
            // furnace niche in the NE corner, opening faces the room (south) so the fire enters the same frame as the dummy
            const float nx0 = 22f, nx1 = 25f, nz0 = 5f, gx0 = 22.9f, gx1 = 24.2f;
            P.Box("Niche_Front_a", new Vector3((nx0 + gx0) / 2f, H / 2, nz0), new Vector3(gx0 - nx0, H, 0.25f), wall, e);
            P.Box("Niche_Front_b", new Vector3((gx1 + nx1) / 2f, H / 2, nz0), new Vector3(nx1 - gx1, H, 0.25f), wall, e);
            P.Box("Niche_Front_lintel", new Vector3((gx0 + gx1) / 2f, (2.2f + H) / 2f, nz0), new Vector3(gx1 - gx0, H - 2.2f, 0.25f), wall, e);
            P.Box("Niche_W", new Vector3(nx0, H / 2, (nz0 + Z) / 2f), new Vector3(0.25f, H, Z - nz0), wall, e);
            P.Box("Niche_Roof", new Vector3((nx0 + nx1) / 2f, H + 0.05f, (nz0 + Z) / 2f), new Vector3(nx1 - nx0 + 0.3f, 0.1f, Z - nz0 + 0.3f), wall, e);
            R.Door(e, "Furnace_Door", new Vector3(gx0, 0f, nz0), 90f, false);
            FirefighterPrototypeSceneBuilder.AddFire(Vfx + "VFX_Fire.prefab", new Vector3(23.55f, 0f, 6.6f), e, 500f);
            P.Label("E · RANGE TEST", new Vector3(20f, 2.5f, -7.7f), e, 180f);
        }
    }
}
