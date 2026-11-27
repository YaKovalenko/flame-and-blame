using System.Linq;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using P = FlameAndBlame.EditorTools.PassShakeDemoBuilder;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Tools > Flame And Blame > Build Rescue Demo
    /// Assets/Scenes/RescueDemo.unity – "Find and rescue the civilian from the smoke-filled building."
    ///
    ///   outdoors (rescue zone, start)  |  A entrance  |door|  B smoke search  |door|  C fire + ventilation
    ///                         front door ┘   fan →          window (south)            window (north)
    ///
    /// Everything runs on the shared systems: ThermalBody/Emitter, SmokeRoom/Opening/Fan, Grabbable, PASS, RescueZone.
    /// False targets are just physically warm things: a mannequin and a teddy warming by the radiator, a chair next to it,
    /// a glass partition reflecting whoever stands in front of it, a teammate carrying something hot.
    /// </summary>
    public static class RescueDemoBuilder
    {
        const string ScenePath = "Assets/Scenes/RescueDemo.unity";
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";
        const string J = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        const string Vfx = "Assets/Assets/VFXPACK_FIRE_WALLCOEUR/Prefab/";
        const float H = 3f, ZHalf = 4f;

        [MenuItem("Tools/Flame And Blame/Build Rescue Demo")]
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
            sun.transform.rotation = Quaternion.Euler(50f, -40f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.42f, 0.46f);

            var ctrl = FirefighterFPSceneBuilder.BuildAnimatorController();
            var level = new GameObject("Building").transform;
            var wall = P.Mat("M_Wall", new Color(0.8f, 0.76f, 0.68f));
            var floor = P.Mat("M_Floor", new Color(0.5f, 0.48f, 0.46f));
            var grass = P.Mat("M_Grass", new Color(0.36f, 0.5f, 0.28f));

            P.Box("Ground", new Vector3(0f, -0.15f, 0f), new Vector3(60f, 0.3f, 40f), grass, level);
            P.Box("Floor", new Vector3(5f, -0.05f, 0f), new Vector3(22.4f, 0.1f, ZHalf * 2 + 0.4f), floor, level);

            // ---------- walls (x: A -6..0, B 0..8, C 8..16; z: -4..4)
            WallX(level, wall, -6f, 0f, gapCenter: 0f, gapW: 1.3f);                         // front wall with front door gap
            WallX(level, wall, 0f, 0f, gapCenter: 1.5f, gapW: 1.3f);                        // A|B
            WallX(level, wall, 8f, 0f, gapCenter: -1.5f, gapW: 1.3f);                       // B|C
            WallX(level, wall, 16f, 0f, gapCenter: 99f, gapW: 0f);                          // back wall
            WallZ(level, wall, ZHalf, -6f, 16f, windowX: 12f, windowW: 1.6f);               // north (window in C)
            WallZ(level, wall, -ZHalf, -6f, 16f, windowX: 4f, windowW: 1.6f);               // south (window in B)

            // ---------- doors & windows (real objects that drive the smoke openings)
            var front = Door(level, "FrontDoor", new Vector3(-6f, 0f, -0.6f), 0f, startOpen: false);
            var doorAB = Door(level, "Door_A_B", new Vector3(0f, 0f, 0.9f), 0f, startOpen: false);
            var doorBC = Door(level, "Door_B_C", new Vector3(8f, 0f, -2.1f), 0f, startOpen: false);
            var winC = Window(level, "Window_C_North", new Vector3(12f, 1.5f, ZHalf));
            var winB = Window(level, "Window_B_South", new Vector3(4f, 1.5f, -ZHalf));

            // ---------- smoke volumes
            var smokeMat = SmokeMaterial();
            var sim = new GameObject("SmokeSimulation").AddComponent<SmokeSimulation>();
            var roomA = Room(level, "Room_A_Entrance", new Vector3(-3f, H / 2, 0f), new Vector3(6f, H, 8f), 0f, smokeMat);
            var roomB = Room(level, "Room_B_Search", new Vector3(4f, H / 2, 0f), new Vector3(8f, H, 8f), 1.1f, smokeMat);
            var roomC = Room(level, "Room_C_Fire", new Vector3(12f, H / 2, 0f), new Vector3(8f, H, 8f), 0.8f, smokeMat);
            Opening(level, "Open_Front", roomA, null, new Vector3(-6f, 1.1f, 0f), 2.6f, front);
            var openAB = Opening(level, "Open_A_B", roomA, roomB, new Vector3(0f, 1.1f, 1.5f), 2.6f, doorAB);
            Opening(level, "Open_B_C", roomB, roomC, new Vector3(8f, 1.1f, -1.5f), 2.6f, doorBC);
            Opening(level, "Open_WinC", roomC, null, new Vector3(12f, 1.5f, ZHalf), 1.6f, winC);
            Opening(level, "Open_WinB", roomB, null, new Vector3(4f, 1.5f, -ZHalf), 1.6f, winB);

            // ---------- Room A: entrance – tools, fan, instructions
            var a = P.Group("RoomA", level);
            P.AddExtinguisherSpray(P.Grab(Lpi + "20_Utility/SM_LPI_Util_Extinguisher_01.prefab", new Vector3(-5.2f, 0.01f, -3.3f), 8f, a, "Extinguisher"));
            P.CreateHose(a, new Vector3(-8f, 0f, -2.5f), new Vector3(-4.8f, 0.15f, -2.2f));
            Fan(a, "PPV_Fan", new Vector3(-1.6f, 0f, 1.5f), 90f, openAB);       // blows through door A→B (positive pressure)
            P.Place(Lpi + "20_Utility/SM_LPI_Util_ShelfRack_01.prefab", new Vector3(-5.4f, 0f, 3.2f), 90f, a);
            var machine = P.Place(Lpi + "20_Utility/SM_LPI_Util_Boiler_01.prefab", new Vector3(-0.6f, 0f, -3.4f), 0f, a);
            machine.name = "SmokeMachine (training)";
            var me = machine.AddComponent<SmokeEmitter>(); me.rate = 5f; me.emitting = false;
            machine.AddComponent<SmokeMachine>();

            // ---------- Room B: smoke search – civilian, false targets, radiator, glass
            var b = P.Group("RoomB", level);
            var radiator = P.Place(Lpi + "20_Utility/SM_LPI_Util_ColumnRad_01.prefab", new Vector3(5.5f, 0f, 3.75f), 180f, b);
            ThermalSetup.AddBody(radiator, ThermalSetup.PaintedMetal, 60f, internalTemp: 60f);
            var re = radiator.AddComponent<ThermalEmitter>(); re.power = 6f; re.radius = 1.8f; re.coreTemperature = 60f; re.occlusion = false;

            var civilian = Person(b, "Civilian", new Vector3(2.0f, 0f, -2.6f), 30f, ctrl, civilianLook: true, temp: 34f, internalTemp: 34f,
                kind: RescueTarget.Kind.Civilian, delivery: "CIVILIAN");
            var mannequin = Person(b, "Mannequin", new Vector3(5.6f, 0f, 2.7f), 200f, null, civilianLook: false, temp: 33f, internalTemp: -273f,
                kind: RescueTarget.Kind.Mannequin, delivery: "MANNEQUIN");
            var teddy = P.Grab(Lpi + "18_Kids/SM_LPI_Kids_Teddy_01.prefab", new Vector3(4.7f, 0.01f, 3.4f), 0.6f, b, "Teddy");
            ThermalSetup.AddBody(teddy, ThermalSetup.Fabric, 36f);
            var rt = teddy.AddComponent<RescueTarget>(); rt.kind = RescueTarget.Kind.Toy; rt.deliveryName = "TEDDY BEAR";
            var chair = P.Grab(Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab", new Vector3(6.6f, 0.01f, 2.9f), 6f, b, "Chair");
            ThermalSetup.AddBody(chair, ThermalSetup.Fabric, 35f);
            P.Dyn(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(1.2f, 0.01f, 2.8f), 3f, b);
            P.Dyn(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(3.2f, 0.01f, 0.4f), 3f, b, yaw: 30f);
            P.Place(Lpi + "06_Storage/SM_LPI_Storage_Bookcase_02.prefab", new Vector3(7.6f, 0f, -2.5f), -90f, b);
            P.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_01.prefab", new Vector3(2.2f, 0f, -0.9f), 0f, b);

            var glass = P.Box("GlassPartition", new Vector3(4.2f, 1.15f, 0.9f), new Vector3(2.4f, 2.3f, 0.06f), GlassMaterial(), b);
            glass.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // faces the door from room A (−X)
            glass.isStatic = false;
            ThermalSetup.AddBody(glass, ThermalSetup.Glass, 20f);
            glass.AddComponent<ThermalReflectionSurface>().localNormal = Vector3.back;

            // optional deterministic shuffle of where the civilian / mannequin are (seed 0 = authored layout)
            var shuffle = new GameObject("SeededPlacement").AddComponent<SeededPlacement>();
            shuffle.transform.SetParent(b);
            shuffle.objects = new[] { civilian.transform, mannequin.transform };
            shuffle.points = new[] { SpawnPoint(b, new Vector3(2.0f, 0.01f, -2.6f)), SpawnPoint(b, new Vector3(5.6f, 0.01f, 2.7f)),
                                     SpawnPoint(b, new Vector3(6.8f, 0.01f, -0.5f)), SpawnPoint(b, new Vector3(1.0f, 0.01f, 3.0f)) };

            // ---------- Room C: fire, hot props, a teammate whose PASS is beeping
            var c = P.Group("RoomC", level);
            var fires = P.Group("Fires", c);
            FirefighterPrototypeSceneBuilder.AddFire(Vfx + "VFX_Fire.prefab", new Vector3(14.2f, 0f, 2.4f), fires, 140f);
            var can = P.Grab(J + "Equipment/Canister.prefab", new Vector3(10.5f, 0.01f, 2.6f), 10f, c, "Canister", 0.5f);
            ThermalSetup.AddBody(can, ThermalSetup.Storage, 90f);
            var plate = P.Grab(Lpi + "10_Kitchenware/SM_LPI_Ware_Saucepan_01.prefab", new Vector3(13.2f, 0.01f, 1.4f), 2f, c, "Saucepan");
            ThermalSetup.AddBody(plate, ThermalSetup.PaintedMetal, 180f);  // hot enough to make steam when sprayed
            P.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_02.prefab", new Vector3(14.5f, 0f, -3.2f), 0f, c);
            P.CreateBuddy(new Vector3(10.5f, 0.05f, -2.4f), 60f, ctrl);

            // ---------- outdoors: start + rescue zone
            var zone = P.Box("RescueZone", new Vector3(-11f, 0.02f, 0f), new Vector3(4f, 0.04f, 4f), P.Mat("M_RescueZone", new Color(0.2f, 0.75f, 0.3f)), level);
            Object.DestroyImmediate(zone.GetComponent<Collider>());
            var trig = new GameObject("RescueZoneTrigger");
            trig.transform.position = new Vector3(-11f, 1f, 0f);
            trig.AddComponent<BoxCollider>().size = new Vector3(4f, 2f, 4f);
            trig.AddComponent<RescueZone>();

            var player = P.CreatePlayer(new Vector3(-9f, 0.05f, -2.5f), 90f, ctrl);

            ThermalSetup.Apply();
            foreach (var fire in Object.FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!fire.GetComponent<SmokeEmitter>()) fire.gameObject.AddComponent<SmokeEmitter>().rate = 7f;
            SetupPlayerSmoke(player);

            P.Label("RESCUE ZONE", new Vector3(-11f, 2.2f, 2.2f), level);
            P.Label("A · ENTRANCE\nC thermal cam · RMB look · F grab · G doors/fan/windows\nPASS: T  Q/E shake", new Vector3(-3f, 2.5f, 3.8f), level);

            EditorSceneManager.SaveScene(scene, ScenePath);
            FirefighterFPSceneBuilder.AddToBuildSettings(ScenePath);
            Selection.activeGameObject = player;
            Debug.Log($"[RescueDemo] Scene created: {ScenePath}");
        }

        // ====================================================================== pieces

        public static void SetupPlayerSmoke(GameObject player)
        {
            player.AddComponent<EnvironmentInteractor>();
            var torchGo = new GameObject("HelmetTorch");
            torchGo.transform.SetParent(player.transform, false);
            torchGo.transform.localPosition = new Vector3(0f, 1.7f, 0.25f);
            var torch = torchGo.AddComponent<Light>();
            torch.type = LightType.Spot; torch.spotAngle = 40f; torch.range = 12f; torch.intensity = 0f;
            torch.color = new Color(1f, 0.95f, 0.85f);
            torch.enabled = false;
            player.AddComponent<SmokeVisibility>().Configure(null, torch);
            player.AddComponent<SmokeDebug>().Configure(player.transform);
        }

        public static SmokeRoom Room(Transform parent, string name, Vector3 center, Vector3 size, float initialSmoke, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = center;
            var r = go.AddComponent<SmokeRoom>();
            r.size = size;
            r.smoke = initialSmoke;
            go.AddComponent<SmokeRoomVisual>().Configure(mat);
            return r;
        }

        public static SmokeOpening Opening(Transform parent, string name, SmokeRoom a, SmokeRoom b, Vector3 pos, float area, MonoBehaviour openable)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.transform.position = pos;
            var o = go.AddComponent<SmokeOpening>();
            o.roomA = a; o.roomB = b; o.area = area; o.openable = openable;
            return o;
        }

        /// Hinged door: pivot at the hinge edge, 1.2 m panel extending along +Z of the wall plane.
        public static InteractiveDoor Door(Transform parent, string name, Vector3 hinge, float yaw, bool startOpen)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent);
            pivot.transform.SetPositionAndRotation(hinge, Quaternion.Euler(0f, yaw - 90f, 0f));
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "Panel";
            panel.transform.SetParent(pivot.transform, false);
            panel.transform.localPosition = new Vector3(0.6f, 1.1f, 0f);
            panel.transform.localScale = new Vector3(1.2f, 2.2f, 0.06f);
            panel.GetComponent<Renderer>().sharedMaterial = P.Mat("M_Door", new Color(0.45f, 0.3f, 0.2f));
            pivot.AddComponent<Rigidbody>();
            var d = pivot.AddComponent<InteractiveDoor>();
            d.kind = InteractiveDoor.Kind.Hinged; d.openAmount = -100f; d.startOpen = startOpen; d.label = name.Replace('_', ' ');
            return d;
        }

        static InteractiveDoor Window(Transform parent, string name, Vector3 center)
        {
            var pivot = new GameObject(name);
            pivot.transform.SetParent(parent);
            pivot.transform.position = center;
            var pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pane.name = "Sash";
            pane.transform.SetParent(pivot.transform, false);
            pane.transform.localScale = new Vector3(1.6f, 1.0f, 0.05f);
            pane.GetComponent<Renderer>().sharedMaterial = GlassMaterial();
            pivot.AddComponent<Rigidbody>();
            ThermalSetup.AddBody(pivot, ThermalSetup.Glass, 20f); // glass is opaque to the thermal camera
            var d = pivot.AddComponent<InteractiveDoor>();
            d.kind = InteractiveDoor.Kind.Sliding; d.openAmount = 1.55f; d.speed = 1.2f; d.label = name.Replace('_', ' ');
            return d;
        }

        static void Fan(Transform parent, string name, Vector3 pos, float yaw, SmokeOpening target)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Housing";
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(0.9f, 0.2f, 0.9f);
            body.GetComponent<Renderer>().sharedMaterial = P.Mat("M_Fan", new Color(0.85f, 0.2f, 0.15f));
            var rotor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rotor.name = "Rotor";
            Object.DestroyImmediate(rotor.GetComponent<Collider>());
            rotor.transform.SetParent(root.transform, false);
            rotor.transform.localPosition = new Vector3(0f, 0.55f, 0.12f);
            rotor.transform.localScale = new Vector3(0.8f, 0.08f, 0.02f);
            rotor.GetComponent<Renderer>().sharedMaterial = P.Mat("M_FanBlade", new Color(0.15f, 0.15f, 0.15f));
            var f = root.AddComponent<SmokeFan>();
            f.opening = target; f.rotor = rotor.transform;
        }

        public static GameObject Person(Transform parent, string name, Vector3 pos, float yaw, UnityEditor.Animations.AnimatorController ctrl,
            bool civilianLook, float temp, float internalTemp, RescueTarget.Kind kind, string delivery)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent);
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            // same low-poly human body for both: civilian keeps its clothes, the mannequin is plain shop plastic.
            // Thermally they are both just a warm human shape; only the civilian moves (cowers, breathes).
            const string modelPath = "Assets/Floreswa/Models/male02_2.fbx";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = src.transform.rotation;
            P.StripColliders(model);
            P.FitSize(model, 1.72f);
            var mb = FirefighterFPSceneBuilder.GetBounds(model);
            model.transform.position += Vector3.up * (pos.y - mb.min.y);

            if (!civilianLook)
            {
                var plastic = P.Mat("M_MannequinPlastic", new Color(0.92f, 0.9f, 0.86f));
                foreach (var r in model.GetComponentsInChildren<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    for (int i = 0; i < mats.Length; i++) mats[i] = plastic;
                    r.sharedMaterials = mats;
                }
            }
            var anim = model.GetComponentInChildren<Animator>();
            if (civilianLook)
            {
                if (!anim) anim = model.AddComponent<Animator>();
                anim.avatar = AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();
                anim.runtimeAnimatorController = CivilianController() ?? (RuntimeAnimatorController)ctrl;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            else if (anim) Object.DestroyImmediate(anim); // mannequins don't breathe

            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.86f, 0f); col.height = 1.72f; col.radius = 0.25f;
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = civilianLook ? 45f : 12f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.angularDamping = 2f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ; // stays upright when bumped
            var g = root.AddComponent<Grabbable>();
            g.gripPoint = new Vector3(0f, 0.95f, 0f);   // hips
            g.holdEuler = new Vector3(0f, 0f, 90f);      // lying across the arms (fits the "being carried" pose)
            g.followSpring = 2500f; g.followDamper = 160f; g.maxHoldForce = 3000f; g.breakForce = 9000f;
            g.rotationSpring = 400f; g.rotationDamper = 30f; g.shakeImpulse = 8f;
            root.AddComponent<RespawnBelow>();
            // clothes, not turnout gear: a civilian's surface is close to skin temperature
            ThermalSetup.AutoRegions(ThermalSetup.AddBody(root, ThermalSetup.Fabric, temp, internalTemp));
            var t = root.AddComponent<RescueTarget>(); t.kind = kind; t.deliveryName = delivery;
            if (civilianLook) root.AddComponent<CivilianAnimator>();
            return root;
        }

        /// Terrified (default, cowering) ↔ Being Carried (bool "Carried"). Null if the Mixamo clips are missing.
        static RuntimeAnimatorController CivilianController()
        {
            AnimationClip Clip(string file) => AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/Mixamo/" + file + ".fbx")
                .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            var scared = Clip("terrified");
            var carried = Clip("pose_beingcarried");
            if (!scared) return null;
            const string path = "Assets/Animations/Civilian.controller";
            AssetDatabase.DeleteAsset(path);
            var c = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
            c.AddParameter("Carried", AnimatorControllerParameterType.Bool);
            var sm = c.layers[0].stateMachine;
            var s1 = sm.AddState("Terrified"); s1.motion = scared;
            sm.defaultState = s1;
            if (carried)
            {
                var s2 = sm.AddState("BeingCarried"); s2.motion = carried;
                var a = s1.AddTransition(s2); a.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0, "Carried"); a.hasExitTime = false; a.duration = 0.2f;
                var b = s2.AddTransition(s1); b.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0, "Carried"); b.hasExitTime = false; b.duration = 0.3f;
            }
            return c;
        }

        static Transform SpawnPoint(Transform parent, Vector3 p)
        {
            var t = new GameObject("SpawnPoint").transform;
            t.SetParent(parent);
            t.position = p;
            return t;
        }

        // wall along Z at x, full depth, with a door gap
        static void WallX(Transform parent, Material m, float x, float _, float gapCenter, float gapW)
        {
            float z0 = -ZHalf, z1 = ZHalf, g0 = gapCenter - gapW / 2f, g1 = gapCenter + gapW / 2f;
            if (gapW <= 0f || g0 > z1) { P.Box("Wall", new Vector3(x, H / 2, 0f), new Vector3(0.25f, H, ZHalf * 2), m, parent); return; }
            P.Box("Wall", new Vector3(x, H / 2, (z0 + g0) / 2f), new Vector3(0.25f, H, g0 - z0), m, parent);
            P.Box("Wall", new Vector3(x, H / 2, (g1 + z1) / 2f), new Vector3(0.25f, H, z1 - g1), m, parent);
            P.Box("Lintel", new Vector3(x, (2.2f + H) / 2f, gapCenter), new Vector3(0.25f, H - 2.2f, gapW), m, parent);
        }

        // wall along X at z, from x0 to x1, with a window opening (1.0–2.0 m high)
        static void WallZ(Transform parent, Material m, float z, float x0, float x1, float windowX, float windowW)
        {
            float w0 = windowX - windowW / 2f, w1 = windowX + windowW / 2f;
            P.Box("Wall", new Vector3((x0 + w0) / 2f, H / 2, z), new Vector3(w0 - x0, H, 0.25f), m, parent);
            P.Box("Wall", new Vector3((w1 + x1) / 2f, H / 2, z), new Vector3(x1 - w1, H, 0.25f), m, parent);
            P.Box("Sill", new Vector3(windowX, 0.5f, z), new Vector3(windowW, 1.0f, 0.25f), m, parent);
            P.Box("Head", new Vector3(windowX, 2.5f, z), new Vector3(windowW, 1.0f, 0.25f), m, parent);
        }

        public static Material SmokeMaterial()
        {
            const string path = "Assets/Thermal/M_Smoke.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            var tex = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
            if (tex) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static Material GlassMaterial()
        {
            var m = P.Mat("M_Glass", new Color(0.7f, 0.85f, 0.95f, 0.25f));
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            return m;
        }
    }
}
