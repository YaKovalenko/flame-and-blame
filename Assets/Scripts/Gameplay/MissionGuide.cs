using FlameAndBlame.Core;
using FlameAndBlame.Pass;
using FlameAndBlame.Thermal;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Gameplay
{
    public class MissionGuide : MonoBehaviour
    {
        public delegate GuideStep? StepProvider();

        public static StepProvider Override;
        public static string StepLabel = "";
        public static bool ShowIdeas = true;
        public static bool HideCard;

        [SerializeField] GameObject player;
        [SerializeField] RescueZone rescueZone;
        [SerializeField] Transform hoseArea;
        [SerializeField] Transform searchArea;
        [SerializeField] string missionTitle = "MISSION: BURNING TOWN";

        PassController _pass;
        HeldObjectHolder _holder;
        ThermalCameraController _tic;
        BuddyShakeInteraction _buddy;
        FireSource[] _fires;
        bool _usedAim, _controlsOpen;
        float _nextEval;
        int _fireOut;
        GuideStep _step = new GuideStep("", "", "");

        public static void Push(StepProvider p) => Override = p;
        public static void Pop(StepProvider p) { if (Override == p) Override = null; }

        void Start()
        {
            _pass = player.GetComponent<PassController>();
            _holder = player.GetComponent<HeldObjectHolder>();
            _tic = player.GetComponent<ThermalCameraController>();
            _buddy = player.GetComponent<BuddyShakeInteraction>();
            _fires = FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        void Update()
        {
            if (Keyboard.current?.hKey.wasPressedThisFrame == true) _controlsOpen = !_controlsOpen;
            if (Time.time < _nextEval) return;
            _nextEval = Time.time + 0.25f;
            if (_tic && _tic.Aiming) _usedAim = true;
            _fireOut = CountExtinguished();
            _step = Override?.Invoke() ?? Evaluate();
        }

        int CountExtinguished()
        {
            int n = 0;
            foreach (var f in _fires)
                if (f && !f.IsBurning && f.gameObject.activeInHierarchy) n++;
            return n;
        }

        Grabbable Held => _holder ? _holder.Held : null;
        string FireCount => $"Fires out: {_fireOut}/{_fires.Length}.";
        static GuideStep? When(bool condition, GuideStep step) => condition ? step : (GuideStep?)null;

        GuideStep Evaluate() => Complete() ?? Beeping() ?? ShakingBuddy() ?? Carrying() ?? GearUp() ?? LookForHeat() ?? Spraying() ?? GrabHose() ?? FindCivilian();

        GuideStep? Complete() => When(rescueZone && rescueZone.Completed, new GuideStep("MISSION COMPLETE", "", "The civilian is safe! Now go wild: prank your buddy with hot objects, ping heat for each other, dance off a PASS alarm."));
        GuideStep? Beeping() => When(_pass && _pass.IsActive, new GuideStep("YOUR PASS IS BEEPING!", "Q / E", "Shake left-right, alternate fast! Or a teammate can grab you (F) and shake you."));
        GuideStep? ShakingBuddy() => When(_buddy && _buddy.IsEngaged, new GuideStep("SHAKE YOUR BUDDY", "Q / E", "Alternate Q and E to shake them until their PASS stops. F to let go."));
        GuideStep? Carrying() => When(Held && Held.GetComponent<RescueTarget>(), new GuideStep("GET IT OUT!", "", "Carry it to the green RESCUE ZONE. (Sure that's a person? The thermal image can't tell…)", GuideStep.At(rescueZone), "RESCUE ZONE"));
        GuideStep? GearUp() => When(_tic && !_tic.Equipped, new GuideStep("GEAR UP", "C", "Take out your THERMAL CAMERA."));
        GuideStep? LookForHeat() => When(!_usedAim, new GuideStep("LOOK FOR HEAT", "RMB", "Raise the thermal camera. Hot = bright. It shows temperature, not who or what."));
        GuideStep? Spraying() => When(Held && Held.GetComponent<HoseNozzle>(), new GuideStep("PUT THE FIRES OUT", "LMB", $"Spray! {FireCount} Shaking (Q/E) sweeps the stream."));
        GuideStep? GrabHose() => When(_fireOut < _fires.Length / 2 && !Held, new GuideStep("GRAB THE HOSE", "F", $"The nozzle lies by the fire truck. {FireCount}", GuideStep.At(hoseArea), "HOSE"));
        GuideStep FindCivilian() => new GuideStep("FIND THE CIVILIAN", "RMB", "Someone is still inside the burning house. Scan with the thermal camera, then grab (F) and carry them out.", GuideStep.At(searchArea), "SEARCH AREA");

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) return;
            if (HideCard) return;
            bool alarm = _pass && _pass.IsActive;
            float bottom = MissionCard.Draw(string.IsNullOrEmpty(StepLabel) ? missionTitle : StepLabel, _step, alarm);
            if (ShowIdeas && rescueZone && rescueZone.Completed) MissionCard.DrawIdea(bottom + 8);
            if (_controlsOpen) MissionCard.DrawControls();
            HudStyle.DrawPrompt(alarm ? 96f : 40f);
            if (_step.Arrow.HasValue && !ViewState.ThermalAiming) HudStyle.EdgeArrow(Camera.main, _step.Arrow.Value, _step.ArrowLabel, HudStyle.Accent);
        }

        public void Configure(GameObject p, RescueZone zone, Transform hose, Transform search)
        {
            player = p; rescueZone = zone; hoseArea = hose; searchArea = search;
        }
    }
}
