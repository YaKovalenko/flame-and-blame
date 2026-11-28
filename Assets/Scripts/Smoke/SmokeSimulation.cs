using System.Collections.Generic;
using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Smoke
{
    [DefaultExecutionOrder(-40)]
    public class SmokeSimulation : MonoBehaviour
    {
        [SerializeField] float tickInterval = 0.14f;

        [Header("Optics (per density unit per metre)")]
        public float smokeVisible = 0.9f;
        public float smokeInfrared = 0.025f;
        public float steamVisible = 1.2f;
        public float steamInfrared = 0.45f;
        public float smokeGasTemperature = 45f;

        [Header("Steam")]
        public float steamPerEvent = 0.5f;

        float _acc;

        public static SmokeSimulation Active { get; private set; }
        public static IReadOnlyList<SmokeRoom> Rooms => SmokeRegistry.Rooms;
        public static IReadOnlyList<SmokeOpening> Openings => SmokeRegistry.Openings;
        public static IReadOnlyList<SmokeEmitter> Emitters => SmokeRegistry.Emitters;

        public static void Register(SmokeRoom r) => SmokeRegistry.Add(SmokeRegistry.Rooms, r);
        public static void Unregister(SmokeRoom r) => SmokeRegistry.Rooms.Remove(r);
        public static void Register(SmokeOpening o) => SmokeRegistry.Add(SmokeRegistry.Openings, o);
        public static void Unregister(SmokeOpening o) => SmokeRegistry.Openings.Remove(o);
        public static void Register(SmokeEmitter e) => SmokeRegistry.Add(SmokeRegistry.Emitters, e);
        public static void Unregister(SmokeEmitter e) => SmokeRegistry.Emitters.Remove(e);
        public static void Register(SmokeFan f) => SmokeRegistry.Add(SmokeRegistry.Fans, f);
        public static void Unregister(SmokeFan f) => SmokeRegistry.Fans.Remove(f);

        void OnEnable()
        {
            Active = this;
            HeatEvents.SteamEmitted += OnSteam;
        }

        void OnDisable()
        {
            HeatEvents.SteamEmitted -= OnSteam;
            if (Active == this) Active = null;
            SmokeShaderGlobals.Clear();
        }

        void Update()
        {
            _acc += Time.deltaTime;
            if (_acc >= tickInterval) Tick();
            SmokeShaderGlobals.Push(this);
        }

        void Tick()
        {
            float dt = Mathf.Min(_acc, 0.5f);
            _acc = 0f;
            SmokeStep.Run(dt);
        }

        void OnSteam(Vector3 point, float strength)
        {
            var room = RoomAt(point);
            if (room) room.steam = Mathf.Min(3f, room.steam + strength * steamPerEvent / room.Volume * 10f);
        }

        public static SmokeRoom RoomAt(Vector3 p)
        {
            foreach (var r in SmokeRegistry.Rooms) if (r && r.Contains(p)) return r;
            return null;
        }

        public static void Integrate(Vector3 a, Vector3 b, out float smoke, out float steam) => SmokeOptics.Integrate(a, b, out smoke, out steam);

        public static float Transmittance(Vector3 a, Vector3 b, bool infrared) => SmokeOptics.Transmittance(Active, a, b, infrared);

        public void ClearAll()
        {
            foreach (var r in SmokeRegistry.Rooms) { r.smoke = 0f; r.steam = 0f; }
        }
    }
}
