using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class ThermalLabGuide : MonoBehaviour
    {
        [System.Serializable]
        public struct Zone { public string title, key, text; public float xMin, xMax; }

        static readonly GuideStep Intro = new GuideStep("THERMAL LAB", "C", "Take out the thermal camera, then walk through the zones (any order).");

        [SerializeField] Transform player;
        [SerializeField] Zone[] zones;
        [SerializeField] RescueZone rescue;

        void OnEnable() => MissionGuide.Push(Step);
        void OnDisable() => MissionGuide.Pop(Step);

        GuideStep? Step()
        {
            int i = player ? CurrentZone(player.position.x) : -1;
            if (i >= 0) MissionGuide.StepLabel = $"ZONE {(char)('A' + i)}";
            var step = i >= 0 ? new GuideStep(zones[i].title, zones[i].key, zones[i].text) : Intro;
            return rescue && rescue.Completed ? new GuideStep(step.Title, step.Key, step.Text + "   ✓ Civilian rescued.") : step;
        }

        int CurrentZone(float x)
        {
            for (int i = 0; i < zones.Length; i++)
                if (x >= zones[i].xMin && x < zones[i].xMax) return i;
            return -1;
        }

        public void Configure(Transform p, Zone[] z, RescueZone r) { player = p; zones = z; rescue = r; }
    }
}
