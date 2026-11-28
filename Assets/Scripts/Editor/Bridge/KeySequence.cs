using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace FlameAndBlame.EditorTools
{
    public class KeySequence : EditorTask
    {
        readonly string _keys;
        readonly float _interval;
        readonly Keyboard _keyboard;
        readonly InputSettings.BackgroundBehavior _prevBackground;
        readonly InputSettings.EditorInputBehaviorInPlayMode _prevPlayMode;
        int _index;
        bool _down;

        public KeySequence(string keys, float interval)
        {
            _keys = keys;
            _interval = interval;
            _keyboard = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            var s = InputSystem.settings;
            _prevBackground = s.backgroundBehavior;
            _prevPlayMode = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        static Key KeyOf(char c) => c switch { 'q' => Key.Q, 'e' => Key.E, 't' => Key.T, _ => Key.F };

        protected override void Tick()
        {
            if (_index >= _keys.Length) { Stop(); return; }
            InputSystem.QueueStateEvent(_keyboard, _down ? new KeyboardState() : new KeyboardState(KeyOf(_keys[_index])));
            InputSystem.Update();
            if (_down) { _index++; Next += _interval; }
            else Next += 0.04;
            _down = !_down;
        }

        protected override void Stop()
        {
            base.Stop();
            InputSystem.settings.backgroundBehavior = _prevBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = _prevPlayMode;
        }
    }
}
