using UnityEngine;

namespace FlameAndBlame.Smoke
{
    static class SmokeExchange
    {
        public static float Get(SmokeRoom r, bool steam) => r ? (steam ? r.steam : r.smoke) : 0f;

        public static void Set(SmokeRoom r, bool steam, float c)
        {
            if (!r) return;
            c = Mathf.Max(0f, c);
            if (steam) r.steam = c;
            else r.smoke = c;
        }

        public static void Add(SmokeRoom r, bool steam, float mass) { if (r) Set(r, steam, Get(r, steam) + mass / r.Volume); }

        public static float Run(SmokeOpening o, float open, float dt, bool steam)
        {
            SmokeRoom a = o.roomA, b = o.roomB;
            float cA = Get(a, steam), cB = Get(b, steam);
            float exch = o.flowCoefficient * o.area * open / (1f + Mathf.Abs(o.ForcedFlow) * open);
            float moved = Limit(a, b, cA, cB, exch * (cA - cB) * dt);
            Set(a, steam, (cA * a.Volume - moved) / a.Volume);
            if (b) Set(b, steam, (cB * b.Volume + moved) / b.Volume);
            return moved;
        }

        static float Limit(SmokeRoom a, SmokeRoom b, float cA, float cB, float moved)
        {
            float mA = cA * a.Volume, mB = b ? cB * b.Volume : 0f;
            float eq = b ? (mA + mB) / (a.Volume + b.Volume) : 0f;
            float maxAtoB = Mathf.Max(0f, mA - eq * a.Volume);
            float maxBtoA = b ? Mathf.Max(0f, mB - eq * b.Volume) : 0f;
            return Mathf.Clamp(moved, -maxBtoA, maxAtoB);
        }
    }
}
