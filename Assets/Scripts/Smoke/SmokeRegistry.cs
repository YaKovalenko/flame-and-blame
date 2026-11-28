using System.Collections.Generic;

namespace FlameAndBlame.Smoke
{
    static class SmokeRegistry
    {
        public static readonly List<SmokeRoom> Rooms = new List<SmokeRoom>();
        public static readonly List<SmokeOpening> Openings = new List<SmokeOpening>();
        public static readonly List<SmokeEmitter> Emitters = new List<SmokeEmitter>();
        public static readonly List<SmokeFan> Fans = new List<SmokeFan>();

        public static void Add<T>(List<T> list, T item)
        {
            if (!list.Contains(item)) list.Add(item);
        }

        public static IEnumerable<SmokeOpening> OpeningsOf(SmokeRoom r, SmokeOpening except)
        {
            foreach (var o in Openings)
                if (o != except && (o.roomA == r || o.roomB == r)) yield return o;
        }

        public static float OtherOpenArea(SmokeRoom r, SmokeOpening except)
        {
            float a = 0f;
            foreach (var o in OpeningsOf(r, except)) a += o.area * o.OpenFraction;
            return a;
        }

        public static SmokeRoom Across(SmokeOpening o, SmokeRoom from) => o.roomA == from ? o.roomB : o.roomA;
    }
}
