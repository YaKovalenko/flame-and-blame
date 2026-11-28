using System.Linq;
using FlameAndBlame.Pass;
using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace FlameAndBlame.EditorTools
{
    public static class FirefighterPrototypeSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/FirefighterPrototype.unity";
        const string NavMeshPath = "Assets/Scenes/FirefighterPrototype_NavMesh.asset";
        const string GroundMatPath = "Assets/Materials/M_Ground.mat";
        static readonly string[] SnapGroups = { "FireBrigade", "Equipment", "RescueTargets", "Cordon", "StreetProps", "Greenery", "TownFires", "BurnedGarden" };

        [MenuItem("Tools/Flame And Blame/Build Prototype Scene")]
        public static void Build()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) BuildNoPrompt();
        }

        public static void BuildNoPrompt()
        {
            var rng = new System.Random(7);
            var scene = SceneKit.NewScene();
            SetupLighting();
            var town = TownBuilder.Build(rng);
            var incident = new GameObject("Incident").transform;
            var hb = BuildIncident(incident, rng);
            var controller = FirefighterAnimator.Build();
            var player = FirefighterFactory.CreatePlayer(new Vector3(hb.center.x, 0.05f, hb.max.z + 4.5f), 180f, controller);
            Finish(scene, town, incident, hb, controller, player);
        }

        static Bounds BuildIncident(Transform incident, System.Random rng)
        {
            var hb = BurningHouseBuilder.Build(incident, rng);
            BurningHouseBuilder.BuildFires(incident, hb, rng);
            BrigadeBuilder.Build(incident, hb);
            return hb;
        }

        static void Finish(Scene scene, Transform town, Transform incident, Bounds hb, AnimatorController controller, GameObject player)
        {
            foreach (var root in new[] { town, incident }) SceneFixups.AddMissingColliders(root);
            BuildGround(town);
            ThermalSetup.Apply();
            BurningHouseBuilder.AddThermalBodies(incident);
            AddGameplay(incident, hb, controller, player);
            BuildBoundary(incident, hb);
            SnapAll();
            SceneFixups.BakeNavMesh(NavMeshPath);
            SceneKit.Save(scene, ScenePath, player, "FirefighterProto");
        }

        static void AddGameplay(Transform incident, Bounds hb, AnimatorController controller, GameObject player)
        {
            var zone = PrototypeRescueBuilder.Build(incident, hb, controller);
            SmokeKit.SetupPlayerSmoke(player);
            var hose = incident.GetComponentInChildren<HoseNozzle>();
            var search = SceneKit.Group("SearchArea", incident);
            search.position = new Vector3(hb.center.x, 1f, hb.max.z);
            DemoPolish.Apply(player, zone, hose ? hose.transform : null, search, "THERMAL CAMERA DEMO");
            PrototypeThermalStations.Build(incident, hb, player);
        }

        static void SnapAll()
        {
            static Transform Find(string n) => GameObject.Find(n)?.transform;
            int snapped = SceneFixups.SnapToGround(SnapGroups.Select(Find).ToArray());
            var course = Find("ThermalCourse");
            if (course) snapped += SceneFixups.SnapToGround(course) + SceneFixups.SnapToGround(course.Cast<Transform>().ToArray());
            Debug.Log($"[FirefighterProto] snapped to ground: {snapped}");
        }

        static void SetupLighting()
        {
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun) { sun.transform.rotation = Quaternion.Euler(38f, -35f, 0f); sun.color = new Color(1f, 0.88f, 0.75f); sun.intensity = 1.2f; sun.shadows = LightShadows.Soft; }
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.62f, 0.6f, 0.58f);
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 220f;
        }

        static void BuildGround(Transform parent)
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(parent);
            ground.transform.position = new Vector3(0f, -0.02f, 10f);
            ground.transform.localScale = new Vector3(60f, 1f, 60f);
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            var slab = ground.AddComponent<BoxCollider>();
            slab.center = new Vector3(0f, -0.5f, 0f); slab.size = new Vector3(10f, 1f, 10f);
            ground.GetComponent<Renderer>().sharedMaterial = GroundMaterial(ground.GetComponent<Renderer>().sharedMaterial);
        }

        static Material GroundMaterial(Material template)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(GroundMatPath);
            if (!mat)
            {
                System.IO.Directory.CreateDirectory("Assets/Materials");
                mat = new Material(template);
                AssetDatabase.CreateAsset(mat, GroundMatPath);
            }
            mat.color = new Color(0.36f, 0.5f, 0.27f);
            return mat;
        }

        static void BuildBoundary(Transform incident, Bounds hb)
        {
            var root = SceneKit.Group("PlayAreaBoundary", incident);
            var m = BoundaryMaterial();
            float x0 = hb.min.x - 4f, x1 = hb.max.x + 4f, z0 = hb.min.z - 0.4f, z1 = hb.max.z + 9f, h = 4f, t = 0.08f;
            BoundaryWall(root, m, "Boundary_N", new Vector3((x0 + x1) / 2f, h / 2f, z1), new Vector3(x1 - x0, h, t));
            BoundaryWall(root, m, "Boundary_S", new Vector3((x0 + x1) / 2f, h / 2f, z0), new Vector3(x1 - x0, h, t));
            BoundaryWall(root, m, "Boundary_W", new Vector3(x0, h / 2f, (z0 + z1) / 2f), new Vector3(t, h, z1 - z0));
            BoundaryWall(root, m, "Boundary_E", new Vector3(x1, h / 2f, (z0 + z1) / 2f), new Vector3(t, h, z1 - z0));
        }

        static Material BoundaryMaterial()
        {
            var m = MaterialKit.Mat("M_Boundary", new Color(0.6f, 0.85f, 1f, 0.07f));
            MaterialKit.MakeTransparent(m);
            m.SetFloat("_Smoothness", 0.95f); m.SetFloat("_Metallic", 0.2f);
            return m;
        }

        static void BoundaryWall(Transform root, Material m, string n, Vector3 c, Vector3 s)
        {
            var w = SceneKit.Box(n, c, s, m, root);
            w.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            w.AddComponent<ThermalIgnore>();
            w.layer = 2;
        }
    }
}
