using System;
using System.Collections.Generic;
using System.Linq;
using FlameAndBlame.Core;
using FlameAndBlame.Gameplay;
using UnityEngine;
using Station = FlameAndBlame.Gameplay.ThermalStationGuide.Station;

namespace FlameAndBlame.EditorTools
{
    public static class PrototypeThermalStations
    {
        static readonly (string anchor, Func<Transform, Station> build)[] Spots =
        {
            ("Spot_Colour", Colour), ("Spot_Metal", Metal), ("Spot_NoXray", NoXray),
            ("Spot_Kitchen", Kitchen), ("Spot_Mirror", Mirror), ("Spot_Snitch", Snitch),
        };

        public static void Build(Transform incident, Bounds hb, GameObject player)
        {
            var root = SceneKit.Group("ThermalCourse", incident);
            var fires = incident.GetComponentsInChildren<FireSource>(true).Where(f => hb.Contains(f.transform.position + Vector3.up)).ToArray();
            var spots = new Queue<Vector3>(FreeSpots(hb, fires, TakenSpots()));
            int free = spots.Count;
            var stations = new List<Station> { HotRoof(root, hb) };
            foreach (var (anchor, build) in Spots.Take(spots.Count)) stations.Add(build(SceneKit.Point(anchor, root, spots.Dequeue())));
            AddLandmarks(stations, root, fires);
            new GameObject("ThermalStationGuide").AddComponent<ThermalStationGuide>().Configure(player.transform, stations.ToArray());
            Debug.Log($"[ThermalCourse] stations: {stations.Count}, free spots: {free}");
        }

        static Station St(Transform anchor, string title, string key, string text, float radius = 3f) =>
            new Station { anchor = anchor, title = title, key = key, text = text, radius = radius };

        static Station HotRoof(Transform root, Bounds hb) => St(SceneKit.Point("Spot_Roof", root, new Vector3(hb.center.x, 0f, hb.max.z + 3.2f)), "HOT ROOF", "RMB",
            "Look at the roof from the street. Bright patches on the tiles = fire burning right below them. The camera can't see through the roof – it sees the roof getting hot.", 4f);

        static List<Vector3> TakenSpots()
        {
            var targets = GameObject.Find("RescueTargets");
            return targets ? targets.GetComponentsInChildren<RescueTarget>().Select(t => t.transform.position).ToList() : new List<Vector3>();
        }

        static void AddLandmarks(List<Station> stations, Transform root, FireSource[] fires)
        {
            var man = GameObject.Find("Mannequin");
            if (man) stations.Add(WarmMannequin(root, man.transform));
            var bigFire = fires.OrderByDescending(f => f.transform.position.z).FirstOrDefault();
            if (bigFire) stations.Add(St(bigFire.transform, "FIRE & RANGE", "WHEEL",
                "Over 150 °C the camera paints heat yellow → orange → red and switches to LOW SENS by itself. Everything cooler turns grey. " +
                "Mouse wheel / [ ] - = sets a MANUAL range to find people next to a fire.", 4f));
        }

        static Station WarmMannequin(Transform root, Transform man)
        {
            ThermalProps.Heater(root, man.position + man.right * 0.8f, man.eulerAngles.y, 65f);
            return St(man, "WARM ≠ ALIVE", "RMB", "Human-shaped and warm – but it's a mannequin warmed by the radiator. It never moves. Real people breathe, shift and cower.");
        }

        static Station Colour(Transform g)
        {
            ThermalProps.Cube(g, "Red_25C", new Vector3(-0.66f, 0, 0), ThermalProps.Red, 25f, 0.35f);
            ThermalProps.Cube(g, "Blue_25C", new Vector3(-0.22f, 0, 0), ThermalProps.Blue, 25f, 0.35f);
            ThermalProps.Cube(g, "Gray_80C", new Vector3(0.22f, 0, 0), ThermalProps.Gray, 80f, 0.35f);
            ThermalProps.Cube(g, "Gray_5C", new Vector3(0.66f, 0, 0), ThermalProps.Gray, 5f, 0.35f);
            return St(g, "COLOUR DOESN'T MATTER", "RMB",
                "Red and blue box are both 25 °C – in the camera they look the same. The two grey boxes look alike to your eyes, but one is 80 °C and one is 5 °C.");
        }

        static Station Metal(Transform g)
        {
            ThermalProps.Ball(g, "Matte_40C", new Vector3(-0.4f, 0, 0), 0.6f, ThermalProps.MatteBlack, ThermalSetup.MattePaint, 40f);
            ThermalProps.Ball(g, "Polished_40C", new Vector3(0.4f, 0, 0), 0.6f, ThermalProps.Metal, ThermalSetup.PolishedMetal, 40f);
            return St(g, "SHINY METAL LIES", "RMB",
                "Both balls are 40 °C. The black one glows, the polished one looks cold: shiny metal barely emits heat, it reflects the cooler room instead.");
        }

