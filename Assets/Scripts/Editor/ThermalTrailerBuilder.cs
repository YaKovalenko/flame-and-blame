using System.Linq;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using P = FlameAndBlame.EditorTools.PassShakeDemoBuilder;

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
            ThermalSetup.AddBody(pizza, ThermalSetup.Storage, 70f, internalTemp: 68f);
            var crust = P.Box("PizzaBox", new Vector3(-9.6f, 0.005f, 2.2f), new Vector3(0.5f, 0.01f, 0.5f), P.Mat("M_PizzaBox", new Color(0.75f, 0.65f, 0.5f)), lab, false);
            crust.isStatic = false;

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
            EditorSceneManager.SaveScene(scene, ScenePath);
            FirefighterFPSceneBuilder.AddToBuildSettings(ScenePath);
            Debug.Log($"[ThermalTrailer] Scene created: {ScenePath}");
        }
    }
}
