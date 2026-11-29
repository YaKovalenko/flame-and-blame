using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class BrigadeBuilder
    {
        const string J = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        const string Lpi = "Assets/Assets/LowPolyInteriorsFree/Prefabs/";
        const float Sidewalk = -4.3f;

        public static void Build(Transform incident, Bounds hb)
        {
            var br = SceneKit.Group("FireBrigade", incident);
            Vehicles(br, hb);
            var eq = SceneKit.Group("Equipment", br);
            Gear(eq, hb);
            Tools(eq, hb);
            Cordon(SceneKit.Group("Cordon", br), hb);
        }

        static void Put(string path, Vector3 pos, float yaw, Transform parent) => SceneKit.TryPlace(path, pos, yaw, parent);

        static void Vehicles(Transform br, Bounds hb)
        {
            Put(J + "Vehicles/FireTruck1.prefab", new Vector3(hb.max.x + 6f, 0, -2.3f), 90, br);
            Put(J + "Vehicles/FireTruck2.prefab", new Vector3(hb.max.x + 17f, 0, 2.3f), -90, br);
            Put(J + "Vehicles/FireCar1.prefab", new Vector3(hb.min.x - 7f, 0, 2.4f), 90, br);
            Put(J + "Vehicles/FireVanForCrew.prefab", new Vector3(hb.min.x - 14f, 0, -2.4f), 90, br);
        }

        static void Gear(Transform eq, Bounds hb)
        {
            Put(J + "Equipment/Distributor.prefab", new Vector3(hb.center.x - 5f, 0, Sidewalk), 0, eq);
            Put(J + "Equipment/CoiledFireHoseYellow.prefab", new Vector3(hb.center.x - 7f, 0, Sidewalk), 0, eq);
            Put(J + "Equipment/CoiledFireHoseWhite.prefab", new Vector3(hb.center.x - 8.2f, 0, Sidewalk), 30, eq);
            Put(J + "Equipment/HighPressureHose.prefab", new Vector3(hb.center.x - 3f, 0, Sidewalk), 0, eq);
            Put(J + "Equipment/Shovel.prefab", new Vector3(hb.min.x - 2.2f, 0, Sidewalk), 10, eq);
            Put(J + "Equipment/Chainsaw.prefab", new Vector3(hb.min.x - 3f, 0, Sidewalk), 70, eq);
            Put(J + "Equipment/ElectricGenerator.prefab", new Vector3(hb.max.x + 2f, 0, 4.2f), 90, eq);
            Put(J + "Equipment/ExtensionCord.prefab", new Vector3(hb.max.x + 3.5f, 0, 4.2f), 0, eq);
            Put(J + "Equipment/Stretcher.prefab", new Vector3(hb.min.x - 12f, 0, -4.2f), 90, eq);
        }

        static void Tools(Transform eq, Bounds hb)
        {
            HoseFactory.CreateHose(eq, new Vector3(hb.max.x + 1.5f, 0, -3.4f), new Vector3(hb.center.x - 1f, 0.15f, Sidewalk - 0.3f));
            PropKit.Grab(J + "Equipment/Axe.prefab", new Vector3(hb.min.x - 1.5f, 0.05f, Sidewalk), 3f, eq, "Axe", 0.9f, lying: true);
            PropKit.Grab(J + "Equipment/Canister.prefab", new Vector3(hb.min.x - 3.8f, 0.01f, Sidewalk), 16f, eq, "Canister", 0.5f);
            PropKit.Grab(Lpi + "20_Utility/SM_LPI_Util_FirstAid_01.prefab", new Vector3(hb.min.x - 10.5f, 0.01f, -4.3f), 2f, eq, "FirstAidKit");
            HoseFactory.AddExtinguisherSpray(PropKit.Grab(Lpi + "20_Utility/SM_LPI_Util_Extinguisher_01.prefab", new Vector3(hb.center.x - 3.2f, 0.01f, Sidewalk), 8f, eq, "Extinguisher"));
            Put(Lpi + "20_Utility/SM_LPI_Util_Ladder_01.prefab", new Vector3(hb.max.x - 1f, 0, Sidewalk), 0, eq);
        }

        static void Cordon(Transform cordon, Bounds hb)
        {
            foreach (float x in new[] { hb.min.x - 20f, hb.max.x + 27f })
                for (float z = -4f; z <= 4.01f; z += 1.6f)
                    Put(Mathf.RoundToInt(z * 10) % 2 == 0 ? J + "Equipment/TrafficCone.prefab" : TownBuilder.Pandazole + "Prop_RoadCone_01.prefab", new Vector3(x, 0, z), 0, cordon);
        }
    }
}
