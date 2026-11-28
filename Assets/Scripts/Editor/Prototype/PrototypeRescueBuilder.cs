using System.Collections.Generic;
using System.Linq;
using FlameAndBlame.Core;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Smoke;
using UnityEditor.Animations;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class PrototypeRescueBuilder
    {
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";

        public static RescueZone Build(Transform incident, Bounds hb, AnimatorController ctrl)
        {
            new GameObject("SmokeSimulation").AddComponent<SmokeSimulation>().transform.SetParent(incident);
            var room = SmokeRoom(incident, hb);
            SmokeOpening(incident, hb, room);
            foreach (var f in incident.GetComponentsInChildren<FireSource>(true))
                if (hb.Contains(f.transform.position + Vector3.up) && !f.GetComponent<SmokeEmitter>())
                    f.gameObject.AddComponent<SmokeEmitter>().rate = 5f;
            PlacePeople(SceneKit.Group("RescueTargets", incident), FreeSpots(incident, hb), hb, ctrl);
            return CreateZone(incident, hb);
        }

        static SmokeRoom SmokeRoom(Transform incident, Bounds hb)
        {
            var go = new GameObject("Smoke_BurningHouse");
            go.transform.SetParent(incident);
            go.transform.position = new Vector3(hb.center.x, 1.5f, hb.center.z);
            var room = go.AddComponent<SmokeRoom>();
            room.size = new Vector3(hb.size.x - 0.4f, 3f, hb.size.z - 0.4f);
            room.smoke = 0.6f;
            go.AddComponent<SmokeRoomVisual>().Configure(SmokeKit.Material());
            return room;
        }

        static void SmokeOpening(Transform incident, Bounds hb, SmokeRoom room)
        {
            var opening = new GameObject("Smoke_GarageOpening").AddComponent<SmokeOpening>();
            opening.transform.SetParent(incident);
            opening.transform.position = new Vector3(hb.center.x, 1.2f, hb.max.z);
            opening.roomA = room;
            opening.area = 3f;
            opening.fixedOpenFraction = 0.6f;
        }

        static List<Vector3> FreeSpots(Transform incident, Bounds hb)
        {
            Physics.SyncTransforms();
            var fires = incident.GetComponentsInChildren<FireSource>(true);
            var spots = new List<Vector3>();
            for (float x = hb.min.x + 1f; x < hb.max.x - 1f; x += 1.1f)
                for (float z = hb.min.z + 1f; z < hb.max.z - 1f; z += 1.1f)
                    if (FreeSpot(x, z, fires, out var p)) spots.Add(p);
            spots.Sort((a, b) => a.z.CompareTo(b.z));
            Debug.Log($"[FirefighterProto] rescue spots found: {spots.Count}");
            return spots;
        }

        static bool FreeSpot(float x, float z, FireSource[] fires, out Vector3 p)
        {
            p = default;
            if (!Physics.Raycast(new Vector3(x, 2.6f, z), Vector3.down, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.9f || hit.point.y > 0.5f) return false;
            p = hit.point;
            if (Physics.CheckCapsule(p + Vector3.up * 0.35f, p + Vector3.up * 1.6f, 0.32f, ~0, QueryTriggerInteraction.Ignore)) return false;
            var at = p;
            return fires.All(f => (f.transform.position - at).sqrMagnitude >= 2.5f * 2.5f);
        }

        static void PlacePeople(Transform people, List<Vector3> spots, Bounds hb, AnimatorController ctrl)
        {
            Vector3 Pick(int i) => spots.Count > 0 ? spots[Mathf.Clamp(i, 0, spots.Count - 1)] : hb.center;
            PersonFactory.Person(people, "Civilian", Pick(0), 0f, ctrl, true, 34f, 34f, RescueTarget.Kind.Civilian, "CIVILIAN");
            PersonFactory.Person(people, "Mannequin", Pick(spots.Count / 2), 180f, null, false, 33f, 33f, RescueTarget.Kind.Mannequin, "MANNEQUIN");
            var teddy = PropKit.Grab(Lpi + "18_Kids/SM_LPI_Kids_Teddy_01.prefab", Pick(spots.Count * 3 / 4) + Vector3.up * 0.01f, 0.6f, people, "Teddy");
            ThermalSetup.AddBody(teddy, ThermalSetup.Fabric, 37f, internalTemp: 36f);
            var rt = teddy.AddComponent<RescueTarget>();
            rt.kind = RescueTarget.Kind.Toy;
            rt.deliveryName = "TEDDY BEAR";
        }

        static RescueZone CreateZone(Transform incident, Bounds hb) => RescueZoneFactory.Create(incident, new Vector3(hb.min.x - 1.5f, 0.06f, hb.max.z + 5f), 3f);
    }
}
