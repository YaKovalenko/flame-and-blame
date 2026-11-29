using FlameAndBlame.Core;
using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.Pass
{
    public class SpeechBubble
    {
        const float Duration = 2.5f;

        readonly TextMesh _text;
        float _until;

        public SpeechBubble(Transform owner)
        {
            _text = WorldText.Create("SpeechBubble", owner, 2.15f, 64, 0.025f);
            _text.anchor = TextAnchor.LowerCenter;
            _text.gameObject.AddComponent<ThermalIgnore>();
        }

        public void Say(string line)
        {
            _text.text = line;
            _until = Time.time + Duration;
            _text.gameObject.SetActive(true);
        }

        public void Update()
        {
            if (!_text.gameObject.activeSelf) return;
            if (Time.time > _until) _text.gameObject.SetActive(false);
            else WorldText.FaceCamera(_text.transform);
        }
    }
}
