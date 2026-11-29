using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public enum ThermalPaletteType { WhiteHot, BlackHot, Ironbow, Rainbow }

    public static class ThermalPalette
    {
        const int Size = 256;

        static readonly Color Black = new Color(0.02f, 0.02f, 0.02f);

        static readonly Dictionary<ThermalPaletteType, (Color c, float t)[]> Keys = new Dictionary<ThermalPaletteType, (Color, float)[]>
        {
            { ThermalPaletteType.WhiteHot, new[] { (Black, 0f), (Color.white, 1f) } },
            { ThermalPaletteType.BlackHot, new[] { (Color.white, 0f), (Black, 1f) } },
            { ThermalPaletteType.Ironbow, new[] { (new Color(0.02f, 0f, 0.08f), 0f), (new Color(0.35f, 0.02f, 0.55f), 0.25f), (new Color(0.85f, 0.1f, 0.35f), 0.5f), (new Color(1f, 0.55f, 0.05f), 0.72f), (new Color(1f, 0.9f, 0.25f), 0.88f), (Color.white, 1f) } },
            { ThermalPaletteType.Rainbow, new[] { (new Color(0f, 0f, 0.3f), 0f), (new Color(0f, 0.5f, 1f), 0.25f), (new Color(0f, 0.9f, 0.3f), 0.5f), (new Color(1f, 0.9f, 0f), 0.75f), (new Color(1f, 0.1f, 0f), 1f) } },
        };

        static readonly Dictionary<ThermalPaletteType, Texture2D> Cache = new Dictionary<ThermalPaletteType, Texture2D>();

        public static Texture2D Get(ThermalPaletteType type)
        {
            if (!Cache.TryGetValue(type, out var t) || !t) Cache[type] = t = Build(type);
            return t;
        }

        public static string Label(ThermalPaletteType type) => type == ThermalPaletteType.WhiteHot ? "WHITE HOT"
            : type == ThermalPaletteType.BlackHot ? "BLACK HOT" : type.ToString().ToUpperInvariant();

        static Gradient GradientFor(ThermalPaletteType type)
        {
            var g = new Gradient { mode = GradientMode.Blend };
            var alpha = new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) };
            g.SetKeys(Keys[type].Select(k => new GradientColorKey(k.c, k.t)).ToArray(), alpha);
            return g;
        }

        static Texture2D Build(ThermalPaletteType type)
        {
            var g = GradientFor(type);
            var t = new Texture2D(Size, 1, TextureFormat.RGBA32, false, false) { name = "ThermalPalette_" + type, hideFlags = HideFlags.DontSave };
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            for (int i = 0; i < Size; i++) t.SetPixel(i, 0, g.Evaluate(i / (Size - 1f)));
            t.Apply(false, false);
            return t;
        }
    }
}
