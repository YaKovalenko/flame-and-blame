using UnityEngine;

namespace FlameAndBlame.Smoke
{
    static class SmokeOptics
    {
        public static void Integrate(Vector3 a, Vector3 b, out float smoke, out float steam)
        {
            smoke = steam = 0f;
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 1e-4f) return;
            var ray = new Ray(a, d / len);
            foreach (var r in SmokeRegistry.Rooms) Accumulate(r, ray, len, ref smoke, ref steam);
        }

        static void Accumulate(SmokeRoom r, Ray ray, float len, ref float smoke, ref float steam)
        {
            if (!Filled(r)) return;
            float inside = SegmentInBox(ray, len, r.Bounds);
            smoke += inside * r.smoke;
            steam += inside * r.steam;
        }

        static bool Filled(SmokeRoom r) => r && (r.smoke >= 0.001f || r.steam >= 0.001f);

        public static float Transmittance(SmokeSimulation s, Vector3 a, Vector3 b, bool infrared)
        {
            if (!s) return 1f;
            Integrate(a, b, out float sm, out float st);
            float tau = infrared ? sm * s.smokeInfrared + st * s.steamInfrared : sm * s.smokeVisible + st * s.steamVisible;
            return Mathf.Exp(-tau);
        }

        static float SegmentInBox(Ray ray, float len, Bounds box)
        {
            var back = new Ray(ray.GetPoint(len), -ray.direction);
            if (box.Contains(ray.origin)) return FromInside(back, len, box);
            if (!box.IntersectRay(ray, out float enter) || enter > len) return 0f;
            if (box.Contains(back.origin)) return len - enter;
            return box.IntersectRay(back, out float exitFromEnd) ? Mathf.Max(0f, len - exitFromEnd - enter) : 0f;
        }

        static float FromInside(Ray back, float len, Bounds box)
        {
            if (box.Contains(back.origin)) return len;
            return box.IntersectRay(back, out float dBack) ? Mathf.Max(0f, len - dBack) : len;
        }
    }
}
