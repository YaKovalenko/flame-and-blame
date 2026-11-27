using System.Linq;
using FlameAndBlame.Player;
using StarterAssets;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Tools > Flame And Blame > Build Firefighter FP Scene
    /// Creates Assets/Scenes/FirefighterFP.unity with the Starter Assets First Person Controller
    /// driving the Jucho firefighter model.
    /// </summary>
    public static class FirefighterFPSceneBuilder
    {
        const string FpPrefabs = "Assets/Assets/Starter Assets/Runtime/FirstPersonController/Prefabs/";
        const string PlayerCapsulePath = FpPrefabs + "PlayerCapsule.prefab";
        const string MainCameraPath = FpPrefabs + "MainCamera.prefab";
        const string FollowCameraPath = FpPrefabs + "PlayerFollowCamera.prefab";

        const string FirefighterFbx = "Assets/Assets/Jucho/FirefightersPack/Models/Exports/Characters/Firefighter.fbx";
        const string FirefighterPrefab = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/Character/Firefighter.prefab";

        const string ControllerPath = "Assets/Animations/Firefighter_FP.controller";
        const string ScenePath = "Assets/Scenes/FirefighterFP.unity";

        const float TargetHeight = 1.8f;   // metres
        const float EyeHeightRatio = 0.93f;
        const float EyeForwardOffset = 0.15f; // push camera in front of the face to avoid clipping

        [InitializeOnLoadMethod]
        static void AutoBuildOnce()
        {
            if (System.IO.File.Exists(ScenePath) || SessionState.GetBool("FirefighterFP_AutoBuilt", false)) return;
            SessionState.SetBool("FirefighterFP_AutoBuilt", true);
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                Build();
            };
        }

        [MenuItem("Tools/Flame And Blame/Build Firefighter FP Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var controller = BuildAnimatorController();
            if (!controller) return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            // Default "Main Camera" gets replaced by the Starter Assets one (with CinemachineBrain).
            var defaultCam = GameObject.Find("Main Camera");
            if (defaultCam) Object.DestroyImmediate(defaultCam);

            // Ground
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 10f);

            var player = CreatePlayer(Vector3.zero, 0f, controller);
            if (!player) return;

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            Selection.activeGameObject = player;
            Debug.Log($"[FirefighterFP] Scene created: {ScenePath}");
        }

        /// <summary>Spawns FP controller + cameras + animated firefighter body into the open scene.</summary>
        public static GameObject CreatePlayer(Vector3 position, float yaw, AnimatorController controller = null)
        {
            if (!controller) controller = BuildAnimatorController();
            if (!controller) return null;

            var mainCam = Spawn(MainCameraPath);
            var player = Spawn(PlayerCapsulePath);
            var followCam = Spawn(FollowCameraPath);
            if (!mainCam || !player || !followCam) return null;

            player.name = "FirefighterPlayer";
            player.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            var fpc = player.GetComponent<FirstPersonController>();
            fpc.GroundLayers = Physics.AllLayers & ~(1 << 2); // everything except Ignore Raycast

            // Hide the placeholder capsule mesh
            var capsuleVisual = player.transform.Find("Capsule");
            if (capsuleVisual) capsuleVisual.gameObject.SetActive(false);

            // Firefighter model
            var modelSource = AssetDatabase.LoadAssetAtPath<GameObject>(FirefighterPrefab);
            if (!modelSource) modelSource = AssetDatabase.LoadAssetAtPath<GameObject>(FirefighterFbx);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(modelSource, player.transform);
            model.name = "FirefighterModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            // Normalize model height
            var bounds = GetBounds(model);
            if (bounds.size.y > 0.01f)
            {
                model.transform.localScale *= TargetHeight / bounds.size.y;
                bounds = GetBounds(model);
                model.transform.localPosition += Vector3.up * (player.transform.position.y - bounds.min.y);
            }

            var animator = model.GetComponentInChildren<Animator>();
            if (!animator) animator = model.AddComponent<Animator>();
            if (!animator.avatar)
                animator.avatar = AssetDatabase.LoadAllAssetsAtPath(FirefighterFbx).OfType<Avatar>().FirstOrDefault();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var driver = player.AddComponent<FirefighterAnimatorDriver>();
            driver.animator = animator;
            driver.characterController = player.GetComponent<CharacterController>();

            // Fit CharacterController to the model
            var cc = player.GetComponent<CharacterController>();
            cc.height = TargetHeight;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, TargetHeight * 0.5f + cc.skinWidth, 0f);

            // Eyes
            var camRoot = fpc.CinemachineCameraTarget.transform;
            camRoot.localPosition = new Vector3(0f, TargetHeight * EyeHeightRatio, EyeForwardOffset);

            var vcam = followCam.GetComponent<CinemachineCamera>();
            vcam.Follow = camRoot;
            var lens = vcam.Lens;
            lens.NearClipPlane = 0.05f;
            vcam.Lens = lens;

            // Body shadows look nicer in first person; body is still rendered (visible when looking down).
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                r.shadowCastingMode = ShadowCastingMode.On;

            return player;
        }

        public static GameObject Spawn(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { Debug.LogError($"[FirefighterFP] Prefab not found: {path}"); return null; }
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        }

        public static Bounds GetBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// Returns an empty controller at <paramref name="path"/> with one blank base layer, reusing the existing asset
        /// (same GUID) when there is one, so scenes built earlier keep a valid reference.
        public static AnimatorController ResetController(string path)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!c) return AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
                if (sub && sub != c) Object.DestroyImmediate(sub, true);
            c.parameters = new AnimatorControllerParameter[0];
            c.layers = new AnimatorControllerLayer[0];
            c.AddLayer("Base Layer");
            EditorUtility.SetDirty(c);
            return c;
        }

        public static AnimatorController BuildAnimatorController()
        {
            // Make all firefighter clips loop
            var importer = (ModelImporter)AssetImporter.GetAtPath(FirefighterFbx);
            if (importer == null) { Debug.LogError("[FirefighterFP] Firefighter.fbx not found"); return null; }
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            if (clips.Any(c => !c.loopTime))
            {
                foreach (var c in clips) c.loopTime = true;
                importer.clipAnimations = clips;
                importer.SaveAndReimport();
            }

            var all = AssetDatabase.LoadAllAssetsAtPath(FirefighterFbx)
                .OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__"))
                .ToArray();
            Debug.Log("[FirefighterFP] Clips found: " + string.Join(", ", all.Select(c => c.name)));

            AnimationClip Find(string key) => all.FirstOrDefault(c => c.name.ToLower().Contains(key));
            var idle = Find("idle");
            var walk = Find("walk");
            var sprint = Find("sprint");
            var run = all.FirstOrDefault(c => c.name.ToLower().Contains("run") && c != sprint);

            if (!idle && !walk && !run)
            {
                Debug.LogError("[FirefighterFP] No idle/walk/run clips found in Firefighter.fbx");
                return null;
            }

            System.IO.Directory.CreateDirectory("Assets/Animations");
            // rebuild IN PLACE: deleting + recreating gives a new GUID and breaks every scene already referencing it
            var controller = ResetController(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);

            var state = controller.CreateBlendTreeInController("Locomotion", out var tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            if (idle) tree.AddChild(idle, 0f);
            if (walk) tree.AddChild(walk, 2f);
            if (run) tree.AddChild(run, 4f);   // FirstPersonController.MoveSpeed
            if (sprint) tree.AddChild(sprint, 6f); // FirstPersonController.SprintSpeed
            controller.layers[0].stateMachine.defaultState = state;
            AddMixamoLayers(controller);

            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>
        /// Optional Mixamo layers. Drop Humanoid FBX clips into Assets/Animations/Mixamo/ (names matter):
        ///   *carry* / *holding*  → "Carry" upper-body layer (needs Assets/Animations/Mixamo/UpperBody.mask)
        ///   *dance*              → "Dance" full-body override, weight driven by shake intensity (random clip per shake burst)
        ///   *terrified* / *panic*→ "Alarm" state on the Dance layer when PASS is beeping and nobody shakes
        /// Works only once the firefighter model is imported as Humanoid (see the setup notes).
        /// </summary>
        static void AddMixamoLayers(AnimatorController controller)
        {
            const string dir = "Assets/Animations/Mixamo";
            if (!AssetDatabase.IsValidFolder(dir)) return;
            var clips = AssetDatabase.FindAssets("t:AnimationClip", new[] { dir })
                .SelectMany(g => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)).OfType<AnimationClip>())
                .Where(c => !c.name.StartsWith("__preview__")).Distinct().ToArray();
            if (clips.Length == 0) return;
            AnimationClip Pick(params string[] keys) => clips.FirstOrDefault(c => keys.Any(k => c.name.ToLower().Contains(k)));
            var carry = Pick("carry", "holding");
            var dances = clips.Where(c => c.name.ToLower().Contains("dance")).ToArray();
            var panic = Pick("terrified", "panic", "scared");
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(dir + "/UpperBody.mask");
            if (!mask)
            {
                // arms + head only: legs keep walking, spine keeps the procedural shake
                mask = new AvatarMask();
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                {
                    var part = (AvatarMaskBodyPart)i;
                    bool on = part == AvatarMaskBodyPart.Head || part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm
                              || part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers;
                    mask.SetHumanoidBodyPartActive(part, on);
                }
                AssetDatabase.CreateAsset(mask, dir + "/UpperBody.mask");
            }

            if (carry)
            {
                controller.AddParameter("Carrying", AnimatorControllerParameterType.Bool);
                controller.AddLayer("Carry");
                var layers = controller.layers;
                var l = layers[layers.Length - 1];
                l.defaultWeight = 1f; l.avatarMask = mask;
                var empty = l.stateMachine.AddState("Empty");
                var hold = l.stateMachine.AddState("Hold"); hold.motion = carry;
                var t1 = empty.AddTransition(hold); t1.AddCondition(AnimatorConditionMode.If, 0, "Carrying"); t1.duration = 0.15f; t1.hasExitTime = false;
                var t2 = hold.AddTransition(empty); t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Carrying"); t2.duration = 0.2f; t2.hasExitTime = false;
                controller.layers = layers;
            }
            if (dances.Length > 0 || panic)
            {
                controller.AddParameter("Shake", AnimatorControllerParameterType.Float);
                controller.AddParameter("Alarm", AnimatorControllerParameterType.Bool);
                controller.AddParameter("DanceIndex", AnimatorControllerParameterType.Int);
                controller.AddParameter(new AnimatorControllerParameter { name = "DanceCount", type = AnimatorControllerParameterType.Int, defaultInt = dances.Length });
                controller.AddLayer("Dance");
                var layers = controller.layers;
                var l = layers[layers.Length - 1];
                l.defaultWeight = 0f; // driven by FirefighterAnimatorDriver
                var sm = l.stateMachine;
                var idle = sm.AddState("Idle");
                if (panic)
                {
                    var p = sm.AddState("Panic"); p.motion = panic;
                    var a = idle.AddTransition(p); a.AddCondition(AnimatorConditionMode.If, 0, "Alarm"); a.hasExitTime = false;
                    var b = p.AddTransition(idle); b.AddCondition(AnimatorConditionMode.IfNot, 0, "Alarm"); b.hasExitTime = false;
                }
                for (int di = 0; di < dances.Length; di++)
                {
                    var d = dances[di];
                    var s = sm.AddState(d.name); s.motion = d;
                    var any = sm.AddAnyStateTransition(s);
                    any.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Shake");
                    any.AddCondition(AnimatorConditionMode.Equals, di, "DanceIndex");
                    any.canTransitionToSelf = false; any.duration = 0.1f; any.hasExitTime = false;
                    var back = s.AddTransition(idle); back.AddCondition(AnimatorConditionMode.Less, 0.1f, "Shake"); back.duration = 0.25f; back.hasExitTime = false;
                }
                controller.layers = layers;
            }
            Debug.Log($"[FirefighterFP] Mixamo layers: carry={(carry ? carry.name : "-")} dances={dances.Length} panic={(panic ? panic.name : "-")}");
        }

        public static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