        static Station NoXray(Transform g)
        {
            ThermalProps.Cube(g, "Hot_120C_A", new Vector3(-0.45f, 0, -0.45f), ThermalProps.Gray, 120f, 0.4f);
            ThermalProps.Cube(g, "Hot_120C_B", new Vector3(0.45f, 0, -0.45f), ThermalProps.Gray, 120f, 0.4f);
            ThermalProps.Slab(g, "Shield_Wall", new Vector3(-0.45f, 0.45f, -0.1f), new Vector3(0.7f, 0.9f, 0.1f), ThermalProps.LabWall);
            ThermalProps.Hot(ThermalProps.Slab(g, "Shield_Glass", new Vector3(0.45f, 0.45f, -0.1f), new Vector3(0.7f, 0.9f, 0.04f), MaterialKit.Glass()), ThermalSetup.Glass, 20f);
            return St(g, "NO X-RAY VISION", "RMB",
                "Behind the wall and behind the window pane there are 120 °C blocks. Through the camera you see… nothing. Walls AND ordinary glass block thermal. Walk around them to check.");
        }

        static Station Kitchen(Transform g)
        {
            ThermalProps.Item(ThermalProps.Saucepan, g, g.position + new Vector3(-0.35f, 0f, 0f), 0f, null, ThermalSetup.PaintedMetal, 160f, 160f);
            ThermalProps.Hot(ThermalProps.Slab(g, "Pizza_70C", new Vector3(0.4f, 0.03f, 0f), new Vector3(0.42f, 0.04f, 0.42f), ThermalProps.Pizza, false), ThermalSetup.Storage, 70f, 68f);
            return St(g, "NOT EVERYTHING WARM IS A PERSON", "RMB",
                "160 °C – a pot that boiled dry on the stove. 70 °C, flat and round – a pizza. Aim at things and read the °C number in the corner: shape + temperature tell you what it is.");
        }

        static Station Mirror(Transform g)
        {
            ThermalProps.Reflector(ThermalProps.Slab(g, "PolishedPanel", new Vector3(0f, 0.95f, -0.3f), new Vector3(1.2f, 1.8f, 0.05f), ThermalProps.Metal), ThermalSetup.PolishedMetal, Vector3.forward);
            return St(g, "MIRRORS LIE", "RMB",
                "Stand in front of the steel panel and look at it through the camera: the warm figure 'inside' it is you. Polished metal and glass reflect heat like a mirror.");
        }

        static Station Snitch(Transform g)
        {
            ThermalProps.Cushions(g, new Vector3(-0.5f, 0.03f, 0f), new Vector3(0.5f, 0.03f, 0f), new Vector3(0.4f, 0.06f, 0.4f));
            ThermalProps.Item(ThermalProps.Mug, g, g.position + new Vector3(-0.15f, 0f, 0.45f), 0f, null, ThermalSetup.MattePaint, 22f, 22f);
            ThermalProps.Item(ThermalProps.Kettle, g, g.position + new Vector3(0.25f, 0f, 0.45f), 0f, null, ThermalSetup.PaintedMetal, 96f, 96f);
            return St(g, "THERMAL IS A SNITCH", "RMB",
                "Two cushions: someone sat on the left one a minute ago (31 °C). The 'fresh' coffee is 22 °C. Only the kettle (96 °C) is really hot.");
        }

        static List<Vector3> FreeSpots(Bounds hb, FireSource[] fires, List<Vector3> taken)
        {
            Physics.SyncTransforms();
            var candidates = new List<Vector3>();
            for (float x = hb.min.x + 1.2f; x < hb.max.x - 1.2f; x += 0.35f)
                for (float z = hb.min.z + 1.2f; z < hb.max.z - 1.2f; z += 0.35f)
                    if (FreeSpot(x, z, fires, taken, out var p)) candidates.Add(p);
            candidates.Sort((a, b) => b.z.CompareTo(a.z));
            var picked = new List<Vector3>();
            foreach (var p in candidates) if (picked.All(q => (q - p).sqrMagnitude > 2f * 2f)) picked.Add(p);
            return picked;
        }

        static bool FreeSpot(float x, float z, FireSource[] fires, List<Vector3> taken, out Vector3 p)
        {
            p = default;
            if (!Physics.Raycast(new Vector3(x, 2.6f, z), Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.9f || hit.point.y > 0.4f) return false;
            var at = p = hit.point;
            if (Physics.CheckBox(at + Vector3.up * 1f, new Vector3(0.5f, 0.9f, 0.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return false;
            return !fires.Any(f => (f.transform.position - at).sqrMagnitude < 2.4f * 2.4f) && !taken.Any(t => (t - at).sqrMagnitude < 1.6f * 1.6f);
        }
    }
}
