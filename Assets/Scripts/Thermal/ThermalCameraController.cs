using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// Handheld thermal imaging camera: equip/unequip, raise to eye level (aim), palette and range selection,
    /// device screen + enlarged view, sampled centre-spot temperature, optional debug overlay.
    /// The image itself comes from ThermalCameraRenderer; nothing here identifies what a hot spot "is".
    /// </summary>
    [DefaultExecutionOrder(120)] // after animation/shake so the device follows the final pose
    public class ThermalCameraController : MonoBehaviour
    {
        [SerializeField] ThermalCameraRenderer sensor;
        [SerializeField] Transform device;
        [SerializeField] Renderer screen;
        [SerializeField] Material displayTemplate;
        [Tooltip("Bone the device is held at (chest). Falls back to the character root.")]
        [SerializeField] Transform holdBone;
        [SerializeField] Vector3 holdOffset = new Vector3(0.25f, -0.05f, 0.38f);
        [SerializeField] ThermalPaletteType palette = ThermalPaletteType.Ironbow;
        [SerializeField, Range(0f, 0.2f)] float noise = 0.035f;
        [SerializeField] bool equippedOnStart;

        [Header("Input")]
        [SerializeField] InputAction equip = new InputAction("ThermalEquip", InputActionType.Button);
        [SerializeField] InputAction aim = new InputAction("ThermalAim", InputActionType.Button);
        [SerializeField] InputAction cycleRange = new InputAction("ThermalRange", InputActionType.Value);
        [SerializeField] InputAction cyclePalette = new InputAction("ThermalPalette", InputActionType.Button);
        [SerializeField] InputAction toggleDebug = new InputAction("ThermalDebug", InputActionType.Button);

        struct RangeMode { public string Label; public float Min, Max; public bool Auto; }
        static readonly RangeMode[] Ranges =
        {
            new RangeMode { Label = "AUTO", Auto = true },
            new RangeMode { Label = "LOW 10–45°C", Min = 10f, Max = 45f },
            new RangeMode { Label = "MID 0–150°C", Min = 0f, Max = 150f },
            new RangeMode { Label = "HIGH 0–650°C", Min = 0f, Max = 650f },
        };

        static readonly int MinId = Shader.PropertyToID("_MinT"), MaxId = Shader.PropertyToID("_MaxT"),
            PalId = Shader.PropertyToID("_Palette"), TexId = Shader.PropertyToID("_MainTex"),
            NoiseId = Shader.PropertyToID("_Noise"), ResId = Shader.PropertyToID("_Res"), GammaId = Shader.PropertyToID("_Gamma");

        Material _display;
        int _range;
        float _minT = 15f, _maxT = 40f;
        bool _debug;
        GUIStyle _style, _big;
        string _paletteLabel, _rangeLabel, _readout = "--.-°C";
        float _nextLabel;
        Camera _eye;

        public bool Equipped { get; private set; }
        public bool Aiming { get; private set; }
        /// Raise the camera without input (AI, tests, cutscenes).
        public bool ForceAim { get; set; }
        public ThermalCameraRenderer Sensor => sensor;
        public Material DisplayMaterial => _display;
        public float RangeMin => _minT;
        public float RangeMax => _maxT;

        void Awake()
        {
            _display = new Material(displayTemplate) { name = "ThermalDisplay (instance)" };
            if (screen) screen.sharedMaterial = _display;
            Default(equip, "<Keyboard>/c", "<Gamepad>/dpad/up");
            Default(aim, "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            Default(cycleRange, "<Mouse>/scroll/y", null);
            Default(cyclePalette, "<Keyboard>/x", "<Gamepad>/dpad/right");
            Default(toggleDebug, "<Keyboard>/f3", null);
            SetEquipped(equippedOnStart);
            UpdateLabels();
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
            equip.performed += OnEquip; cyclePalette.performed += OnPalette; toggleDebug.performed += OnDebug;
            cycleRange.performed += OnScroll;
            equip.Enable(); aim.Enable(); cycleRange.Enable(); cyclePalette.Enable(); toggleDebug.Enable();
        }

        void OnDisable()
        {
            equip.performed -= OnEquip; cyclePalette.performed -= OnPalette; toggleDebug.performed -= OnDebug;
            cycleRange.performed -= OnScroll;
            equip.Disable(); aim.Disable(); cycleRange.Disable(); cyclePalette.Disable(); toggleDebug.Disable();
        }

        void OnDestroy() { if (_display) Destroy(_display); if (_agcTex) Destroy(_agcTex); }

        Texture2D _agcTex;
        readonly float[] _agc = new float[ThermalCameraRenderer.EqBins];
        static readonly int EqId = Shader.PropertyToID("_EqLut"), UseEqId = Shader.PropertyToID("_UseEq");

        /// Smoothly follows the sensor's histogram-equalisation curve (AUTO range only).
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

        void OnEquip(InputAction.CallbackContext _) => SetEquipped(!Equipped);
        void OnPalette(InputAction.CallbackContext _) => CyclePalette();
        void OnDebug(InputAction.CallbackContext _) => _debug = !_debug;
        void OnScroll(InputAction.CallbackContext c)
        {
            float v = c.ReadValue<float>();
            if (!Equipped || Mathf.Abs(v) < 0.01f) return;
            _range = (_range + (v > 0 ? 1 : Ranges.Length - 1)) % Ranges.Length;
            UpdateLabels();
        }

        // ------------------------------------------------------------ public API (AI, tests, other systems)

        public void SetEquipped(bool on)
        {
            Equipped = on;
            if (device) device.gameObject.SetActive(on);
            if (sensor) sensor.enabled = on;
            if (!on) Aiming = false;
        }

        public void CyclePalette()
        {
            palette = (ThermalPaletteType)(((int)palette + 1) % 4);
            UpdateLabels();
        }

        public void SetRangeMode(int index) { _range = Mathf.Clamp(index, 0, Ranges.Length - 1); UpdateLabels(); }

        void UpdateLabels()
        {
            _paletteLabel = ThermalPalette.Label(palette);
            _rangeLabel = Ranges[_range].Label;
        }

        // ------------------------------------------------------------ per frame

        void LateUpdate()
        {
            if (!Equipped) return;
            Aiming = aim.IsPressed() || ForceAim;

            // device in hand (moves with the animated / shaking chest)
            Transform b = holdBone ? holdBone : transform;
            Vector3 handPos = b.position + transform.TransformDirection(holdOffset) + (holdBone ? Vector3.zero : Vector3.up * 1.1f);
            device.SetPositionAndRotation(handPos, transform.rotation);

            // sensor: from the device, or from the eye when raised
            if (!_eye) _eye = Camera.main;
            if (Aiming && _eye)
            {
                // at eye level, looking where the player looks (not from the over-the-shoulder camera)
                sensor.Position = transform.position + Vector3.up * 1.62f + transform.forward * 0.25f;
                sensor.Rotation = _eye.transform.rotation;
            }
            else { sensor.Position = device.position + device.forward * 0.1f; sensor.Rotation = device.rotation; }

            // range
            var rm = Ranges[_range];
            float lo = rm.Min, hi = rm.Max;
            if (rm.Auto && sensor.HasSceneStats)
            {
                lo = sensor.SceneMin; hi = Mathf.Max(sensor.SceneMax, lo + 10f);
            }
            float k = 1f - Mathf.Exp(-Time.deltaTime * (rm.Auto ? 3f : 20f));
            _minT = Mathf.Lerp(_minT, lo, k);
            _maxT = Mathf.Lerp(_maxT, hi, k);

            _display.SetTexture(TexId, sensor.Texture);
            _display.SetTexture(PalId, ThermalPalette.Get(palette));
            _display.SetFloat(MinId, _minT);
            _display.SetFloat(MaxId, _maxT);
            _display.SetFloat(NoiseId, noise);
            // AUTO: non-linear curve keeps people/warm objects readable next to fire; fixed ranges stay linear
            _display.SetFloat(GammaId, 1f);
            UpdateAgcCurve(rm.Auto && sensor.HasSceneStats);
            _display.SetVector(ResId, new Vector4(sensor.Resolution.x, sensor.Resolution.y, 0, 0));

            if (Time.unscaledTime >= _nextLabel)
            {
                _nextLabel = Time.unscaledTime + 0.25f;
                float c = sensor.CenterTemperature;
                _readout = !sensor.ReadbackSupported ? "n/a" : float.IsNaN(c) ? "--.-°C" : c.ToString("0.0") + "°C";
            }
        }

        // ------------------------------------------------------------ UI

        void OnGUI()
        {
            if (!Equipped) return;
            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label) { fontSize = 13, normal = { textColor = Color.white } };
                _big = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            }

            if (Aiming)
            {
                float h = Screen.height * 0.72f, w = h * sensor.Resolution.x / sensor.Resolution.y;
                var r = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.42f, w, h);
                GUI.Box(new Rect(r.x - 8, r.y - 8, r.width + 16, r.height + 40), GUIContent.none);
                if (Event.current.type == EventType.Repaint) Graphics.DrawTexture(r, sensor.Texture, _display);
                // centre spot
                float cx = r.center.x, cy = r.center.y;
                GUI.Box(new Rect(cx - 9, cy - 1, 18, 2), GUIContent.none);
                GUI.Box(new Rect(cx - 1, cy - 9, 2, 18), GUIContent.none);
                GUI.Label(new Rect(cx + 12, cy - 22, 120, 24), _readout, _big);
                GUI.Label(new Rect(r.x, r.yMax + 6, r.width, 22), $"{_paletteLabel}   ·   {_rangeLabel}  ({_minT:0}…{_maxT:0}°C)   ·   X palette · wheel range", _style);
            }
            else
            {
                GUI.Label(new Rect(Screen.width - 330, 10, 320, 60),
                    $"TIC  {_paletteLabel} · {_rangeLabel}\nspot {_readout}   RMB raise · C stow", _style);
            }

            if (_debug) DrawDebug();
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
            GUI.Label(new Rect(10, Screen.height - 60, 500, 50),
                $"[THERMAL DEBUG] bodies {bodies.Count} · emitters {ThermalSimulation.Emitters.Count} · ambient {ThermalSimulation.Ambient:0}°C · aim {Aiming}", _style);
        }

        public void Configure(ThermalCameraRenderer s, Transform dev, Renderer scr, Material template, Transform bone, bool startEquipped)
        {
            sensor = s; device = dev; screen = scr; displayTemplate = template; holdBone = bone; equippedOnStart = startEquipped;
        }
    }
}
