using System.Linq;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using P = FlameAndBlame.EditorTools.PassShakeDemoBuilder;
using R = FlameAndBlame.EditorTools.RescueDemoBuilder;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Tools > Flame And Blame > Build Thermal Trailer
    /// Assets/Scenes/ThermalTrailer.unity – the Thermal Lab plus a ~2 min self-playing trailer (ThermalTrailerDirector):
    /// the player is replaced by a cinematic camera that carries a real TIC; a pizza joins the suspects.
    /// </summary>
    public static class ThermalTrailerBuilder
    {
        public const string ScenePath = "Assets/Scenes/ThermalTrailer.unity";

        [MenuItem("Tools/Flame And Blame/Build Thermal Trailer")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildNoPrompt();
        }

        public static void BuildNoPrompt()
        {
            ThermalLabBuilder.BuildNoPrompt();
            var scene = EditorSceneManager.GetActiveScene();

            // no player: a bare cinematic camera instead (keeps the lab's smoke look by sampling at the camera)
            foreach (var n in new[] { "Firefighter_Player", "PlayerFollowCamera", "MissionGuide", "ThermalLabGuide" })
            {
                var go = GameObject.Find(n);
                if (go) Object.DestroyImmediate(go);
            }
            var cam = Camera.main;
            var brain = cam.GetComponent<Unity.Cinemachine.CinemachineBrain>();
            if (brain) Object.DestroyImmediate(brain);
            cam.gameObject.AddComponent<SmokeVisibility>().Configure(null, null);

            // the "operator": an invisible holder for a real thermal camera
            var op = new GameObject("Firefighter_YOU");
            var tic = ThermalSetup.AddThermalCamera(op, false);
            foreach (var r in op.GetComponentsInChildren<Renderer>(true)) r.enabled = false;

            // story tweaks: the evening's pizza, a mannequin that has been by the radiator for a while,
            // and a closet wall that has been heated by the fire behind it for some minutes
            var lab = GameObject.Find("Zone_B_SmokeSearch").transform;
            var pizza = P.Box("Pizza_Hot", new Vector3(-9.6f, 0.03f, 2.2f), new Vector3(0.42f, 0.04f, 0.42f), P.Mat("M_Pizza", new Color(0.85f, 0.55f, 0.2f)), lab);
            pizza.isStatic = false;
            ThermalSetup.AddBody(pizza, ThermalSetup.Storage, 88f, internalTemp: 88f); // reads ≈70 °C through the smoke, as the voice-over says
            var crust = P.Box("PizzaBox", new Vector3(-9.6f, 0.005f, 2.2f), new Vector3(0.5f, 0.01f, 0.5f), P.Mat("M_PizzaBox", new Color(0.75f, 0.65f, 0.5f)), lab, false);
            crust.isStatic = false;

            // the pot keeps boiling dry on the stove: held at its temperature (it would otherwise cool down before its shot)
            var pot = GameObject.Find("Saucepan_Hot");
            var potBody = pot ? pot.GetComponent<ThermalBody>() : null;
            if (potBody) { potBody.internalTemperature = 185f; potBody.SetTemperature(185f); } // reads ≈160 °C through the smoke

            var mannequin = GameObject.Find("Mannequin");
            var mb = mannequin ? mannequin.GetComponentInChildren<ThermalBody>() : null;
            if (mb) mb.SetTemperature(30f);

            var fires = Object.FindObjectsByType<FireSource>(FindObjectsSortMode.None);
            FireSource Near(Vector3 p) => fires.OrderBy(f => (f.transform.position - p).sqrMagnitude).FirstOrDefault();
            var closetFire = Near(new Vector3(9.3f, 0f, 6.1f));
            var furnaceFire = Near(new Vector3(23.55f, 0f, 6.6f));
            var panels = GameObject.Find("Closet_FrontPanels").transform;
            foreach (var b in panels.GetComponentsInChildren<ThermalBody>())
            {
                float d = Vector2.Distance(new Vector2(b.transform.position.x, b.transform.position.y), new Vector2(9.3f, 1.1f));
                b.SetTemperature(Mathf.Lerp(95f, 35f, Mathf.Clamp01(d / 2.2f)));
            }

            // Gary paces right in front of the metal panel, so his reflection shares the frame with him
            var patrol = GameObject.Find("Firefighter_Patrol");
            if (patrol && patrol.TryGetComponent(out Patrol pat))
            {
                pat.a = new Vector3(0.2f, 0f, 5.6f); pat.b = new Vector3(2.4f, 0f, 5.6f); pat.pause = 0.8f;
                patrol.transform.position = new Vector3(1.2f, 0.05f, 5.6f);
            }

            InteractiveDoor Door(string n) { var g = GameObject.Find(n); return g ? g.GetComponentInChildren<InteractiveDoor>() : null; }
            Transform T(string n) { var g = GameObject.Find(n); return g ? g.transform : null; }

            var wallFocus = new GameObject("Trailer_WallFocus").transform;
            wallFocus.position = new Vector3(9.8f, 1.2f, 4.5f);
            var mirrorFocus = new GameObject("Trailer_MirrorFocus").transform;
            mirrorFocus.position = new Vector3(0f, 1.2f, 7.8f);

            var dir = new GameObject("ThermalTrailerDirector").AddComponent<ThermalTrailerDirector>();
            dir.Configure(cam, tic, T("Saucepan_Hot"), pizza.transform, mannequin ? mannequin.transform : null, T("Civilian"),
                mirrorFocus, T("Firefighter_Patrol"), wallFocus, closetFire ? closetFire.transform : null, T("TrainingDummy"),
                furnaceFire ? furnaceFire.transform : null, Door("Closet_Door"), Door("Furnace_Door"));

            dir.SetWallPanels(panels);
            dir.gameObject.AddComponent<TrailerFrameRecorder>();
            BuildFieldStories();
            EditorSceneManager.SaveScene(scene, ScenePath);
            FirefighterFPSceneBuilder.AddToBuildSettings(ScenePath);
            Debug.Log($"[ThermalTrailer] Scene created: {ScenePath}");
        }

        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";

        /// Chapter 6 props: small, believable situations where thermal tells a (funny) story.
        /// Every value is a real thermal body temperature; the director only points the camera.
        static void BuildFieldStories()
        {
            var root = new GameObject("Trailer_FieldStories").transform;
            var ctrl = FirefighterFPSceneBuilder.BuildAnimatorController();
            var floorMat = P.Mat("M_LabFloor", new Color(0.42f, 0.42f, 0.44f));

            // 1) Steve skips the fire drill: he really walks (ScriptedWalk) round a partition and hides behind it.
            //    Thermal cannot see through the partition – you have to look round it.
            var wallMat = P.Mat("M_LabWall", new Color(0.8f, 0.78f, 0.72f));
            var partition = P.Box("Partition", new Vector3(2.3f, 1f, -4.9f), new Vector3(0.15f, 2f, 2.4f), wallMat, root);
            partition.isStatic = false;
            // Steve is a firefighter (same model + locomotion controller as Gary) skipping the drill
            var steve = new GameObject("Steve");
            steve.transform.SetParent(root);
            steve.transform.SetPositionAndRotation(new Vector3(-3.2f, 0f, -1.8f), Quaternion.Euler(0f, 120f, 0f));
            var model = P.Place("Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/Character/FirefighterOrange.prefab", steve.transform.position, 120f, steve.transform);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            P.StripColliders(model);
            P.FitSize(model, 1.8f);
            var mb = FirefighterFPSceneBuilder.GetBounds(model);
            model.transform.position += Vector3.up * (0f - mb.min.y); // feet on the floor (floor top is y = 0)
            var steveAnim = model.GetComponentInChildren<Animator>();
            if (!steveAnim) steveAnim = model.AddComponent<Animator>();
            steveAnim.runtimeAnimatorController = ctrl; steveAnim.applyRootMotion = false;
            ThermalSetup.AutoRegions(ThermalSetup.AddBody(steve, ThermalSetup.Gear, 31f, internalTemp: 31f));
            var walk = steve.AddComponent<ScriptedWalk>();
            walk.path = new[] { new Vector3(-3.2f, 0f, -1.8f), new Vector3(-0.4f, 0f, -3.0f), new Vector3(2.0f, 0f, -3.4f),
                new Vector3(2.9f, 0f, -3.5f), new Vector3(3.1f, 0f, -4.9f) };
            walk.speed = 1.3f;
            walk.bob = 0f;
            var sandwich = P.Box("Sandwich", Vector3.zero, new Vector3(0.16f, 0.06f, 0.1f), P.Mat("M_Sandwich", new Color(0.9f, 0.75f, 0.45f)), steve.transform, false);
            sandwich.transform.localPosition = new Vector3(0.25f, 1.0f, 0.25f);
            var handBone = steveAnim.isHuman ? steveAnim.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (handBone)
            {
                // held in the right hand, so it moves with the walk
                sandwich.transform.SetParent(handBone, false);
                sandwich.transform.localPosition = new Vector3(0f, 0.08f, 0.03f);
                var ls = handBone.lossyScale;
                sandwich.transform.localScale = new Vector3(0.16f / ls.x, 0.06f / ls.y, 0.1f / ls.z);
            }
            sandwich.isStatic = false;
            ThermalSetup.AddBody(sandwich, ThermalSetup.Default, 45f, internalTemp: 45f); // toasted, obviously

            // 2) the break table in zone D: one warm cushion, Gary's "fresh" coffee and the kettle
            var table = P.Place(Lpi + "05_Tables/SM_LPI_Table_Dining_01.prefab", new Vector3(10f, 0f, -4.6f), 0f, root);
            table.name = "BreakTable";
            float top = FirefighterFPSceneBuilder.GetBounds(table).max.y;
            Material cushionMat = P.Mat("M_Cushion", new Color(0.55f, 0.15f, 0.15f));
            for (int c = 0; c < 2; c++)
            {
                var chair = P.Place(Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab", new Vector3(9.3f + c * 1.4f, 0f, -3.5f), 180f, root);
                var cb = FirefighterFPSceneBuilder.GetBounds(chair);
                var cushion = P.Box(c == 0 ? "Cushion_Warm" : "Cushion_Cold", new Vector3(cb.center.x, cb.min.y + cb.size.y * 0.5f + 0.03f, cb.center.z),
                    new Vector3(0.38f, 0.05f, 0.38f), cushionMat, root, false);
                cushion.isStatic = false;
                float t = c == 0 ? 31f : 20f;
                ThermalSetup.AddBody(cushion, ThermalSetup.Fabric, t, internalTemp: c == 0 ? 31f : -273f);
            }
            var mug = P.Place(Lpi + "10_Kitchenware/SM_LPI_Ware_Mug_01.prefab", new Vector3(9.6f, top, -4.6f), 0f, root);
            mug.name = "Mug_GarysCoffee"; mug.isStatic = false;
            ThermalSetup.AddBody(mug, ThermalSetup.MattePaint, 22f, internalTemp: 22f);
            var kettle = P.Place(Lpi + "10_Kitchenware/SM_LPI_Ware_Kettle_01.prefab", new Vector3(10.5f, top, -4.7f), 0f, root);
            kettle.name = "Kettle_Fresh"; kettle.isStatic = false;
            ThermalSetup.AddBody(kettle, ThermalSetup.PaintedMetal, 96f, internalTemp: 96f);

            // 3) "don't turn around": someone standing right behind the camera, seen only in the metal panel
            R.Person(root, "Sneaky_Buddy", new Vector3(-1.1f, 0f, 1.0f), 0f, ctrl, true, 34f, 34f, RescueTarget.Kind.Object, "BUDDY");
        }
    }
}
