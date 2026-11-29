using System;
using System.Linq;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using FlameAndBlame.Player;
using StarterAssets;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace FlameAndBlame.EditorTools
{
    public static class FirefighterFactory
    {
        const string Tpc = "Assets/Assets/Starter Assets/Runtime/ThirdPersonController/Prefabs/";
        const string Characters = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/Character/";
        const string Extinguisher = "Assets/Assets/LowPolyInteriorsFree/Prefabs/20_Utility/SM_LPI_Util_Extinguisher_01.prefab";

        public static GameObject CreatePlayer(Vector3 pos, float yaw, AnimatorController controller)
        {
            CreateMainCamera();
            var root = SceneKit.Spawn(Tpc + "PlayerArmature.prefab");
            var vcam = SceneKit.Spawn(Tpc + "PlayerFollowCamera.prefab");
            SceneKit.Unpack(root);
            SceneKit.Pose(root, "Firefighter_Player", pos, yaw);
            StripStarterVisual(root);
            SetupFollowCamera(vcam, root.GetComponent<ThirdPersonController>());
            Setup(root, Characters + "Firefighter.prefab", controller, true, "YOU");
            return root;
        }

        static void CreateMainCamera()
        {
            var go = new GameObject("MainCamera") { tag = "MainCamera" };
            var cam = go.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 1000f; cam.fieldOfView = 50f;
            go.AddComponent<AudioListener>();
            go.AddComponent<CinemachineBrain>();
        }

        static void StripStarterVisual(GameObject root)
        {
            Object.DestroyImmediate(root.GetComponent<Animator>());
            foreach (var n in new[] { "Geometry", "Skeleton" })
            {
                var t = root.transform.Find(n);
                if (t) Object.DestroyImmediate(t.gameObject);
            }
        }

        static void SetupFollowCamera(GameObject vcamGo, ThirdPersonController tpc)
        {
            vcamGo.GetComponent<CinemachineCamera>().Follow = tpc.CinemachineCameraTarget.transform;
            var follow = vcamGo.GetComponent<CinemachineThirdPersonFollow>();
            follow.CameraDistance = 4f;
            follow.ShoulderOffset = new Vector3(0.6f, -0.15f, 0f);
            follow.VerticalArmLength = 0.2f;
        }

        public static GameObject Puppet(Transform parent, string name, Vector3 pos, float yaw, AnimatorController ctrl, string prefab = "FirefighterOrange", float height = 1.8f)
        {
            var root = SceneKit.Pivot(name, parent, pos, Quaternion.Euler(0f, yaw, 0f));
            var model = PuppetModel(root, prefab, pos, yaw, height);
            var anim = model.GetComponentInChildren<Animator>();
            if (!anim) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            return root.gameObject;
        }

        static GameObject PuppetModel(Transform root, string prefab, Vector3 pos, float yaw, float height)
        {
            var model = SceneKit.Place(Characters + prefab + ".prefab", pos, yaw, root);
            SceneKit.Unpack(model);
            SceneKit.StripColliders(model);
            SceneKit.FitSize(model, height);
            model.transform.position += Vector3.up * (pos.y - SceneKit.GetBounds(model).min.y);
            return model;
        }

        public static GameObject CreateBuddy(Vector3 pos, float yaw, AnimatorController controller)
        {
            var root = new GameObject();
            SceneKit.Pose(root, "Firefighter_Buddy_AI", pos, yaw);
            var cc = root.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.93f, 0);
            Setup(root, Characters + "FirefighterOrange.prefab", controller, false, "BUDDY");
            var ext = PropKit.Grab(Extinguisher, pos + root.transform.right * 0.7f + Vector3.up * 0.01f, 8f, null, "Extinguisher_Buddy");
            HoseFactory.AddExtinguisherSpray(ext);
            root.GetComponent<FirefighterBuddyAI>().SetTool(ext.GetComponent<Grabbable>());
            SceneKit.SetProperty(root.GetComponent<PassTriggerSensor>(), "inactivityTime", 45f);
            return root;
        }

        static void Setup(GameObject root, string modelPath, AnimatorController controller, bool isPlayer, string label)
        {
            var model = AttachModel(root, modelPath);
            SetupAnimator(root, model, modelPath, controller);
            var bone = BoneFinder(model);
            var motor = root.AddComponent<FirefighterShakeMotor>();
            var pass = root.AddComponent<PassController>();
            var holder = AddShakeRig(root, motor, bone, isPlayer);
            var buddy = AddInteractions(root, motor, holder, pass, bone, isPlayer);
            AddPassDevice(root, bone("spine.003"), pass);
            AddBrain(root, pass, holder, buddy, isPlayer, label);
        }

        static GameObject AttachModel(GameObject root, string path)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), root.transform);
            SceneKit.Unpack(model);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            SceneKit.StripColliders(model);
            model.transform.localScale *= 1.8f / SceneKit.GetBounds(model).size.y;
            model.transform.position += Vector3.up * (root.transform.position.y - SceneKit.GetBounds(model).min.y);
            return model;
        }

        static void SetupAnimator(GameObject root, GameObject model, string path, AnimatorController controller)
        {
            var animator = model.GetComponentInChildren<Animator>();
            if (!animator) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            if ((!animator.avatar || !animator.avatar.isHuman) && FindAvatar(path) is Avatar av && av) animator.avatar = av;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var driver = root.AddComponent<FirefighterAnimatorDriver>();
            driver.animator = animator;
            driver.characterController = root.GetComponent<CharacterController>();
        }

        static Avatar FindAvatar(string path)
        {
            var fbx = PrefabUtility.GetCorrespondingObjectFromOriginalSource(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            return fbx ? AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(fbx)).OfType<Avatar>().FirstOrDefault() : null;
        }

        static Func<string, Transform> BoneFinder(GameObject model)
        {
            var all = model.GetComponentsInChildren<Transform>(true);
            return n => all.First(t => t.name == n);
        }

        static HeldObjectHolder AddShakeRig(GameObject root, FirefighterShakeMotor motor, Func<string, Transform> bone, bool isPlayer)
        {
            root.AddComponent<FirefighterShakeAnimation>().Configure(motor, root.transform,
                new[] { bone("spine.001"), bone("spine.002"), bone("spine.003") }, bone("spine.006"),
                bone("shoulder.L"), bone("shoulder.R"), bone("upper_arm.L"), bone("upper_arm.R"), bone("spine.003"));
            root.AddComponent<CharacterImpulseReceiver>();
            root.AddComponent<RespawnBelow>();
            var holder = root.AddComponent<HeldObjectHolder>();
            holder.Configure(motor, bone("spine.003"), isPlayer, MaterialKit.Mat("M_GrabMarker", new Color(1f, 0.85f, 0.1f), emissive: true));
            return holder;
        }

        static BuddyShakeInteraction AddInteractions(GameObject root, FirefighterShakeMotor motor, HeldObjectHolder holder, PassController pass, Func<string, Transform> bone, bool isPlayer)
        {
            root.AddComponent<ShakeInteraction>().Configure(motor, holder);
            var buddy = root.AddComponent<BuddyShakeInteraction>();
            buddy.Configure(motor);
            root.AddComponent<PassTriggerSensor>().Configure(pass, inactivity: !isPlayer);
            root.AddComponent<ArmReach>().Configure(holder, buddy, bone("upper_arm.L"), bone("forearm.L"), bone("hand.L"), bone("upper_arm.R"), bone("forearm.R"), bone("hand.R"));
            root.AddComponent<ShakeFX>();
            root.AddComponent<PassAlarmIcon>();
            return buddy;
        }

        static void AddPassDevice(GameObject root, Transform chest, PassController pass)
        {
            var device = CreateIndicator(root.transform, chest);
            var light = new GameObject("PASS_Light").AddComponent<Light>();
            light.type = LightType.Point; light.range = 2.2f; light.intensity = 0.2f;
            light.transform.SetParent(device.transform, false);
            var audio = root.AddComponent<AudioSource>();
            audio.playOnAwake = false; audio.spatialBlend = 0.6f; audio.minDistance = 4f; audio.maxDistance = 30f;
            root.AddComponent<PassAlarmFeedback>().Configure(pass, audio, device, light);
        }

        static Renderer CreateIndicator(Transform root, Transform chest)
        {
            var device = SceneKit.Primitive(PrimitiveType.Sphere, "PASS_Indicator", null, Vector3.zero, Vector3.one * 0.09f, MaterialKit.Mat("M_PassIndicator", Color.green, emissive: true), collider: false);
            device.transform.position = root.position + Vector3.up * 1.32f + root.forward * 0.2f - root.right * 0.12f;
            device.transform.SetParent(chest, true);
            var r = device.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            return r;
        }

        static void AddBrain(GameObject root, PassController pass, HeldObjectHolder holder, BuddyShakeInteraction buddy, bool isPlayer, string label)
        {
            root.AddComponent<PassProgressUI>().Configure(pass, holder, buddy, isPlayer ? PassProgressUI.Mode.Hud : PassProgressUI.Mode.WorldSpace, label);
            if (isPlayer) { root.AddComponent<PassInputAdapter>().Configure(pass, holder, buddy); return; }
            root.AddComponent<FirefighterBuddyAI>().Configure(pass, buddy);
            SceneKit.SetProperty(pass, "startInAlarm", true);
        }
    }
}
