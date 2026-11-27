using System.Collections.Generic;
using System.Linq;
using FlameAndBlame.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Tools > Flame And Blame > Build Prototype Scene
    /// Builds Assets/Scenes/FirefighterPrototype.unity: a small town (Pandazole) with a house fire
    /// (Low Poly Interiors + fire VFX), a fire brigade on scene (Jucho) and the playable firefighter (Starter Assets FPC).
    ///
    /// Layout (top view, +Z up):
    ///                 motels | N side street | houses
    ///   shops/offices ======== MAIN STREET (z=0) ======== offices/shops
    ///   houses               |              [BURNING HOUSE] trucks on the road, cordon
    /// </summary>
    public static class FirefighterPrototypeSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/FirefighterPrototype.unity";

        const string P = "Assets/Assets/Pandazole_Ultimate_Pack/Pandazole City Town Pack/Prefabs/";
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";
        const string Vfx = "Assets/Assets/VFXPACK_FIRE_WALLCOEUR/Prefab/";
        const string J = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";

        const float Tile = 10f;
        const float StreetHalf = 5f;   // half road tile incl. sidewalk
        const float Setback = 1.5f;    // gap between sidewalk and facade
        const float MainLen = 7;       // tiles each side of the crossing
        const float SideLen = 5;       // tiles of the north side street

        static System.Random _rng;

        [MenuItem("Tools/Flame And Blame/Build Prototype Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            BuildNoPrompt();
        }

        public static void BuildNoPrompt()
        {
            _rng = new System.Random(7);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var defaultCam = GameObject.Find("Main Camera");
            if (defaultCam) Object.DestroyImmediate(defaultCam);
            SetupLighting();

            var town = new GameObject("Town").transform;
            BuildRoads(Group("Roads", town));
            BuildBlocks(Group("Buildings", town));
            BuildStreetDressing(Group("StreetProps", town));
            BuildGreenery(Group("Greenery", town));

            var incident = new GameObject("Incident").transform;
            var houseB = BuildBurningHouse(incident);
            BuildFires(incident, houseB);
            BuildBrigade(incident, houseB);

            var spawn = new Vector3(houseB.center.x - 16f, 0.05f, -2.2f);
            var animCtrl = FirefighterFPSceneBuilder.BuildAnimatorController();
            var player = PassShakeDemoBuilder.CreatePlayer(spawn, 90f, animCtrl);
            // teammate on the sidewalk in front of the house – his PASS is already beeping
            PassShakeDemoBuilder.CreateBuddy(new Vector3(houseB.center.x + 3f, 0.05f, -4.4f), -150f, animCtrl);

            AddMissingColliders(town);
            AddMissingColliders(incident);
            BuildGround(town);

            // thermal layer: fires, firefighters, hose/extinguisher, player TIC + furniture near the fires
            ThermalSetup.Apply();
            AddHouseThermalBodies(incident);

            EditorSceneManager.SaveScene(scene, ScenePath);
            FirefighterFPSceneBuilder.AddToBuildSettings(ScenePath);
            if (player) Selection.activeGameObject = player;
            Debug.Log($"[FirefighterProto] Scene created: {ScenePath} fires={incident.GetComponentsInChildren<FireSource>().Length}");
        }

        // ------------------------------------------------------------------ environment

        static void SetupLighting()
        {
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun)
            {
                sun.transform.rotation = Quaternion.Euler(38f, -35f, 0f);
                sun.color = new Color(1f, 0.88f, 0.75f);
                sun.intensity = 1.2f;
                sun.shadows = LightShadows.Soft;
            }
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
            // a solid 1 m thick slab instead of the paper-thin plane collider, so fast or dropped bodies can't tunnel through
            Object.DestroyImmediate(ground.GetComponent<Collider>());
            var slab = ground.AddComponent<BoxCollider>();
            slab.center = new Vector3(0f, -0.5f, 0f);
            slab.size = new Vector3(10f, 1f, 10f);
            System.IO.Directory.CreateDirectory("Assets/Materials");
            const string matPath = "Assets/Materials/M_Ground.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (!mat)
            {
                mat = new Material(ground.GetComponent<Renderer>().sharedMaterial);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.color = new Color(0.36f, 0.5f, 0.27f);
            ground.GetComponent<Renderer>().sharedMaterial = mat;
        }

        static void BuildRoads(Transform r)
        {
            // main street along X
            for (int i = -(int)MainLen; i <= MainLen; i++)
            {
                if (i == 0) Place(P + "Env_Road_Cross_02.prefab", new Vector3(0, 0, 0), 0, r);
                else Place(P + "Env_Road_Side_01.prefab", new Vector3(i * Tile, 0, 0), 0, r);
            }
            Place(P + "Env_Road_End_01.prefab", new Vector3(-(MainLen + 1) * Tile, 0, 0), 0, r);
            Place(P + "Env_Road_End_01.prefab", new Vector3((MainLen + 1) * Tile, 0, 0), 180, r);
            // north side street along Z
            for (int i = 1; i <= SideLen; i++)
                Place(P + "Env_Road_Side_01.prefab", new Vector3(0, 0, i * Tile), 90, r);
            Place(P + "Env_Road_End_01.prefab", new Vector3(0, 0, (SideLen + 1) * Tile), 90, r);
            // short south stub
            Place(P + "Env_Road_End_01.prefab", new Vector3(0, 0, -Tile), -90, r);
        }

        static void BuildBlocks(Transform r)
        {
            float start = StreetHalf + 1f, end = MainLen * Tile + 4f;

            // north of main street – shops & offices, facing the street (-Z)
            Row(r, new[] { "Env_CommercialBuilding_01", "Env_CompanyBuilding_02", "Env_CommercialBuilding_03", "Env_CompanyBuilding_04", "Env_CommercialBuilding_02", "Env_CompanyBuilding_01" },
                axisX: true, from: -start, to: -end, frontLine: StreetHalf + Setback, yaw: 180);
            Row(r, new[] { "Env_CompanyBuilding_03", "Env_CommercialBuilding_04", "Env_CompanyBuilding_02", "Env_CommercialBuilding_01", "Env_CompanyBuilding_04" },
                axisX: true, from: start, to: end, frontLine: StreetHalf + Setback, yaw: 180);

            // south of main street – houses, facing the street (+Z)
            Row(r, new[] { "Env_ResidentBuilding_01", "Env_ResidentBuilding_04", "Env_ResidentBuilding_02", "Env_ResidentBuilding_05", "Env_ResidentBuilding_03", "Env_ResidentBuilding_06" },
                axisX: true, from: -start, to: -end, frontLine: -(StreetHalf + Setback), yaw: 0);
            // east-south: neighbours of the burning house (house itself occupies x 12..32)
            Row(r, new[] { "Env_ResidentBuilding_03", "Env_ResidentBuilding_02", "Env_ResidentBuilding_01" },
                axisX: true, from: 36f, to: end, frontLine: -(StreetHalf + Setback), yaw: 0);

            // side street – motels on the west, houses on the east
            float sStart = StreetHalf + 2f, sEnd = SideLen * Tile + 4f;
            Row(r, new[] { "Env_Motel_01", "Env_Motel_02", "Env_Motel_03", "Env_Motel_04", "Env_Motel_05" },
                axisX: false, from: sStart, to: sEnd, frontLine: -(StreetHalf + Setback), yaw: 90);
            Row(r, new[] { "Env_ResidentBuilding_05", "Env_ResidentBuilding_04", "Env_ResidentBuilding_06" },
                axisX: false, from: sStart, to: sEnd, frontLine: StreetHalf + Setback, yaw: -90);
        }

        /// Places buildings one after another along an axis with their facade on frontLine.
        static void Row(Transform parent, string[] names, bool axisX, float from, float to, float frontLine, float yaw)
        {
            float dir = Mathf.Sign(to - from);
            float cursor = from;
            int i = 0;
            while (Mathf.Abs(cursor - from) < Mathf.Abs(to - from))
            {
                var go = Place(P + names[i % names.Length] + ".prefab", Vector3.zero, yaw, parent);
                i++;
                if (!go) continue;
                var b = FirefighterFPSceneBuilder.GetBounds(go);
                float len = axisX ? b.size.x : b.size.z;
                if (Mathf.Abs(cursor + dir * len - from) > Mathf.Abs(to - from) + 2f) { Object.DestroyImmediate(go); break; }
                // along-axis: start edge at cursor
                float along = axisX ? (dir > 0 ? cursor - b.min.x : cursor - b.max.x)
                                    : (dir > 0 ? cursor - b.min.z : cursor - b.max.z);
                // across-axis: facade (edge nearest the street) on frontLine
                float across = axisX ? (frontLine > 0 ? frontLine - b.min.z : frontLine - b.max.z)
                                     : (frontLine > 0 ? frontLine - b.min.x : frontLine - b.max.x);
                go.transform.position += axisX ? new Vector3(along, 0, across) : new Vector3(across, 0, along);
                cursor += dir * (len + 1.5f + (float)_rng.NextDouble() * 1.5f);
            }
        }

        static void BuildStreetDressing(Transform r)
        {
            // trees & lamps along sidewalks are handled in greenery; here: signs, bins, cabinets
            Place(P + "Prop_StreetSign_Stop.prefab", new Vector3(-6.2f, 0, 4.6f), 180, r);
            Place(P + "Prop_StreetSign_Stop.prefab", new Vector3(6.2f, 0, -4.6f), 0, r);
            Place(P + "Prop_StreetSign_Speed_30.prefab", new Vector3(-45f, 0, -4.6f), 0, r);
            Place(P + "Prop_StreetSign_Speed_30.prefab", new Vector3(55f, 0, 4.6f), 180, r);
            Place(P + "Prop_StreetSign_NoParking.prefab", new Vector3(-4.6f, 0, 25f), 90, r);
            Place(P + "Prop_StreetSign_Parking.prefab", new Vector3(4.6f, 0, 35f), -90, r);
            Place(P + "Prop_StreetSign_T.prefab", new Vector3(4.6f, 0, 52f), -90, r);
            Place(P + "Prop_StreetSign_Footpath_01.prefab", new Vector3(-25f, 0, 4.6f), 180, r);

            var bins = new[] { "Prop_CTPTrashCan_01", "Prop_CTPTrashCan_02" };
            for (int x = -65; x <= 65; x += 20)
            {
                if (x > 5 && x < 40) continue; // incident zone
                Place(P + bins[_rng.Next(2)] + ".prefab", new Vector3(x + 3f, 0, 4.4f), 180, r);
                Place(P + bins[_rng.Next(2)] + ".prefab", new Vector3(x - 4f, 0, -4.4f), 0, r);
            }
            Place(P + "Prop_ElectracityCabinet_01.prefab", new Vector3(-12f, 0, -4.4f), 0, r);
            Place(P + "Prop_ElectracityCabinet_02.prefab", new Vector3(14f, 0, 4.8f), 180, r);
            Place(P + "Prop_ElectracityCabinet_03.prefab", new Vector3(-4.4f, 0, 42f), 90, r);
            Place(P + "Prop_TrashBag_01.prefab", new Vector3(-30f, 0, -4.2f), 0, r);
            Place(P + "Prop_TrashBag_02.prefab", new Vector3(-30.6f, 0, -4.0f), 40, r);
            Place(P + "Prop_OilBerrel_01.prefab", new Vector3(48f, 0, 4.3f), 0, r);
        }

        static void BuildGreenery(Transform r)
        {
            var trees = new[] { "Prop_Tree_01", "Prop_Tree_02", "Prop_Tree_03", "Prop_Tree_05", "Prop_Tree_06" };
            var bushes = new[] { "Prop_Bush_01", "Prop_Bush_02", "Prop_Plant_01", "Prop_Plant_03" };
            // backyards behind the house rows
            for (int i = 0; i < 90; i++)
            {
                float x = -80f + (float)_rng.NextDouble() * 160f;
                bool north = _rng.Next(2) == 0;
                float z = north ? 22f + (float)_rng.NextDouble() * 10f : -22f - (float)_rng.NextDouble() * 14f;
                if (north && Mathf.Abs(x) < 22f) continue; // side street block
                if (!north && x > 8f && x < 36f) continue; // keep incident backyard for burned trees
                Place(P + trees[_rng.Next(trees.Length)] + ".prefab", new Vector3(x, 0, z), _rng.Next(360), r);
            }
            // bushes in front gardens
            for (int x = -68; x <= 68; x += 7)
            {
                if (x > 8 && x < 36) continue;
                if (Mathf.Abs(x) < 7) continue;
                Place(P + bushes[_rng.Next(bushes.Length)] + ".prefab", new Vector3(x + 0.5f, 0, -5.9f), _rng.Next(360), r);
            }
            // forest edge behind the town (Jucho trees)
            var forest = new[] { "Tree1", "Tree2", "Tree3", "Bush1" };
            for (int i = 0; i < 160; i++)
            {
                float x = -150f + (float)_rng.NextDouble() * 300f;
                float z = _rng.Next(2) == 0 ? 75f + (float)_rng.NextDouble() * 25f : -45f - (float)_rng.NextDouble() * 20f;
                Place(J + "Enviroment/" + forest[_rng.Next(forest.Length)] + ".prefab", new Vector3(x, 0, z), _rng.Next(360), r);
            }
        }

        // ------------------------------------------------------------------ incident

        static Bounds BuildBurningHouse(Transform incident)
        {
            var house = Place(Lpi + "Rooms/SM_LPI_Room_FlatFamily.prefab", Vector3.zero, 90, incident); // garage door (the only exterior opening) faces the street
            if (!house) return new Bounds(new Vector3(22, 1.5f, -12), new Vector3(20, 3, 11));
            house.name = "BurningHouse";
            var b = FirefighterFPSceneBuilder.GetBounds(house);
            // facade on the south sidewalk line, between x=12 and x=32
            house.transform.position += new Vector3(16f - b.min.x, -b.min.y, -(StreetHalf + Setback + 0.5f) - b.max.z);
            b = FirefighterFPSceneBuilder.GetBounds(house);

            // garage door was forced open by the brigade -> entrance for the player
            foreach (var t in house.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("GarageDoor")).ToList())
                t.gameObject.SetActive(false);

            // burned garden behind it
            var veg = Group("BurnedGarden", incident);
            string[] burned = { "Tree1burned", "Tree2burned", "Tree3burned", "Bush1burned" };
            for (int i = 0; i < 10; i++)
            {
                var p = new Vector3(b.min.x + (float)_rng.NextDouble() * b.size.x, 0, b.min.z - 3f - (float)_rng.NextDouble() * 10f);
                Place(J + "Enviroment/" + burned[_rng.Next(burned.Length)] + ".prefab", p, _rng.Next(360), veg);
            }
            return b;
        }

        static void BuildFires(Transform incident, Bounds hb)
        {
            var fires = Group("Fires", incident);
            var house = incident.Find("BurningHouse")?.gameObject;
            foreach (var p in PickFirePoints(house, hb, 6))
                AddFire(Vfx + "VFX_Fire.prefab", p, fires, 100f);
            // burning garden
            for (int i = 0; i < 3; i++)
                AddFire(Vfx + "VFX_GroundFire_Circle.prefab",
                    new Vector3(hb.min.x + 3f + i * 6f, 0, hb.min.z - 4f - i * 2f), fires, 50f);
            // smoke columns
            Place(Vfx + "VFX_BlackSmoke.prefab", new Vector3(hb.center.x - 3f, hb.max.y, hb.center.z), 0, fires);
            Place(Vfx + "VFX_BlackSmoke.prefab", new Vector3(hb.center.x + 5f, hb.max.y, hb.center.z - 2f), 0, fires);
            Place(Vfx + "VFX_Smoke.prefab", new Vector3(hb.min.x + 3f, hb.max.y, hb.max.z - 2f), 0, fires);
        }

        static void BuildBrigade(Transform incident, Bounds hb)
        {
            var br = Group("FireBrigade", incident);
            float lane = -2.3f;  // south lane, next to the house
            Place(J + "Vehicles/FireTruck1.prefab", new Vector3(hb.max.x + 6f, 0, lane), 90, br);
            Place(J + "Vehicles/FireTruck2.prefab", new Vector3(hb.max.x + 17f, 0, 2.3f), -90, br);
            Place(J + "Vehicles/FireCar1.prefab", new Vector3(hb.min.x - 7f, 0, 2.4f), 90, br);
            Place(J + "Vehicles/FireVanForCrew.prefab", new Vector3(hb.min.x - 14f, 0, -2.4f), 90, br);

            // hose line from the truck to the front door, equipment on the sidewalk
            var eq = Group("Equipment", br);
            float sw = -4.3f; // south sidewalk
            Place(J + "Equipment/Distributor.prefab", new Vector3(hb.center.x - 5f, 0, sw), 0, eq);
            Place(J + "Equipment/CoiledFireHoseYellow.prefab", new Vector3(hb.center.x - 7f, 0, sw), 0, eq);
            Place(J + "Equipment/CoiledFireHoseWhite.prefab", new Vector3(hb.center.x - 8.2f, 0, sw), 30, eq);
            Place(J + "Equipment/HighPressureHose.prefab", new Vector3(hb.center.x - 3f, 0, sw), 0, eq);
            PassShakeDemoBuilder.CreateHose(eq, new Vector3(hb.max.x + 1.5f, 0, -3.4f), new Vector3(hb.center.x - 1f, 0.15f, sw - 0.3f));
            PassShakeDemoBuilder.Grab(J + "Equipment/Axe.prefab", new Vector3(hb.min.x - 1.5f, 0.05f, sw), 3f, eq, "Axe", 0.9f, lying: true);
            Place(J + "Equipment/Shovel.prefab", new Vector3(hb.min.x - 2.2f, 0, sw), 10, eq);
            Place(J + "Equipment/Chainsaw.prefab", new Vector3(hb.min.x - 3f, 0, sw), 70, eq);
            PassShakeDemoBuilder.Grab(J + "Equipment/Canister.prefab", new Vector3(hb.min.x - 3.8f, 0.01f, sw), 16f, eq, "Canister", 0.5f);
            Place(J + "Equipment/ElectricGenerator.prefab", new Vector3(hb.max.x + 2f, 0, 4.2f), 90, eq);
            Place(J + "Equipment/ExtensionCord.prefab", new Vector3(hb.max.x + 3.5f, 0, 4.2f), 0, eq);
            Place(J + "Equipment/Stretcher.prefab", new Vector3(hb.min.x - 12f, 0, -4.2f), 90, eq);
            PassShakeDemoBuilder.Grab(Lpi + "20_Utility/SM_LPI_Util_FirstAid_01.prefab", new Vector3(hb.min.x - 10.5f, 0.01f, -4.3f), 2f, eq, "FirstAidKit");
            PassShakeDemoBuilder.AddExtinguisherSpray(PassShakeDemoBuilder.Grab(Lpi + "20_Utility/SM_LPI_Util_Extinguisher_01.prefab", new Vector3(hb.center.x - 3.2f, 0.01f, sw), 8f, eq, "Extinguisher"));
            Place(Lpi + "20_Utility/SM_LPI_Util_Ladder_01.prefab", new Vector3(hb.max.x - 1f, 0, sw), 0, eq);

            // cordon: cones across the street on both sides of the incident
            var cordon = Group("Cordon", br);
            foreach (float x in new[] { hb.min.x - 20f, hb.max.x + 27f })
                for (float z = -4f; z <= 4.01f; z += 1.6f)
                {
                    bool jucho = Mathf.RoundToInt(z * 10) % 2 == 0;
                    Place(jucho ? J + "Equipment/TrafficCone.prefab" : P + "Prop_RoadCone_01.prefab", new Vector3(x, 0, z), 0, cordon);
                }
        }

        /// Furniture and wall pieces of the burning house that are close enough to a fire to heat up get a ThermalBody.
        static void AddHouseThermalBodies(Transform incident)
        {
            var house = incident.Find("BurningHouse");
            if (!house) return;
            var fires = incident.GetComponentsInChildren<FireSource>();
            int added = 0;
            foreach (var r in house.GetComponentsInChildren<MeshRenderer>())
            {
                var go = r.gameObject;
                if (go.GetComponent<FlameAndBlame.Thermal.ThermalBody>()) continue;
                var b = r.bounds;
                if (b.size.magnitude > 8f) continue; // floors/ceilings stay ambient environment
                bool near = false;
                foreach (var f in fires) if (b.SqrDistance(f.transform.position) < 4.5f * 4.5f) { near = true; break; }
                if (!near) continue;
                ThermalSetup.AddBody(go, ThermalSetup.Default, 20f);
                added++;
            }
            Debug.Log($"[FirefighterProto] thermal bodies in house: {added}");
        }

        public static void AddFire(string vfxPath, Vector3 pos, Transform parent, float hp)
        {
            var root = new GameObject("Fire");
            root.transform.SetParent(parent);
            root.transform.position = pos;
            Place(vfxPath, pos, 0f, root.transform);
            var fs = root.AddComponent<FireSource>();
            fs.maxHealth = fs.health = hp;
            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.2f;
            trigger.center = Vector3.up;
            var l = new GameObject("FireLight").AddComponent<Light>();
            l.transform.SetParent(root.transform, false);
            l.transform.localPosition = Vector3.up * 1.2f;
            l.type = LightType.Point;
            l.color = new Color(1f, 0.55f, 0.2f);
            l.range = 7f;
            l.intensity = 4f;
        }

        static List<Vector3> PickFirePoints(GameObject house, Bounds hb, int count)
        {
            var result = new List<Vector3>();
            if (!house) return result;
            var candidates = house.GetComponentsInChildren<Renderer>()
                .Select(r => r.bounds)
                .Where(b => b.size.y > 0.3f && b.size.y < 2.2f && b.size.x < 3f && b.size.z < 3f
                            && b.min.y < hb.min.y + 0.6f
                            && b.center.x > hb.min.x + 1f && b.center.x < hb.max.x - 1f
                            && b.center.z > hb.min.z + 1f && b.center.z < hb.max.z - 1f)
                .OrderBy(_ => _rng.Next())
                .ToList();
            foreach (var b in candidates)
            {
                var p = new Vector3(b.center.x, hb.min.y + 0.05f, b.center.z);
                if (result.All(q => (q - p).sqrMagnitude > 9f)) result.Add(p);
                if (result.Count >= count) break;
            }
            return result;
        }

        // ------------------------------------------------------------------ helpers

        static Transform Group(string name, Transform parent)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent);
            return t;
        }

        static GameObject Place(string path, Vector3 pos, float yaw, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab) { Debug.LogWarning($"[FirefighterProto] Missing prefab: {path}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f) * prefab.transform.rotation);
            return go;
        }

        static void AddMissingColliders(Transform root)
        {
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.sharedMesh || mf.GetComponent<Collider>()) continue;
                if (mf.GetComponentInParent<ParticleSystem>() || mf.GetComponentInParent<Rigidbody>() || mf.GetComponentInParent<CharacterController>()) continue;
                if (mf.sharedMesh.bounds.size.magnitude < 0.25f) continue;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
        }
    }
}
