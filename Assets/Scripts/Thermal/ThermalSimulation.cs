using System.Collections.Generic;
using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Thermal
{
    [DefaultExecutionOrder(-50)]
    public class ThermalSimulation : MonoBehaviour
    {
        [SerializeField] float ambientTemperature = 20f;
        [SerializeField] float interval = 0.1f;
        [SerializeField] Material steamMaterial;

        static readonly List<ThermalBody> BodyList = new List<ThermalBody>();
        static readonly List<ThermalEmitter> EmitterList = new List<ThermalEmitter>();
        static ThermalSimulation _active;

        float _acc;
        SteamEffect _steam;

        public static float Ambient { get; private set; } = 20f;
        public static IReadOnlyList<ThermalBody> Bodies => BodyList;
        public static IReadOnlyList<ThermalEmitter> Emitters => EmitterList;

        public static void Register(ThermalBody b) { if (!BodyList.Contains(b)) BodyList.Add(b); }
        public static void Unregister(ThermalBody b) => BodyList.Remove(b);
        public static void Register(ThermalEmitter e) { if (!EmitterList.Contains(e)) EmitterList.Add(e); }
        public static void Unregister(ThermalEmitter e) => EmitterList.Remove(e);

        void OnEnable()
        {
            _active = this;
            Ambient = ambientTemperature;
        }

        void OnDisable() { if (_active == this) _active = null; }

        void Update()
        {
            Ambient = ambientTemperature;
            _acc += Time.deltaTime;
            if (_acc >= interval) Tick();
        }

        void Tick()
        {
            float dt = Mathf.Min(_acc, 0.5f);
            _acc = 0f;
            foreach (var e in EmitterList) e.Emit(dt);
            for (int i = BodyList.Count - 1; i >= 0; i--) BodyList[i].Step(dt, Ambient);
        }

        public static void EmitSteam(Vector3 point, float strength)
        {
            HeatEvents.EmitSteam(point, strength);
            if (_active) _active.Steam.Emit(point, strength);
        }

        SteamEffect Steam => _steam ?? (_steam = new SteamEffect(transform, steamMaterial));

        public void Configure(Material steam) => steamMaterial = steam;
    }
}
