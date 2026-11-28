using FlameAndBlame.Pass;
using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// The "what now?" panel. Reads the real game state (thermal camera, held item, PASS, fires, rescue zone) and shows
    /// the most relevant next step with key hints, a checklist, an optional screen-edge arrow towards places
    /// (truck/hose, the burning house, the rescue zone – never towards the civilian), and rotating "try this" ideas
    /// that suggest open-ended, silly uses of the thermal camera and PASS.
    /// </summary>
    public class MissionGuide : MonoBehaviour
    {
        [SerializeField] GameObject player;
        [SerializeField] RescueZone rescueZone;
        [SerializeField] Transform hoseArea;
        [SerializeField] Transform searchArea;
        [SerializeField] string missionTitle = "MISSION: BURNING TOWN";

        static readonly string[] Ideas =
        {
            "Hold a hot canister in front of your buddy's thermal camera. Ghost or friend?",
            "Spray your teammate: their thermal glow fades. Hide-and-seek, firefighter edition.",
            "Drop a THERMAL PING (MMB while aiming) so your buddy knows where the heat is… or isn't.",
            "Stand in front of glass with the TIC raised. Is someone trapped behind it? (It's you.)",
            "PASS beeping? Dance it off with Q/E – or let a friend shake you by the shoulders (F).",
            "Switch palettes (X). Black-hot makes everyone look like a ninja.",
            "A warm silhouette in the smoke is not always a person. Mannequins love radiators.",
            "Leave something hot by the exit as a thermal breadcrumb for the way back.",
            "Wheel = range. LOW (10–45°C) makes people pop, HIGH shows what's about to ignite.",
        };

        PassController _pass;
        HeldObjectHolder _holder;
        ThermalCameraController _tic;
        BuddyShakeInteraction _buddy;
        FireSource[] _fires;
        Camera _cam;
        bool _usedAim, _shookOnce;
        float _nextEval;
        string _step = "", _stepKey = "", _stepText = "";
        Vector3? _arrowTarget;
        string _arrowLabel;
        int _fireTotal, _fireOut;
        bool _collapsed;

        void Start()
        {
            _pass = player.GetComponent<PassController>();
            _holder = player.GetComponent<HeldObjectHolder>();
            _tic = player.GetComponent<ThermalCameraController>();
            _buddy = player.GetComponent<BuddyShakeInteraction>();
            _fires = FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _fireTotal = _fires.Length;
            if (_pass) _pass.Motor.Shaken += OnShake;
        }

        void OnDestroy() { if (_pass) _pass.Motor.Shaken -= OnShake; }
        void OnShake(in ShakeEvent e) { if (!e.External) _shookOnce = true; }

        void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current?.hKey.wasPressedThisFrame == true) _collapsed = !_collapsed;
            if (Time.time < _nextEval) return;
            _nextEval = Time.time + 0.25f;
            if (_tic && _tic.Aiming) _usedAim = true;
            _fireOut = 0;
            foreach (var f in _fires) if (f && !f.IsBurning && f.gameObject.activeInHierarchy) _fireOut++;
            Evaluate();
        }

        /// A director (scripted demo) can take over the step line and the arrow. Return false to fall back to the adaptive guide.
        public delegate bool StepProvider(out string title, out string key, out string text, out Vector3? arrow, out string arrowLabel);
        public static StepProvider Override;

        void Evaluate()
        {
            _arrowTarget = null;
            if (Override != null && Override(out var ot, out var ok, out var ox, out var oa, out var ol))
            {
                Set(ot, ok, ox);
                _arrowTarget = oa; _arrowLabel = ol;
                return;
            }
            var held = _holder ? _holder.Held : null;
            var heldTarget = held ? held.GetComponent<RescueTarget>() : null;

            if (rescueZone && rescueZone.Completed)
                Set("MISSION COMPLETE", "", "The civilian is safe! Now go wild: prank your buddy with hot objects, ping heat for each other, dance off a PASS alarm.");
            else if (_pass && _pass.IsActive)
                Set("YOUR PASS IS BEEPING!", "Q / E", "Shake left-right, alternate fast! Or a teammate can grab you (F) and shake you.");
            else if (_buddy && _buddy.IsEngaged)
                Set("SHAKE YOUR BUDDY", "Q / E", "Alternate Q and E to shake them until their PASS stops. F to let go.");
            else if (heldTarget)
            {
                Set("GET IT OUT!", "", "Carry it to the green RESCUE ZONE. (Sure that's a person? The thermal image can't tell…)");
                Arrow(rescueZone ? rescueZone.transform.position : (Vector3?)null, "RESCUE ZONE");
            }
            else if (_tic && !_tic.Equipped)
                Set("GEAR UP", "C", "Take out your THERMAL CAMERA.");
            else if (!_usedAim)
                Set("LOOK FOR HEAT", "RMB", "Raise the thermal camera. Hot = bright. It shows temperature, not who or what.");
            else if (held && held.GetComponent<HoseNozzle>())
                Set("PUT THE FIRES OUT", "LMB", $"Spray! Fires out: {_fireOut}/{_fireTotal}. Shaking (Q/E) sweeps the stream.");
            else if (_fireOut < _fireTotal / 2 && !held)
            {
                Set("GRAB THE HOSE", "F", $"The nozzle lies by the fire truck. Fires out: {_fireOut}/{_fireTotal}.");
                Arrow(hoseArea ? hoseArea.position : (Vector3?)null, "HOSE");
            }
            else
            {
                Set("FIND THE CIVILIAN", "RMB", "Someone is still inside the burning house. Scan with the thermal camera, then grab (F) and carry them out.");
                Arrow(searchArea ? searchArea.position : (Vector3?)null, "SEARCH AREA");
            }
        }

        void Set(string step, string key, string text) { _step = step; _stepKey = key; _stepText = text; }
        void Arrow(Vector3? target, string label) { _arrowTarget = target; _arrowLabel = label; }

        /// "STEP 3/7" set by a director; empty = no step counter.
        public static string StepLabel = "";
        /// Show the rotating "try this" ideas (free play only).
        public static bool ShowIdeas = true;
        /// Hides the objective card (and the rest of this HUD) – e.g. while a centred tutorial is on screen.
        public static bool HideCard;

        static readonly (string key, string what)[] AllControls =
        {
            ("WASD", "move"), ("Shift", "sprint"), ("Space", "jump"), ("F", "grab / drop / grab teammate"),
            ("LMB", "spray held hose / extinguisher"), ("G", "doors, windows, fan"), ("C", "thermal camera"),
            ("RMB", "raise thermal camera"), ("X", "palette"), ("Wheel", "temperature range"),
            ("MMB", "heat ping (while aiming)"), ("Q / E", "shake (alternate!)"), ("T", "trigger PASS (test)"),
            ("N", "skip demo step"), ("F1", "restart demo"),
        };

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) return;
            if (HideCard) return;

            // 1) one objective card, top-left
            bool alarm = _pass && _pass.IsActive;
            Color accent = alarm ? ((Time.time % 0.5f) < 0.25f ? HudStyle.Bad : HudStyle.Warn) : HudStyle.Accent;
            float x = 18, y = 18, w = 400;
            float textH = HudStyle.Small.CalcHeight(new GUIContent(_stepText), w - 28);
            float h = 58 + textH;
            HudStyle.Panel(new Rect(x, y, w, h), accent);
            string header = string.IsNullOrEmpty(StepLabel) ? missionTitle : StepLabel;
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, 0.6f);
            GUI.Label(new Rect(x + 16, y + 6, w - 90, 18), header, HudStyle.Small);
            GUI.Label(new Rect(x + w - 86, y + 6, 80, 18), "H  controls", HudStyle.Small);
            GUI.color = alarm ? accent : Color.white;
            float tx = x + 16;
            if (!string.IsNullOrEmpty(_stepKey)) tx += HudStyle.KeyHint(tx, y + 27, _stepKey, "") - 10;
            GUI.Label(new Rect(tx, y + 24, w - (tx - x) - 10, 26), "<b>" + _step + "</b>", HudStyle.Body);
            GUI.color = old;
            GUI.Label(new Rect(x + 16, y + 50, w - 28, textH + 4), _stepText, HudStyle.Small);

            // 2) free-play ideas (only when nothing else is asked of the player)
            if (ShowIdeas && rescueZone && rescueZone.Completed)
            {
                int i = Mathf.FloorToInt(Time.time / 9f) % Ideas.Length;
                float iy = y + h + 8;
                HudStyle.Panel(new Rect(x, iy, w, 40), HudStyle.Warn);
                GUI.Label(new Rect(x + 16, iy + 4, w - 28, 36), "<b>TRY:</b> " + Ideas[i], HudStyle.Small);
            }

            // 3) full controls, on demand
            if (_collapsed) DrawControls();

            // 4) the single context prompt (bottom centre) and the guidance arrow
            HudStyle.DrawPrompt(alarm ? 96f : 40f);
            if (_arrowTarget.HasValue && !Thermal.ThermalCameraController.LocalAiming)
            {
                if (!_cam) _cam = Camera.main;
                HudStyle.EdgeArrow(_cam, _arrowTarget.Value, _arrowLabel, HudStyle.Accent);
            }
        }

        static void DrawControls()
        {
            float w = 330, h = 24 + AllControls.Length * 22, x = (Screen.width - w) * 0.5f, y = (Screen.height - h) * 0.5f;
            HudStyle.Panel(new Rect(x, y, w, h));
            GUI.Label(new Rect(x + 16, y + 4, w, 20), "CONTROLS  (H to close)", HudStyle.Title);
            for (int i = 0; i < AllControls.Length; i++)
                HudStyle.KeyHint(x + 16, y + 26 + i * 22, AllControls[i].key, AllControls[i].what);
        }

        public void Configure(GameObject p, RescueZone zone, Transform hose, Transform search)
        {
            player = p; rescueZone = zone; hoseArea = hose; searchArea = search;
        }
    }
}
