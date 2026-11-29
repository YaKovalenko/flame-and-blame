using UnityEditor;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class MaterialKit
    {
        public const string Dir = "Assets/Materials/PassDemo/";

        public static Material Mat(string n, Color c, bool emissive = false)
        {
            var m = LoadOrCreate(n, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", c);
            if (emissive) Emit(m, c);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static Material Particle(string n, Color c)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(Dir + n + ".mat");
            if (existing) return existing;
            var m = LoadOrCreate(n, "Universal Render Pipeline/Particles/Unlit");
            m.SetColor("_BaseColor", c);
            return m;
        }

        public static Material Glass()
        {
            var m = Mat("M_Glass", new Color(0.7f, 0.85f, 0.95f, 0.25f));
            MakeTransparent(m);
            return m;
        }

        public static Material SoftParticle(string path)
        {
            var m = LoadOrCreateAt(path, "Universal Render Pipeline/Particles/Unlit");
            m.SetFloat("_Blend", 0f);
            MakeTransparent(m);
            var tex = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
        }

        static Material LoadOrCreate(string n, string shader) => LoadOrCreateAt(Dir + n + ".mat", shader);

        public static Material LoadOrCreateAt(string path, string shader)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m) return m;
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            m = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static void Emit(Material m, Color c)
        {
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            m.SetColor("_EmissionColor", c);
        }
    }
}
