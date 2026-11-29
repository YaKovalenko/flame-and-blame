using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class ThermalStationGuide : MonoBehaviour
    {
        [System.Serializable]
        public class Station
        {
            public Transform anchor;
            public string title, key, text;
            public float radius = 3.5f;
            [HideInInspector] public bool visited;

            public GuideStep Step => new GuideStep(title, key, text);
        }

        static readonly GuideStep Explore = new GuideStep("EXPLORE THE HOUSE", "RMB", "Go inside. Each orange number is a test spot – stand next to it and the hint appears here. Any order, as long as you like.");
        static readonly GuideStep Complete = new GuideStep("TUTORIAL COMPLETE", "", "Now go into the house and try everything. Hints appear in the top-left corner.");

        [SerializeField] Transform player;
        [SerializeField] Station[] stations;
        [SerializeField] string intro = "Press C to take out the thermal camera, hold RMB to look through it. " +
                                        "Walk into the burning house: numbered spots show what the camera can (and can't) do.";

        ThermalTutorial _tutorial;

        void OnEnable() { MissionGuide.Push(Step); MissionGuide.ShowIdeas = false; }
        void OnDisable() { MissionGuide.HideCard = false; MissionGuide.Pop(Step); }

        void Start() => _tutorial = new ThermalTutorial(player ? player.GetComponent<ThermalCameraController>() : null);

        GuideStep? Step()
        {
            if (_tutorial == null) return null;
            _tutorial.Advance();
            if (_tutorial.Running) { MissionGuide.StepLabel = ""; return _tutorial.Current; }
            var near = Nearest(out float dist);
            if (near != null && dist <= near.radius) { near.visited = true; MissionGuide.StepLabel = "THERMAL CAMERA"; return near.Step; }
            MissionGuide.StepLabel = Time.time - _tutorial.DoneAt < 6f ? "TUTORIAL COMPLETE" : "THERMAL CAMERA";
            return Explore;
        }

        Station Nearest(out float dist)
        {
            Station best = null;
            dist = float.MaxValue;
            if (!player || stations == null) return null;
            foreach (var s in stations)
            {
                float d = s.anchor ? Vector3.ProjectOnPlane(s.anchor.position - player.position, Vector3.up).magnitude : float.MaxValue;
                if (d < dist) { dist = d; best = s; }
            }
            return best;
        }

        void OnGUI()
        {
            if (_tutorial == null) return;
            int total = ThermalTutorial.Steps.Length;
            MissionGuide.HideCard = _tutorial.Running;
            float since = Time.time - _tutorial.DoneAt;
            if (_tutorial.Running) TutorialPanel.Draw(_tutorial.Current, _tutorial.Index, total, 1f);
            else if (_tutorial.DoneAt > 0f && since < 3f) TutorialPanel.Draw(Complete, total, total, Mathf.Clamp01((3f - since) / 0.5f));
        }

        public void Configure(Transform p, Station[] s) { player = p; stations = s; }
    }
}
