using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// Handheld firefighting thermal imaging camera, modelled on real NFPA-1801-style TICs:
    ///  • FIRE (default): white-hot greyscale with automatic HIGH/LOW sensitivity and absolute-temperature colourisation
    ///    of dangerous heat (yellow ≥150 °C → orange ≥260 °C → red ≥450 °C);
    ///  • SEARCH: fixed 20–40 °C window – bodies (and anything body-warm…) glow white;
    ///  • HEAT SEEKER: greyscale with the hottest 15 % of the scene painted;
    ///  • IRONBOW: classic colour palette.
    /// Screen UI like a real device: mode, sensitivity badge, battery, spot box with reading, temperature bar with spot marker.
    /// The image itself comes from ThermalCameraRenderer; nothing here identifies what a hot spot "is".
    /// </summary>
    [DefaultExecutionOrder(120)] // after animation/shake so the device follows the final pose
    public class ThermalCameraController : MonoBehaviour
    {
        public enum TicMode { Fire, WhiteHot, BlackHot, Ironbow }
        public enum RangeMode { Auto, HighSens, LowSens, Manual }

        [SerializeField] ThermalCameraRenderer sensor;
        [SerializeField] Transform device;
        [SerializeField] Renderer screen;
        [SerializeField] Material displayTemplate;
        [Tooltip("Bone the device is held at (chest). Falls back to the character root.")]
        [SerializeField] Transform holdBone;
        [SerializeField] Vector3 holdOffset = new Vector3(0.25f, -0.05f, 0.38f);
        [SerializeField] TicMode mode = TicMode.Fire;
        [SerializeField, Range(0f, 0.2f)] float noise = 0.03f;
        [SerializeField] bool equippedOnStart;
        [Header("Fire mode colourisation (°C)")]
        [SerializeField] float colourFrom = 150f, orangeFrom = 260f, redAt = 450f;
        [Header("Sensitivity")]
        [Tooltip("HIGH sensitivity tops out here (°C).")]
        [SerializeField] float highSensMax = 150f;
        [SerializeField] float lowSensMax = 650f;
        [Tooltip("Switch to LOW sensitivity when this fraction of the image is hotter than 150 °C (back at half).")]
        [SerializeField] float lowSensTrigger = 0.03f;

        [Header("Input")]
        [SerializeField] InputAction equip = new InputAction("ThermalEquip", InputActionType.Button);
        [SerializeField] InputAction aim = new InputAction("ThermalAim", InputActionType.Button);
        [SerializeField] InputAction cycleRange = new InputAction("ThermalRange", InputActionType.Value);
        [SerializeField] InputAction cyclePalette = new InputAction("ThermalPalette", InputActionType.Button);
        [SerializeField] InputAction toggleDebug = new InputAction("ThermalDebug", InputActionType.Button);
        [SerializeField] InputAction ping = new InputAction("ThermalPing", InputActionType.Button);
        [Tooltip("MANUAL range: shift window (-1/+1) and change span (-1/+1).")]
        [SerializeField] InputAction manualShift = new InputAction("ThermalShift", InputActionType.Value);
        [SerializeField] InputAction manualSpan = new InputAction("ThermalSpan", InputActionType.Value);

        static readonly string[] ModeNames = { "FIRE", "WHITE HOT", "BLACK HOT", "IRONBOW" };
        static readonly string[] RangeNames = { "AUTO", "HI SENS", "LO SENS", "MANUAL" };
        static readonly string[] ModeHints =
        {
            "white = hot · colour = dangerous heat",
            "bright = hot",
            "dark = hot",
            "colour palette (display only)",
        };

        static readonly int MinId = Shader.PropertyToID("_MinT"), MaxId = Shader.PropertyToID("_MaxT"),
            PalId = Shader.PropertyToID("_Palette"), TexId = Shader.PropertyToID("_MainTex"),
            NoiseId = Shader.PropertyToID("_Noise"), ResId = Shader.PropertyToID("_Res"), GammaId = Shader.PropertyToID("_Gamma"),
            ModeId = Shader.PropertyToID("_Mode"), C1Id = Shader.PropertyToID("_C1"), C2Id = Shader.PropertyToID("_C2"), C3Id = Shader.PropertyToID("_C3");

        Material _display;
        RangeMode _range = RangeMode.Auto;
        float _manualLo = 20f, _manualHi = 40f;
        bool _lowSens;
        float _minT = 15f, _maxT = 40f;
        bool _debug;
        GUIStyle _style, _big, _small, _badge;
        string _readout = "— —";
        float _spot = float.NaN;
        float _nextLabel, _battery = 1f;
        Camera _eye;
        Texture2D _scaleTex;

        public bool Equipped { get; private set; }
        public bool Aiming { get; private set; }
        /// True while the local player looks through a thermal camera – other HUD layers hide world labels then.
        public static bool LocalAiming { get; private set; }
        /// Raise the camera without input (AI, tests, cutscenes).
        public bool ForceAim { get; set; }
        /// Cinematics: keep the sensor running but let another script present the image (no device bezel / HUD).
        public bool HideDeviceUI { get; set; }
        public ThermalCameraRenderer Sensor => sensor;
        public Material DisplayMaterial => _display;
        public float RangeMin => _minT;
        public float RangeMax => _maxT;
        public TicMode Mode => mode;
        public bool LowSensitivity => _lowSens;

        void Awake()
        {
            _display = new Material(displayTemplate) { name = "ThermalDisplay (instance)" };
            if (screen) screen.sharedMaterial = _display;
            Default(equip, "<Keyboard>/c", "<Gamepad>/dpad/up");
            Default(aim, "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            Default(cycleRange, "<Mouse>/scroll/y", null);
            Default(cyclePalette, "<Keyboard>/x", "<Gamepad>/dpad/right");
            Default(toggleDebug, "<Keyboard>/f3", null);
            Default(ping, "<Mouse>/middleButton", "<Gamepad>/rightStickPress");
            if (manualShift.bindings.Count == 0) manualShift.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftBracket").With("Positive", "<Keyboard>/rightBracket");
            if (manualSpan.bindings.Count == 0) manualSpan.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/minus").With("Positive", "<Keyboard>/equals");
            SetEquipped(equippedOnStart);
        }

        static void Default(InputAction a, string kb, string pad)
        {
            if (a.bindings.Count > 0) return;
            a.AddBinding(kb);
            if (pad != null) a.AddBinding(pad);
        }

        void Start() { if (sensor) sensor.Owner = GetComponent<ThermalBody>(); }

        void OnEnable()
        {
            equip.performed += OnEquip; cyclePalette.performed += OnPalette; toggleDebug.performed += OnDebug; ping.performed += OnPing;
            cycleRange.performed += OnScroll;
            equip.Enable(); aim.Enable(); cycleRange.Enable(); cyclePalette.Enable(); toggleDebug.Enable(); ping.Enable(); manualShift.Enable(); manualSpan.Enable();
        }

        void OnDisable()
        {
            equip.performed -= OnEquip; cyclePalette.performed -= OnPalette; toggleDebug.performed -= OnDebug; ping.performed -= OnPing;
            cycleRange.performed -= OnScroll;
            equip.Disable(); aim.Disable(); cycleRange.Disable(); cyclePalette.Disable(); toggleDebug.Disable(); ping.Disable(); manualShift.Disable(); manualSpan.Disable();
            if (LocalAiming && Aiming) LocalAiming = false;
        }

        void OnDestroy()
        {
            if (_display) Destroy(_display);
            if (_agcTex) Destroy(_agcTex);
            if (_scaleTex) Destroy(_scaleTex);
        }

        // ------------------------------------------------------------ automatic gain (histogram curve from the sensor)

        Texture2D _agcTex;
        readonly float[] _agc = new float[ThermalCameraRenderer.EqBins];
        static readonly int EqId = Shader.PropertyToID("_EqLut"), UseEqId = Shader.PropertyToID("_UseEq");

        void UpdateAgcCurve(bool on)
        {
            _display.SetFloat(UseEqId, on ? 1f : 0f);
            if (!on) return;
            if (!_agcTex)
            {
                _agcTex = new Texture2D(ThermalCameraRenderer.EqBins, 1, TextureFormat.RFloat, false, true)
                    { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                for (int i = 0; i < _agc.Length; i++) _agc[i] = i / (_agc.Length - 1f);
            }
            var target = sensor.EqualizationCurve;
            float k = 1f - Mathf.Exp(-Time.deltaTime * 3f);
            for (int i = 0; i < _agc.Length; i++) _agc[i] = Mathf.Lerp(_agc[i], target[i], k);
            _agcTex.SetPixelData(_agc, 0);
            _agcTex.Apply(false);
            _display.SetTexture(EqId, _agcTex);
        }

        // manual and locked ranges are strictly linear (what you set is what you get); AGC curve only in AUTO
        static ThermalPaletteType PaletteFor(TicMode m) => m == TicMode.BlackHot ? ThermalPaletteType.BlackHot : m == TicMode.Ironbow ? ThermalPaletteType.Ironbow : ThermalPaletteType.WhiteHot;

        // FIRE mode stays linear like firefighter TICs: room-temperature background stays dark, people and heat stand out.
        // Histogram equalisation (AGC curve) is only used for the other palettes.
        bool UsesAgc => _range == RangeMode.Auto && sensor.HasSceneStats && mode != TicMode.Fire;

        // ------------------------------------------------------------ input

        void OnEquip(InputAction.CallbackContext _) => SetEquipped(!Equipped);
        void OnPalette(InputAction.CallbackContext _) => CyclePalette();
        void OnDebug(InputAction.CallbackContext _) => _debug = !_debug;
        void OnPing(InputAction.CallbackContext _) => Ping();
        void OnScroll(InputAction.CallbackContext c)
        {
            float v = c.ReadValue<float>();
            if (!Equipped || Mathf.Abs(v) < 0.01f) return;
            _range = (RangeMode)(((int)_range + (v > 0 ? 1 : 3)) % 4); // AUTO → HI → LO → MANUAL
        }

        readonly ThermalPing[] _pings = new ThermalPing[6];
        int _nextPing;

        /// Marks the spot under the crosshair with the sampled temperature (aiming only).
        public bool Ping()
        {
            if (!Equipped || !Aiming) return false;
            Vector3 dir = sensor.Rotation * Vector3.forward;
            if (!Physics.Raycast(sensor.Position, dir, out RaycastHit hit, 60f, ~0, QueryTriggerInteraction.Ignore)) return false;
            var p = _pings[_nextPing];
            if (!p) { p = new GameObject("ThermalPing").AddComponent<ThermalPing>(); _pings[_nextPing] = p; }
            _nextPing = (_nextPing + 1) % _pings.Length;
            p.Place(hit.point, sensor.CenterTemperature, name.Replace("Firefighter_", ""));
            return true;
        }

        // ------------------------------------------------------------ public API (AI, tests, other systems)

        public void SetEquipped(bool on)
        {
            Equipped = on;
            if (device) device.gameObject.SetActive(on);
            if (sensor) sensor.enabled = on;
            if (!on) { Aiming = false; LocalAiming = false; }
        }

        /// X cycles FIRE → BLACK HOT → IRONBOW. Plain WHITE HOT is left out: FIRE already is white-hot below 150 °C,
        /// plus the danger colours above it, so a separate white-hot step only adds a near-identical image.
        public void CyclePalette() => mode = mode == TicMode.Fire ? TicMode.BlackHot : mode == TicMode.BlackHot ? TicMode.Ironbow : TicMode.Fire;
        public void SetMode(TicMode m) => mode = m;
        /// 0 = auto, 1 = high, 2 = low sensitivity.
        public void SetRangeMode(int index) => _range = (RangeMode)Mathf.Clamp(index, 0, 3);
        public RangeMode Range => _range;
        public void SetManualRange(float lo, float hi) { _manualLo = Mathf.Min(lo, hi - 2f); _manualHi = Mathf.Max(hi, lo + 2f); _range = RangeMode.Manual; }

        // ------------------------------------------------------------ per frame

        void LateUpdate()
        {
            if (!Equipped) return;
            Aiming = aim.IsPressed() || ForceAim;
            LocalAiming = Aiming;
            _battery = Mathf.Max(0.12f, _battery - Time.deltaTime / 1800f); // cosmetic: ~30 min to "low"

            // device in hand (moves with the animated / shaking chest)
            Transform b = holdBone ? holdBone : transform;
            Vector3 handPos = b.position + transform.TransformDirection(holdOffset) + (holdBone ? Vector3.zero : Vector3.up * 1.1f);
            device.SetPositionAndRotation(handPos, transform.rotation);

            // sensor: from the device, or from the eye when raised
            if (!_eye) _eye = Camera.main;
            if (Aiming && _eye)
            {
                sensor.Position = transform.position + Vector3.up * 1.62f + transform.forward * 0.25f;
                sensor.Rotation = _eye.transform.rotation;
            }
            else { sensor.Position = device.position + device.forward * 0.1f; sensor.Rotation = device.rotation; }

            // sensitivity: like real TICs, flip to LOW when a meaningful part of the image is very hot (with hysteresis)
            if (_range == RangeMode.Auto && sensor.HasSceneStats)
            {
                if (!_lowSens && sensor.HotFraction > lowSensTrigger) _lowSens = true;
                else if (_lowSens && sensor.HotFraction < lowSensTrigger * 0.5f) _lowSens = false;
            }
            else _lowSens = _range == RangeMode.LowSens;
            ManualKeys();

            // display range
            float lo, hi;
            float sMin = sensor.HasSceneStats ? sensor.SceneMin : 10f, sMax = sensor.HasSceneStats ? sensor.SceneMax : 40f;
            switch (_range)
            {
                case RangeMode.Manual: lo = _manualLo; hi = _manualHi; break;           // user sets the window: nothing adapts
                case RangeMode.HighSens: lo = Mathf.Max(-20f, sMin); hi = highSensMax; break;
                case RangeMode.LowSens: lo = Mathf.Max(-20f, sMin); hi = lowSensMax; break;
                default: // AUTO: robust scene range; in FIRE mode capped by the active sensitivity like a real TIC
                    lo = Mathf.Max(-20f, sMin);
                    hi = mode == TicMode.Fire ? (_lowSens ? lowSensMax : Mathf.Clamp(sMax, lo + 15f, highSensMax)) : Mathf.Max(sMax, sMin + 15f);
                    break;
            }
            float k = 1f - Mathf.Exp(-Time.deltaTime * 4f);
            _minT = Mathf.Lerp(_minT, lo, k);
            _maxT = Mathf.Lerp(_maxT, hi, k);

            _display.SetTexture(TexId, sensor.Texture);
            _display.SetTexture(PalId, ThermalPalette.Get(PaletteFor(mode)));
            _display.SetFloat(ModeId, mode == TicMode.Fire ? 1f : 0f);
            _display.SetFloat(C1Id, colourFrom); _display.SetFloat(C2Id, orangeFrom); _display.SetFloat(C3Id, redAt);
            _display.SetFloat(MinId, _minT);
            _display.SetFloat(MaxId, _maxT);
            _display.SetFloat(NoiseId, noise);
            _display.SetFloat(GammaId, 1f);
            UpdateAgcCurve(UsesAgc);
            _display.SetVector(ResId, new Vector4(sensor.Resolution.x, sensor.Resolution.y, 0, 0));

            if (Time.unscaledTime >= _nextLabel)
            {
                _nextLabel = Time.unscaledTime + 0.25f;
                float c = sensor.CenterTemperature;
                bool valid = sensor.ReadbackSupported && !float.IsNaN(c) && c > -15f;
                _spot = valid ? c : float.NaN;
                _readout = !sensor.ReadbackSupported ? "n/a" : valid ? Mathf.RoundToInt(c) + "°C" : "— —";
            }
        }

        /// Held [ / ] move the MANUAL window (8 °C/s), - / = widen or narrow it. Any change switches to MANUAL.
        void ManualKeys()
        {
            float sh = manualShift.ReadValue<float>(), sp = manualSpan.ReadValue<float>();
            if (Mathf.Abs(sh) < 0.1f && Mathf.Abs(sp) < 0.1f) return;
            if (_range != RangeMode.Manual) { _manualLo = Mathf.Round(_minT); _manualHi = Mathf.Round(_maxT); _range = RangeMode.Manual; }
            float d = sh * 8f * Time.deltaTime, w = sp * 12f * Time.deltaTime;
            _manualLo = Mathf.Clamp(_manualLo + d - w, -20f, 1000f);
            _manualHi = Mathf.Clamp(_manualHi + d + w, _manualLo + 2f, 1200f);
        }

        // ------------------------------------------------------------ colours (CPU mirror of the display shader, for the scale bar)

        Color ColourAt(float t)
        {
            float lin = Mathf.Clamp01((t - _minT) / Mathf.Max(0.01f, _maxT - _minT));
            float n = lin;
            if (UsesAgc && _agcTex) n = _agc[Mathf.Clamp(Mathf.RoundToInt(lin * (_agc.Length - 1)), 0, _agc.Length - 1)];
            if (mode != TicMode.Fire) return ThermalPalette.Get(PaletteFor(mode)).GetPixelBilinear(n, 0.5f);
            var g = new Color(n, n, n);
            if (mode == TicMode.Fire && t >= colourFrom)
            {
                var y = new Color(1f, 0.95f, 0.2f); var o = new Color(1f, 0.55f, 0.05f); var r = new Color(0.95f, 0.05f, 0.02f);
                return t < orangeFrom ? Color.Lerp(y, o, (t - colourFrom) / (orangeFrom - colourFrom)) : Color.Lerp(o, r, (t - orangeFrom) / (redAt - orangeFrom));
            }
            return g;
        }

        void UpdateScaleTexture()
        {
            if (!_scaleTex) _scaleTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int i = 0; i < 64; i++) _scaleTex.SetPixel(0, i, ColourAt(Mathf.Lerp(_minT, _maxT, i / 63f)));
            _scaleTex.Apply(false);
        }

        // ------------------------------------------------------------ UI

        void OnGUI()
        {
            if (!Equipped) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 13, normal = { textColor = Color.white } };
                _small = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = new Color(1, 1, 1, 0.8f) } };
                _big = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = Color.white } };
                _badge = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.black } };
            }
            if (Aiming) { if (!HideDeviceUI) DrawDeviceScreen(); }
            else
            {
                var chip = new Rect(Screen.width - 250, Screen.height - 46, 232, 28);
                FlameAndBlame.Gameplay.HudStyle.Panel(chip, new Color(1f, 0.45f, 0.1f));
                GUI.Label(new Rect(chip.x + 12, chip.y + 5, 220, 20), $"TIC  {ModeNames[(int)mode]}   ·   RMB to look", _style);
            }
            if (_debug) DrawDebug();
        }

        void DrawDeviceScreen()
        {
            if (Event.current.type != EventType.Repaint) return;
            float h = Screen.height * 0.7f, w = h * sensor.Resolution.x / sensor.Resolution.y;
            var img = new Rect((Screen.width - w) * 0.5f - 24f, (Screen.height - h) * 0.45f, w, h);
            const float top = 30f, bottom = 26f, side = 64f, pad = 10f;
            var bezel = new Rect(img.x - pad, img.y - top, img.width + side + pad * 2, img.height + top + bottom);

            // dim the world behind so the eye goes to the device
            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.45f); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            // rugged device body
            GUI.color = new Color(0.09f, 0.09f, 0.1f, 0.97f); GUI.DrawTexture(bezel, Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.45f, 0.05f, 1f); GUI.DrawTexture(new Rect(bezel.x, bezel.y, bezel.width, 3), Texture2D.whiteTexture);
            GUI.color = old;

            Graphics.DrawTexture(img, sensor.Texture, _display);

            // status bar: mode · sensitivity · battery
            float y0 = bezel.y + 7f;
            GUI.Label(new Rect(img.x, y0 - 1, 200, 20), ModeNames[(int)mode], _style);
            bool showSens = true;
            if (showSens)
            {
                var sr = new Rect(img.x + 110, y0, 74, 17);
                bool manual = _range == RangeMode.Manual;
                GUI.color = manual ? new Color(0.85f, 0.85f, 0.85f) : _lowSens ? new Color(1f, 0.6f, 0.1f) : new Color(0.6f, 0.9f, 1f);
                GUI.DrawTexture(sr, Texture2D.whiteTexture);
                GUI.color = old;
                GUI.Label(sr, manual ? "MANUAL" : (_lowSens ? "LO SENS" : "HI SENS"), _badge);
                GUI.Label(new Rect(sr.xMax + 8, y0 - 1, 160, 20), _range == RangeMode.Auto ? "auto" : manual ? $"{_manualLo:0}–{_manualHi:0}°C" : "locked", _small);
            }
            DrawBattery(new Rect(bezel.xMax - 52, y0 + 2, 34, 14));

            // spot box (centre) + big reading
            float cx = img.center.x, cy = img.center.y, s = 22f;
            DrawFrame(new Rect(cx - s - 1, cy - s - 1, s * 2 + 2, s * 2 + 2), 4f, new Color(0, 0, 0, 0.8f));
            DrawFrame(new Rect(cx - s, cy - s, s * 2, s * 2), 2f, Color.white);
            GUI.color = new Color(0, 0, 0, 0.5f); GUI.DrawTexture(new Rect(img.x + 8, img.y + 8, 132, 40), Texture2D.whiteTexture); GUI.color = old;
            GUI.Label(new Rect(img.x + 16, img.y + 10, 130, 36), _readout, _big);

            // temperature bar with spot marker
            UpdateScaleTexture();
            var bar = new Rect(img.xMax + 14, img.y + 20, 16, img.height - 40);
            GUI.DrawTexture(bar, _scaleTex);
            DrawFrame(bar, 1f, new Color(1, 1, 1, 0.6f));
            GUI.Label(new Rect(bar.xMax + 4, bar.y - 9, 50, 18), Mathf.RoundToInt(_maxT) + "°", _small);
            GUI.Label(new Rect(bar.xMax + 4, bar.yMax - 9, 50, 18), Mathf.RoundToInt(_minT) + "°", _small);
            if (mode == TicMode.Fire && _maxT > colourFrom)
            {
                float yc = Mathf.Lerp(bar.yMax, bar.y, Mathf.InverseLerp(_minT, _maxT, colourFrom));
                GUI.color = new Color(1f, 0.85f, 0.2f); GUI.DrawTexture(new Rect(bar.x - 4, yc, bar.width + 8, 1), Texture2D.whiteTexture); GUI.color = old;
                GUI.Label(new Rect(bar.xMax + 4, yc - 9, 50, 18), Mathf.RoundToInt(colourFrom) + "°", _small);
            }
            if (!float.IsNaN(_spot))
            {
                float ys = Mathf.Lerp(bar.yMax, bar.y, Mathf.Clamp01(Mathf.InverseLerp(_minT, _maxT, _spot)));
                GUI.Label(new Rect(bar.x - 16, ys - 10, 16, 20), "▶", _style);
            }

            // bottom hint
            GUI.Label(new Rect(img.x, img.yMax + 5, img.width + side, 18),
                $"{ModeHints[(int)mode]}      X palette · wheel range · [ ] - = manual · MMB ping · F3 debug", _small);
        }

        void DrawBattery(Rect r)
        {
            var old = GUI.color;
            DrawFrame(r, 1f, Color.white);
            GUI.color = Color.white; GUI.DrawTexture(new Rect(r.xMax, r.y + 4, 2, r.height - 8), Texture2D.whiteTexture);
            GUI.color = _battery > 0.3f ? new Color(0.4f, 1f, 0.5f) : new Color(1f, 0.3f, 0.2f);
            GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, (r.width - 4) * _battery, r.height - 4), Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void DrawFrame(Rect r, float t, Color c)
        {
            var old = GUI.color; GUI.color = c;
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.yMax - t, r.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x, r.y, t, r.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.xMax - t, r.y, t, r.height), Texture2D.whiteTexture);
            GUI.color = old;
        }

        void DrawDebug()
        {
            var cam = Camera.main;
            if (!cam) return;
            var bodies = ThermalSimulation.Bodies;
            for (int i = 0; i < bodies.Count; i++)
            {
                var b = bodies[i];
                Vector3 p = b.GetBounds().center;
                if ((p - cam.transform.position).sqrMagnitude > 400f) continue;
                Vector3 sp = cam.WorldToScreenPoint(p);
                if (sp.z < 0) continue;
                string wet = b.wetness > 0.01f ? " wet " + b.wetness.ToString("0.0") : "";
                GUI.Label(new Rect(sp.x - 60, Screen.height - sp.y, 160, 40),
                    b.name + "\n" + b.Temperature.ToString("0.0") + "°C e=" + b.Emissivity.ToString("0.00") + wet, _style);
            }
            GUI.Label(new Rect(10, Screen.height - 60, 900, 50),
                $"[THERMAL DEBUG] {ModeNames[(int)mode]} · {RangeNames[(int)_range]} {_minT:0}–{_maxT:0}°C (raw {sensor.RawMin:0}–{sensor.RawMax:0}) · RT {sensor.Resolution.x}x{sensor.Resolution.y} · mirrors {sensor.MirrorsActive} · hot {sensor.HotFraction:P0} · bodies {bodies.Count}", _style);
        }

        public void Configure(ThermalCameraRenderer s, Transform dev, Renderer scr, Material template, Transform bone, bool startEquipped)
        {
            sensor = s; device = dev; screen = scr; displayTemplate = template; holdBone = bone; equippedOnStart = startEquipped;
        }
    }
}
