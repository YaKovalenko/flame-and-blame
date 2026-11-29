using System;
using System.Collections.Generic;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace FlameAndBlame.Gameplay
{
    [DefaultExecutionOrder(-100)]
    public partial class ThermalTrailerDirector : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] ThermalCameraController tic;
        [Header("Story props")]
        [SerializeField] Transform soup, pizza, mannequin, civilian, mirror, patrol, closetWall, fire, dummy, furnace;
        [SerializeField] InteractiveDoor closetDoor, furnaceDoor;
        [SerializeField] Transform wallPanels;

        readonly List<TrailerShot> _shots = new List<TrailerShot>();
        int _i = -1;
        float _t;
        bool _hideCaptions = true;
        TrailerCameraRig _rig;
        TrailerEffects _fx;

        TrailerShot Current => _shots[_i];
        public bool Finished => _i == _shots.Count - 1 && _t >= Current.dur;

        public void SetWallPanels(Transform t) => wallPanels = t;

        void Start()
        {
            if (!cam) cam = Camera.main;
            _rig = new TrailerCameraRig(cam);
            _fx = new TrailerEffects(cam, fire, wallPanels);
            Build();
            FitToVoice();
            Next();
        }

        public void JumpTo(int i)
        {
            _i = Mathf.Clamp(i, 0, _shots.Count - 1) - 1;
            Next();
            _rig.SnapTo(Current);
        }

        void Next()
        {
            if (_i >= 0 && _i < _shots.Count) _rig.Remember();
            if (++_i >= _shots.Count) { _i = _shots.Count - 1; _t = Current.dur; return; }
            _t = 0f;
            if (Current.cut || _i == 0) _rig.SnapTo(Current);
            if (!_fx.Sprays(Current)) _fx.StopSpray();
            ApplyCamera(Current);
            Current.start?.Invoke();
        }

        void ApplyCamera(TrailerShot s)
        {
            if (!tic) return;
            bool on = s.thermal && !s.black;
            if (on != tic.Equipped) tic.SetEquipped(on);
            tic.ForceAim = on;
            tic.HideDeviceUI = s.full;
            tic.SetMode(s.mode);
            if (s.range == 3) tic.SetManualRange(s.manual.x, s.manual.y);
            else tic.SetRangeMode(s.range);
        }

        void Update()
        {
            if (HandleKeys() || _i < 0) return;
            _t += Time.deltaTime;
            if (_t >= Current.dur && _i < _shots.Count - 1) Next();
        }

        bool HandleKeys()
        {
            var kb = Keyboard.current;
            if (kb == null) return false;
            if (kb.rKey.wasPressedThisFrame) { Replay(); return true; }
            if (kb.spaceKey.wasPressedThisFrame) Next();
            if (kb.hKey.wasPressedThisFrame) _hideCaptions = !_hideCaptions;
            return false;
        }

        static void Replay()
        {
            var scene = SceneManager.GetActiveScene();
            SceneManager.LoadScene(scene.buildIndex >= 0 ? scene.name : "ThermalTrailer");
        }

        void LateUpdate()
        {
            if (_i < 0 || !cam) return;
            var s = Current;
            _rig.Move(s, _t);
            var mode = s.palette?.Invoke(_t);
            if (mode.HasValue && tic) tic.SetMode(mode.Value);
            s.tick?.Invoke(Time.deltaTime);
            if (!_fx.Sprays(s)) _fx.StopSpray();
            if (tic) _rig.Carry(tic.transform);
        }

        void OnGUI()
        {
            if (_i < 0) return;
            TrailerStyles.Ensure();
            var view = new TrailerView(Current, _t, _i == _shots.Count - 1, _hideCaptions, ChapterOf(_i));
            if (Current.black) TrailerOverlay.DrawCard(view);
            else TrailerOverlay.DrawShot(view, tic);
        }

        string ChapterOf(int i)
        {
            for (int k = i; k >= 0; k--)
                if (!string.IsNullOrEmpty(_shots[k].chapter)) return _shots[k].chapter;
            return null;
        }

        void PingNow() { if (tic) tic.Ping(); }

        public void Configure(Camera c, ThermalCameraController t, Transform soupT, Transform pizzaT, Transform mannequinT, Transform civilianT,
            Transform mirrorT, Transform patrolT, Transform wallT, Transform fireT, Transform dummyT, Transform furnaceT,
            InteractiveDoor closet, InteractiveDoor furnaceD)
        {
            cam = c; tic = t; soup = soupT; pizza = pizzaT; mannequin = mannequinT; civilian = civilianT; mirror = mirrorT; patrol = patrolT;
            closetWall = wallT; fire = fireT; dummy = dummyT; furnace = furnaceT; closetDoor = closet; furnaceDoor = furnaceD;
        }
    }
}
