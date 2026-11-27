using System;
using System.Collections.Generic;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// ~2 minute self-playing trailer for the thermal camera (scene ThermalTrailer).
    /// Drives a cinematic camera through the Thermal Lab, raises a real ThermalCameraController (no faked images:
    /// everything on the device screen is the live sensor render) and tells a little comedy story with captions.
    /// Space = skip shot, R = replay, H = hide captions.
    /// </summary>
    [DefaultExecutionOrder(-100)] // pose the camera before the TIC reads it in its LateUpdate
    public class ThermalTrailerDirector : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] ThermalCameraController tic;
        [Header("Story props")]
        [SerializeField] Transform soup, pizza, mannequin, civilian, mirror, patrol, closetWall, fire, dummy, furnace;
        [SerializeField] InteractiveDoor closetDoor, furnaceDoor;

        class Shot
        {
            public float dur;
            public Vector3 pos, look;
            public bool cut, thermal;
            public ThermalCameraController.TicMode mode = ThermalCameraController.TicMode.Fire;
            public string chapter, title, body;
            public bool black;
            public float fov = 55f;
            public Action start;
            public Func<float, ThermalCameraController.TicMode?> palette; // optional per-frame palette (montage)
        }

        readonly List<Shot> _shots = new List<Shot>();
        int _i = -1;
        float _t;
        Vector3 _fromPos, _fromLook, _curLook;
        float _fromFov;
        bool _hideCaptions;
        GUIStyle _title, _body, _chapter, _card, _cardSub, _hint;

        static Vector3 P(Transform t, float up = 0f) => t ? t.position + Vector3.up * up : Vector3.zero;

        void Start()
        {
            if (!cam) cam = Camera.main;
            Build();
            Next();
        }

        void Build()
        {
            Vector3 doorB = new Vector3(-15.6f, 1.65f, -0.4f);

            Add(new Shot { dur = 5f, black = true, cut = true, pos = doorB, look = doorB + Vector3.right,
                title = "FLAME & BLAME", body = "presents: a thermal camera, in two minutes" });

            // ---- 1. smoke search
            Add(new Shot { dur = 7f, cut = true, pos = doorB, look = new Vector3(-9f, 1.1f, 2f),
                chapter = "1 · SMOKE", title = "A flat full of smoke.", body = "Somewhere in here is one person. Can you see them?" });
            Add(new Shot { dur = 4.5f, pos = new Vector3(-13.8f, 1.6f, -0.6f), look = new Vector3(-9f, 1f, 3f),
                title = "No.", body = "Neither can we. Eyes are rubbish in smoke." });
            Add(new Shot { dur = 5.5f, thermal = true, pos = new Vector3(-13.6f, 1.7f, -1.2f), look = new Vector3(-9.5f, 0.6f, 2.5f), fov = 60f,
                title = "Thermal camera: ON.", body = "Smoke is almost transparent in long-wave infrared. Suddenly: suspects." });
            Add(new Shot { dur = 5.5f, thermal = true, pos = new Vector3(-11f, 1.6f, -3.6f), look = P(soup, 0.1f),
                title = "Suspect #1  ·  160 °C", body = "Way too hot to be a human. It's soup. Someone left the soup on." });
            Add(new Shot { dur = 5.5f, thermal = true, pos = new Vector3(-10.8f, 1.5f, 0.2f), look = P(pizza),
                title = "Suspect #2  ·  ~70 °C, flat, round", body = "That is a pizza. Somebody was having a lovely evening." });
            Add(new Shot { dur = 6.5f, thermal = true, pos = new Vector3(-12.2f, 1.6f, 3.4f), look = P(mannequin, 1.1f),
                title = "Suspect #3  ·  human-shaped, warm", body = "Warmed up by the radiator. Made of plastic. Zero pulse. Very convincing." });
            Add(new Shot { dur = 5.5f, thermal = true, pos = new Vector3(-8.6f, 1.6f, 1.2f), look = new Vector3(-7.5f, 0.7f, 4.6f),
                title = "Behind the sofa...", body = "Thermal can't see through sofas, walls or even glass. Luckily, this one is bad at hiding." });
            Add(new Shot { dur = 6.5f, thermal = true, pos = new Vector3(-7.6f, 2.35f, 3.9f), look = P(civilian, 0.6f),
                title = "FOUND  ·  34 °C", body = "Real human. Breathing. Mildly annoyed you checked the pizza first.",
                start = () => Invoke(nameof(PingNow), 2.2f) });

            // ---- 2. mirrors
            Vector3 cPos = new Vector3(-3f, 1.65f, 0.8f);
            Add(new Shot { dur = 7f, cut = true, thermal = true, pos = cPos, look = P(mirror), fov = 48f,
                chapter = "2 · MIRRORS LIE", title = "Two firefighters?!", body = "One in the room... and one walking around INSIDE the wall?!" });
            Add(new Shot { dur = 6f, thermal = true, pos = cPos + new Vector3(0.8f, 0f, -0.6f), look = P(patrol, 1.1f), fov = 55f,
                title = "...nope. Reflection.", body = "Polished metal reflects heat like a mirror. That's just Gary, pacing." });

            // ---- 3. hidden fire
            Vector3 dPos = new Vector3(10f, 1.6f, 0.4f);
            Add(new Shot { dur = 4f, cut = true, pos = dPos, look = P(closetWall),
                chapter = "3 · THE WALL IS HOT", title = "A perfectly normal wall.", body = "Nothing to see here." });
            Add(new Shot { dur = 6f, thermal = true, pos = dPos + new Vector3(0f, 0f, 0.8f), look = P(closetWall),
                title = "A perfectly normal, boiling-hot wall.", body = "Walls should not be hotter than the soup. Something is burning behind it." });
            Add(new Shot { dur = 7.5f, thermal = true, pos = new Vector3(14.6f, 1.6f, 6.0f), look = P(fire, 0.7f),
                title = "Open the side door...", body = "There it is. Over 150 °C the screen paints yellow → orange → red, and switches to LO SENS.",
                start = () => { if (closetDoor) closetDoor.SetOpen(true); } });

            // ---- 4. palettes + auto range
            Vector3 ePos = new Vector3(18.3f, 1.65f, -0.6f);
            Add(new Shot { dur = 9f, cut = true, thermal = true, pos = ePos, look = P(dummy, 1f),
                chapter = "4 · PICK A LOOK", title = "One dummy, four palettes.", body = "Fire · white-hot · black-hot · ironbow. Same data, different paint.",
                palette = t => (ThermalCameraController.TicMode)(Mathf.FloorToInt(t / 2.2f) % 4) });
            Add(new Shot { dur = 7.5f, thermal = true, pos = ePos + new Vector3(1.2f, 0f, 0.2f), look = Vector3.Lerp(P(dummy, 1f), P(furnace, 1f), 0.5f), fov = 62f,
                title = "Now open the furnace.", body = "Auto range stretches to fit 500 °C – and the dummy fades to grey. Real cameras do this too.",
                start = () => { if (furnaceDoor) furnaceDoor.SetOpen(true); } });

            Add(new Shot { dur = 7f, black = true, cut = true, pos = ePos, look = P(dummy, 1f),
                title = "FLAME & BLAME", body = "Find people. Not pizza.\n\nR – watch again" });
        }

        void Add(Shot s) => _shots.Add(s);

        void PingNow() { if (tic) tic.Ping(); }

        void Next()
        {
            if (_i >= 0 && _i < _shots.Count) { _fromPos = cam.transform.position; _fromLook = _curLook; _fromFov = cam.fieldOfView; }
            _i++;
            if (_i >= _shots.Count) { _i = _shots.Count - 1; _t = _shots[_i].dur; return; }
            var s = _shots[_i];
            _t = 0f;
            if (s.cut || _i == 0) { _fromPos = s.pos; _fromLook = s.look; _fromFov = s.fov; }
            if (tic)
            {
                bool on = s.thermal && !s.black;
                if (on != tic.Equipped) tic.SetEquipped(on);
                tic.ForceAim = on;
                tic.SetMode(s.mode);
                tic.SetRangeMode(0);
            }
            s.start?.Invoke();
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.rKey.wasPressedThisFrame) { SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().name : "ThermalTrailer"); return; }
                if (kb.spaceKey.wasPressedThisFrame) Next();
                if (kb.hKey.wasPressedThisFrame) _hideCaptions = !_hideCaptions;
            }
            if (_i < 0) return;
            _t += Time.deltaTime;
            if (_t >= _shots[_i].dur && _i < _shots.Count - 1) Next();
        }

        void LateUpdate()
        {
            if (_i < 0 || !cam) return;
            var s = _shots[_i];
            float u = Mathf.Clamp01(_t / Mathf.Max(0.01f, Mathf.Min(s.dur, 3.5f))); // move in the first ~3.5 s, then hold
            u = u * u * (3f - 2f * u);
            Vector3 pos = Vector3.Lerp(_fromPos, s.pos, u);
            _curLook = Vector3.Lerp(_fromLook, s.look, u);
            // a little "handheld" life, plus a slow drift so held shots never freeze
            float tt = Time.time;
            Vector3 hand = new Vector3(Mathf.PerlinNoise(tt * 0.6f, 1.3f) - 0.5f, Mathf.PerlinNoise(2.1f, tt * 0.5f) - 0.5f, 0f) * 0.05f;
            cam.transform.position = pos + cam.transform.TransformDirection(hand);
            cam.transform.rotation = Quaternion.LookRotation(_curLook - pos + Vector3.up * (Mathf.PerlinNoise(tt * 0.4f, 7f) - 0.5f) * 0.04f);
            cam.fieldOfView = Mathf.Lerp(_fromFov, s.fov, u);

            if (s.palette != null && tic) { var m = s.palette(_t); if (m.HasValue) tic.SetMode(m.Value); }

            // the TIC raises the sensor from its owner's "eye" (owner position + 1.62 m up, 0.25 m forward)
            if (tic)
            {
                var yaw = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
                tic.transform.SetPositionAndRotation(cam.transform.position - Vector3.up * 1.62f - yaw * Vector3.forward * 0.25f, yaw);
            }
        }

        // ------------------------------------------------------------ captions

        void Styles()
        {
            if (_title != null) return;
            _title = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            _body = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = new Color(1f, 1f, 1f, 0.9f) } };
            _chapter = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = HudStyle.Accent } };
            _card = new GUIStyle(_title) { fontSize = 64 };
            _cardSub = new GUIStyle(_body) { fontSize = 24 };
            _hint = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(1, 1, 1, 0.45f) } };
        }

        void OnGUI()
        {
            if (_i < 0) return;
            Styles();
            var s = _shots[_i];
            float W = Screen.width, H = Screen.height;
            var old = GUI.color;

            if (s.black)
            {
                GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
                float a = Mathf.Clamp01(_t / 0.8f) * Mathf.Clamp01((s.dur - _t) / 0.6f + (_i == _shots.Count - 1 ? 1f : 0f));
                GUI.color = new Color(1f, 0.55f, 0.1f, a);
                GUI.DrawTexture(new Rect(W * 0.5f - 160, H * 0.5f - 6, 320, 4), Texture2D.whiteTexture);
                GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new Rect(0, H * 0.5f - 100, W, 90), s.title, _card);
                GUI.Label(new Rect(W * 0.15f, H * 0.5f + 10, W * 0.7f, 120), s.body, _cardSub);
                GUI.color = old;
                return;
            }

            // letterbox
            float bar = H * 0.1f;
            GUI.color = Color.black;
            GUI.DrawTexture(new Rect(0, 0, W, bar), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, H - bar, W, bar), Texture2D.whiteTexture);

            // quick dip to black on cuts
            if (s.cut && _t < 0.45f) { GUI.color = new Color(0, 0, 0, 1f - _t / 0.45f); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); }
            GUI.color = old;

            if (!string.IsNullOrEmpty(s.chapter) || ChapterOf(_i) != null)
                GUI.Label(new Rect(24, bar * 0.5f - 12, 600, 24), ChapterOf(_i), _chapter);
            GUI.Label(new Rect(0, bar * 0.5f - 10, W - 24, 20), "SPACE skip · R replay · H captions", _hint);

            // big chapter stamp for the first seconds of a chapter
            if (!string.IsNullOrEmpty(s.chapter) && _t < 2.2f)
            {
                float a = Mathf.Clamp01(_t / 0.3f) * Mathf.Clamp01((2.2f - _t) / 0.4f);
                GUI.color = new Color(1, 1, 1, a);
                GUI.Label(new Rect(0, H * 0.42f, W, 90), s.chapter, _card);
                GUI.color = old;
            }

            if (_hideCaptions) return;
            // caption: title pops in, body types out
            float ta = Mathf.Clamp01((_t - 0.3f) / 0.25f);
            GUI.color = new Color(1, 1, 1, ta);
            GUI.Label(new Rect(0, H - bar - 4, W, 40), s.title, _title);
            int n = Mathf.Clamp(Mathf.FloorToInt((_t - 0.7f) * 45f), 0, s.body.Length);
            GUI.Label(new Rect(W * 0.1f, H - bar + 30, W * 0.8f, bar - 34), s.body.Substring(0, n), _body);
            GUI.color = old;
        }

        string ChapterOf(int i)
        {
            for (int k = i; k >= 0; k--) if (!string.IsNullOrEmpty(_shots[k].chapter)) return _shots[k].chapter;
            return null;
        }

        public void Configure(Camera c, ThermalCameraController t, Transform soupT, Transform pizzaT, Transform mannequinT, Transform civilianT,
            Transform mirrorT, Transform patrolT, Transform wallT, Transform fireT, Transform dummyT, Transform furnaceT,
            InteractiveDoor closet, InteractiveDoor furnaceD)
        {
            cam = c; tic = t; soup = soupT; pizza = pizzaT; mannequin = mannequinT; civilian = civilianT; mirror = mirrorT; patrol = patrolT;
            closetWall = wallT; fire = fireT; dummy = dummyT; furnace = furnaceT; closetDoor = closet; furnaceDoor = furnaceD;
        }
    }
}
