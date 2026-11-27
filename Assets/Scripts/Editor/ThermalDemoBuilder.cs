using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using P = FlameAndBlame.EditorTools.PassShakeDemoBuilder;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Tools > Flame And Blame > Build Thermal Camera Demo
    /// Assets/Scenes/ThermalDemo.unity – one building, three areas, one thermal system:
    ///  A  Thermal basics: identical crates (one hot), an oven to heat things, an extinguisher to cool them.
    ///  B  Search through smoke: person behind a sofa, radiator, wall heated by a fire in a closet behind it,
    ///     a glass panel that reflects your own heat, cold furniture.
    ///  C  Cooperative chaos: AI buddy (PASS), hose, a fire next to a combustible sofa, a hot canister to carry,
    ///     a polished metal panel (thermal mirror).
    /// </summary>
    public static class ThermalDemoBuilder
    {
        const string ScenePath = "Assets/Scenes/ThermalDemo.unity";
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";
        const string J = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        const string JuchoChar = J + "Character/";
        const string Vfx = "Assets/Assets/VFXPACK_FIRE_WALLCOEUR/Prefab/";
        const float HalfX = 18f, HalfZ = 7f, WallH = 3f;

        [MenuItem("Tools/Flame And Blame/Build Thermal Camera Demo")]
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
            sun.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            sun.intensity = 0.9f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.4f, 0.45f);

            var level = new GameObject("Level").transform;
            var controller = FirefighterFPSceneBuilder.BuildAnimatorController();
            BuildShell(level);

            var player = P.CreatePlayer(new Vector3(-15f, 0.05f, -3f), 90f, controller);

            BuildAreaA(P.Group("Area_A_Basics", level));
            BuildAreaB(P.Group("Area_B_Smoke", level), controller);
            BuildAreaC(P.Group("Area_C_Chaos", level), controller);

            ThermalSetup.Apply();
            Labels(level);

            EditorSceneManager.SaveScene(scene, ScenePath);
            FirefighterFPSceneBuilder.AddToBuildSettings(ScenePath);
            Selection.activeGameObject = player;
            Debug.Log($"[ThermalDemo] Scene created: {ScenePath}");
        }

        // ------------------------------------------------------------------ building shell

        static void BuildShell(Transform level)
        {
            var floor = P.Mat("M_Floor", new Color(0.55f, 0.53f, 0.5f));
            var wall = P.Mat("M_Wall", new Color(0.82f, 0.78f, 0.7f));
            P.Box("Floor", new Vector3(0, -0.1f, 1f), new Vector3(HalfX * 2 + 0.6f, 0.2f, HalfZ * 2 + 4f), floor, level);
            P.Box("Wall_S", new Vector3(0, WallH / 2, -HalfZ), new Vector3(HalfX * 2, WallH, 0.3f), wall, level);
            P.Box("Wall_W", new Vector3(-HalfX, WallH / 2, 0), new Vector3(0.3f, WallH, HalfZ * 2), wall, level);
            P.Box("Wall_E", new Vector3(HalfX, WallH / 2, 0), new Vector3(0.3f, WallH, HalfZ * 2), wall, level);
            // north wall: solid except a panel grid in area B that the hidden fire behind it can heat unevenly
            P.Box("Wall_N_West", new Vector3((-HalfX - 1f) / 2f, WallH / 2, HalfZ), new Vector3(HalfX - 1f, WallH, 0.3f), wall, level);
            P.Box("Wall_N_East", new Vector3((HalfX + 3f) / 2f, WallH / 2, HalfZ), new Vector3(HalfX - 3f, WallH, 0.3f), wall, level);
            var panels = P.Group("HeatedWall_Panels", level);
            for (int x = 0; x < 4; x++)
                for (int y = 0; y < 3; y++)
                {
                    var p = P.Box($"WallPanel_{x}_{y}", new Vector3(-0.5f + x, 0.5f + y, HalfZ), new Vector3(1f, 1f, 0.3f), wall, panels);
                    p.isStatic = false;
                    ThermalSetup.AddBody(p, ThermalSetup.Wall, 20f);
                }
            // dividers with 3 m doorways
            foreach (float x in new[] { -6f, 6f })
            {
                float seg = HalfZ - 1.5f;
                P.Box("Divider", new Vector3(x, WallH / 2, 1.5f + seg / 2), new Vector3(0.3f, WallH, seg), wall, level);
                P.Box("Divider", new Vector3(x, WallH / 2, -1.5f - seg / 2), new Vector3(0.3f, WallH, seg), wall, level);
            }
            // closet behind the north wall of area B (closed – you can't see in, only its heat through the wall)
            var closet = P.Group("Closet", level);
            P.Box("Closet_W", new Vector3(-1.2f, WallH / 2, 8.5f), new Vector3(0.3f, WallH, 3f), wall, closet);
            P.Box("Closet_E", new Vector3(3.2f, WallH / 2, 8.5f), new Vector3(0.3f, WallH, 3f), wall, closet);
            P.Box("Closet_N", new Vector3(1f, WallH / 2, 10f), new Vector3(4.6f, WallH, 0.3f), wall, closet);
            P.Box("Closet_Roof", new Vector3(1f, WallH + 0.1f, 8.5f), new Vector3(4.6f, 0.2f, 3.2f), wall, closet);
            FirefighterPrototypeSceneBuilder.AddFire(Vfx + "VFX_Fire.prefab", new Vector3(1.3f, 0f, 8.1f), closet, 400f);
        }

        // ------------------------------------------------------------------ A: basics

        static void BuildAreaA(Transform a)
        {
            var hot = P.Grab(Lpi + "20_Utility/SM_LPI_Util_Crate_01.prefab", new Vector3(-12f, 0.01f, 3f), 4f, a, "Crate");
            var cold = P.Grab(Lpi + "20_Utility/SM_LPI_Util_Crate_01.prefab", new Vector3(-10.5f, 0.01f, 3f), 4f, a, "Crate ");
            ThermalSetup.AddBody(hot, ThermalSetup.Storage, 75f);
            ThermalSetup.AddBody(cold, ThermalSetup.Storage, 20f);

            // oven: a hot appliance – put a crate next to it and watch it warm up
            var oven = P.Place(Lpi + "09_Appliances/SM_LPI_Appl_Oven_01.prefab", new Vector3(-8f, 0f, 6.3f), 180f, a);
            ThermalSetup.AddBody(oven, ThermalSetup.PaintedMetal, 160f);
            var e = oven.AddComponent<ThermalEmitter>();
            e.power = 25f; e.radius = 1.6f; e.coreTemperature = 170f; e.occlusion = false;

            P.AddExtinguisherSpray(P.Grab(Lpi + "20_Utility/SM_LPI_Util_Extinguisher_01.prefab", new Vector3(-13.5f, 0.01f, -5.5f), 8f, a, "Extinguisher"));
            P.Place(Lpi + "20_Utility/SM_LPI_Util_ShelfRack_01.prefab", new Vector3(-16.8f, 0f, 5.8f), 90f, a);
        }

        // ------------------------------------------------------------------ B: smoke search

        static void BuildAreaB(Transform b, UnityEditor.Animations.AnimatorController controller)
        {
            // a person sitting it out behind the sofa (no AI, just warm)
            var person = new GameObject("Person");
            person.transform.SetParent(b);
            person.transform.SetPositionAndRotation(new Vector3(3.6f, 0f, 5.2f), Quaternion.Euler(0, 200f, 0));
            var model = P.Place(JuchoChar + "FirefighterBrown.prefab", person.transform.position, 0f, person.transform);
            model.transform.localRotation = AssetDatabase.LoadAssetAtPath<GameObject>(JuchoChar + "FirefighterBrown.prefab").transform.rotation;
            P.FitSize(model, 1.75f);
            var mb = FirefighterFPSceneBuilder.GetBounds(model);
            model.transform.position += Vector3.up * -mb.min.y;
            var anim = model.GetComponentInChildren<Animator>();
            if (!anim) anim = model.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            ThermalSetup.AddBody(person, ThermalSetup.Gear, 33f, internalTemp: 33f);
            P.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_01.prefab", new Vector3(3.4f, 0f, 3.9f), 0f, b);

            var radiator = P.Place(Lpi + "20_Utility/SM_LPI_Util_ColumnRad_01.prefab", new Vector3(-4.5f, 0f, 6.7f), 180f, b);
            ThermalSetup.AddBody(radiator, ThermalSetup.PaintedMetal, 55f, internalTemp: 55f);

            // glass partition facing the doorway: shows your own thermal reflection, not what's behind it
            var glass = P.Box("GlassPanel", new Vector3(-2.5f, 1.15f, -3.6f), new Vector3(2.4f, 2.3f, 0.06f), GlassMaterial(), b);
            glass.isStatic = false;
            ThermalSetup.AddBody(glass, ThermalSetup.Glass, 20f);
            glass.AddComponent<ThermalReflectionSurface>().localNormal = Vector3.forward;
            // something cold behind the glass – invisible to the TIC (no X-ray)
            P.Place(Lpi + "06_Storage/SM_LPI_Storage_Box_01.prefab", new Vector3(-2.5f, 0f, -5.4f), 0f, b);

            P.Place(Lpi + "04_Seating/SM_LPI_Seat_Chair_01.prefab", new Vector3(0.5f, 0f, -1.8f), 40f, b);
            P.Place(Lpi + "05_Tables/SM_LPI_Table_Side_01.prefab", new Vector3(-0.8f, 0f, 2.5f), 0f, b);
            P.Place(Lpi + "06_Storage/SM_LPI_Storage_Bookcase_02.prefab", new Vector3(5.2f, 0f, -5f), -90f, b);

            // smoke: blocks the eye, not the thermal sensor
            var smoke = P.Group("Smoke", b);
            for (int i = 0; i < 6; i++)
                P.Place(Vfx + (i % 3 == 0 ? "VFX_BlackSmoke.prefab" : "VFX_Smoke.prefab"),
                    new Vector3(-4.5f + (i % 3) * 4f, 0.6f + (i / 3) * 0.8f, -2.5f + (i / 3) * 5f), 0f, smoke);
        }

        // ------------------------------------------------------------------ C: chaos

        static void BuildAreaC(Transform c, UnityEditor.Animations.AnimatorController controller)
        {
            P.CreateBuddy(new Vector3(10f, 0.05f, 3.5f), -120f, controller);
            P.CreateHose(c, new Vector3(7.2f, 0f, -5.6f), new Vector3(8.6f, 0.15f, -4.6f));

            var fires = P.Group("Fires", c);
            FirefighterPrototypeSceneBuilder.AddFire(Vfx + "VFX_Fire.prefab", new Vector3(16f, 0f, 3.6f), fires, 100f);

            // combustible sofa near the fire: heats up and catches fire on its own unless you cool it
            var sofa = P.Place(Lpi + "04_Seating/SM_LPI_Seat_Sofa_02.prefab", new Vector3(13.4f, 0f, 5.9f), 180f, c);
            var sb = ThermalSetup.AddBody(sofa, ThermalSetup.Fabric, 20f);
            sb.ignitionTemperature = 110f;
            FirefighterPrototypeSceneBuilder.AddFire(Vfx + "VFX_Fire.prefab", sofa.transform.position + Vector3.up * 0.3f, fires, 80f);
            var sofaFire = fires.GetChild(fires.childCount - 1).gameObject;
            sofaFire.name = "Fire_Sofa (ignites)";
            sofaFire.SetActive(false);
            sb.fireOnIgnite = sofaFire;

            var can = P.Grab(J + "Equipment/Canister.prefab", new Vector3(12f, 0.01f, -3f), 10f, c, "Canister", 0.5f);
            ThermalSetup.AddBody(can, ThermalSetup.Storage, 95f);

            var mirror = P.Box("PolishedMetalPanel", new Vector3(HalfX - 0.2f, 1.2f, -2.5f), new Vector3(2.4f, 2.2f, 0.05f),
                P.Mat("M_PolishedMetal", new Color(0.75f, 0.77f, 0.8f)), c);
            mirror.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            mirror.isStatic = false;
            ThermalSetup.AddBody(mirror, ThermalSetup.PolishedMetal, 20f);
            mirror.AddComponent<ThermalReflectionSurface>().localNormal = Vector3.forward;
        }

        static void Labels(Transform level)
        {
            P.Label("A · THERMAL BASICS\nC = thermal camera · RMB raise · X palette · wheel range\nTwo identical crates. Oven heats, extinguisher cools.", new Vector3(-12f, 2.4f, 6.8f), level);
            P.Label("B · SEARCH THROUGH SMOKE\nWhat is warm in here? Check before you trust it.", new Vector3(-3.5f, 2.6f, -6.8f), level, 180f);
            P.Label("C · COOPERATIVE CHAOS\nHose (F + LMB) · hot canister · buddy · polished metal", new Vector3(12f, 2.4f, 6.8f), level);
        }

        static Material GlassMaterial()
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
