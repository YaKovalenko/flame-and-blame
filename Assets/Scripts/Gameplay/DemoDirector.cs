using FlameAndBlame.Core;
using FlameAndBlame.Pass;
using FlameAndBlame.Thermal;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace FlameAndBlame.Gameplay
{
    public class DemoDirector : MonoBehaviour
    {
        enum Stage { Intro, Thermal, RoofHeat, BuddyPass, Hose, Search, Rescue, PassDance, Finale }

        static readonly (string title, string subtitle)[] Cards =
        {
            ("FLAME & BLAME", "A thermal-camera & PASS SHAKE prototype"),
            ("1 · THE THERMAL CAMERA", "It shows HEAT – not who or what."),
            ("2 · FIRE BEHIND WALLS", "You can't see through walls… but heat gets through them."),
            ("3 · PASS SHAKE", "Your buddy stopped moving – his PASS alarm is screaming."),
            ("4 · FIGHT THE FIRE", "The AI buddy fights fire too. Same tools, same rules."),
            ("5 · SEARCH IN THE SMOKE", "Warm silhouettes. Smoke. One of them is a real person."),
            ("6 · GET THEM OUT", "Carry them to the green rescue zone. Hope it's a human."),
            ("7 · PASS DANCE-OFF", "Now it's your turn to beep. Dance it off!"),
            ("DEMO COMPLETE", "Everything you saw runs on the same shared systems."),
        };

        [SerializeField] GameObject player;
        [SerializeField] PassController buddy;
        [SerializeField] RescueZone rescueZone;
        [SerializeField] Transform roofSpot;
        [SerializeField] Transform hose;
        [SerializeField] Transform searchArea;
        [SerializeField] float titleSeconds = 3.2f;

        Stage _stage;
        float _stageStart, _titleUntil, _aimAtRoof, _demoStart;
        PassController _pass;
        HeldObjectHolder _holder;
        ThermalCameraController _tic;
        BuddyShakeInteraction _buddyShake;
        FireSource[] _fires;
        int _startFiresOut, _shakes, _wrongRescues, _wrongAtEnter;
        bool _civilianSaved;

        void Start()
        {
            _pass = player.GetComponent<PassController>();
            _holder = player.GetComponent<HeldObjectHolder>();
            _tic = player.GetComponent<ThermalCameraController>();
            _buddyShake = player.GetComponent<BuddyShakeInteraction>();
            _fires = FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Subscribe(true);
            _demoStart = Time.time;
            Enter(Stage.Intro);
        }

        void OnDestroy() => Subscribe(false);

        void Subscribe(bool on)
        {
            if (on) MissionGuide.Push(Step); else MissionGuide.Pop(Step);
            if (_pass) { if (on) _pass.Motor.Shaken += OnShake; else _pass.Motor.Shaken -= OnShake; }
            if (rescueZone) { if (on) rescueZone.Delivered += OnDelivered; else rescueZone.Delivered -= OnDelivered; }
        }

        void OnShake(in ShakeEvent e) { if (!e.External) _shakes++; }

        void OnDelivered(RescueTarget t)
        {
            if (t.kind == RescueTarget.Kind.Civilian) _civilianSaved = true;
            else _wrongRescues++;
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
            OnEnterStage(s);
        }

        void OnEnterStage(Stage s)
        {
            if (s == Stage.BuddyPass && buddy && !buddy.IsActive) buddy.TriggerAlarm();
            if (s == Stage.Hose) _startFiresOut = FiresOut();
            if (s == Stage.PassDance && !_pass.IsActive) _pass.TriggerAlarm();
        }

        void Next() { if (_stage < Stage.Finale) Enter(_stage + 1); }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.nKey.wasPressedThisFrame) Next();
            if (kb != null && kb.f1Key.wasPressedThisFrame) SceneManager.LoadScene(gameObject.scene.buildIndex);
            if (Time.time < _titleUntil) return;
            var next = Transition(Time.time - _stageStart - titleSeconds);
            if (next.HasValue) Enter(next.Value);
        }

        static Stage? If(bool condition, Stage s) => condition ? s : (Stage?)null;
        bool Holding<T>() where T : Component => _holder.Held && _holder.Held.GetComponent<T>();

        Stage? Transition(float t) => _stage switch
        {
            Stage.Intro => If(t > 1.5f, Stage.Thermal),
            Stage.Thermal => If(_tic && _tic.Equipped && _tic.Aiming && t > 4f, Stage.RoofHeat),
            Stage.RoofHeat => If(TrackRoofAim() > 2.5f, Stage.BuddyPass),
            Stage.BuddyPass => If(buddy && !buddy.IsActive && t > 1f, Stage.Hose),
            Stage.Hose => If(FiresOut() - _startFiresOut >= 2, Stage.Search),
            Stage.Search => _civilianSaved ? Stage.PassDance : If(Holding<RescueTarget>(), Stage.Rescue),
            Stage.Rescue => _civilianSaved ? Stage.PassDance : If(_wrongRescues > _wrongAtEnter, Stage.Search),
            Stage.PassDance => If(!_pass.IsActive && t > 1f, Stage.Finale),
            _ => null,
        };

        float TrackRoofAim()
        {
            if (!_tic || !_tic.Aiming || !roofSpot) return _aimAtRoof;
            Vector3 to = roofSpot.position - _tic.Sensor.Position;
            if (Vector3.Angle(_tic.Sensor.Rotation * Vector3.forward, to) < 18f) _aimAtRoof += Time.deltaTime;
            return _aimAtRoof;
        }

        GuideStep? Step() => _stage switch
        {
            Stage.Intro => new GuideStep("WELCOME, FIREFIGHTER", "", "Grab your gear – the town is burning."),
            Stage.Thermal => ThermalStep(),
            Stage.RoofHeat => new GuideStep("LOOK AT THE ROOF", "RMB", "Hot spots on the roof = fire right below. That's how you find hidden fires.", GuideStep.At(roofSpot), "ROOF"),
            Stage.BuddyPass => BuddyStep().Pointing(buddy ? buddy.transform.position + Vector3.up * 1.2f : (Vector3?)null, "BUDDY"),
            Stage.Hose => HoseStep(),
            Stage.Search => new GuideStep("FIND THE PERSON", "RMB", _wrongRescues > 0 ? "That was NOT a person. Look again – people breathe and move." : "Use the thermal camera in the smoke. Grab what you think is a person (F).", GuideStep.At(searchArea), "HOUSE"),
            Stage.Rescue => new GuideStep("CARRY THEM OUT", "", "To the green rescue zone!", GuideStep.At(rescueZone), "RESCUE ZONE"),
            Stage.PassDance => new GuideStep("YOUR PASS IS BEEPING", "Q / E", "Shake it off! (Or let your buddy shake you.)"),
            _ => new GuideStep("FREE PLAY", "", "Prank your buddy with hot objects, ping heat (MMB), dance. F1 = restart."),
        };

        GuideStep ThermalStep() => _tic && !_tic.Equipped
            ? new GuideStep("TAKE OUT THE THERMAL CAMERA", "C", "Your most important tool today.")
            : new GuideStep("RAISE IT", "RMB", "Bright = hot. Look at people, fires, the street. X = palette, wheel = range.");

        GuideStep BuddyStep() => _buddyShake && _buddyShake.IsEngaged
            ? new GuideStep("SHAKE HIM!", "Q / E", "Alternate fast until his alarm stops.")
            : new GuideStep("GRAB YOUR BUDDY", "F", "Walk up to the beeping firefighter and grab him by the shoulders.");

        GuideStep HoseStep() => Holding<HoseNozzle>()
            ? new GuideStep("PUT FIRES OUT", "LMB", $"Extinguished: {FiresOut() - _startFiresOut}/2. Try shaking (Q/E) while spraying…")
            : new GuideStep("GRAB A HOSE OR EXTINGUISHER", "F", "Then hold LMB to spray. Your AI buddy is already on it.", GuideStep.At(hose), "HOSE");

        void OnGUI()
        {
            bool finale = _stage == Stage.Finale;
            if (!finale && (Time.time >= _titleUntil || ViewState.ThermalAiming)) return;
            float a = finale ? 1f : Mathf.Clamp01((_titleUntil - Time.time) / 0.6f) * Mathf.Clamp01((Time.time - _stageStart) / 0.3f);
            var card = Cards[(int)_stage];
            DemoTitleCard.Draw(card.title, card.subtitle, a);
            if (finale) DemoTitleCard.DrawStats(Stats());
        }

        string Stats() => $"Time {(Time.time - _demoStart) / 60f:0.0} min   ·   Fires out {FiresOut()}/{_fires.Length}   ·   Shakes {_shakes}   ·   " +
                          $"Civilian {(_civilianSaved ? "SAVED" : "—")}   ·   Mannequins rescued {_wrongRescues}";

        public void Configure(GameObject p, PassController b, RescueZone zone, Transform roof, Transform hoseT, Transform search)
        {
            player = p; buddy = b; rescueZone = zone; roofSpot = roof; hose = hoseT; searchArea = search;
        }
    }
}
