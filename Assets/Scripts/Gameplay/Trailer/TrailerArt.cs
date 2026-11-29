using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public static class TrailerArt
    {
        static Texture2D _glow, _stripes;
        static Vector4[] _embers;

        static Texture2D Glow => _glow ? _glow : _glow = MakeGlow();
        static Texture2D Stripes => _stripes ? _stripes : _stripes = MakeStripes();
        static Vector4[] Embers => _embers ??= MakeEmbers();

        public static void Fill(Rect r, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
        }

        public static void Backdrop(float w, float h, float a)
        {
            var old = GUI.color;
            Fill(new Rect(0, 0, w, h), new Color(0.03f, 0.01f, 0.005f, 1f));
            GUI.color = new Color(1, 1, 1, a * (0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 3f, 0.3f)));
            GUI.DrawTexture(new Rect(0, h * 0.35f, w, h * 0.65f), Glow);
            for (int i = 0; i < Embers.Length; i++) DrawEmber(Embers[i], i, w, h, a);
            GUI.color = old;
        }

        static void DrawEmber(Vector4 e, int i, float w, float h, float a)
        {
            float y = Mathf.Repeat(e.y - Time.time * e.z, 1f);
            float x = e.x + Mathf.Sin(Time.time * 1.3f + i) * 0.01f;
            float life = Mathf.SmoothStep(0f, 1f, y) * (0.5f + 0.5f * Mathf.Sin(Time.time * 9f + i * 1.7f));
            Fill(new Rect(x * w, y * h, e.w, e.w), new Color(1f, Mathf.Lerp(0.3f, 0.75f, life), 0.1f, a * life));
        }

        public static void Hazard(Rect r, float a)
        {
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, a);
            GUI.DrawTextureWithTexCoords(r, Stripes, new Rect(Time.time * 0.25f, 0f, r.width / r.height, 1f));
            GUI.color = old;
        }

        public static void FireText(Rect r, string text, GUIStyle style, float a)
        {
            var old = GUI.color;
            GUI.color = new Color(0.6f, 0.05f, 0f, 0.6f * a);
            for (int i = 0; i < 8; i++) GUI.Label(Offset(r, i * Mathf.PI / 4f), text, style);
            GUI.color = new Color(1f, 0.45f, 0.05f, a);
            GUI.Label(new Rect(r.x, r.y + 2f, r.width, r.height), text, style);
            float f = Mathf.PerlinNoise(Time.time * 6f, 1.7f);
            GUI.color = new Color(1f, Mathf.Lerp(0.8f, 0.95f, f), Mathf.Lerp(0.45f, 0.75f, f), a);
            GUI.Label(r, text, style);
            GUI.color = old;
        }

        static Rect Offset(Rect r, float angle) => new Rect(r.x + Mathf.Cos(angle) * 4f, r.y + Mathf.Sin(angle) * 4f - 2f, r.width, r.height);

        static Texture2D MakeGlow()
        {
            var t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int i = 0; i < 64; i++)
            {
                float k = Mathf.Pow(1f - i / 63f, 2.2f);
                t.SetPixel(0, i, new Color(Mathf.Lerp(0.6f, 1f, k), Mathf.Lerp(0.05f, 0.45f, k * k), 0.02f, k));
            }
            t.Apply();
            return t;
        }

        static Texture2D MakeStripes()
        {
            var t = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            for (int x = 0; x < 32; x++)
                for (int y = 0; y < 32; y++)
                    t.SetPixel(x, y, (x + y) / 16 % 2 == 0 ? new Color(1f, 0.78f, 0.05f) : new Color(0.06f, 0.05f, 0.04f));
            t.Apply();
            return t;
        }

        static Vector4[] MakeEmbers()
        {
            var rnd = new System.Random(7);
            var e = new Vector4[90];
            for (int i = 0; i < e.Length; i++)
                e[i] = new Vector4((float)rnd.NextDouble(), (float)rnd.NextDouble(), 0.05f + (float)rnd.NextDouble() * 0.12f, 2f + (float)rnd.NextDouble() * 4f);
            return e;
        }
    }
}
