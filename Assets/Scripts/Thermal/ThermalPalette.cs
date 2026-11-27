using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public enum ThermalPaletteType { WhiteHot, BlackHot, Ironbow, Rainbow }

    /// <summary>Temperature → colour lookup textures (256×1, generated once and shared).</summary>
    public static class ThermalPalette
    {
        static Texture2D[] _cache;

        public static Texture2D Get(ThermalPaletteType type)
        {
            if (_cache == null) _cache = new Texture2D[4];
            int i = (int)type;
            if (!_cache[i]) _cache[i] = Build(Gradient(type), type.ToString());
            return _cache[i];
        }

        public static string Label(ThermalPaletteType type)
        {
            switch (type)
            {
                case ThermalPaletteType.WhiteHot: return "WHITE HOT";
                case ThermalPaletteType.BlackHot: return "BLACK HOT";
                case ThermalPaletteType.Ironbow: return "IRONBOW";
                default: return "RAINBOW";
            }
        }

        static Gradient Gradient(ThermalPaletteType type)
        {
            var g = new Gradient { mode = GradientMode.Blend };
            var a = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) };
            switch (type)
            {
                case ThermalPaletteType.WhiteHot:
                    g.SetKeys(new[] { new GradientColorKey(new Color(0.02f, 0.02f, 0.02f), 0f), new GradientColorKey(Color.white, 1f) }, a);
                    break;
                case ThermalPaletteType.BlackHot:
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.02f, 0.02f, 0.02f), 1f) }, a);
                    break;
                case ThermalPaletteType.Ironbow:
                    g.SetKeys(new[]
                    {
                        new GradientColorKey(new Color(0.02f, 0f, 0.08f), 0f),
                        new GradientColorKey(new Color(0.35f, 0.02f, 0.55f), 0.25f),
                        new GradientColorKey(new Color(0.85f, 0.1f, 0.35f), 0.5f),
                        new GradientColorKey(new Color(1f, 0.55f, 0.05f), 0.72f),
                        new GradientColorKey(new Color(1f, 0.9f, 0.25f), 0.88f),
                        new GradientColorKey(Color.white, 1f),
                    }, a);
                    break;
                default:
                    g.SetKeys(new[]
                    {
                        new GradientColorKey(new Color(0f, 0f, 0.3f), 0f),
                        new GradientColorKey(new Color(0f, 0.5f, 1f), 0.25f),
                        new GradientColorKey(new Color(0f, 0.9f, 0.3f), 0.5f),
                        new GradientColorKey(new Color(1f, 0.9f, 0f), 0.75f),
                        new GradientColorKey(new Color(1f, 0.1f, 0f), 1f),
                    }, a);
                    break;
            }
            return g;
        }

        static Texture2D Build(Gradient g, string name)
        {
            var t = new Texture2D(256, 1, TextureFormat.RGBA32, false, false)
            {
                name = "ThermalPalette_" + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            for (int i = 0; i < 256; i++) t.SetPixel(i, 0, g.Evaluate(i / 255f));
            t.Apply(false, false); // stays CPU-readable: the scale bar samples it
            return t;
        }
    }
}
