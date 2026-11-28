using System;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Thermal
{
    [Serializable]
    public class ThermalInput
    {
        public InputAction equip = new InputAction("ThermalEquip", InputActionType.Button);
        public InputAction aim = new InputAction("ThermalAim", InputActionType.Button);
        public InputAction cycleRange = new InputAction("ThermalRange", InputActionType.Value);
        public InputAction cyclePalette = new InputAction("ThermalPalette", InputActionType.Button);
        public InputAction toggleDebug = new InputAction("ThermalDebug", InputActionType.Button);
        public InputAction ping = new InputAction("ThermalPing", InputActionType.Button);
        public InputAction manualShift = new InputAction("ThermalShift", InputActionType.Value);
        public InputAction manualSpan = new InputAction("ThermalSpan", InputActionType.Value);

        public bool AimHeld => aim.IsPressed();
        public float ManualShift => manualShift.ReadValue<float>();
        public float ManualSpan => manualSpan.ReadValue<float>();

        InputAction[] All => new[] { equip, aim, cycleRange, cyclePalette, toggleDebug, ping, manualShift, manualSpan };

        public void Bind(Action onEquip, Action onPalette, Action onDebug, Action onPing, Action<float> onScroll)
        {
            AddDefaults();
            equip.performed += _ => onEquip();
            cyclePalette.performed += _ => onPalette();
            toggleDebug.performed += _ => onDebug();
            ping.performed += _ => onPing();
            cycleRange.performed += c => onScroll(c.ReadValue<float>());
        }

        public void Enable() { foreach (var a in All) a.Enable(); }
        public void Disable() { foreach (var a in All) a.Disable(); }

        void AddDefaults()
        {
            Default(equip, "<Keyboard>/c", "<Gamepad>/dpad/up");
            Default(aim, "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            Default(cycleRange, "<Mouse>/scroll/y", null);
            Default(cyclePalette, "<Keyboard>/x", "<Gamepad>/dpad/right");
            Default(toggleDebug, "<Keyboard>/f3", null);
            Default(ping, "<Mouse>/middleButton", "<Gamepad>/rightStickPress");
            Axis(manualShift, "<Keyboard>/leftBracket", "<Keyboard>/rightBracket");
            Axis(manualSpan, "<Keyboard>/minus", "<Keyboard>/equals");
        }

        static void Default(InputAction a, string kb, string pad)
        {
            if (a.bindings.Count > 0) return;
            a.AddBinding(kb);
            if (pad != null) a.AddBinding(pad);
        }

        static void Axis(InputAction a, string negative, string positive)
        {
            if (a.bindings.Count == 0) a.AddCompositeBinding("1DAxis").With("Negative", negative).With("Positive", positive);
        }
    }
}
