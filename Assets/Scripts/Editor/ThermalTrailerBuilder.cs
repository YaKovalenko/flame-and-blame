using System.Linq;
using FlameAndBlame.Core;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class ThermalTrailerBuilder
    {
        public const string ScenePath = "Assets/Scenes/ThermalTrailer.unity";
        static readonly string[] PlayerParts = { "Firefighter_Player", "PlayerFollowCamera", "MissionGuide", "ThermalLabGuide" };
        static readonly Vector3[] StevePath = { new Vector3(-3.2f, 0f, -1.8f), new Vector3(-0.4f, 0f, -3.0f), new Vector3(2.0f, 0f, -3.4f), new Vector3(2.9f, 0f, -3.5f), new Vector3(3.1f, 0f, -4.9f) };

        [MenuItem("Tools/Flame And Blame/Build Thermal Trailer")]
        public static void Build()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildNoPrompt();
        }

        public static void BuildNoPrompt()
        {
            ThermalLabBuilder.BuildNoPrompt();
            var scene = EditorSceneManager.GetActiveScene();
            StripPlayer();
            var tic = CreateOperator();
            var pizza = AddPizza(Find("Zone_B_SmokeSearch"));
            RetuneLab();
            CreateDirector(Camera.main, tic, pizza);
            BuildFieldStories();
            SceneKit.Save(scene, ScenePath, null, "ThermalTrailer");
        }

        static Transform Find(string n) { var g = GameObject.Find(n); return g ? g.transform : null; }
        static ThermalBody Body(string n) { var t = Find(n); return t ? t.GetComponentInChildren<ThermalBody>() : null; }
        static InteractiveDoor Door(string n) { var t = Find(n); return t ? t.GetComponentInChildren<InteractiveDoor>() : null; }

        static void StripPlayer()
        {
            foreach (var t in PlayerParts.Select(Find).Where(t => t)) Object.DestroyImmediate(t.gameObject);
            var cam = Camera.main;
            var brain = cam.GetComponent<CinemachineBrain>();
            if (brain) Object.DestroyImmediate(brain);
            cam.gameObject.AddComponent<SmokeVisibility>().Configure(null, null);
        }

        static ThermalCameraController CreateOperator()
        {
            var op = new GameObject("Firefighter_YOU");
            var tic = ThermalSetup.AddThermalCamera(op, false);
            foreach (var r in op.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            return tic;
        }

        static Transform AddPizza(Transform lab)
        {
            var pizza = SceneKit.Box("Pizza_Hot", new Vector3(-9.6f, 0.03f, 2.2f), new Vector3(0.42f, 0.04f, 0.42f), ThermalProps.Pizza, lab);
            ThermalProps.Hot(pizza, ThermalSetup.Storage, 88f, 88f);
            SceneKit.Box("PizzaBox", new Vector3(-9.6f, 0.005f, 2.2f), new Vector3(0.5f, 0.01f, 0.5f), MaterialKit.Mat("M_PizzaBox", new Color(0.75f, 0.65f, 0.5f)), lab, false).isStatic = false;
            return pizza.transform;
        }

        static void RetuneLab()
        {
            var pot = Body("Saucepan_Hot");
            if (pot) { pot.internalTemperature = 185f; pot.SetTemperature(185f); }
            var mannequin = Body("Mannequin");
            if (mannequin) mannequin.SetTemperature(30f);
            foreach (var b in Find("Closet_FrontPanels").GetComponentsInChildren<ThermalBody>())
                b.SetTemperature(Mathf.Lerp(95f, 35f, Mathf.Clamp01(Vector2.Distance(b.transform.position, new Vector2(9.3f, 1.1f)) / 2.2f)));
            RetunePatrol();
        }

        static void RetunePatrol()
        {
            var patrol = Find("Firefighter_Patrol");
            if (!patrol || !patrol.TryGetComponent(out Patrol pat)) return;
            pat.a = new Vector3(0.2f, 0f, 5.6f);
            pat.b = new Vector3(2.4f, 0f, 5.6f);
            pat.pause = 0.8f;
            patrol.position = new Vector3(1.2f, 0.05f, 5.6f);
        }

        static Transform NearestFire(Vector3 p) => Object.FindObjectsByType<FireSource>(FindObjectsSortMode.None).OrderBy(f => (f.transform.position - p).sqrMagnitude).Select(f => f.transform).FirstOrDefault();

        static void CreateDirector(Camera cam, ThermalCameraController tic, Transform pizza)
        {
            var wallFocus = SceneKit.Point("Trailer_WallFocus", null, new Vector3(9.8f, 1.2f, 4.5f));
            var mirrorFocus = SceneKit.Point("Trailer_MirrorFocus", null, new Vector3(0f, 1.2f, 7.8f));
            var dir = new GameObject("ThermalTrailerDirector").AddComponent<ThermalTrailerDirector>();
            dir.Configure(cam, tic, Find("Saucepan_Hot"), pizza, Find("Mannequin"), Find("Civilian"), mirrorFocus, Find("Firefighter_Patrol"), wallFocus,
                NearestFire(new Vector3(9.3f, 0f, 6.1f)), Find("TrainingDummy"), NearestFire(new Vector3(23.55f, 0f, 6.6f)), Door("Closet_Door"), Door("Furnace_Door"));
            dir.SetWallPanels(Find("Closet_FrontPanels"));
            dir.gameObject.AddComponent<TrailerFrameRecorder>();
        }

        static void BuildFieldStories()
        {
            var root = new GameObject("Trailer_FieldStories").transform;
            var ctrl = FirefighterAnimator.Build();
            SceneKit.Box("Partition", new Vector3(2.3f, 1f, -4.9f), new Vector3(0.15f, 2f, 2.4f), ThermalProps.LabWall, root).isStatic = false;
            Steve(root, ctrl);
            BreakTable(root);
            PersonFactory.Person(root, "Sneaky_Buddy", new Vector3(-1.1f, 0f, 1.0f), 0f, ctrl, true, 34f, 34f, RescueTarget.Kind.Object, "BUDDY");
        }

        static void Steve(Transform root, AnimatorController ctrl)
        {
            var steve = FirefighterFactory.Puppet(root, "Steve", StevePath[0], 120f, ctrl);
            ThermalSetup.AutoRegions(ThermalSetup.AddBody(steve, ThermalSetup.Gear, 31f, internalTemp: 31f));
            var walk = steve.AddComponent<ScriptedWalk>();
            walk.path = StevePath;
            walk.speed = 1.3f;
            walk.bob = 0f;
            Sandwich(steve.transform, steve.GetComponentInChildren<Animator>());
        }

        static void Sandwich(Transform steve, Animator anim)
        {
            var sandwich = ThermalProps.Slab(steve, "Sandwich", new Vector3(0.25f, 1.0f, 0.25f), new Vector3(0.16f, 0.06f, 0.1f), MaterialKit.Mat("M_Sandwich", new Color(0.9f, 0.75f, 0.45f)), false);
            var hand = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (hand) Hold(sandwich.transform, hand);
            ThermalProps.Hot(sandwich, ThermalSetup.Default, 45f, 45f);
        }

        static void Hold(Transform item, Transform hand)
        {
            var size = item.localScale;
            item.SetParent(hand, false);
            item.localPosition = new Vector3(0f, 0.08f, 0.03f);
            var ls = hand.lossyScale;
            item.localScale = new Vector3(size.x / ls.x, size.y / ls.y, size.z / ls.z);
        }

        static void BreakTable(Transform root)
        {
            var table = SceneKit.Place(ThermalProps.Lpi + "05_Tables/SM_LPI_Table_Dining_01.prefab", new Vector3(10f, 0f, -4.6f), 0f, root);
            table.name = "BreakTable";
            float top = SceneKit.GetBounds(table).max.y;
            ThermalProps.Cushions(root, SeatTop(root, 9.3f), SeatTop(root, 10.7f), new Vector3(0.38f, 0.05f, 0.38f));
            ThermalProps.Item(ThermalProps.Mug, root, new Vector3(9.6f, top, -4.6f), 0f, "Mug_GarysCoffee", ThermalSetup.MattePaint, 22f, 22f);
            ThermalProps.Item(ThermalProps.Kettle, root, new Vector3(10.5f, top, -4.7f), 0f, "Kettle_Fresh", ThermalSetup.PaintedMetal, 96f, 96f);
        }

        static Vector3 SeatTop(Transform root, float x)
        {
            var b = SceneKit.GetBounds(SceneKit.Place(ThermalProps.Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab", new Vector3(x, 0f, -3.5f), 180f, root));
            return new Vector3(b.center.x, b.min.y + b.size.y * 0.5f + 0.03f, b.center.z);
        }
    }
}
