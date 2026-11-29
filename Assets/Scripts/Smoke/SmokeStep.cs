using UnityEngine;

namespace FlameAndBlame.Smoke
{
    static class SmokeStep
    {
        public static void Run(float dt)
        {
            Emit(dt);
            ResetFlows();
            foreach (var o in SmokeRegistry.Openings) Diffuse(o, dt);
            foreach (var o in SmokeRegistry.Openings) SmokeForcedFlow.Apply(o, dt);
            foreach (var r in SmokeRegistry.Rooms) Decay(r, dt);
        }

        static void Emit(float dt)
        {
            foreach (var e in SmokeRegistry.Emitters)
            {
                float rate = e.CurrentRate;
                var room = rate > 0f ? SmokeSimulation.RoomAt(e.transform.position + Vector3.up * 0.5f) : null;
                if (room) room.smoke += rate * dt / room.Volume;
            }
        }

        static void ResetFlows()
        {
            foreach (var o in SmokeRegistry.Openings) o.ForcedFlow = 0f;
            foreach (var f in SmokeRegistry.Fans) f.ApplyToOpening();
            foreach (var r in SmokeRegistry.Rooms) r.Airflow = Vector3.zero;
        }

        static void Diffuse(SmokeOpening o, float dt)
        {
            if (!o.roomA) return;
            float open = o.OpenFraction;
            if (open <= 0.001f) { o.LastTransfer = 0f; return; }
            float moved = SmokeExchange.Run(o, open, dt, false);
            SmokeExchange.Run(o, open, dt, true);
            o.LastTransfer = moved / dt;
            AddAirflow(o, o.ForcedFlow + o.flowCoefficient * o.area * open * Mathf.Sign(moved) * 0.5f);
        }

        static void AddAirflow(SmokeOpening o, float flow)
        {
            o.roomA.Airflow += Flat(o.transform.position - o.roomA.transform.position) * flow;
            if (o.roomB) o.roomB.Airflow += Flat(o.roomB.transform.position - o.transform.position) * flow;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v.normalized; }

        static void Decay(SmokeRoom r, float dt)
        {
            r.smoke = Mathf.Max(0f, r.smoke * Mathf.Exp(-r.smokeLeak * dt));
            r.steam = Mathf.Max(0f, r.steam * Mathf.Exp(-r.steamDecay * dt));
        }
    }
}
