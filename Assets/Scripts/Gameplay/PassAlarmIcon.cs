using FlameAndBlame.Pass;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// <summary>
    /// Big bobbing "!" above a firefighter while the PASS device is beeping – readable through light smoke
    /// and from across the street. Uses a TextMesh billboard; no UI marker, no identity information.
    /// </summary>
    [RequireComponent(typeof(PassController))]
    public class PassAlarmIcon : MonoBehaviour
    {
        PassController _pass;
        bool _isLocal;
        Transform _icon;
        TextMesh _text;
        Camera _cam;

        void Awake()
        {
            _pass = GetComponent<PassController>();
            _isLocal = GetComponent<PassInputAdapter>();
            var go = new GameObject("PassAlarmIcon");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 2.35f;
            _text = go.AddComponent<TextMesh>();
            _text.text = "!";
            _text.fontSize = 120; _text.characterSize = 0.022f;
            _text.anchor = TextAnchor.MiddleCenter; _text.alignment = TextAlignment.Center;
            _text.fontStyle = FontStyle.Bold;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _text.font = font;
            go.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            go.AddComponent<Thermal.ThermalIgnore>();
            _icon = go.transform;
            go.SetActive(false);
        }

        void LateUpdate()
        {
            // the local player sees their own alarm in the HUD; the icon is for everybody else
            bool on = (_pass.IsActive || _pass.State == PassState.Reset) && !_isLocal;
            if (_icon.gameObject.activeSelf != on) _icon.gameObject.SetActive(on);
            if (!on) return;
            if (!_cam) _cam = Camera.main;
            if (_cam) _icon.rotation = Quaternion.LookRotation(_icon.position - _cam.transform.position);
            float t = Time.time;
            _icon.localPosition = Vector3.up * (2.35f + Mathf.Sin(t * 6f) * 0.08f);
            switch (_pass.State)
            {
                case PassState.Warning: _text.text = "!"; _text.color = new Color(1f, 0.85f, 0f); break;
                case PassState.Alarm: _text.text = "!!"; _text.color = (t % 0.3f) < 0.15f ? new Color(1f, 0.15f, 0.1f) : Color.white; break;
                default: _text.text = "✓"; _text.color = new Color(0.3f, 1f, 0.4f); break;
            }
            float pulse = 1f + Mathf.Sin(t * 14f) * (_pass.State == PassState.Alarm ? 0.12f : 0.04f);
            _icon.localScale = Vector3.one * pulse;
        }
    }

}
