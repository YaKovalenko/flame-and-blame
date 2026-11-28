using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class TownBuilder
    {
        public const string Pandazole = "Assets/Assets/Pandazole_Ultimate_Pack/Pandazole City Town Pack/Prefabs/";
        const string Jucho = "Assets/Assets/Jucho/FirefightersPack/Models/Prefabs/";
        public const float StreetHalf = 5f, Setback = 1.5f;
        const float Tile = 10f, MainLen = 7, SideLen = 5;
        const float Start = StreetHalf + 1f, End = MainLen * Tile + 4f, SideStart = StreetHalf + 2f, SideEnd = SideLen * Tile + 4f, Front = StreetHalf + Setback;

        struct RowSpec
        {
            public string[] names;
            public bool axisX;
            public float from, to, front, yaw;
        }

        static readonly RowSpec[] Rows =
        {
            new RowSpec { names = new[] { "Env_CommercialBuilding_01", "Env_CompanyBuilding_02", "Env_CommercialBuilding_03", "Env_CompanyBuilding_04", "Env_CommercialBuilding_02", "Env_CompanyBuilding_01" }, axisX = true, from = -Start, to = -End, front = Front, yaw = 180 },
            new RowSpec { names = new[] { "Env_CompanyBuilding_03", "Env_CommercialBuilding_04", "Env_CompanyBuilding_02", "Env_CommercialBuilding_01", "Env_CompanyBuilding_04" }, axisX = true, from = Start, to = End, front = Front, yaw = 180 },
            new RowSpec { names = new[] { "Env_ResidentBuilding_01", "Env_ResidentBuilding_04", "Env_ResidentBuilding_02", "Env_ResidentBuilding_05", "Env_ResidentBuilding_03", "Env_ResidentBuilding_06" }, axisX = true, from = -Start, to = -End, front = -Front, yaw = 0 },
            new RowSpec { names = new[] { "Env_ResidentBuilding_03", "Env_ResidentBuilding_02", "Env_ResidentBuilding_01" }, axisX = true, from = 36f, to = End, front = -Front, yaw = 0 },
            new RowSpec { names = new[] { "Env_Motel_01", "Env_Motel_02", "Env_Motel_03", "Env_Motel_04", "Env_Motel_05" }, axisX = false, from = SideStart, to = SideEnd, front = -Front, yaw = 90 },
            new RowSpec { names = new[] { "Env_ResidentBuilding_05", "Env_ResidentBuilding_04", "Env_ResidentBuilding_06" }, axisX = false, from = SideStart, to = SideEnd, front = Front, yaw = -90 },
        };

        static readonly (string name, Vector3 pos, float yaw)[] Fixtures =
        {
            ("Prop_StreetSign_Stop", new Vector3(-6.2f, 0, 4.6f), 180), ("Prop_StreetSign_Stop", new Vector3(6.2f, 0, -4.6f), 0),
            ("Prop_StreetSign_Speed_30", new Vector3(-45f, 0, -4.6f), 0), ("Prop_StreetSign_Speed_30", new Vector3(55f, 0, 4.6f), 180),
            ("Prop_StreetSign_NoParking", new Vector3(-4.6f, 0, 25f), 90), ("Prop_StreetSign_Parking", new Vector3(4.6f, 0, 35f), -90),
            ("Prop_StreetSign_T", new Vector3(4.6f, 0, 52f), -90), ("Prop_StreetSign_Footpath_01", new Vector3(-25f, 0, 4.6f), 180),
            ("Prop_ElectracityCabinet_01", new Vector3(-12f, 0, -4.4f), 0), ("Prop_ElectracityCabinet_02", new Vector3(14f, 0, 4.8f), 180),
            ("Prop_ElectracityCabinet_03", new Vector3(-4.4f, 0, 42f), 90), ("Prop_TrashBag_01", new Vector3(-30f, 0, -4.2f), 0),
            ("Prop_TrashBag_02", new Vector3(-30.6f, 0, -4.0f), 40), ("Prop_OilBerrel_01", new Vector3(48f, 0, 4.3f), 0),
        };

        static readonly string[] Bins = { "Prop_CTPTrashCan_01", "Prop_CTPTrashCan_02" };
        static readonly string[] Trees = { "Prop_Tree_01", "Prop_Tree_02", "Prop_Tree_03", "Prop_Tree_05", "Prop_Tree_06" };
        static readonly string[] Bushes = { "Prop_Bush_01", "Prop_Bush_02", "Prop_Plant_01", "Prop_Plant_03" };
        static readonly string[] Forest = { "Tree1", "Tree2", "Tree3", "Bush1" };

        public static Transform Build(System.Random rng)
        {
            var town = new GameObject("Town").transform;
            BuildRoads(SceneKit.Group("Roads", town));
            var buildings = SceneKit.Group("Buildings", town);
            foreach (var row in Rows) Row(buildings, row, rng);
            BuildStreetDressing(SceneKit.Group("StreetProps", town), rng);
            BuildGreenery(SceneKit.Group("Greenery", town), rng);
            return town;
        }

        static GameObject Prop(string name, Vector3 pos, float yaw, Transform parent) => SceneKit.TryPlace(Pandazole + name + ".prefab", pos, yaw, parent);
        static float Range(System.Random rng, float from, float size) => from + (float)rng.NextDouble() * size;

        static void BuildRoads(Transform r)
        {
            for (int i = -(int)MainLen; i <= MainLen; i++)
                Prop(i == 0 ? "Env_Road_Cross_02" : "Env_Road_Side_01", new Vector3(i * Tile, 0, 0), 0, r);
            Prop("Env_Road_End_01", new Vector3(-(MainLen + 1) * Tile, 0, 0), 0, r);
            Prop("Env_Road_End_01", new Vector3((MainLen + 1) * Tile, 0, 0), 180, r);
            for (int i = 1; i <= SideLen; i++)
                Prop("Env_Road_Side_01", new Vector3(0, 0, i * Tile), 90, r);
            Prop("Env_Road_End_01", new Vector3(0, 0, (SideLen + 1) * Tile), 90, r);
            Prop("Env_Road_End_01", new Vector3(0, 0, -Tile), -90, r);
        }

        static void Row(Transform parent, RowSpec s, System.Random rng)
        {
            float dir = Mathf.Sign(s.to - s.from), span = Mathf.Abs(s.to - s.from), cursor = s.from;
            for (int i = 0; Mathf.Abs(cursor - s.from) < span; i++)
            {
                var go = Prop(s.names[i % s.names.Length], Vector3.zero, s.yaw, parent);
                if (!go) continue;
                float len = Align(go, s, cursor, dir);
                if (Mathf.Abs(cursor + dir * len - s.from) > span + 2f) { Object.DestroyImmediate(go); break; }
                cursor += dir * (len + 1.5f + (float)rng.NextDouble() * 1.5f);
            }
        }

        static float Align(GameObject go, RowSpec s, float cursor, float dir)
        {
            var b = SceneKit.GetBounds(go);
            float along = s.axisX ? Edge(cursor, dir, b.min.x, b.max.x) : Edge(cursor, dir, b.min.z, b.max.z);
            float across = s.axisX ? Edge(s.front, s.front, b.min.z, b.max.z) : Edge(s.front, s.front, b.min.x, b.max.x);
            go.transform.position += s.axisX ? new Vector3(along, 0, across) : new Vector3(across, 0, along);
            return s.axisX ? b.size.x : b.size.z;
        }

        static float Edge(float line, float side, float min, float max) => side > 0 ? line - min : line - max;

        static void BuildStreetDressing(Transform r, System.Random rng)
        {
            foreach (var f in Fixtures) Prop(f.name, f.pos, f.yaw, r);
            for (int x = -65; x <= 65; x += 20)
            {
                if (x > 5 && x < 40) continue;
                Prop(Bins[rng.Next(2)], new Vector3(x + 3f, 0, 4.4f), 180, r);
                Prop(Bins[rng.Next(2)], new Vector3(x - 4f, 0, -4.4f), 0, r);
            }
        }

        static void BuildGreenery(Transform r, System.Random rng)
        {
            for (int i = 0; i < 90; i++) StreetTree(r, rng);
            for (int x = -68; x <= 68; x += 7)
                if (!(x > 8 && x < 36) && Mathf.Abs(x) >= 7)
                    Prop(Bushes[rng.Next(Bushes.Length)], new Vector3(x + 0.5f, 0, -5.9f), rng.Next(360), r);
            for (int i = 0; i < 160; i++) ForestTree(r, rng);
        }

        static void StreetTree(Transform r, System.Random rng)
        {
            float x = Range(rng, -80f, 160f);
            bool north = rng.Next(2) == 0;
            float z = north ? Range(rng, 22f, 10f) : -22f - (float)rng.NextDouble() * 14f;
            if (north && Mathf.Abs(x) < 22f) return;
            if (!north && x > 8f && x < 36f) return;
            Prop(Trees[rng.Next(Trees.Length)], new Vector3(x, 0, z), rng.Next(360), r);
        }

        static void ForestTree(Transform r, System.Random rng)
        {
            float x = Range(rng, -150f, 300f);
            float z = rng.Next(2) == 0 ? Range(rng, 75f, 25f) : -45f - (float)rng.NextDouble() * 20f;
            SceneKit.TryPlace(Jucho + "Enviroment/" + Forest[rng.Next(Forest.Length)] + ".prefab", new Vector3(x, 0, z), rng.Next(360), r);
        }
    }
}
