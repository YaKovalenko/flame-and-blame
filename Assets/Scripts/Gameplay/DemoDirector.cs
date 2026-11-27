using FlameAndBlame.Pass;
using FlameAndBlame.Thermal;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// ~5 minute guided demo for recording. Each stage shows a title card, then hands the step line + arrow to the
    /// MissionGuide and waits for a REAL game event (camera raised, buddy's PASS reset, fires out, someone carried out…).
    /// Nothing is faked: the director only tells the player what to try and, at the PASS stages, uses the public
    /// PassController.TriggerAlarm() as the "configured event". N = skip stage (for recording), F1 = restart demo.
    /// </summary>
    public class DemoDirector : MonoBehaviour
    {
        [SerializeField] GameObject player;
        [SerializeField] PassController buddy;
        [SerializeField] RescueZone rescueZone;
        [SerializeField] Transform roofSpot;
        [SerializeField] Transform hose;
        [SerializeField] Transform searchArea;
        [SerializeField] float titleSeconds = 3.2f;

        enum Stage { Intro, Thermal, RoofHeat, BuddyPass, Hose, Search, Rescue, PassDance, Finale }

        static readonly string[] Titles =
        {
            "FLAME & BLAME",
            "1 · THE THERMAL CAMERA",
            "2 · FIRE BEHIND WALLS",
            "3 · PASS SHAKE",
            "4 · FIGHT THE FIRE",
            "5 · SEARCH IN THE SMOKE",
            "6 · GET THEM OUT",
            "7 · PASS DANCE-OFF",
            "DEMO COMPLETE",
        };

        static readonly string[] Subtitles =
        {
            "A thermal-camera & PASS SHAKE prototype",
            "It shows HEAT – not who or what.",
            "You can't see through walls… but heat gets through them.",
            "Your buddy stopped moving – his PASS alarm is screaming.",
            "The AI buddy fights fire too. Same tools, same rules.",
            "Warm silhouettes. Smoke. One of them is a real person.",
            "Carry them to the green rescue zone. Hope it's a human.",
            "Now it's your turn to beep. Dance it off!",
            "Everything you saw runs on the same shared systems.",
        };

        Stage _stage;
        float _stageStart, _titleUntil;
        PassController _pass;
        HeldObjectHolder _holder;
        ThermalCameraController _tic;
        BuddyShakeInteraction _buddyShake;
        FireSource[] _fires;
        float _aimAtRoof;
        int _startFiresOut;
        // stats
        float _demoStart;
        int _shakes, _wrongRescues, _wrongAtEnter;
        bool _civilianSaved;
        GUIStyle _titleStyle, _subStyle;

        void Start()
        {
            _pass = player.GetComponent<PassController>();
            _holder = player.GetComponent<HeldObjectHolder>();
            _tic = player.GetComponent<ThermalCameraController>();
            _buddyShake = player.GetComponent<BuddyShakeInteraction>();
            _fires = FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            _pass.Motor.Shaken += OnShake;
            if (rescueZone) rescueZone.Delivered += OnDelivered;
            MissionGuide.Override = Step;
            _demoStart = Time.time;
            Enter(Stage.Intro);
        }

        void OnDestroy()
        {
            if (_pass) _pass.Motor.Shaken -= OnShake;
            if (rescueZone) rescueZone.Delivered -= OnDelivered;
            if (MissionGuide.Override == (MissionGuide.StepProvider)Step) MissionGuide.Override = null;
        }

        void OnShake(in ShakeEvent e) { if (!e.External) _shakes++; }

        void OnDelivered(RescueTarget t)
        {
            if (t.kind == RescueTarget.Kind.Civilian) _civilianSaved = true; else _wrongRescues++;
        }

        int FiresOut()
        {
            int n = 0;
            foreach (var f in _fires) if (f && !f.IsBurning) n++;
            return n;
        }

        void Enter(Stage s)
        {
            _stage = s;
            _stageStart = Time.time;
            _titleUntil = Time.time + titleSeconds;
            _aimAtRoof = 0f;
            _wrongAtEnter = _wrongRescues;
            Debug.Log($"[Demo] stage {s}");
            MissionGuide.StepLabel = s == Stage.Intro || s == Stage.Finale ? "DEMO" : $"STEP {(int)s} / 7";
            MissionGuide.ShowIdeas = s == Stage.Finale;
            switch (s)
            {
                case Stage.BuddyPass: if (buddy && !buddy.IsActive) buddy.TriggerAlarm(); break;
                case Stage.Hose: _startFiresOut = FiresOut(); break;
                case Stage.PassDance: if (!_pass.IsActive) _pass.TriggerAlarm(); break;
            }
        }

        void Next() { if (_stage < Stage.Finale) Enter(_stage + 1); }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.nKey.wasPressedThisFrame) Next();
            if (kb != null && kb.f1Key.wasPressedThisFrame)
                UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex);

            if (Time.time < _titleUntil) return; // let the title card breathe
            float t = Time.time - _stageStart;
            switch (_stage)
            {
                case Stage.Intro:
                    if (t > titleSeconds + 1.5f) Next();
                    break;
                case Stage.Thermal:
                    if (_tic && _tic.Equipped && _tic.Aiming && t > titleSeconds + 4f) Next();
                    break;
                case Stage.RoofHeat:
                    if (_tic && _tic.Aiming && roofSpot)
                    {
                        Vector3 to = roofSpot.position - _tic.Sensor.Position;
                        if (Vector3.Angle(_tic.Sensor.Rotation * Vector3.forward, to) < 18f) _aimAtRoof += Time.deltaTime;
                    }
                    if (_aimAtRoof > 2.5f) Next();
                    break;
                case Stage.BuddyPass:
                    if (buddy && !buddy.IsActive && t > titleSeconds + 1f) Next();
                    break;
                case Stage.Hose:
                    if (FiresOut() - _startFiresOut >= 2) Next();
                    break;
                case Stage.Search:
                    if (_civilianSaved) Enter(Stage.PassDance); // dragged/pushed out somehow – still counts
                    else if (_holder.Held && _holder.Held.GetComponent<RescueTarget>()) Next();
                    break;
                case Stage.Rescue:
                    if (_civilianSaved) Next();
                    else if (_wrongRescues > _wrongAtEnter) Enter(Stage.Search); // it was the mannequin (or the teddy)…
                    break;
                case Stage.PassDance:
                    if (!_pass.IsActive && t > titleSeconds + 1f) Next();
                    break;
            }
        }

        bool Step(out string title, out string key, out string text, out Vector3? arrow, out string arrowLabel)
        {
            arrow = null; arrowLabel = null; key = ""; title = ""; text = "";
            switch (_stage)
            {
                case Stage.Intro:
                    title = "WELCOME, FIREFIGHTER"; text = "Grab your gear – the town is burning."; break;
                case Stage.Thermal:
                    if (_tic && !_tic.Equipped) { title = "TAKE OUT THE THERMAL CAMERA"; key = "C"; text = "Your most important tool today."; }
                    else { title = "RAISE IT"; key = "RMB"; text = "Bright = hot. Look at people, fires, the street. X = palette, wheel = range."; }
                    break;
                case Stage.RoofHeat:
                    title = "LOOK AT THE ROOF"; key = "RMB";
                    text = "Hot spots on the roof = fire right below. That's how you find hidden fires.";
                    arrow = roofSpot ? roofSpot.position : (Vector3?)null; arrowLabel = "ROOF";
                    break;
                case Stage.BuddyPass:
                    if (_buddyShake && _buddyShake.IsEngaged) { title = "SHAKE HIM!"; key = "Q / E"; text = "Alternate fast until his alarm stops."; }
                    else { title = "GRAB YOUR BUDDY"; key = "F"; text = "Walk up to the beeping firefighter and grab him by the shoulders."; }
                    arrow = buddy ? buddy.transform.position + Vector3.up * 1.2f : (Vector3?)null; arrowLabel = "BUDDY";
                    break;
                case Stage.Hose:
                    bool hasHose = _holder.Held && _holder.Held.GetComponent<HoseNozzle>();
                    if (!hasHose) { title = "GRAB A HOSE OR EXTINGUISHER"; key = "F"; text = "Then hold LMB to spray. Your AI buddy is already on it."; arrow = hose ? hose.position : (Vector3?)null; arrowLabel = "HOSE"; }
                    else { title = "PUT FIRES OUT"; key = "LMB"; text = $"Extinguished: {FiresOut() - _startFiresOut}/2. Try shaking (Q/E) while spraying…"; }
                    break;
                case Stage.Search:
                    title = "FIND THE PERSON"; key = "RMB";
                    text = _wrongRescues > 0 ? "That was NOT a person. Look again – people breathe and move." : "Use the thermal camera in the smoke. Grab what you think is a person (F).";
                    arrow = searchArea ? searchArea.position : (Vector3?)null; arrowLabel = "HOUSE";
                    break;
                case Stage.Rescue:
                    title = "CARRY THEM OUT"; text = "To the green rescue zone!";
                    arrow = rescueZone ? rescueZone.transform.position : (Vector3?)null; arrowLabel = "RESCUE ZONE";
                    break;
                case Stage.PassDance:
                    title = "YOUR PASS IS BEEPING"; key = "Q / E"; text = "Shake it off! (Or let your buddy shake you.)"; break;
                case Stage.Finale:
                    title = "FREE PLAY"; text = "Prank your buddy with hot objects, ping heat (MMB), dance. F1 = restart."; break;
            }
            return true;
        }

        void OnGUI()
        {
            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
                _subStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.85f, 0.5f) } };
            }
            int i = (int)_stage;


            // title card
            bool card = (Time.time < _titleUntil && !Thermal.ThermalCameraController.LocalAiming) || _stage == Stage.Finale;
            if (!card) return;
            float a = _stage == Stage.Finale ? 1f : Mathf.Clamp01((_titleUntil - Time.time) / 0.6f) * Mathf.Clamp01((Time.time - _stageStart) / 0.3f);
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.55f * a);
            GUI.DrawTexture(new Rect(0, Screen.height * 0.32f, Screen.width, 150), Texture2D.whiteTexture);
            GUI.color = new Color(1, 1, 1, a);
            GUI.Label(new Rect(0, Screen.height * 0.32f + 18, Screen.width, 64), Titles[i], _titleStyle);
            GUI.Label(new Rect(0, Screen.height * 0.32f + 88, Screen.width, 40), Subtitles[i], _subStyle);
            if (_stage == Stage.Finale)
            {
                float mins = (Time.time - _demoStart) / 60f;
                string stats = $"Time {mins:0.0} min   ·   Fires out {FiresOut()}/{_fires.Length}   ·   Shakes {_shakes}   ·   " +
                               $"Civilian {(_civilianSaved ? "SAVED" : "—")}   ·   Mannequins rescued {_wrongRescues}";
                GUI.color = new Color(0, 0, 0, 0.55f);
                GUI.DrawTexture(new Rect(0, Screen.height * 0.32f + 150, Screen.width, 40), Texture2D.whiteTexture);
                GUI.color = Color.white;
                GUI.Label(new Rect(0, Screen.height * 0.32f + 152, Screen.width, 36), stats, _subStyle);
            }
            GUI.color = old;
        }

        public void Configure(GameObject p, PassController b, RescueZone zone, Transform roof, Transform hoseT, Transform search)
        {
            player = p; buddy = b; rescueZone = zone; roofSpot = roof; hose = hoseT; searchArea = search;
        }
    }
}
