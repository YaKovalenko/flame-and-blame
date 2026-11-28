using FlameAndBlame.Thermal;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Gameplay
{
    public class ThermalTutorial
    {
        public static readonly GuideStep[] Steps =
        {
            new GuideStep("MOVE", "WASD", "Walk with WASD, look around with the mouse. Shift = run."),
            new GuideStep("TAKE OUT THE THERMAL CAMERA", "C", "Press C. The camera hangs at your chest – press C again any time to put it away."),
            new GuideStep("LOOK THROUGH IT", "RMB", "Hold the right mouse button to raise the camera. The big number top-left is the temperature in the small centre box."),
            new GuideStep("CHANGE THE PALETTE", "X", "While looking (RMB), press X: FIRE → BLACK HOT → IRONBOW. Same heat, different colours."),
            new GuideStep("CHANGE THE RANGE", "WHEEL", "Scroll the mouse wheel: AUTO → HIGH → LOW → MANUAL. In MANUAL, [ ] move and - = widen the window."),
            new GuideStep("MARK A HOT SPOT", "MMB", "Aim at something warm and click the middle mouse button: a temperature tag stays in the world."),
        };

        readonly ThermalCameraController _tic;
        ThermalCameraController.TicMode _startMode;
        ThermalCameraController.RangeMode _startRange;

        public int Index { get; private set; }
        public float DoneAt { get; private set; } = -1f;
        public bool Running => Index < Steps.Length;
        public GuideStep Current => Steps[Index];

        public ThermalTutorial(ThermalCameraController tic)
        {
            _tic = tic;
            Remember();
        }

        public void Advance()
        {
            while (Running && IsDone(Index)) { Index++; Remember(); }
            if (!Running && DoneAt < 0f) DoneAt = Time.time;
        }

        void Remember()
        {
            if (!_tic) return;
            _startMode = _tic.Mode;
            _startRange = _tic.Range;
        }

        bool IsDone(int i) => !_tic || i switch
        {
            0 => AnyMoveKey(),
            1 => _tic.Equipped,
            2 => _tic.Aiming,
            3 => _tic.Mode != _startMode,
            4 => _tic.Range != _startRange,
            _ => Object.FindFirstObjectByType<ThermalPing>() != null,
        };

        static bool AnyMoveKey()
        {
            var kb = Keyboard.current;
            return kb != null && (kb.wKey.isPressed || kb.aKey.isPressed || kb.sKey.isPressed || kb.dKey.isPressed);
        }
    }
}
