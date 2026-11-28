using System.Linq;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class PersonFactory
    {
        const string ModelPath = "Assets/Floreswa/Models/male02_2.fbx";
        const string CivilianControllerPath = "Assets/Animations/Civilian.controller";

        public static GameObject Person(Transform parent, string name, Vector3 pos, float yaw, AnimatorController ctrl,
            bool civilianLook, float temp, float internalTemp, RescueTarget.Kind kind, string delivery)
        {
            var root = SceneKit.Pivot(name, parent, pos, Quaternion.Euler(0f, yaw, 0f)).gameObject;
            var model = AttachModel(root, pos);
            if (civilianLook) Animate(model, ctrl); else Mannequin(model);
            AddPhysics(root, civilianLook ? 45f : 12f);
            ThermalSetup.AutoRegions(ThermalSetup.AddBody(root, ThermalSetup.Fabric, temp, internalTemp));
            var t = root.AddComponent<RescueTarget>(); t.kind = kind; t.deliveryName = delivery;
            if (civilianLook) root.AddComponent<CivilianAnimator>();
            return root;
        }

        static GameObject AttachModel(GameObject root, Vector3 pos)
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(src, root.transform);
            SceneKit.Unpack(model);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = src.transform.rotation;
            SceneKit.StripColliders(model);
            SceneKit.FitSize(model, 1.72f);
            model.transform.position += Vector3.up * (pos.y - SceneKit.GetBounds(model).min.y);
            return model;
        }

        static void Mannequin(GameObject model)
        {
            var plastic = MaterialKit.Mat("M_MannequinPlastic", new Color(0.92f, 0.9f, 0.86f));
            foreach (var r in model.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = Enumerable.Repeat(plastic, r.sharedMaterials.Length).ToArray();
            var anim = model.GetComponentInChildren<Animator>();
            if (anim) Object.DestroyImmediate(anim);
        }

        static void Animate(GameObject model, AnimatorController ctrl)
        {
            var anim = model.GetComponentInChildren<Animator>();
            if (!anim) anim = model.AddComponent<Animator>();
            anim.avatar = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<Avatar>().FirstOrDefault();
            anim.runtimeAnimatorController = CivilianController() ?? (RuntimeAnimatorController)ctrl;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        static void AddPhysics(GameObject root, float mass)
        {
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.86f, 0f); col.height = 1.72f; col.radius = 0.25f;
            var rb = root.AddComponent<Rigidbody>();
            rb.mass = mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.angularDamping = 2f;
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            AddGrip(root);
            root.AddComponent<RespawnBelow>();
        }

        static void AddGrip(GameObject root)
        {
            var g = root.AddComponent<Grabbable>();
            g.gripPoint = new Vector3(0f, 0.95f, 0f);
            g.holdEuler = new Vector3(0f, 0f, 90f);
            g.followSpring = 2500f; g.followDamper = 160f; g.maxHoldForce = 3000f; g.breakForce = 9000f;
            g.rotationSpring = 400f; g.rotationDamper = 30f; g.shakeImpulse = 8f;
        }

        static AnimationClip MixamoClip(string file) => AssetDatabase.LoadAllAssetsAtPath("Assets/Animations/Mixamo/" + file + ".fbx")
            .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));

        static RuntimeAnimatorController CivilianController()
        {
            var scared = MixamoClip("terrified");
            if (!scared) return null;
            var c = FirefighterAnimator.ResetController(CivilianControllerPath);
            c.AddParameter("Carried", AnimatorControllerParameterType.Bool);
            var sm = c.layers[0].stateMachine;
            var terrified = sm.AddState("Terrified"); terrified.motion = scared;
            sm.defaultState = terrified;
            if (MixamoClip("pose_beingcarried") is AnimationClip carried && carried) AddCarried(sm, terrified, carried);
            return c;
        }

        static void AddCarried(AnimatorStateMachine sm, AnimatorState terrified, AnimationClip carried)
        {
            var s = sm.AddState("BeingCarried");
            s.motion = carried;
            FirefighterAnimator.Link(terrified, s, AnimatorConditionMode.If, 0, "Carried", 0.2f);
            FirefighterAnimator.Link(s, terrified, AnimatorConditionMode.IfNot, 0, "Carried", 0.3f);
        }
    }
}
