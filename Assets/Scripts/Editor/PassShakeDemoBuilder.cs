using System.Linq;
using FlameAndBlame.Pass;
using FlameAndBlame.Player;
using StarterAssets;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Tools > Flame And Blame > Build PASS SHAKE Demo
    /// Builds Assets/Scenes/PassShakeDemo.unity – a small interior with three zones:
    ///  A (west)   basic training: manual PASS + Q/E shaking
    ///  B (middle) physical props of different masses to carry / knock over
    ///  C (east)   fires, a hose with a nozzle and an AI teammate whose PASS is beeping
    /// The playable firefighter is the Starter Assets ThirdPersonController with the Jucho firefighter model.
    /// </summary>
    public static class PassShakeDemoBuilder
    {
        const string ScenePath = "Assets/Scenes/PassShakeDemo.unity";
        const string Tpc = "Assets/Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/";
        const string JuchoChar = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/Character/";
        const string J = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";
        const string Vfx = "Assets/Assets/VFXPACK_FIRE_WALLCOEUR/Prefab/";
        const string MatDir = "Assets/Materials/PassDemo/";

        const float HalfX = 18f, HalfZ = 7f, WallH = 3f;

        [MenuItem("Tools/Flame And Blame/Build PASS SHAKE Demo")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildNoPrompt();
        }

        public static void BuildNoPrompt()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Object.DestroyImmediate(GameObject.Find("Main Camera"));
            System.IO.Directory.CreateDirectory(MatDir);

            var sun = Object.FindFirstObjectByType<Light>();
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            sun.intensity = 1.1f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);

            var level = new GameObject("Level").transform;
            BuildRoom(level);

            var controller = FirefighterFPSceneBuilder.BuildAnimatorController();

            // ---- player (Zone A)
            var player = CreatePlayer(new Vector3(-14f, 0.05f, 0f), 90f, controller);

            // ---- Zone B props
            var props = Group("Props_ZoneB", level);
            Grab(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(-3.5f, 0, 2.5f), 3f, props, "Box (3 kg)");
            Grab(Lpi + "20_Utility/SM_LPI_Util_Bucket_01.prefab", new Vector3(-2.2f, 0, 2.8f), 2f, props, "Bucket (2 kg)");
            Grab(Lpi + "20_Utility/SM_LPI_Util_Toolbox_01.prefab", new Vector3(-1f, 0, 2.6f), 6f, props, "Toolbox (6 kg)");
            AddExtinguisherSpray(Grab(Lpi + "20_Utility/SM_LPI_Util_Extinguisher_01.prefab", new Vector3(0.3f, 0, 2.9f), 8f, props, "Extinguisher (8 kg)"));
            Grab(J + "Equipment/Canister.prefab", new Vector3(1.6f, 0, 2.7f), 16f, props, "Canister (16 kg)", 0.5f);
            Grab(J + "Equipment/Axe.prefab", new Vector3(2.9f, 0.4f, 2.6f), 3f, props, "Axe (3 kg)", 0.9f, lying: true);

            Dyn(Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab", new Vector3(-3f, 0, -2.5f), 6f, props, yaw: 30);
            Dyn(Lpi + "13_Lighting/SM_LPI_Light_Floor_01.prefab", new Vector3(-1.5f, 0, -3.2f), 5f, props);
            Dyn(Lpi + "05_Tables/SM_LPI_Table_Side_01.prefab", new Vector3(0f, 0, -2.6f), 10f, props);
            Dyn(Lpi + "06_Storage/SM_LPI_Storage_Bookcase_01.prefab", new Vector3(3.8f, 0, -5.9f), 35f, props);
            // crate tower – shake next to it to topple it
            float top = 0.01f;
            for (int i = 0; i < 4; i++)
                top = FirefighterFPSceneBuilder.GetBounds(Dyn(Lpi + "20_Utility/SM_LPI_Util_Crate_01.prefab", new Vector3(2f, top + 0.005f, -2.8f), 3f, props)).max.y;

            // ---- Zone C: fires, hose, buddy
            var zoneC = Group("ZoneC", level);
            var fires = Group("Fires", zoneC);
            FirefighterPrototypeSceneBuilder.AddFire(Vfx + "VFX_Fire.prefab", new Vector3(16f, 0, 4f), fires, 100f);
            FirefighterPrototypeSceneBuilder.AddFire(Vfx + "VFX_Fire.prefab", new Vector3(16.5f, 0, 0f), fires, 100f);
            FirefighterPrototypeSceneBuilder.AddFire(Vfx + "VFX_GroundFire_Circle.prefab", new Vector3(15.5f, 0, -4f), fires, 80f);
            Dyn(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(13.5f, 0, 1.8f), 3f, zoneC);
            Dyn(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(13.8f, 0, -1.6f), 3f, zoneC, yaw: 20);
            Dyn(Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab", new Vector3(12.5f, 0, -3.5f), 6f, zoneC, yaw: -60);
            CreateHose(zoneC);

            CreateBuddy(new Vector3(10.5f, 0.05f, 3.2f), -120f, controller);

            Labels(level);

            EditorSceneManager.SaveScene(scene, ScenePath);
            FirefighterFPSceneBuilder.AddToBuildSettings(ScenePath);
            Selection.activeGameObject = player;
            Debug.Log($"[PassDemo] Scene created: {ScenePath}");
        }

        // ======================================================== characters

        public static GameObject CreatePlayer(Vector3 pos, float yaw, UnityEditor.Animations.AnimatorController controller)
        {
            // plain camera + brain (the Starter Assets camera prefab carries renderer/post settings that don't match this project's URP asset)
            var mainCam = new GameObject("MainCamera") { tag = "MainCamera" };
            var cam = mainCam.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 1000f; cam.fieldOfView = 50f;
            mainCam.AddComponent<AudioListener>();
            mainCam.AddComponent<CinemachineBrain>();
            var root = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Tpc + "PlayerArmature.prefab"));
            var vcamGo = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Tpc + "PlayerFollowCamera.prefab"));
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = "Firefighter_Player";
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));

            // replace the robot with the firefighter; TPC drives no Animator on the root (it checks TryGetComponent)
            Object.DestroyImmediate(root.GetComponent<Animator>());
            foreach (var n in new[] { "Geometry", "Skeleton" })
            {
                var t = root.transform.Find(n);
                if (t) Object.DestroyImmediate(t.gameObject);
            }

            var tpc = root.GetComponent<ThirdPersonController>();
            var vcam = vcamGo.GetComponent<CinemachineCamera>();
            vcam.Follow = tpc.CinemachineCameraTarget.transform;
            // pull the camera back so the whole upper body (and the shake) stays readable
            var follow = vcamGo.GetComponent<CinemachineThirdPersonFollow>();
            follow.CameraDistance = 4f;
            follow.ShoulderOffset = new Vector3(0.6f, -0.15f, 0f);
            follow.VerticalArmLength = 0.2f;

            SetupFirefighter(root, JuchoChar + "Firefighter.prefab", controller, isPlayer: true, label: "YOU");
            return root;
        }

        public static GameObject CreateBuddy(Vector3 pos, float yaw, UnityEditor.Animations.AnimatorController controller)
        {
            var root = new GameObject("Firefighter_Buddy_AI");
            root.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var cc = root.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.93f, 0);
            SetupFirefighter(root, JuchoChar + "FirefighterOrange.prefab", controller, isPlayer: false, label: "BUDDY");
            // its own extinguisher, right next to it – the AI fetches it and fights fires with the same spray system
            var ext = Grab("Assets/Assets/LowPolyInteriorsFree/Prefabs/20_Utility/SM_LPI_Util_Extinguisher_01.prefab",
                pos + root.transform.right * 0.7f + Vector3.up * 0.01f, 8f, null, "Extinguisher_Buddy");
            AddExtinguisherSpray(ext);
            root.GetComponent<FirefighterBuddyAI>().SetTool(ext.GetComponent<Grabbable>());
            var sensor = new SerializedObject(root.GetComponent<PassTriggerSensor>());
            sensor.FindProperty("inactivityTime").floatValue = 45f; // spraying still for too long → PASS goes off (funny, not constant)
            sensor.ApplyModifiedPropertiesWithoutUndo();
            return root;
        }

        static void SetupFirefighter(GameObject root, string modelPath, UnityEditor.Animations.AnimatorController controller, bool isPlayer, string label)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath), root.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var b = FirefighterFPSceneBuilder.GetBounds(model);
            model.transform.localScale *= 1.8f / b.size.y;
            b = FirefighterFPSceneBuilder.GetBounds(model);
            model.transform.position += Vector3.up * (root.transform.position.y - b.min.y);

            var animator = model.GetComponentInChildren<Animator>();
            if (!animator) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            if (!animator.avatar || !animator.avatar.isHuman)
            {
                // humanoid avatar from the source FBX, so Mixamo clips retarget onto the Jucho rig
                var fbx = PrefabUtility.GetCorrespondingObjectFromOriginalSource(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
                var av = fbx ? AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(fbx)).OfType<Avatar>().FirstOrDefault() : null;
                if (av) animator.avatar = av;
            }
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var driver = root.AddComponent<FirefighterAnimatorDriver>();
            driver.animator = animator;
            driver.characterController = root.GetComponent<CharacterController>();

            Transform Bone(string n) => model.GetComponentsInChildren<Transform>(true).First(t => t.name == n);
            var chest = Bone("spine.003");
            Vector3 fwd = root.transform.forward, right = root.transform.right;

            // components
            var motor = root.AddComponent<FirefighterShakeMotor>();
            var pass = root.AddComponent<PassController>();
            var anim = root.AddComponent<FirefighterShakeAnimation>();
            anim.Configure(motor, root.transform,
                new[] { Bone("spine.001"), Bone("spine.002"), Bone("spine.003") }, Bone("spine.006"),
                Bone("shoulder.L"), Bone("shoulder.R"), Bone("upper_arm.L"), Bone("upper_arm.R"), chest);
            root.AddComponent<CharacterImpulseReceiver>();
            root.AddComponent<FlameAndBlame.Gameplay.RespawnBelow>();

            var holder = root.AddComponent<HeldObjectHolder>();
            holder.Configure(motor, chest, isPlayer, Mat("M_GrabMarker", new Color(1f, 0.85f, 0.1f), emissive: true));

            root.AddComponent<ShakeInteraction>().Configure(motor, holder);
            var buddy = root.AddComponent<BuddyShakeInteraction>();
            buddy.Configure(motor);
            root.AddComponent<PassTriggerSensor>().Configure(pass, inactivity: !isPlayer);
            root.AddComponent<ArmReach>().Configure(holder, buddy, Bone("upper_arm.L"), Bone("forearm.L"), Bone("hand.L"), Bone("upper_arm.R"), Bone("forearm.R"), Bone("hand.R"));
            root.AddComponent<FlameAndBlame.Gameplay.ShakeFX>();
            root.AddComponent<FlameAndBlame.Gameplay.PassAlarmIcon>();

            // feedback: device on the chest strap + light + audio
            var device = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            device.name = "PASS_Indicator";
            Object.DestroyImmediate(device.GetComponent<Collider>());
            device.transform.localScale = Vector3.one * 0.09f;
            device.transform.position = root.transform.position + Vector3.up * 1.32f + fwd * 0.2f - right * 0.12f;
            device.transform.SetParent(chest, true);
            device.GetComponent<Renderer>().sharedMaterial = Mat("M_PassIndicator", Color.green, emissive: true);
            device.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var light = new GameObject("PASS_Light").AddComponent<Light>();
            light.type = LightType.Point; light.range = 2.2f; light.intensity = 0.2f;
            light.transform.SetParent(device.transform, false);
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 0.6f; audio.minDistance = 4f; audio.maxDistance = 30f;
            root.AddComponent<PassAlarmFeedback>().Configure(pass, audio, device.GetComponent<Renderer>(), light);

            root.AddComponent<PassProgressUI>().Configure(pass, holder, buddy, isPlayer ? PassProgressUI.Mode.Hud : PassProgressUI.Mode.WorldSpace, label);

            if (isPlayer)
            {
                root.AddComponent<PassInputAdapter>().Configure(pass, holder, buddy);
            }
            else
            {
                root.AddComponent<FirefighterBuddyAI>().Configure(pass, buddy);
                var so = new SerializedObject(pass);
                so.FindProperty("startInAlarm").boolValue = true;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ======================================================== hose

        static void CreateHose(Transform parent) => CreateHose(parent, new Vector3(7.2f, 0, -5.6f), new Vector3(8.6f, 0.15f, -4.6f));

        public static void CreateHose(Transform parent, Vector3 originPos, Vector3 nozzlePos)
        {
            var origin = Place(J + "Equipment/CoiledFireHoseYellow.prefab", originPos, 0, parent);
            FitSize(origin, 0.8f);
            StripColliders(origin);
            origin.AddComponent<BoxCollider>();
            var hoseOut = new GameObject("HoseOutlet").transform;
            hoseOut.SetParent(origin.transform, false);
            hoseOut.position = origin.transform.position + Vector3.up * 0.3f;

            // nozzle root defines the spray axis (+Z); the model is aligned with its longest axis along +Z
            var nozzle = new GameObject("HoseNozzle");
            nozzle.transform.position = nozzlePos;
            var visual = Place(J + "Equipment/Nozzle.prefab", nozzle.transform.position, 0, nozzle.transform);
            StripColliders(visual);
            FitSize(visual, 0.55f);
            var vb = FirefighterFPSceneBuilder.GetBounds(visual);
            if (vb.size.x > vb.size.z && vb.size.x > vb.size.y) visual.transform.Rotate(0, -90, 0, Space.World);
            else if (vb.size.y > vb.size.z) visual.transform.Rotate(90, 0, 0, Space.World);
            vb = FirefighterFPSceneBuilder.GetBounds(visual);
            visual.transform.position += nozzle.transform.position - vb.center;
            var col = nozzle.AddComponent<CapsuleCollider>();
            col.direction = 2; col.height = 0.55f; col.radius = 0.06f;

            var rb = nozzle.AddComponent<Rigidbody>();
            rb.mass = 2.5f; rb.linearDamping = 0.5f; rb.angularDamping = 2f;
            nozzle.AddComponent<FlameAndBlame.Gameplay.RespawnBelow>();
            var g = nozzle.AddComponent<Grabbable>();
            g.gripPoint = new Vector3(0, 0, -0.12f);
            g.followSpring = 1200f; g.followDamper = 60f;
            g.rotationSpring = 220f; g.rotationDamper = 10f;   // keeps pointing roughly forward, still sways
            g.breakForce = 2500f; g.shakeImpulse = 2.2f;

            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(nozzle.transform, false);
            muzzle.localPosition = new Vector3(0, 0, 0.3f);

            var ps = CreateSpray(muzzle, "M_Water", new Color(0.6f, 0.8f, 1f, 0.7f), 13f);

            var lineGo = new GameObject("HoseLine");
            lineGo.transform.SetParent(parent);
            var line = lineGo.AddComponent<LineRenderer>();
            line.widthMultiplier = 0.08f;
            line.sharedMaterial = Mat("M_Hose", new Color(0.95f, 0.75f, 0.1f));
            line.numCapVertices = 2;
            line.useWorldSpace = true;

            var hose = nozzle.AddComponent<HoseNozzle>();
            hose.Configure(muzzle, hoseOut, ps, line);
            nozzle.transform.SetParent(parent, true);
        }

        /// Makes a grabbed extinguisher usable: foam spray from its top, forward, short range, no hose.
        public static void AddExtinguisherSpray(GameObject go)
        {
            var b = FirefighterFPSceneBuilder.GetBounds(go);
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(go.transform, false);
            muzzle.position = new Vector3(b.center.x, b.max.y - 0.05f, b.center.z) + go.transform.forward * (b.extents.z + 0.05f);
            muzzle.rotation = Quaternion.LookRotation(go.transform.forward, Vector3.up);
            var ps = CreateSpray(muzzle, "M_Foam", new Color(0.95f, 0.95f, 0.95f, 0.85f), 8f);
            go.AddComponent<HoseNozzle>().Configure(muzzle, null, ps, null, sprayRange: 5.5f, extinguishPerSecond: 40f, push: 25f, recoilNozzle: 10f, recoilHolder: 0.2f);
        }

        static ParticleSystem CreateSpray(Transform muzzle, string matName, Color color, float speed)
        {
            var go = new GameObject("WaterSpray");
            go.transform.SetParent(muzzle, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 0.8f;
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = color;
            main.gravityModifier = 0.7f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 800;
            var em = ps.emission; em.rateOverTime = 220f;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 4f; sh.radius = 0.02f;
            var colm = ps.collision; colm.enabled = true; colm.type = ParticleSystemCollisionType.World;
            colm.bounce = 0.1f; colm.lifetimeLoss = 0.5f; colm.quality = ParticleSystemCollisionQuality.Low;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatDir + matName + ".mat");
            if (!mat)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                mat.SetColor("_BaseColor", color);
                AssetDatabase.CreateAsset(mat, MatDir + matName + ".mat");
            }
            r.sharedMaterial = mat;
            return ps;
        }

        // ======================================================== level

        static void BuildRoom(Transform level)
        {
            var floorMat = Mat("M_Floor", new Color(0.55f, 0.53f, 0.5f));
            var wallMat = Mat("M_Wall", new Color(0.82f, 0.78f, 0.7f));
            var zoneMats = new[] { Mat("M_ZoneA", new Color(0.35f, 0.55f, 0.75f)), Mat("M_ZoneB", new Color(0.55f, 0.7f, 0.4f)), Mat("M_ZoneC", new Color(0.75f, 0.45f, 0.35f)) };

            Box("Floor", new Vector3(0, -0.1f, 0), new Vector3(HalfX * 2 + 0.6f, 0.2f, HalfZ * 2 + 0.6f), floorMat, level);
            for (int i = 0; i < 3; i++)
                Box($"ZoneMat_{(char)('A' + i)}", new Vector3(-12f + i * 12f, 0.005f, 0), new Vector3(11f, 0.01f, HalfZ * 2 - 1f), zoneMats[i], level, collider: false);

            Box("Wall_N", new Vector3(0, WallH / 2, HalfZ), new Vector3(HalfX * 2, WallH, 0.3f), wallMat, level);
            Box("Wall_S", new Vector3(0, WallH / 2, -HalfZ), new Vector3(HalfX * 2, WallH, 0.3f), wallMat, level);
            Box("Wall_W", new Vector3(-HalfX, WallH / 2, 0), new Vector3(0.3f, WallH, HalfZ * 2), wallMat, level);
            Box("Wall_E", new Vector3(HalfX, WallH / 2, 0), new Vector3(0.3f, WallH, HalfZ * 2), wallMat, level);
            // dividers with a 3 m doorway
            foreach (float x in new[] { -6f, 6f })
            {
                float seg = HalfZ - 1.5f;
                Box("Divider", new Vector3(x, WallH * 0.35f, 1.5f + seg / 2), new Vector3(0.3f, WallH * 0.7f, seg), wallMat, level);
                Box("Divider", new Vector3(x, WallH * 0.35f, -1.5f - seg / 2), new Vector3(0.3f, WallH * 0.7f, seg), wallMat, level);
            }

            // a bit of set dressing (static)
            var deco = Group("Deco", level);
            Place(Lpi + "20_Utility/SM_LPI_Util_ShelfRack_01.prefab", new Vector3(-16.8f, 0, 5.8f), 90, deco);
            Place(Lpi + "20_Utility/SM_LPI_Util_Workbench_01.prefab", new Vector3(-10f, 0, 6.2f), 180, deco);
            Place(Lpi + "15_Plants/SM_LPI_Plant_Monstera_01.prefab", new Vector3(-7f, 0, -6.2f), 0, deco);
            Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_01.prefab", new Vector3(11f, 0, 6.1f), 180, deco);
            Place(Lpi + "05_Tables/SM_LPI_Table_Coffee_01.prefab", new Vector3(11f, 0, 4.7f), 0, deco);
            Place(Lpi + "16_Textiles/SM_LPI_Text_RugRect_01.prefab", new Vector3(12f, 0.01f, 0f), 90, deco);
        }

        static void Labels(Transform level)
        {
            Label("ZONE A · BASIC TRAINING\nT = trigger PASS   Q / E = shake (alternate!)", new Vector3(-12f, 2.4f, 6.7f), level);
            Label("ZONE B · PHYSICS\nF = grab · shake while holding · bump the crates", new Vector3(0f, 2.4f, 6.7f), level);
            Label("ZONE C · FIREFIGHTING CHAOS\nGrab the nozzle (F), hold LMB to spray.\nYour buddy's PASS is beeping: F on him + Q/E", new Vector3(12f, 2.6f, -6.7f), level, 180f);
        }

        // ======================================================== helpers

        public static Transform Group(string n, Transform p) { var t = new GameObject(n).transform; t.SetParent(p); return t; }

        public static GameObject Place(string path, Vector3 pos, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { Debug.LogWarning($"[PassDemo] Missing prefab {path}"); return new GameObject("MISSING " + path); }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0) * prefab.transform.rotation);
            return go;
        }

        /// Dynamic prop: convex box collider fitted to the visuals + Rigidbody. Sits on the floor at pos.
        public static GameObject Dyn(string path, Vector3 pos, float mass, Transform parent, float yaw = 0f, float fit = 0f, bool stackOnY = false, bool lying = false)
        {
            var go = Place(path, Vector3.zero, yaw, parent);
            if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (fit > 0f) FitSize(go, fit);
            if (lying) go.transform.Rotate(90f, 0, 0, Space.World);
            StripColliders(go);
            var b = FirefighterFPSceneBuilder.GetBounds(go);
            go.transform.position += new Vector3(pos.x - b.center.x, pos.y - b.min.y, pos.z - b.center.z);
            b = FirefighterFPSceneBuilder.GetBounds(go);
            var bc = go.AddComponent<BoxCollider>();
            // AABB → local box (props are placed upright, so this is a good fit)
            bc.center = go.transform.InverseTransformPoint(b.center);
            Vector3 ls = go.transform.lossyScale;
            Vector3 size = Quaternion.Inverse(go.transform.rotation) * b.size;
            bc.size = new Vector3(Mathf.Abs(size.x / ls.x), Mathf.Abs(size.y / ls.y), Mathf.Abs(size.z / ls.z));
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            go.AddComponent<FlameAndBlame.Gameplay.RespawnBelow>();
            return go;
        }

        public static GameObject Grab(string path, Vector3 pos, float mass, Transform parent, string displayName, float fit = 0f, bool lying = false)
        {
            var go = Dyn(path, pos, mass, parent, fit: fit, lying: lying);
            go.name = displayName;
            var g = go.AddComponent<Grabbable>();
            var rb = go.GetComponent<Rigidbody>();
            g.gripPoint = go.transform.InverseTransformPoint(rb.worldCenterOfMass + Vector3.up * 0.1f);
            // light items flail, heavy ones lag – same joint, the mass does the work
            g.followSpring = 700f + mass * 60f;
            g.followDamper = 25f + mass * 2f;
            g.rotationSpring = 15f + mass * 4f;
            g.rotationDamper = 1f + mass * 0.2f;
            g.maxHoldForce = 400f + mass * 40f;
            g.breakForce = 900f + mass * 70f;
            g.shakeImpulse = 3f + mass * 0.4f;
            return go;
        }

        public static void StripColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
        }

        public static void FitSize(GameObject go, float maxDim)
        {
            var b = FirefighterFPSceneBuilder.GetBounds(go);
            float m = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (m > 0.001f) go.transform.localScale *= maxDim / m;
        }

        public static GameObject Box(string n, Vector3 pos, Vector3 size, Material mat, Transform parent, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(parent);
            go.transform.position = pos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.isStatic = true;
            return go;
        }

        public static void Label(string text, Vector3 pos, Transform parent, float yaw = 0f)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = 0.06f;
            tm.fontSize = 60;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.15f, 0.15f, 0.15f);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        }

        public static Material Mat(string n, Color c, bool emissive = false)
        {
            string path = MatDir + n + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetColor("_BaseColor", c);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", c);
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
