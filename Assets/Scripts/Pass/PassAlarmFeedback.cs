using UnityEngine;

namespace FlameAndBlame.Pass
{
    public class PassAlarmFeedback : MonoBehaviour
    {
        [SerializeField] PassController pass;
        [SerializeField] AudioSource audioSource;
        [SerializeField] Renderer indicator;
        [SerializeField] Light indicatorLight;

        [Header("Volumes")]
        [SerializeField, Range(0f, 1f)] float warningVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] float alarmVolume = 0.6f;
        [SerializeField, Range(0f, 1f)] float resetVolume = 0.5f;

        [Header("Patterns")]
        [SerializeField] float warningPeriod = 0.8f;
        [SerializeField] float alarmPeriod = 0.32f;

        [Header("Colors")]
        [SerializeField] Color idleColor = new Color(0.1f, 0.8f, 0.2f);
        [SerializeField] Color warningColor = new Color(1f, 0.8f, 0f);
        [SerializeField] Color alarmColor = new Color(1f, 0.05f, 0.05f);
        [SerializeField] Color resetColor = new Color(0.2f, 1f, 0.5f);

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        AudioClip _warnClip, _alarmClip, _resetClip;
        MaterialPropertyBlock _mpb;
        float _nextBeep, _stateStart;

        void Awake()
        {
            _warnClip = Tone.Create("PASS_Warn", 0.09f, 2300f, 2300f, 0f);
            _alarmClip = Tone.Create("PASS_Alarm", 0.28f, 2900f, 1900f, 0.5f);
            _resetClip = Tone.Create("PASS_Reset", 0.35f, 900f, 1800f, 0.5f);
        }

        void OnEnable() => pass.StateChanged += OnStateChanged;

        void OnDisable()
        {
            pass.StateChanged -= OnStateChanged;
            if (audioSource) audioSource.Stop();
            SetColor(idleColor, 0.3f);
        }

        void OnStateChanged(PassState prev, PassState next)
        {
            _stateStart = _nextBeep = Time.time;
            if (next == PassState.Reset) PlayReset();
            if (next == PassState.Warning || next == PassState.Alarm) audioSource.volume = 1f;
        }

        void PlayReset()
        {
            audioSource.Stop();
            audioSource.volume = resetVolume;
            audioSource.PlayOneShot(_resetClip, 1f);
        }

        void Update()
        {
            float t = Time.time - _stateStart;
            if (pass.State == PassState.Idle) SetColor(idleColor, 0.25f);
            if (pass.State == PassState.Warning) Signal(_warnClip, warningVolume, warningPeriod, warningColor, t, 0.35f, 4f, 0.2f);
            if (pass.State == PassState.Alarm) Signal(_alarmClip, alarmVolume, alarmPeriod, alarmColor, t, 0.5f, 8f, 0.3f);
            if (pass.State == PassState.Reset) SetColor(resetColor, 5f * (1f - Mathf.Clamp01(t / 0.8f)) + 0.3f);
        }

        void Signal(AudioClip clip, float volume, float period, Color c, float t, float duty, float on, float off)
        {
            Beep(clip, volume, period);
            SetColor(c, t % period < period * duty ? on : off);
        }

        void Beep(AudioClip clip, float volume, float period)
        {
            if (Time.time < _nextBeep) return;
            _nextBeep = Time.time + period;
            audioSource.PlayOneShot(clip, volume);
        }

        void SetColor(Color c, float emission)
        {
            if (indicator) Tint(c, emission);
            if (!indicatorLight) return;
            indicatorLight.color = c;
            indicatorLight.intensity = emission * 0.6f;
        }

        void Tint(Color c, float emission)
        {
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            indicator.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColor, c);
            _mpb.SetColor(EmissionColor, c * emission);
            indicator.SetPropertyBlock(_mpb);
        }

        public void Configure(PassController p, AudioSource src, Renderer ind, Light l)
        {
            pass = p; audioSource = src; indicator = ind; indicatorLight = l;
        }
    }
}
