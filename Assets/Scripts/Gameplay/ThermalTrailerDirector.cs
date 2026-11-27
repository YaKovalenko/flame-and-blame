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
        [SerializeField] Transform wallPanels;
        public void SetWallPanels(Transform t) => wallPanels = t;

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
            public int range;                 // 0 auto, 1 high sens, 2 low sens, 3 manual
            public Vector2 manual;            // manual window (°C) when range == 3
            public Action<float> tick;        // per-frame story action (dt)
        }

        static readonly string[] ModeLabel = { "FIRE MODE", "WHITE HOT", "BLACK HOT", "IRONBOW" };
        static readonly string[] RangeLabel = { "AUTO RANGE", "HIGH SENS", "LOW SENS", "MANUAL" };
        const ThermalCameraController.TicMode Fire = ThermalCameraController.TicMode.Fire, White = ThermalCameraController.TicMode.WhiteHot,
            Black = ThermalCameraController.TicMode.BlackHot, Iron = ThermalCameraController.TicMode.Ironbow;

        readonly List<Shot> _shots = new List<Shot>();
        int _i = -1;
        float _t;
        Vector3 _fromPos, _fromLook, _curLook;
        float _fromFov;
        bool _hideCaptions;
        GUIStyle _title, _body, _chapter, _chapterC, _card, _cardSub, _hint;

        static Vector3 P(Transform t, float up = 0f) => t ? t.position + Vector3.up * up : Vector3.zero;
        static Transform F(string n) { var g = GameObject.Find(n); return g ? g.transform : null; }

        void Start()
        {
            if (!cam) cam = Camera.main;
            Build();
            Next();
        }

        void Build()
        {
            Vector3 doorB = new Vector3(-15.6f, 1.65f, -0.4f);
            Vector3 boxes = new Vector3(-22.2f, 0.4f, 5f), balls = new Vector3(-23.3f, 0.45f, 2f), hidden = new Vector3(-17.5f, 0.6f, 2.6f);

            Add(new Shot { dur = 4.5f, black = true, cut = true, pos = new Vector3(-22.2f, 1.6f, 0.6f), look = boxes,
                title = "FLAME & BLAME", body = "presents: the thermal camera, in six very different situations" });

            // ---- 1. what it sees (calibration corner)
            Add(new Shot { dur = 4f, cut = true, pos = new Vector3(-22.2f, 1.6f, 0.6f), look = boxes,
                chapter = "1 · WHAT IT SEES", title = "Red box. Blue box. Two grey boxes.", body = "Your eyes: totally different colours." });
            Add(new Shot { dur = 5.5f, thermal = true, mode = White, pos = new Vector3(-22.2f, 1.55f, 0.9f), look = boxes,
                title = "WHITE HOT: red = blue.", body = "Both are 25 °C, so thermal can't tell them apart. The grey ones? 80 °C vs 5 °C – night and day." });
            Add(new Shot { dur = 6f, thermal = true, mode = White, pos = new Vector3(-23.3f, 1.3f, -0.4f), look = balls,
                title = "Two balls, both 40 °C.", body = "The shiny one 'looks' freezing: polished metal barely glows, it mirrors the cool room instead." });
            Add(new Shot { dur = 3.5f, pos = new Vector3(-17.5f, 1.4f, -1.4f), look = hidden,
                title = "A wall and a window.", body = "Behind each one: a 120 °C block." });
            Add(new Shot { dur = 5.5f, thermal = true, mode = Black, pos = new Vector3(-17.5f, 1.4f, -1.2f), look = hidden,
                title = "BLACK HOT: ...nothing.", body = "Hot is dark in this palette – and there is no dark. Walls AND glass are opaque to thermal. No X-ray vision, sorry." });

            // ---- 2. smoke search (FIRE mode = what real firefighters use)
            Add(new Shot { dur = 5f, cut = true, pos = doorB, look = new Vector3(-9f, 1.1f, 2f),
                chapter = "2 · SMOKE", title = "A flat full of smoke.", body = "Somewhere in here is one person. Can you see them? No. Neither can we." });
            Add(new Shot { dur = 5f, thermal = true, pos = new Vector3(-13.6f, 1.7f, -1.2f), look = new Vector3(-9.5f, 0.6f, 2.5f), fov = 60f,
                title = "FIRE MODE: smoke? What smoke.", body = "Long-wave infrared goes straight through it. Suddenly: suspects." });
            Add(new Shot { dur = 5f, thermal = true, pos = new Vector3(-11f, 1.6f, -3.6f), look = P(soup, 0.1f),
                title = "Suspect #1  ·  160 °C", body = "Way too hot to be a human. It's soup. Someone left the soup on." });
            Add(new Shot { dur = 5f, thermal = true, pos = new Vector3(-10.8f, 1.5f, 0.2f), look = P(pizza),
                title = "Suspect #2  ·  ~70 °C, flat, round", body = "That is a pizza. Somebody was having a lovely evening." });
            Add(new Shot { dur = 5.5f, thermal = true, pos = new Vector3(-12.2f, 1.6f, 3.4f), look = P(mannequin, 1.1f),
                title = "Suspect #3  ·  human-shaped, warm", body = "Warmed up by the radiator. Made of plastic. Zero pulse. Very convincing." });
            Add(new Shot { dur = 6f, thermal = true, pos = new Vector3(-7.6f, 2.35f, 3.9f), look = P(civilian, 0.6f),
                title = "FOUND  ·  34 °C", body = "Real human. Breathing. Mildly annoyed you checked the pizza first.",
                start = () => Invoke(nameof(PingNow), 2f) });
            Add(new Shot { dur = 4.5f, thermal = true, mode = Iron, pos = new Vector3(-7.9f, 2.2f, 3.4f), look = P(civilian, 0.6f),
                title = "Same person, IRONBOW.", body = "Purple = cool, yellow = warm. Great for showing off, worse for fast searching." });

            // ---- 3. mirrors
            Vector3 cPos = new Vector3(-3f, 1.65f, 0.8f);
            Add(new Shot { dur = 6.5f, cut = true, thermal = true, mode = White, pos = cPos, look = P(mirror), fov = 48f,
                chapter = "3 · MIRRORS LIE", title = "Two firefighters?!", body = "One in the room... and one walking around INSIDE the wall?!" });
            Add(new Shot { dur = 5.5f, thermal = true, mode = White, pos = cPos + new Vector3(0.8f, 0f, -0.6f), look = P(patrol, 1.1f), fov = 55f,
                title = "...nope. Reflection.", body = "Polished metal reflects heat like a mirror. That's just Gary, pacing." });

            // ---- 4. hidden fire: discover, open, put out, watch it cool
            Vector3 dPos = new Vector3(10f, 1.6f, 0.4f);
            Add(new Shot { dur = 3.5f, cut = true, pos = dPos, look = P(closetWall),
                chapter = "4 · THE WALL IS HOT", title = "A perfectly normal wall.", body = "Nothing to see here." });
            Add(new Shot { dur = 5.5f, thermal = true, mode = Iron, pos = dPos + new Vector3(0f, 0f, 0.8f), look = P(closetWall),
                title = "IRONBOW: a boiling-hot wall.", body = "The inspector's palette. A glowing patch = fire behind it. Walls should not be hotter than soup." });
            Add(new Shot { dur = 6.5f, thermal = true, pos = new Vector3(14.6f, 1.6f, 6.0f), look = P(fire, 0.7f),
                title = "Open the side door → LOW SENS", body = "FIRE MODE paints >150 °C yellow → orange → red and switches to low sensitivity on its own.",
                start = () => { if (closetDoor) closetDoor.SetOpen(true); } });
            Add(new Shot { dur = 7f, thermal = true, mode = Iron, pos = dPos + new Vector3(0f, 0f, 1.2f), look = P(closetWall),
                title = "Fire out. Wall gets a shower.", body = "Watch it cool down live – the hot patch shrinks as the water soaks in.",
                tick = Hose });

            // ---- 5. range: auto vs manual
            Vector3 ePos = new Vector3(18.3f, 1.65f, -0.6f);
            Vector3 both = Vector3.Lerp(P(dummy, 1f), P(furnace, 1f), 0.5f);
            Add(new Shot { dur = 7f, cut = true, thermal = true, pos = ePos, look = P(dummy, 1f),
                chapter = "5 · RANGE", title = "One dummy, four palettes.", body = "Fire · white-hot · black-hot · ironbow. Same data, different paint.",
                palette = t => (ThermalCameraController.TicMode)(Mathf.FloorToInt(t / 1.75f) % 4) });
            Add(new Shot { dur = 6.5f, thermal = true, pos = ePos + new Vector3(1.2f, 0f, 0.2f), look = both, fov = 62f,
                title = "AUTO: open the furnace...", body = "Range stretches to fit 500 °C – and the dummy fades into grey mush.",
                start = () => { if (furnaceDoor) furnaceDoor.SetOpen(true); } });
            Add(new Shot { dur = 6.5f, thermal = true, mode = Iron, range = 3, manual = new Vector2(20f, 38f), pos = ePos + new Vector3(1.2f, 0f, 0.2f),
                look = both, fov = 62f,
                title = "MANUAL 20–38 °C: dummy's back!", body = "You pick the window. The furnace just clips to white – it's the person you care about." });

            // ---- 6. field stories: small everyday situations where thermal tells on people
            Transform steve = F("Steve"), cushion = F("Cushion_Warm"), mug = F("Mug_GarysCoffee"), kettle = F("Kettle_Fresh"), sneak = F("Sneaky_Buddy");
            Vector3 hall = new Vector3(-3.8f, 1.6f, -1.2f), trail = new Vector3(-0.6f, 0.05f, -3.8f);
            Add(new Shot { dur = 4f, cut = true, pos = hall, look = trail,
                chapter = "6 · THERMAL IS A SNITCH", title = "Fire drill. Everybody's out.", body = "An empty corridor. Nobody here. Definitely." });
            Add(new Shot { dur = 5f, thermal = true, mode = White, pos = hall + new Vector3(0.3f, 0f, -0.3f), look = trail,
                title = "...except these warm footprints.", body = "Fresh ones are warmer. They lead behind that partition." });
            Add(new Shot { dur = 5.5f, thermal = true, mode = White, pos = new Vector3(4.8f, 1.6f, -2.4f), look = P(steve, 1.1f),
                title = "Steve. With a toasted sandwich.", body = "45 °C sandwich, 34 °C Steve. \"I was never here.\" You were, Steve." });

            Vector3 table = new Vector3(10f, 0.6f, -4.3f);
            Add(new Shot { dur = 3.5f, cut = true, pos = new Vector3(10f, 1.55f, -1.2f), look = table,
                title = "The break room. Two empty chairs.", body = "Who's been slacking off? No way to tell." });
            Add(new Shot { dur = 5f, thermal = true, mode = Iron, pos = new Vector3(10f, 1.5f, -1.6f), look = P(cushion),
                title = "Left cushion: 31 °C.", body = "Someone sat here a minute ago. Right one: 20 °C, honest chair." });
            Add(new Shot { dur = 5f, thermal = true, mode = Iron, pos = new Vector3(9.3f, 1.35f, -2.6f), look = P(mug, 0.05f), fov = 40f,
                title = "Gary: \"my coffee is fresh!\"", body = "22 °C. That coffee is older than this trailer, Gary." });
            Add(new Shot { dur = 4.5f, thermal = true, pos = new Vector3(10.8f, 1.35f, -2.6f), look = P(kettle, 0.1f), fov = 40f,
                title = "THIS is fresh: 96 °C.", body = "FIRE MODE stays grey below 150 °C – hot, but not dangerous-hot." });

            Vector3 me = new Vector3(-1.0f, 1.65f, 3.0f);
            Add(new Shot { dur = 6.5f, cut = true, thermal = true, mode = White, pos = me, look = new Vector3(-0.8f, 1.3f, 7.8f), fov = 45f,
                title = "Just checking the metal panel...", body = "...hang on. Who is that standing RIGHT BEHIND ME?" });
            Add(new Shot { dur = 4.5f, thermal = true, mode = White, pos = me + new Vector3(0.1f, 0f, 0.3f), look = P(sneak, 1.5f), fov = 55f,
                title = "BOO.", body = "Thermal: great for finding people. Also great for being found." });

            Add(new Shot { dur = 7f, black = true, cut = true, pos = ePos, look = P(dummy, 1f),
                title = "FLAME & BLAME", body = "Find people. Not pizza.\n\nR – watch again" });
        }

        void Hose(float dt)
        {
            if (fire && fire.TryGetComponent(out FireSource fs)) fs.Extinguish(fs.maxHealth * dt * 0.5f);
            if (!wallPanels) return;
            foreach (var b in wallPanels.GetComponentsInChildren<ThermalBody>()) b.ApplyWater(0.5f * dt, b.transform.position);
        }

        void Add(Shot s) => _shots.Add(s);

        /// Debug/recording: jump straight to shot i (keeps story state such as opened doors from earlier shots only if they ran).
        public void JumpTo(int i) { _i = Mathf.Clamp(i, 0, _shots.Count - 1) - 1; Next(); _fromPos = _shots[_i].pos; _fromLook = _shots[_i].look; _fromFov = _shots[_i].fov; }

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
                if (s.range == 3) tic.SetManualRange(s.manual.x, s.manual.y); else tic.SetRangeMode(s.range);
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
            s.tick?.Invoke(Time.deltaTime);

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
            _chapterC = new GUIStyle(_chapter) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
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
            if (s.thermal && tic && tic.Equipped) ModeChip(new Rect(W * 0.5f - 170, bar * 0.5f - 17, 340, 34));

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

        void ModeChip(Rect r)
        {
            HudStyle.Panel(r, HudStyle.Accent);
            string range = tic.Range == ThermalCameraController.RangeMode.Manual ? $"MANUAL {tic.RangeMin:0}–{tic.RangeMax:0} °C" : tic.LowSensitivity ? "AUTO · LOW SENS" : RangeLabel[(int)tic.Range];
            GUI.Label(r, ModeLabel[(int)tic.Mode] + "   ·   " + range, _chapterC);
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
