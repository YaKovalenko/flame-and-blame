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
    public static class FirefighterFPSceneBuilder
    {
        const string FpPrefabs = "Assets/Assets/Starter Assets/Runtime/FirstPersonController/Prefabs/";
        const string FirefighterPrefab = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/Character/Firefighter.prefab";
        const string ScenePath = "Assets/Scenes/FirefighterFP.unity";
        const float TargetHeight = 1.8f;

        [InitializeOnLoadMethod]
        static void AutoBuildOnce()
        {
            if (System.IO.File.Exists(ScenePath) || SessionState.GetBool("FirefighterFP_AutoBuilt", false)) return;
            SessionState.SetBool("FirefighterFP_AutoBuilt", true);
            EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) Build(); };
        }

        [MenuItem("Tools/Flame And Blame/Build Firefighter FP Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var controller = FirefighterAnimator.Build();
            if (!controller) return;
            var scene = SceneKit.NewScene();
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 10f);
            var player = CreatePlayer(Vector3.zero, 0f, controller);
            if (player) SceneKit.Save(scene, ScenePath, player, "FirefighterFP");
        }

        public static GameObject CreatePlayer(Vector3 position, float yaw, AnimatorController controller = null)
        {
            if (!controller) controller = FirefighterAnimator.Build();
            if (!controller) return null;
            GameObject mainCam = SceneKit.Spawn(FpPrefabs + "MainCamera.prefab"), player = SceneKit.Spawn(FpPrefabs + "PlayerCapsule.prefab"), followCam = SceneKit.Spawn(FpPrefabs + "PlayerFollowCamera.prefab");
            if (!mainCam || !player || !followCam) return null;
            SceneKit.Pose(player, "FirefighterPlayer", position, yaw);
            var fpc = ConfigureController(player);
            AttachModel(player, controller);
            AttachCamera(followCam, fpc);
            return player;
        }

        static FirstPersonController ConfigureController(GameObject player)
        {
            var fpc = player.GetComponent<FirstPersonController>();
            fpc.GroundLayers = Physics.AllLayers & ~(1 << 2);
            var capsule = player.transform.Find("Capsule");
            if (capsule) capsule.gameObject.SetActive(false);
            var cc = player.GetComponent<CharacterController>();
            cc.height = TargetHeight;
            cc.radius = 0.3f;
            cc.center = new Vector3(0f, TargetHeight * 0.5f + cc.skinWidth, 0f);
            return fpc;
        }

        static void AttachModel(GameObject player, AnimatorController controller)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(FirefighterPrefab);
            if (!source) source = AssetDatabase.LoadAssetAtPath<GameObject>(FirefighterAnimator.Fbx);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, player.transform);
            model.name = "FirefighterModel";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            FitModel(player, model);
            SetupAnimator(player, model, controller);
        }

        static void FitModel(GameObject player, GameObject model)
        {
            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var r in model.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.On;
            var bounds = SceneKit.GetBounds(model);
            if (bounds.size.y <= 0.01f) return;
            model.transform.localScale *= TargetHeight / bounds.size.y;
            model.transform.localPosition += Vector3.up * (player.transform.position.y - SceneKit.GetBounds(model).min.y);
        }

        static void SetupAnimator(GameObject player, GameObject model, AnimatorController controller)
        {
            var animator = model.GetComponentInChildren<Animator>();
            if (!animator) animator = model.AddComponent<Animator>();
            if (!animator.avatar) animator.avatar = AssetDatabase.LoadAllAssetsAtPath(FirefighterAnimator.Fbx).OfType<Avatar>().FirstOrDefault();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var driver = player.AddComponent<FirefighterAnimatorDriver>();
            driver.animator = animator;
            driver.characterController = player.GetComponent<CharacterController>();
        }

        static void AttachCamera(GameObject followCam, FirstPersonController fpc)
        {
            var camRoot = fpc.CinemachineCameraTarget.transform;
            camRoot.localPosition = new Vector3(0f, TargetHeight * 0.93f, 0.15f);
            var vcam = followCam.GetComponent<CinemachineCamera>();
            vcam.Follow = camRoot;
            var lens = vcam.Lens;
            lens.NearClipPlane = 0.05f;
            vcam.Lens = lens;
        }
    }
}
