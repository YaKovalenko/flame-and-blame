using System.Collections.Generic;
using System.Linq;
using FlameAndBlame.Core;
using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class BurningHouseBuilder
    {
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";
        const string Jucho = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        static readonly string[] Burned = { "Tree1burned", "Tree2burned", "Tree3burned", "Bush1burned" };

        public static Bounds Build(Transform incident, System.Random rng)
        {
            var house = SceneKit.TryPlace(Lpi + "Rooms/SM_LPI_Room_FlatFamily.prefab", Vector3.zero, 90, incident);
            if (!house) return new Bounds(new Vector3(22, 1.5f, -12), new Vector3(20, 3, 11));
            house.name = "BurningHouse";
            var b = Position(house);
            foreach (var t in house.GetComponentsInChildren<Transform>(true).Where(t => t.name.Contains("GarageDoor") || t.name.Contains("DoorSet")).ToList())
                t.gameObject.SetActive(false);
            RoofBuilder.Build(incident, b);
            BurnedGarden(SceneKit.Group("BurnedGarden", incident), b, rng);
            return b;
        }

        static Bounds Position(GameObject house)
        {
            var b = SceneKit.GetBounds(house);
            house.transform.position += new Vector3(16f - b.min.x, -b.min.y, -(TownBuilder.StreetHalf + TownBuilder.Setback + 0.5f) - b.max.z);
            return SceneKit.GetBounds(house);
        }

        static void BurnedGarden(Transform veg, Bounds b, System.Random rng)
        {
            for (int i = 0; i < 10; i++)
            {
                var p = new Vector3(b.min.x + (float)rng.NextDouble() * b.size.x, 0, b.min.z - 3f - (float)rng.NextDouble() * 10f);
                SceneKit.TryPlace(Jucho + "Enviroment/" + Burned[rng.Next(Burned.Length)] + ".prefab", p, rng.Next(360), veg);
            }
        }

        public static void BuildFires(Transform incident, Bounds hb, System.Random rng)
        {
            var fires = SceneKit.Group("Fires", incident);
            var house = incident.Find("BurningHouse");
            foreach (var p in PickFirePoints(house ? house.gameObject : null, hb, 1, rng))
                FireFactory.AddFire(FireFactory.Vfx + "VFX_Fire.prefab", p, fires, 100f);
            for (int i = 0; i < 3; i++)
                FireFactory.AddFire(FireFactory.Vfx + "VFX_GroundFire_Circle.prefab", new Vector3(hb.min.x + 3f + i * 6f, 0, hb.min.z - 4f - i * 2f), fires, 50f);
            SceneKit.TryPlace(FireFactory.Vfx + "VFX_BlackSmoke.prefab", new Vector3(hb.center.x - 3f, hb.max.y, hb.center.z), 0, fires);
            SceneKit.TryPlace(FireFactory.Vfx + "VFX_BlackSmoke.prefab", new Vector3(hb.center.x + 5f, hb.max.y, hb.center.z - 2f), 0, fires);
            SceneKit.TryPlace(FireFactory.Vfx + "VFX_Smoke.prefab", new Vector3(hb.min.x + 3f, hb.max.y, hb.max.z - 2f), 0, fires);
        }

        static List<Vector3> PickFirePoints(GameObject house, Bounds hb, int count, System.Random rng)
        {
            var result = new List<Vector3>();
            if (!house) return result;
            foreach (var b in FireCandidates(house, hb).OrderBy(_ => rng.Next()).ToList())
            {
                var p = new Vector3(b.center.x, hb.min.y + 0.05f, b.center.z);
                if (result.All(q => (q - p).sqrMagnitude > 9f)) result.Add(p);
                if (result.Count >= count) break;
            }
            return result;
        }

        static IEnumerable<Bounds> FireCandidates(GameObject house, Bounds hb) => house.GetComponentsInChildren<Renderer>()
            .Select(r => r.bounds)
            .Where(b => b.size.y > 0.3f && b.size.y < 2.2f && b.size.x < 3f && b.size.z < 3f && b.min.y < hb.min.y + 0.6f
                        && b.center.x > hb.min.x + 1f && b.center.x < hb.max.x - 1f && b.center.z > hb.min.z + 1f && b.center.z < hb.max.z - 1f);

        public static void AddThermalBodies(Transform incident)
        {
            var house = incident.Find("BurningHouse");
            if (!house) return;
            var fires = incident.GetComponentsInChildren<FireSource>();
            var heated = house.GetComponentsInChildren<MeshRenderer>().Where(r => !r.GetComponent<ThermalBody>() && r.bounds.size.magnitude <= 8f && NearFire(r.bounds, fires)).ToList();
            foreach (var r in heated) ThermalSetup.AddBody(r.gameObject, ThermalSetup.Default, 20f);
            Debug.Log($"[FirefighterProto] thermal bodies in house: {heated.Count}");
        }

        static bool NearFire(Bounds b, FireSource[] fires) => fires.Any(f => b.SqrDistance(f.transform.position) < 4.5f * 4.5f);
    }
}
