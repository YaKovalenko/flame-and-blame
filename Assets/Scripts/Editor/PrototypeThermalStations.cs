using System.Collections.Generic;
using System.Linq;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Thermal;
using UnityEngine;
using P = FlameAndBlame.EditorTools.PassShakeDemoBuilder;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Thermal camera course inside the burning house of the prototype scene: the same situations as the trailer,
    /// each on a free floor spot, numbered and explained by ThermalStationGuide.
    /// </summary>
    public static class PrototypeThermalStations
    {
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";

        public static void Build(Transform incident, Bounds hb, GameObject player)
        {
            var root = new GameObject("ThermalCourse").transform;
            root.SetParent(incident);
            var fires = incident.GetComponentsInChildren<FireSource>(true).Where(f => hb.Contains(f.transform.position + Vector3.up)).ToArray();
            var taken = new List<Vector3>();
            foreach (var t in GameObject.Find("RescueTargets")?.GetComponentsInChildren<RescueTarget>() ?? new RescueTarget[0]) taken.Add(t.transform.position);
            var spots = FreeSpots(hb, fires, taken);
            var stations = new List<ThermalStationGuide.Station>();
            void Add(Transform anchor, string title, string key, string text, float radius = 3f)
                => stations.Add(new ThermalStationGuide.Station { anchor = anchor, title = title, key = key, text = text, radius = radius });

            // ---- outside: roof hot spots (heat conducted through the structure)
            var roofLook = Anchor(root, "Spot_Roof", new Vector3(hb.center.x, 0f, hb.max.z + 3.2f));
            Add(roofLook, "HOT ROOF", "RMB",
                "Look at the roof from the street. Bright patches on the tiles = fire burning right below them. The camera can't see through the roof – it sees the roof getting hot.", 4f);

            int next = 0;
            Vector3? Take() => next < spots.Count ? spots[next++] : (Vector3?)null;
            Material M(string n, Color c) => P.Mat(n, c);

            // 1) colour doesn't matter
            if (Take() is Vector3 p1)
            {
                var g = Anchor(root, "Spot_Colour", p1);
                Cube(g, "Red_25C", new Vector3(-0.66f, 0, 0), M("M_CalibRed", new Color(0.85f, 0.1f, 0.1f)), 25f);
                Cube(g, "Blue_25C", new Vector3(-0.22f, 0, 0), M("M_CalibBlue", new Color(0.1f, 0.2f, 0.85f)), 25f);
                var gray = M("M_CalibGray", new Color(0.55f, 0.55f, 0.55f));
                Cube(g, "Gray_80C", new Vector3(0.22f, 0, 0), gray, 80f);
                Cube(g, "Gray_5C", new Vector3(0.66f, 0, 0), gray, 5f);
                Add(g, "COLOUR DOESN'T MATTER", "RMB",
                    "Red and blue box are both 25 °C – in the camera they look the same. The two grey boxes look alike to your eyes, but one is 80 °C and one is 5 °C.");
            }
            // 2) shiny metal lies
            if (Take() is Vector3 p2)
            {
                var g = Anchor(root, "Spot_Metal", p2);
                Ball(g, "Matte_40C", new Vector3(-0.4f, 0, 0), M("M_CalibMatteBlack", new Color(0.12f, 0.12f, 0.12f)), ThermalSetup.MattePaint);
                Ball(g, "Polished_40C", new Vector3(0.4f, 0, 0), M("M_PolishedMetal", new Color(0.8f, 0.82f, 0.85f)), ThermalSetup.PolishedMetal);
                Add(g, "SHINY METAL LIES", "RMB",
                    "Both balls are 40 °C. The black one glows, the polished one looks cold: shiny metal barely emits heat, it reflects the cooler room instead.");
            }
            // 3) no X-ray: wall and glass block the view
            if (Take() is Vector3 p3)
            {
                var g = Anchor(root, "Spot_NoXray", p3);
                var gray = M("M_CalibGray", new Color(0.55f, 0.55f, 0.55f));
                Cube(g, "Hot_120C_A", new Vector3(-0.45f, 0, -0.45f), gray, 120f, 0.4f);
                Cube(g, "Hot_120C_B", new Vector3(0.45f, 0, -0.45f), gray, 120f, 0.4f);
                var wall = P.Box("Shield_Wall", Vector3.zero, new Vector3(0.7f, 0.9f, 0.1f), M("M_LabWall", new Color(0.8f, 0.78f, 0.72f)), g);
                wall.transform.localPosition = new Vector3(-0.45f, 0.45f, -0.1f);
                var glass = P.Box("Shield_Glass", Vector3.zero, new Vector3(0.7f, 0.9f, 0.04f), RescueDemoBuilder.GlassMaterial(), g);
                glass.transform.localPosition = new Vector3(0.45f, 0.45f, -0.1f);
                wall.isStatic = glass.isStatic = false;
                ThermalSetup.AddBody(glass, ThermalSetup.Glass, 20f);
                Add(g, "NO X-RAY VISION", "RMB",
                    "Behind the wall and behind the window pane there are 120 °C blocks. Through the camera you see… nothing. Walls AND ordinary glass block thermal. Walk around them to check.");
            }
            // 4) kitchen suspects: a dry-boiled pot and a pizza
            if (Take() is Vector3 p4)
            {
                var g = Anchor(root, "Spot_Kitchen", p4);
                var pot = P.Place(Lpi + "10_Kitchenware/SM_LPI_Ware_Saucepan_01.prefab", p4 + new Vector3(-0.35f, 0f, 0f), 0f, g);
                pot.isStatic = false; ThermalSetup.AddBody(pot, ThermalSetup.PaintedMetal, 160f, internalTemp: 160f);
                var pizza = P.Box("Pizza_70C", Vector3.zero, new Vector3(0.42f, 0.04f, 0.42f), M("M_Pizza", new Color(0.85f, 0.55f, 0.2f)), g, false);
                pizza.transform.localPosition = new Vector3(0.4f, 0.03f, 0f);
                pizza.isStatic = false; ThermalSetup.AddBody(pizza, ThermalSetup.Storage, 70f, internalTemp: 68f);
                Add(g, "NOT EVERYTHING WARM IS A PERSON", "RMB",
                    "160 °C – a pot that boiled dry on the stove. 70 °C, flat and round – a pizza. Aim at things and read the °C number in the corner: shape + temperature tell you what it is.");
            }
            // 5) mirror: polished panel reflects YOUR heat
            if (Take() is Vector3 p5)
            {
                var g = Anchor(root, "Spot_Mirror", p5);
                var panel = P.Box("PolishedPanel", Vector3.zero, new Vector3(1.2f, 1.8f, 0.05f), M("M_PolishedMetal", new Color(0.8f, 0.82f, 0.85f)), g);
                panel.transform.localPosition = new Vector3(0f, 0.95f, -0.3f);
                panel.isStatic = false;
                ThermalSetup.AddBody(panel, ThermalSetup.PolishedMetal, 20f);
                panel.AddComponent<ThermalReflectionSurface>().localNormal = Vector3.forward;
                Add(g, "MIRRORS LIE", "RMB",
                    "Stand in front of the steel panel and look at it through the camera: the warm figure 'inside' it is you. Polished metal and glass reflect heat like a mirror.");
            }
            // 6) the snitch: warm cushion, cold coffee, fresh kettle
            if (Take() is Vector3 p6)
            {
                var g = Anchor(root, "Spot_Snitch", p6);
                var cush = M("M_Cushion", new Color(0.55f, 0.15f, 0.15f));
                for (int c = 0; c < 2; c++)
                {
                    var cu = P.Box(c == 0 ? "Cushion_Warm" : "Cushion_Cold", Vector3.zero, new Vector3(0.4f, 0.06f, 0.4f), cush, g, false);
                    cu.transform.localPosition = new Vector3(-0.5f + c * 1f, 0.03f, 0f);
                    cu.isStatic = false;
                    ThermalSetup.AddBody(cu, ThermalSetup.Fabric, c == 0 ? 31f : 20f, internalTemp: c == 0 ? 31f : -273f);
                }
                var mug = P.Place(Lpi + "10_Kitchenware/SM_LPI_Ware_Mug_01.prefab", p6 + new Vector3(-0.15f, 0f, 0.45f), 0f, g);
                mug.isStatic = false; ThermalSetup.AddBody(mug, ThermalSetup.MattePaint, 22f, internalTemp: 22f);
                var kettle = P.Place(Lpi + "10_Kitchenware/SM_LPI_Ware_Kettle_01.prefab", p6 + new Vector3(0.25f, 0f, 0.45f), 0f, g);
                kettle.isStatic = false; ThermalSetup.AddBody(kettle, ThermalSetup.PaintedMetal, 96f, internalTemp: 96f);
                Add(g, "THERMAL IS A SNITCH", "RMB",
                    "Two cushions: someone sat on the left one a minute ago (31 °C). The 'fresh' coffee is 22 °C. Only the kettle (96 °C) is really hot.");
            }

            // existing people/objects in the house get their own spots
            var civ = GameObject.Find("Civilian");
            if (civ) Add(civ.transform, "FIND THE PERSON", "F",
                "Smoke hides people from your eyes, not from the camera. A warm human shape that moves = a real person. Grab with F and carry them to the green zone outside.");
            var man = GameObject.Find("Mannequin");
            if (man)
            {
                var rad = P.Place(Lpi + "20_Utility/SM_LPI_Util_ColumnRad_01.prefab", man.transform.position + man.transform.right * 0.8f, man.transform.eulerAngles.y, root);
                rad.isStatic = false;
                ThermalSetup.AddBody(rad, ThermalSetup.PaintedMetal, 65f, internalTemp: 65f);
                Add(man.transform, "WARM ≠ ALIVE", "RMB",
                    "Human-shaped and warm – but it's a mannequin warmed by the radiator. It never moves. Real people breathe, shift and cower.");
            }
            // big fire: range switching
            var bigFire = fires.OrderByDescending(f => f.transform.position.z).FirstOrDefault();
            if (bigFire) Add(bigFire.transform, "FIRE & RANGE", "WHEEL",
                "Over 150 °C the camera paints heat yellow → orange → red and switches to LOW SENS by itself. Everything cooler turns grey. " +
                "Mouse wheel / [ ] - = sets a MANUAL range to find people next to a fire.", 4f);

            var guide = new GameObject("ThermalStationGuide").AddComponent<ThermalStationGuide>();
            guide.Configure(player.transform, stations.ToArray());
            Debug.Log($"[ThermalCourse] stations: {stations.Count}, free spots: {spots.Count}");
        }

        // ------------------------------------------------------------ helpers

        static Transform Anchor(Transform root, string name, Vector3 p)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root);
            t.position = p;
            return t;
        }

        static void Cube(Transform g, string n, Vector3 local, Material m, float t, float size = 0.35f)
        {
            var go = P.Box(n, Vector3.zero, Vector3.one * size, m, g);
            go.transform.localPosition = local + Vector3.up * size / 2f;
            go.isStatic = false;
            ThermalSetup.AddBody(go, ThermalSetup.MattePaint, t, internalTemp: t);
        }

        static void Ball(Transform g, string n, Vector3 local, Material m, ThermalMaterialProfile prof)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = n; go.transform.SetParent(g);
            go.transform.localPosition = local + Vector3.up * 0.3f;
            go.transform.localScale = Vector3.one * 0.6f;
            go.GetComponent<Renderer>().sharedMaterial = m;
            ThermalSetup.AddBody(go, prof, 40f, internalTemp: 40f);
        }

        /// Clear floor spots inside the house (1.3 m around free, ≥ 3 m from fires, ≥ 2.6 m apart), nearest to the street first.
        static List<Vector3> FreeSpots(Bounds hb, FireSource[] fires, List<Vector3> taken)
        {
            Physics.SyncTransforms();
            var c = new List<Vector3>();
            for (float x = hb.min.x + 1.2f; x < hb.max.x - 1.2f; x += 0.35f)
                for (float z = hb.min.z + 1.2f; z < hb.max.z - 1.2f; z += 0.35f)
                {
                    if (!Physics.Raycast(new Vector3(x, 2.6f, z), Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.normal.y < 0.9f || hit.point.y > 0.4f) continue;
                    var p = hit.point;
                    if (Physics.CheckBox(p + Vector3.up * 1f, new Vector3(0.5f, 0.9f, 0.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (fires.Any(f => (f.transform.position - p).sqrMagnitude < 2.4f * 2.4f)) continue;
                    if (taken.Any(t => (t - p).sqrMagnitude < 1.6f * 1.6f)) continue;
                    c.Add(p);
                }
            c.Sort((a, b) => b.z.CompareTo(a.z)); // street side (+z) first
            var picked = new List<Vector3>();
            foreach (var p in c)
                if (picked.All(q => (q - p).sqrMagnitude > 2f * 2f)) picked.Add(p);
            return picked;
        }
    }
}
