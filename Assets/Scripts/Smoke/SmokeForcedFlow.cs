using UnityEngine;

namespace FlameAndBlame.Smoke
{
    static class SmokeForcedFlow
    {
        public static void Apply(SmokeOpening o, float dt)
        {
            if (Mathf.Abs(o.ForcedFlow) < 0.001f || !o.roomA) return;
            var src = o.ForcedFlow > 0f ? o.roomA : o.roomB;
            var dst = o.ForcedFlow > 0f ? o.roomB : o.roomA;
            float flow = Throughput(o, src, dst);
            if (flow <= 0.001f) return;
            Move(o, src, dst, flow * dt, false);
            Move(o, src, dst, flow * dt, true);
            o.LastTransfer += Mathf.Sign(o.ForcedFlow) * flow * SmokeExchange.Get(src, false);
        }

        static float Throughput(SmokeOpening o, SmokeRoom src, SmokeRoom dst)
        {
            float f = Mathf.Abs(o.ForcedFlow) * o.OpenFraction;
            if (src) f *= Mathf.Clamp01(SmokeRegistry.OtherOpenArea(src, o) / 1.5f);
            if (dst) f *= Mathf.Clamp01(SmokeRegistry.OtherOpenArea(dst, o) / 1.5f);
            return f;
        }

        static void Move(SmokeOpening through, SmokeRoom src, SmokeRoom dst, float vol, bool steam)
        {
            if (dst) PushOut(through, dst, vol, steam);
            if (src) Pull(through, src, dst, vol, steam);
        }

        static void PushOut(SmokeOpening through, SmokeRoom dst, float vol, bool steam)
        {
            float c = SmokeExchange.Get(dst, steam);
            float mass = Mathf.Min(vol * c, c * dst.Volume * 0.5f);
            float total = SmokeRegistry.OtherOpenArea(dst, through);
            if (total <= 0f) return;
            foreach (var o in SmokeRegistry.OpeningsOf(dst, through))
                SmokeExchange.Add(SmokeRegistry.Across(o, dst), steam, mass * o.area * o.OpenFraction / total);
            SmokeExchange.Set(dst, steam, c - mass / dst.Volume);
        }

        static void Pull(SmokeOpening through, SmokeRoom src, SmokeRoom dst, float vol, bool steam)
        {
            float c = SmokeExchange.Get(src, steam);
            float moved = Mathf.Min(vol * c, c * src.Volume * 0.5f);
            SmokeExchange.Set(src, steam, c - moved / src.Volume);
            SmokeExchange.Add(dst, steam, moved);
            float total = SmokeRegistry.OtherOpenArea(src, through);
            if (total <= 0f) return;
            foreach (var o in SmokeRegistry.OpeningsOf(src, through)) Refill(o, src, vol * o.area * o.OpenFraction / total, steam);
        }

        static void Refill(SmokeOpening o, SmokeRoom src, float vol, bool steam)
        {
            var other = SmokeRegistry.Across(o, src);
            if (vol <= 0f || !other) return;
            float c = SmokeExchange.Get(other, steam);
            float take = Mathf.Min(vol * c, c * other.Volume * 0.5f);
            SmokeExchange.Add(other, steam, -take);
            SmokeExchange.Add(src, steam, take);
        }
    }
}
