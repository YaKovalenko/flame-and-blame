using FlameAndBlame.Core;
using FlameAndBlame.Pass;
using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    [RequireComponent(typeof(PassController))]
    public class PassAlarmIcon : MonoBehaviour
    {
        const float Height = 2.35f;
        static readonly Color Warning = new Color(1f, 0.85f, 0f);
        static readonly Color Alarm = new Color(1f, 0.15f, 0.1f);
        static readonly Color Ok = new Color(0.3f, 1f, 0.4f);

        PassController _pass;
        bool _isLocal;
        TextMesh _text;

        void Awake()
        {
            _pass = GetComponent<PassController>();
            _isLocal = GetComponent<PassInputAdapter>();
            _text = WorldText.Create("PassAlarmIcon", transform, Height, 120, 0.022f);
            _text.anchor = TextAnchor.MiddleCenter;
            _text.fontStyle = FontStyle.Bold;
            _text.gameObject.AddComponent<ThermalIgnore>();
        }

        bool Visible => (_pass.IsActive || _pass.State == PassState.Reset) && !_isLocal;

        void LateUpdate()
        {
            bool on = Visible;
            if (_text.gameObject.activeSelf != on) _text.gameObject.SetActive(on);
            if (!on) return;
            var icon = _text.transform;
            WorldText.FaceCamera(icon);
            icon.localPosition = Vector3.up * (Height + Mathf.Sin(Time.time * 6f) * 0.08f);
            icon.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 14f) * (_pass.State == PassState.Alarm ? 0.12f : 0.04f));
            Paint();
        }

        void Paint()
        {
            switch (_pass.State)
            {
                case PassState.Warning: Set("!", Warning); break;
                case PassState.Alarm: Set("!!", Time.time % 0.3f < 0.15f ? Alarm : Color.white); break;
                default: Set("✓", Ok); break;
            }
        }

        void Set(string text, Color color)
        {
            _text.text = text;
            _text.color = color;
        }
    }
}
