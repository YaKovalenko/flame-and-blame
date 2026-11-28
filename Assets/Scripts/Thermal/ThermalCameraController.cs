using FlameAndBlame.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Thermal
{
    [DefaultExecutionOrder(120)]
    public class ThermalCameraController : MonoBehaviour
    {
        public enum TicMode { Fire, WhiteHot, BlackHot, Ironbow }
        public enum RangeMode { Auto, HighSens, LowSens, Manual }

        [SerializeField] ThermalCameraRenderer sensor;
        [SerializeField] Transform device;
        [SerializeField] Renderer screen;
        [SerializeField] Material displayTemplate;
        [SerializeField] Transform holdBone;
        [SerializeField] Vector3 holdOffset = new Vector3(0.25f, -0.05f, 0.38f);
        [SerializeField] TicMode mode = TicMode.Fire;
        [SerializeField, Range(0f, 0.2f)] float noise = 0.03f;
        [SerializeField] bool equippedOnStart;
        [Header("Fire mode colourisation (°C)")]
        [SerializeField] float colourFrom = 150f, orangeFrom = 260f, redAt = 450f;
        [Header("Sensitivity")]
        [SerializeField] float highSensMax = 150f;
        [SerializeField] float lowSensMax = 650f;
        [SerializeField] float lowSensTrigger = 0.03f;
        [Header("Input")]
        [SerializeField] ThermalInput input = new ThermalInput();

        ThermalRange _range;
        ThermalDisplay _display;
        ThermalReadout _readout;
        ThermalDeviceHud _hud;
        readonly ThermalPinger _pinger = new ThermalPinger();
        bool _debug;
        Camera _eye;

        public bool Equipped { get; private set; }
        public bool Aiming { get; private set; }
        public static bool LocalAiming { get => ViewState.ThermalAiming; private set => ViewState.ThermalAiming = value; }
        public bool ForceAim { get; set; }
        public bool HideDeviceUI { get; set; }
        public ThermalCameraRenderer Sensor => sensor;
        public Material DisplayMaterial => _display.Material;
        public float RangeMin => _range.Min;
        public float RangeMax => _range.Max;
        public TicMode Mode => mode;
        public bool LowSensitivity => _range.LowSensitivity;
        public RangeMode Range => _range.Mode;
        internal ThermalRange RangeState => _range;
        internal ThermalDisplay Display => _display;
        internal ThermalReadout Readout => _readout;
        internal bool DebugVisible => _debug;

        void Awake()
        {
            _range = new ThermalRange(highSensMax, lowSensMax, lowSensTrigger);
            _display = new ThermalDisplay(displayTemplate, new FireColours(colourFrom, orangeFrom, redAt), noise);
            _readout = new ThermalReadout();
            _hud = new ThermalDeviceHud(this);
            if (screen) screen.sharedMaterial = _display.Material;
            input.Bind(SetEquippedToggle, CyclePalette, () => _debug = !_debug, () => Ping(), OnScroll);
            SetEquipped(equippedOnStart);
        }

        void Start() { if (sensor) sensor.Owner = GetComponent<ThermalBody>(); }

        void OnEnable() => input.Enable();

        void OnDisable()
        {
            input.Disable();
            if (LocalAiming && Aiming) LocalAiming = false;
        }

        void OnDestroy() => _display?.Dispose();

        void SetEquippedToggle() => SetEquipped(!Equipped);

        void OnScroll(float v)
        {
            if (Equipped && Mathf.Abs(v) >= 0.01f) _range.Step(v > 0 ? 1 : 3);
        }

        public bool Ping() => Equipped && Aiming && _pinger.Ping(sensor, name.Replace("Firefighter_", ""));

        public void SetEquipped(bool on)
        {
            Equipped = on;
            if (device) device.gameObject.SetActive(on);
            if (sensor) sensor.enabled = on;
            if (!on) { Aiming = false; LocalAiming = false; }
        }

        public void CyclePalette() => mode = mode == TicMode.Fire ? TicMode.BlackHot : mode == TicMode.BlackHot ? TicMode.Ironbow : TicMode.Fire;
        public void SetMode(TicMode m) => mode = m;
        public void SetRangeMode(int index) => _range.Set((RangeMode)Mathf.Clamp(index, 0, 3));
        public void SetManualRange(float lo, float hi) => _range.SetManual(lo, hi);

        void LateUpdate()
        {
            if (!Equipped) return;
            Aiming = input.AimHeld || ForceAim;
            LocalAiming = Aiming;
            PlaceDevice();
            PointSensor();
            _range.Update(sensor, mode == TicMode.Fire, input.ManualShift, input.ManualSpan, Time.deltaTime);
            _display.Update(sensor, mode, _range);
            _readout.Update(sensor);
            _hud.Tick();
        }

        void PlaceDevice()
        {
            Transform b = holdBone ? holdBone : transform;
            Vector3 lift = holdBone ? Vector3.zero : Vector3.up * 1.1f;
            device.SetPositionAndRotation(b.position + transform.TransformDirection(holdOffset) + lift, transform.rotation);
        }

        void PointSensor()
        {
            if (!_eye) _eye = Camera.main;
            bool eye = Aiming && _eye;
            sensor.Position = eye ? transform.position + Vector3.up * 1.62f + transform.forward * 0.25f : device.position + device.forward * 0.1f;
            sensor.Rotation = eye ? _eye.transform.rotation : device.rotation;
        }

        void OnGUI()
        {
            if (!Equipped) return;
            if (!Aiming) _hud.DrawChip();
            else if (!HideDeviceUI) _hud.DrawScreen();
            if (_debug) ThermalDebugOverlay.Draw(this);
        }

        public void Configure(ThermalCameraRenderer s, Transform dev, Renderer scr, Material template, Transform bone, bool startEquipped)
        {
            sensor = s; device = dev; screen = scr; displayTemplate = template; holdBone = bone; equippedOnStart = startEquipped;
        }
    }
}
