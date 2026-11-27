using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// Optional, location-based hints for the Thermal Lab: shows what the zone you are standing in demonstrates.
    /// Never forces an order, never marks targets. Drives the shared MissionGuide card.
    /// </summary>
    public class ThermalLabGuide : MonoBehaviour
    {
        [System.Serializable]
        public struct Zone { public string title, key, text; public float xMin, xMax; }

        [SerializeField] Transform player;
        [SerializeField] Zone[] zones;
        [SerializeField] RescueZone rescue;

        void OnEnable() => MissionGuide.Override = Step;
        void OnDisable() { if (MissionGuide.Override == (MissionGuide.StepProvider)Step) MissionGuide.Override = null; }

        bool Step(out string title, out string key, out string text, out Vector3? arrow, out string arrowLabel)
        {
            arrow = null; arrowLabel = null;
            title = "THERMAL LAB"; key = "C"; text = "Take out the thermal camera, then walk through the zones (any order).";
            if (!player) return true;
            float x = player.position.x;
            for (int i = 0; i < zones.Length; i++)
                if (x >= zones[i].xMin && x < zones[i].xMax)
                {
                    MissionGuide.StepLabel = $"ZONE {(char)('A' + i)}";
                    title = zones[i].title; key = zones[i].key; text = zones[i].text;
                    break;
                }
            if (rescue && rescue.Completed) text += "   ✓ Civilian rescued.";
            return true;
        }

        public void Configure(Transform p, Zone[] z, RescueZone r) { player = p; zones = z; rescue = r; }
    }
}
