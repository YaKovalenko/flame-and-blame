using UnityEditor;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class RoofBuilder
    {
        const float Pitch = 26f, Over = 0.45f, Thick = 0.16f;
        const int Rows = 3;
        const string GablePath = "Assets/Thermal/GableMesh.asset";

        readonly struct Geometry
        {
            public readonly bool LongX;
            public readonly float Len, Span, Half, Rise, Tan, SlopeLen, TileX;
            public readonly int Nx;

            public Geometry(Bounds hb)
            {
                LongX = hb.size.x >= hb.size.z;
                Len = LongX ? hb.size.x : hb.size.z;
                Span = LongX ? hb.size.z : hb.size.x;
                Tan = Mathf.Tan(Pitch * Mathf.Deg2Rad);
                Half = Span * 0.5f;
                Rise = Tan * Half;
                SlopeLen = (Half + Over) / Mathf.Cos(Pitch * Mathf.Deg2Rad);
                Nx = Mathf.Max(1, Mathf.RoundToInt((Len + Over * 2f) / 2.2f));
                TileX = (Len + Over * 2f) / Nx;
            }
        }

        public static void Build(Transform incident, Bounds hb)
        {
            var roof = SceneKit.Group("Roof", incident);
            var g = new Geometry(hb);
            roof.SetPositionAndRotation(new Vector3(hb.center.x, hb.max.y, hb.center.z), Quaternion.Euler(0f, g.LongX ? 0f : 90f, 0f));
            var tiles = MaterialKit.Mat("M_RoofTiles", new Color(0.62f, 0.22f, 0.16f));
            Tiles(roof, g, tiles);
            Gables(roof, g, MaterialKit.Mat("M_Wall_House", new Color(0.78f, 0.74f, 0.66f)));
            Ridge(roof, g, tiles);
            SceneKit.TryPlace(TownBuilder.Pandazole + "Prop_Chimney_02.prefab", Vector3.zero, 0f, roof).transform.localPosition = new Vector3(-g.Len * 0.25f, g.Rise * 0.5f, g.Half * 0.45f);
        }

        static void Tiles(Transform roof, Geometry g, Material mat)
        {
            for (int side = -1; side <= 1; side += 2)
                for (int ix = 0; ix < g.Nx; ix++)
                    for (int s = 0; s < Rows; s++)
                        Tile(roof, g, mat, side, ix, s);
        }

        static void Tile(Transform roof, Geometry g, Material mat, int side, int ix, int s)
        {
            float d = (g.Half + Over) * (s + 0.5f) / Rows;
            var t = SceneKit.Box($"RoofTile_{(side < 0 ? "A" : "B")}{ix}_{s}", Vector3.zero, new Vector3(g.TileX + 0.02f, Thick, g.SlopeLen / Rows + 0.03f), mat, roof);
            t.transform.localPosition = new Vector3(-g.Len * 0.5f - Over + g.TileX * (ix + 0.5f), g.Rise - g.Tan * d + Thick * 0.5f, side * d);
            t.transform.localRotation = Quaternion.Euler(side * Pitch, 0f, 0f);
            t.isStatic = false;
            ThermalSetup.AddBody(t, ThermalSetup.Roof, 20f);
        }

        static void Gables(Transform roof, Geometry g, Material mat)
        {
            var tri = GableMesh(g.Span, g.Rise, 0.2f);
            foreach (float gx in new[] { -g.Len * 0.5f, g.Len * 0.5f }) Gable(roof, tri, mat, gx);
        }

        static void Gable(Transform roof, Mesh tri, Material mat, float x)
        {
            var gable = new GameObject("Gable");
            gable.transform.SetParent(roof, false);
            gable.transform.localPosition = new Vector3(x, 0f, 0f);
            gable.AddComponent<MeshFilter>().sharedMesh = tri;
            gable.AddComponent<MeshRenderer>().sharedMaterial = mat;
            gable.AddComponent<MeshCollider>().sharedMesh = tri;
        }

        static void Ridge(Transform roof, Geometry g, Material mat)
        {
            var ridge = SceneKit.Box("Ridge", Vector3.zero, new Vector3(g.Len + Over * 2f, 0.18f, 0.32f), mat, roof);
            ridge.transform.localPosition = new Vector3(0f, g.Rise + 0.12f, 0f);
            ridge.transform.localRotation = Quaternion.identity;
        }

        static Mesh GableMesh(float span, float rise, float depth)
        {
            if (AssetDatabase.LoadAssetAtPath<Mesh>(GablePath)) AssetDatabase.DeleteAsset(GablePath);
            var m = new Mesh { name = "Gable", vertices = GableVertices(span * 0.5f, rise, depth * 0.5f) };
            m.triangles = new[] { 0, 2, 1, 3, 4, 5, 0, 1, 4, 0, 4, 3, 1, 2, 5, 1, 5, 4, 2, 0, 3, 2, 3, 5 };
            m.RecalculateNormals();
            m.RecalculateBounds();
            AssetDatabase.CreateAsset(m, GablePath);
            return m;
        }

        static Vector3[] GableVertices(float h, float rise, float x) => new[]
        {
            new Vector3(-x, 0, -h), new Vector3(-x, 0, h), new Vector3(-x, rise, 0),
            new Vector3(x, 0, -h), new Vector3(x, 0, h), new Vector3(x, rise, 0),
        };
    }
}
