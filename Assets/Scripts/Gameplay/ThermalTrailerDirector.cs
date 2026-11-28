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
            public bool black, punch;          // punch: title card slams in
            public bool full, wipe;            // full: thermal image fills the screen (no device); wipe: reveal it with a scan line
            public Transform follow;           // look at this (live) instead of a fixed point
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
        bool _hideCaptions = true; // voice-over carries the story; H shows the caption text as a timing reference
        GUIStyle _title, _body, _chapter, _chapterC, _card, _cardSub, _hint;

        static Vector3 P(Transform t, float up = 0f) => t ? t.position + Vector3.up * up : Vector3.zero;
        /// Visual centre of an object (its pivot is often on the floor or off to one side) – keeps the spot meter on it.
        static Vector3 BC(Transform t)
        {
            if (!t) return Vector3.zero;
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return t.position;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return b.center;
        }
        static Transform F(string n) { var g = GameObject.Find(n); return g ? g.transform : null; }

        void Start()
        {
            if (!cam) cam = Camera.main;
            Build();
            FitToVoice();
            Next();
        }

        // Every shot's body = the Ukrainian voice-over line for that moment (hidden by default, H shows it as a prompter).
        // The same lines with timecodes are in Docs/ThermalTrailer_VoiceOver_UA.md.
        void Build()
        {
            Vector3 doorB = new Vector3(-14.3f, 1.65f, -0.3f); // just inside room B, so the move never clips the door frame
            Vector3 cold = new Vector3(-12.8f, 1.7f, -0.6f);
            Vector3 boxes = new Vector3(-22.2f, 0.4f, 5f), balls = new Vector3(-23.3f, 0.45f, 2f), hidden = new Vector3(-17.5f, 0.6f, 2.6f);

            // ---- cold open: hook first, title after
            Add(new Shot { dur = 4.5f, cut = true, pos = cold, look = P(civilian, 0.9f), fov = 32f,
                title = "COLD OPEN", body = "Десь у цьому диму дихає людина. Бачите її? Я теж ні." });
            Add(new Shot { dur = 4.5f, thermal = true, full = true, wipe = true, pos = cold + new Vector3(0.2f, 0f, 0.2f), look = P(civilian, 0.9f), fov = 30f,
                title = "REVEAL", body = "А тепловізор — бачить." });
            Add(new Shot { dur = 4f, black = true, punch = true, cut = true, pos = cold, look = P(civilian, 0.9f),
                title = "FLAME & BLAME", body = "ДЕМО МЕХАНІКИ ТЕПЛОВІЗОРА" });

            // ---- 1. what it sees
            Add(new Shot { dur = 3.5f, cut = true, pos = new Vector3(-22.2f, 1.6f, 0.6f), look = boxes,
                chapter = "1 · ЩО БАЧИТЬ ТЕПЛОВІЗОР", title = "Boxes", body = "Червона коробка. Синя коробка." });
            Add(new Shot { dur = 5f, thermal = true, mode = Fire, pos = new Vector3(-22.2f, 1.55f, 0.9f), look = new Vector3(-22.8f, 0.4f, 5f), // spot meter on the blue box = 25 °C
                title = "FIRE", body = "Для тепловізора — однакові. Колір йому байдужий, лише температура." });
            Add(new Shot { dur = 5f, thermal = true, mode = Fire, pos = new Vector3(-23.3f, 1.3f, -0.4f), look = new Vector3(-24f, 0.45f, 2f), // spot meter on the matte ball = 40 °C
                title = "Balls 40 °C", body = "Обидві кулі сорок градусів. Але блискуча «холодна» — бо віддзеркалює кімнату." });
            Add(new Shot { dur = 5f, thermal = true, mode = Black, pos = new Vector3(-17.5f, 1.4f, -1.2f), look = hidden,
                title = "BLACK HOT", body = "За стіною і за склом — розпечені блоки. І нічого. Крізь стіни він не бачить." });

            // ---- 2. smoke
            Add(new Shot { dur = 4f, cut = true, pos = doorB, look = new Vector3(-9f, 1.1f, 2f),
                chapter = "2 · ДИМ", title = "Smoke", body = "Тепер — квартира в диму." });
            Add(new Shot { dur = 4.5f, thermal = true, full = true, wipe = true, pos = new Vector3(-13.6f, 1.7f, -1.2f), look = new Vector3(-9.5f, 0.6f, 2.5f), fov = 60f,
                title = "FIRE MODE", body = "Вмикаємо — і маємо підозрюваних." });
            Add(new Shot { dur = 4f, thermal = true, pos = new Vector3(-11f, 1.6f, -3.6f), look = BC(soup),
                title = "Soup", body = "Сто шістдесят градусів. Це не людина. Це каструля, з якої все давно википіло." });
            Add(new Shot { dur = 4f, thermal = true, pos = new Vector3(-10.8f, 1.5f, 0.2f), look = BC(pizza),
                title = "Pizza", body = "Плоска, кругла, сімдесят градусів. Піца." });
            Add(new Shot { dur = 4.5f, thermal = true, pos = new Vector3(-12.2f, 1.6f, 3.4f), look = P(mannequin, 1.1f),
                title = "Mannequin", body = "Манекен. Нагрівся від батареї. Дуже переконливий. Пульсу нуль." });
            Add(new Shot { dur = 4.5f, thermal = true, pos = new Vector3(-7.6f, 2.35f, 3.9f), look = P(civilian, 0.6f),
                title = "FOUND", body = "А ось і справжня людина. Трохи ображена, що спершу ми перевірили піцу.",
                start = () => Invoke(nameof(PingNow), 1.5f) });

            // ---- 3. mirrors
            Vector3 cPos = new Vector3(-3f, 1.65f, 0.8f);
            Add(new Shot { dur = 5.5f, cut = true, thermal = true, full = true, mode = Iron, pos = cPos, look = P(mirror), fov = 48f,
                chapter = "3 · ДЗЕРКАЛА БРЕШУТЬ", title = "Two firefighters", body = "Два пожежники? Один у кімнаті… а другий ходить усередині стіни?!" });
            Add(new Shot { dur = 4.5f, thermal = true, mode = Iron, pos = cPos + new Vector3(0.8f, 0f, -0.6f), look = P(patrol, 1.1f), fov = 55f,
                title = "Reflection", body = "Ні. Полірований метал відбиває тепло, як дзеркало. Це просто Гері." });

            // ---- 4. hidden fire
            Vector3 dPos = new Vector3(10f, 1.6f, 0.4f);
            Add(new Shot { dur = 3f, cut = true, pos = dPos, look = P(closetWall), tick = ClampWall,
                chapter = "4 · ГАРЯЧА СТІНА", title = "Wall", body = "Звичайна стіна." });
            Add(new Shot { dur = 4.5f, thermal = true, full = true, wipe = true, mode = Iron, pos = dPos + new Vector3(0f, 0f, -1.2f), look = P(closetWall), fov = 60f, tick = ClampWall,
                title = "IRONBOW", body = "Звичайна стіна — майже сто градусів. Отже, за нею горить." });
            Add(new Shot { dur = 5f, thermal = true, pos = new Vector3(14.6f, 1.6f, 6.0f), look = P(fire, 0.7f),
                title = "LOW SENS", body = "Відчиняємо — понад сто п'ятдесят градусів камера фарбує небезпеку кольором.",
                start = () => { if (closetDoor) closetDoor.SetOpen(true); } });
            Add(new Shot { dur = 2.3f, pos = new Vector3(14.4f, 1.5f, 5.9f), look = P(fire, 0.5f), tick = Spray,
                title = "Spray", body = "Гасимо вогонь, поливаємо стіну…" });
            Add(new Shot { dur = 5.5f, thermal = true, mode = Iron, pos = dPos + new Vector3(0f, 0f, 1.2f), look = P(closetWall),
                title = "Cooling", body = "Вогонь загашено. Поливаємо стіну — і бачимо, як вона холоне.", tick = Hose });

            // ---- 5. range
            Vector3 ePos = new Vector3(18.3f, 1.65f, -0.6f);
            Vector3 both = Vector3.Lerp(P(dummy, 1f), P(furnace, 1f), 0.5f);
            Add(new Shot { dur = 6f, cut = true, thermal = true, pos = ePos, look = P(dummy, 1f),
                chapter = "5 · ДІАПАЗОН", title = "Palettes", body = "Одна людина — три палітри. Дані ті самі, фарби різні.",
                palette = t => new[] { Fire, Black, Iron }[Mathf.FloorToInt(t / 2f) % 3] });
            Add(new Shot { dur = 5f, thermal = true, pos = ePos + new Vector3(1.2f, 0f, 0.2f), look = both, fov = 62f,
                title = "AUTO", body = "Відчиняємо піч — автодіапазон розтягується, і людина зникає в сірому.",
                start = () => { if (furnaceDoor) furnaceDoor.SetOpen(true); } });
            Add(new Shot { dur = 5f, thermal = true, mode = Iron, range = 3, manual = new Vector2(20f, 38f), pos = ePos + new Vector3(1.2f, 0f, 0.2f), look = both, fov = 62f,
                title = "MANUAL", body = "Ручний діапазон від двадцяти до тридцяти восьми — і людина знову тут." });

            // ---- 6. thermal is a snitch
            var steveWalk = F("Steve") ? F("Steve").GetComponent<ScriptedWalk>() : null;
            Transform steve = F("Steve"), cushion = F("Cushion_Warm"), mug = F("Mug_GarysCoffee"), kettle = F("Kettle_Fresh"), sneak = F("Sneaky_Buddy");
            Vector3 hall = new Vector3(-4.2f, 1.6f, -0.6f), trail = new Vector3(-0.2f, 0.05f, -3.6f);
            Add(new Shot { dur = 6.5f, cut = true, pos = hall, look = trail, follow = steve, fov = 50f,
                chapter = "6 · ТЕПЛОВІЗОР — СТУКАЧ", title = "Steve sneaks", body = "Навчальна тривога. Усі вийшли. Майже всі. Стів має інші плани.",
                start = () => { if (steveWalk) steveWalk.Begin(); } });
            Add(new Shot { dur = 5.5f, thermal = true, full = true, wipe = true, mode = Fire, pos = new Vector3(0.5f, 1.45f, -3.5f), look = new Vector3(2.3f, 1.0f, -4.6f), fov = 45f,
                title = "Partition", body = "Тепловізор крізь перегородку не бачить. Стіва ніде немає… Але варто зазирнути збоку." });
            Add(new Shot { dur = 4.5f, cut = true, thermal = true, mode = Iron, pos = new Vector3(4.8f, 1.6f, -2.4f), look = new Vector3(3.1f, 1.1f, -4.9f), follow = steve,
                title = "Steve", body = "Попався, Стіве. З гарячим бутербродом." });
            Add(new Shot { dur = 4.5f, thermal = true, mode = Iron, pos = new Vector3(10f, 1.5f, -1.6f), look = BC(cushion),
                title = "Cushion", body = "Два порожні стільці. Але на одному хтось сидів хвилину тому." });
            Add(new Shot { dur = 4.5f, thermal = true, mode = Iron, pos = new Vector3(9.3f, 1.35f, -2.6f), look = BC(mug), fov = 40f,
                title = "Coffee", body = "Гері каже, що кава свіжа. Двадцять два градуси, Гері." });
            Add(new Shot { dur = 3.5f, thermal = true, pos = new Vector3(10.8f, 1.35f, -2.6f), look = BC(kettle), fov = 40f,
                title = "Kettle", body = "Ось це — свіже." });
            Vector3 me = new Vector3(-1.0f, 1.65f, 3.0f);
            Add(new Shot { dur = 5f, cut = true, thermal = true, full = true, mode = Iron, pos = me, look = new Vector3(-0.8f, 1.3f, 7.8f), fov = 45f,
                title = "Behind me", body = "Просто дивлюся в металеву панель… стоп. Хто це стоїть у мене за спиною?" });
            Add(new Shot { dur = 3f, thermal = true, full = true, mode = Iron, pos = me + new Vector3(0.1f, 0f, 0.3f), look = P(sneak, 1.5f), fov = 55f,
                title = "BOO", body = "БУ!" });

            Add(new Shot { dur = 6f, black = true, punch = true, cut = true, pos = ePos, look = P(dummy, 1f),
                title = "FLAME & BLAME", body = "Шукайте людей. Не піцу.\n\nR — ще раз" });
        }


        void Hose(float dt)
        {
            if (fire && fire.TryGetComponent(out FireSource fs)) fs.Extinguish(fs.maxHealth * dt * 0.6f);
            if (!wallPanels) return;
            foreach (var b in wallPanels.GetComponentsInChildren<ThermalBody>()) b.ApplyWater(0.6f * dt, b.transform.position);
        }

        /// Voice-over timing, shot by shot, from the narrator's own timestamps (Recordings/voice_raw2.m4a, raw seconds).
        /// Each value is the RAW time the line for that shot starts; the voice track is sped up 1.1× and trimmed so that
        /// raw 1.48 s lands at video 0.3 s → video = raw / 1.1 − 1.045. The last two shots (BOO, end card) keep their length.
        static readonly float[] VoiceCues =
        {
            1.48f, 9f, 12.5f,                       // cold open, reveal, title
            18.4f, 22.5f, 31f, 40f,                 // 1: boxes, FIRE boxes, balls, wall/glass
            50.65f, 55f, 61f, 66f, 71f, 77f,        // 2: smoke, switch on, pot, pizza, mannequin, person
            82.3f, 88f,                             // 3: two firefighters, Gary
            95f, 98.5f, 102f, 109f, 111.5f,         // 4: wall, hot wall, door, spray, cooling
            116.4f, 123f, 130f,                     // 5: palettes, furnace, manual
            136f, 146f, 148f, 151f, 155f, 159f, 162f, // 6: drill, partition, peek, chairs, coffee, kettle, panel
            167.5f,                                 // end of narration → BOO
        };

        void FitToVoice()
        {
            float V(float raw) => raw / 1.1f - 1.045f;
            int n = Mathf.Min(VoiceCues.Length - 1, _shots.Count);
            for (int i = 0; i < n; i++)
                _shots[i].dur = Mathf.Max(0.8f, V(VoiceCues[i + 1]) - (i == 0 ? 0f : V(VoiceCues[i])));
        }

        /// Staging: the wall stays "almost 100 °C" while it is talked about (the fire behind it would keep heating it).
        void ClampWall(float dt)
        {
            if (!wallPanels) return;
            foreach (var b in wallPanels.GetComponentsInChildren<ThermalBody>()) if (b.Temperature > 98f) b.SetTemperature(98f);
        }

        ParticleSystem _spray;

        /// Visible water jet from just below the camera into the closet fire, which shrinks and dies.
        void Spray(float dt)
        {
            if (!_spray)
            {
                var go = new GameObject("TrailerSpray");
                _spray = go.AddComponent<ParticleSystem>();
                var main = _spray.main;
                main.startSpeed = 14f; main.startLifetime = 0.45f; main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                main.startColor = new Color(0.75f, 0.88f, 1f, 0.8f); main.gravityModifier = 0.6f; main.maxParticles = 3000;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = _spray.emission; em.rateOverTime = 900f;
                var sh = _spray.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 3f; sh.radius = 0.02f;
                var r = go.GetComponent<ParticleSystemRenderer>();
                var fx = FindFirstObjectByType<FxLibrary>();
                r.sharedMaterial = fx && fx.ParticleMaterial ? new Material(fx.ParticleMaterial) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 2.5f; r.velocityScale = 0.04f;
                r.sharedMaterial.color = new Color(0.8f, 0.9f, 1f, 0.85f);
            }
            var c = cam.transform;
            Vector3 from = c.position + c.right * 0.25f - c.up * 0.35f + c.forward * 0.4f;
            Vector3 to = fire ? fire.position + Vector3.up * 0.6f : from + c.forward;
            _spray.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from + Vector3.up * 0.4f));
            if (!_spray.isPlaying) _spray.Play();
            Hose(dt);
        }

        void Add(Shot s) => _shots.Add(s);

        /// True once the end card has been on screen for its full duration (used by the frame recorder).
        public bool Finished => _i == _shots.Count - 1 && _t >= _shots[_i].dur;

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
            if (_spray && s.tick != (Action<float>)Spray) _spray.Stop();
            if (tic)
            {
                bool on = s.thermal && !s.black;
                if (on != tic.Equipped) tic.SetEquipped(on);
                tic.ForceAim = on;
                tic.HideDeviceUI = s.full;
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
            float u = Mathf.Clamp01(_t / Mathf.Max(0.01f, Mathf.Min(s.dur * 0.5f, 1.2f))); // arrive fast so the spot meter reads the subject while it is talked about; then hold
            u = u * u * (3f - 2f * u);
            Vector3 pos = Vector3.Lerp(_fromPos, s.pos, u);
            Vector3 look = s.follow ? s.follow.position + Vector3.up * 1.1f : s.look;
            _curLook = Vector3.Lerp(_fromLook, look, u);
            // a little "handheld" life, plus a slow drift so held shots never freeze
            float tt = Time.time;
            Vector3 hand = new Vector3(Mathf.PerlinNoise(tt * 0.6f, 1.3f) - 0.5f, Mathf.PerlinNoise(2.1f, tt * 0.5f) - 0.5f, 0f) * 0.05f;
            cam.transform.position = pos + cam.transform.TransformDirection(hand);
            cam.transform.rotation = Quaternion.LookRotation(_curLook - pos + Vector3.up * (Mathf.PerlinNoise(tt * 0.4f, 7f) - 0.5f) * 0.04f);
            cam.fieldOfView = Mathf.Lerp(_fromFov, s.fov, u);

            if (s.palette != null && tic) { var m = s.palette(_t); if (m.HasValue) tic.SetMode(m.Value); }
            s.tick?.Invoke(Time.deltaTime);

            // the TIC raises the sensor from its owner's "eye" (owner position + 1.62 m up, 0.25 m forward)
            if (_spray && s.tick != (Action<float>)Spray) _spray.Stop();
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
                float a = Mathf.Clamp01(_t / 0.6f) * Mathf.Clamp01((s.dur - _t) / 0.6f + (_i == _shots.Count - 1 ? 1f : 0f));
                FireBackdrop(W, H, a);
                var m0 = GUI.matrix;
                if (s.punch)
                {
                    // slam: starts big, snaps to size
                    float k = Mathf.Clamp01(_t / 0.22f);
                    float sc = Mathf.Lerp(2.6f, 1f, 1f - (1f - k) * (1f - k)) + Mathf.Sin(Mathf.Clamp01((_t - 0.22f) / 0.3f) * Mathf.PI) * 0.06f;
                    GUIUtility.ScaleAroundPivot(new Vector2(sc, sc), new Vector2(W * 0.5f, H * 0.5f - 55));
                    a = 1f;
                }
                FireText(new Rect(0, H * 0.5f - 110, W, 110), s.title, _card, a);
                GUI.matrix = m0;
                Hazard(new Rect(W * 0.5f - 260, H * 0.5f + 6, 520, 12), a);
                if (!string.IsNullOrEmpty(s.body) && (!_hideCaptions || s.punch || _i == _shots.Count - 1))
                {
                    GUI.color = new Color(1f, 0.85f, 0.55f, a);
                    GUI.Label(new Rect(W * 0.15f, H * 0.5f + 30, W * 0.7f, 120), s.body, _cardSub);
                }
                if (s.punch && _t < 0.35f) { GUI.color = new Color(1f, 0.6f, 0.2f, (0.35f - _t) * 1.6f); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture); }
                GUI.color = old;
                return;
            }

            if (s.full && tic && tic.Equipped && tic.Sensor && tic.Sensor.Texture) DrawFullThermal(s, W, H);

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
            if (!TrailerFrameRecorder.Active) GUI.Label(new Rect(0, bar * 0.5f - 10, W - 24, 20), "SPACE skip · R replay · H text", _hint);
            if (s.thermal && tic && tic.Equipped) ModeChip(new Rect(W * 0.5f - 170, bar * 0.5f - 17, 340, 34));

            // chapter stamp: a hazard-taped strip slides in with a burning title, for the first seconds of a chapter
            if (!string.IsNullOrEmpty(s.chapter) && _t < 2.4f)
            {
                float a = Mathf.Clamp01(_t / 0.25f) * Mathf.Clamp01((2.4f - _t) / 0.4f);
                float slide = (1f - Mathf.Clamp01(_t / 0.3f)) * W * 0.3f;
                var strip = new Rect(-20 + slide, H * 0.40f, W + 40, 120);
                GUI.color = new Color(0.05f, 0.02f, 0.01f, 0.82f * a); GUI.DrawTexture(strip, Texture2D.whiteTexture);
                Hazard(new Rect(strip.x, strip.y - 10, strip.width, 10), a);
                Hazard(new Rect(strip.x, strip.yMax, strip.width, 10), a);
                FireText(new Rect(slide, strip.y + 10, W, 100), s.chapter, _card, a);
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

        // ------------------------------------------------------------ fire-themed title graphics (procedural, no assets)

        Texture2D _glow, _stripes;
        Vector4[] _embers; // x, y (0..1 screen), speed, size

        void FireBackdrop(float W, float H, float a)
        {
            var old = GUI.color;
            GUI.color = new Color(0.03f, 0.01f, 0.005f, 1f); GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            if (!_glow)
            {
                _glow = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                for (int i = 0; i < 64; i++)
                {
                    float v = i / 63f; // 0 = bottom
                    float k = Mathf.Pow(1f - v, 2.2f);
                    _glow.SetPixel(0, i, new Color(Mathf.Lerp(0.6f, 1f, k), Mathf.Lerp(0.05f, 0.45f, k * k), 0.02f, k));
                }
                _glow.Apply();
            }
            // heat glow from below, flickering like a fire behind the frame
            float flick = 0.75f + 0.25f * Mathf.PerlinNoise(Time.time * 3f, 0.3f);
            GUI.color = new Color(1, 1, 1, a * flick);
            GUI.DrawTexture(new Rect(0, H * 0.35f, W, H * 0.65f), _glow);
            // rising embers
            if (_embers == null)
            {
                var rnd = new System.Random(7);
                _embers = new Vector4[90];
                for (int i = 0; i < _embers.Length; i++)
                    _embers[i] = new Vector4((float)rnd.NextDouble(), (float)rnd.NextDouble(), 0.05f + (float)rnd.NextDouble() * 0.12f, 2f + (float)rnd.NextDouble() * 4f);
            }
            for (int i = 0; i < _embers.Length; i++)
            {
                var e = _embers[i];
                float y = Mathf.Repeat(e.y - Time.time * e.z, 1f);
                float x = e.x + Mathf.Sin(Time.time * 1.3f + i) * 0.01f;
                float life = Mathf.SmoothStep(0f, 1f, y) * (0.5f + 0.5f * Mathf.Sin(Time.time * 9f + i * 1.7f));
                GUI.color = new Color(1f, Mathf.Lerp(0.3f, 0.75f, life), 0.1f, a * life);
                GUI.DrawTexture(new Rect(x * W, y * H, e.w, e.w), Texture2D.whiteTexture);
            }
            GUI.color = old;
        }

        /// Yellow/black hazard tape, scrolling slowly.
        void Hazard(Rect r, float a)
        {
            if (!_stripes)
            {
                _stripes = new Texture2D(32, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                for (int x = 0; x < 32; x++)
                    for (int y = 0; y < 32; y++)
                        _stripes.SetPixel(x, y, ((x + y) / 16) % 2 == 0 ? new Color(1f, 0.78f, 0.05f) : new Color(0.06f, 0.05f, 0.04f));
                _stripes.Apply();
            }
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, a);
            GUI.DrawTextureWithTexCoords(r, _stripes, new Rect(Time.time * 0.25f, 0f, r.width / r.height, 1f));
            GUI.color = old;
        }

        /// Burning title: dark-red glow, orange body, flickering yellow-white core.
        void FireText(Rect r, string text, GUIStyle style, float a)
        {
            var old = GUI.color;
            float f = Mathf.PerlinNoise(Time.time * 6f, 1.7f);
            GUI.color = new Color(0.6f, 0.05f, 0f, 0.6f * a);
            for (int i = 0; i < 8; i++)
            {
                float ang = i * Mathf.PI / 4f;
                GUI.Label(new Rect(r.x + Mathf.Cos(ang) * 4f, r.y + Mathf.Sin(ang) * 4f - 2f, r.width, r.height), text, style);
            }
            GUI.color = new Color(1f, 0.45f, 0.05f, a);
            GUI.Label(new Rect(r.x, r.y + 2f, r.width, r.height), text, style);
            GUI.color = new Color(1f, Mathf.Lerp(0.8f, 0.95f, f), Mathf.Lerp(0.45f, 0.75f, f), a);
            GUI.Label(r, text, style);
            GUI.color = old;
        }

        GUIStyle _bigTemp;

        /// Full-screen live sensor image (same display material as the device), optionally revealed by a scan-line wipe.
        void DrawFullThermal(Shot s, float W, float H)
        {
            float w = s.wipe ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_t - 0.15f) / 0.8f)) : 1f;
            if (w <= 0f) return;
            if (Event.current.type == EventType.Repaint)
            {
                // sensor is 4:3, screen ~16:9 → crop top/bottom instead of stretching
                float srcH = Mathf.Clamp01((4f / 3f) / (W / H));
                Graphics.DrawTexture(new Rect(0, 0, W * w, H), tic.Sensor.Texture, new Rect(0f, (1f - srcH) * 0.5f, w, srcH), 0, 0, 0, 0, tic.DisplayMaterial);
            }
            var old = GUI.color;
            if (w < 1f)
            {
                GUI.color = new Color(1f, 0.6f, 0.15f, 0.9f); GUI.DrawTexture(new Rect(W * w - 3, 0, 6, H), Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.6f, 0.15f, 0.25f); GUI.DrawTexture(new Rect(W * w - 40, 0, 40, H), Texture2D.whiteTexture);
            }
            // minimal HUD: centre box + big spot reading
            GUI.color = Color.white;
            float cx = W * 0.5f, cy = H * 0.5f, b = 26f;
            foreach (var r in new[] { new Rect(cx - b, cy - b, b * 2, 2), new Rect(cx - b, cy + b - 2, b * 2, 2), new Rect(cx - b, cy - b, 2, b * 2), new Rect(cx + b - 2, cy - b, 2, b * 2) })
                GUI.DrawTexture(r, Texture2D.whiteTexture);
            if (_bigTemp == null) _bigTemp = new GUIStyle(_card) { fontSize = 54, alignment = TextAnchor.MiddleLeft };
            float c = tic.Sensor.CenterTemperature;
            if (!float.IsNaN(c) && w >= 1f) GUI.Label(new Rect(40, H * 0.9f - 96, 400, 80), Mathf.RoundToInt(c) + " °C", _bigTemp);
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
