using UnityEngine;

namespace FlameAndBlame.Pass
{
    /// <summary>
    /// Audio + light feedback for one PASS device. Tones are synthesised at startup (no external assets).
    /// Warning: short yellow chirps. Alarm: fast red two-tone pattern. Reset: green rising confirmation.
    /// </summary>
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
            _stateStart = Time.time;
            _nextBeep = Time.time;
            if (next == PassState.Reset)
            {
                audioSource.Stop();
                audioSource.volume = resetVolume;
                audioSource.PlayOneShot(_resetClip, 1f);
            }
            if (next == PassState.Warning || next == PassState.Alarm) audioSource.volume = 1f;
        }

        void Update()
        {
            float t = Time.time - _stateStart;
            switch (pass.State)
            {
                case PassState.Idle:
                    SetColor(idleColor, 0.25f);
                    break;
                case PassState.Warning:
                    Beep(_warnClip, warningVolume, warningPeriod);
                    SetColor(warningColor, Blink(t, warningPeriod, 0.35f) ? 4f : 0.2f);
                    break;
                case PassState.Alarm:
                    Beep(_alarmClip, alarmVolume, alarmPeriod);
                    SetColor(alarmColor, Blink(t, alarmPeriod, 0.5f) ? 8f : 0.3f);
                    break;
                case PassState.Reset:
                    SetColor(resetColor, 5f * (1f - Mathf.Clamp01(t / 0.8f)) + 0.3f);
                    break;
            }
        }

        void Beep(AudioClip clip, float volume, float period)
        {
            if (Time.time < _nextBeep) return;
            _nextBeep = Time.time + period;
            audioSource.PlayOneShot(clip, volume);
        }

        static bool Blink(float t, float period, float duty) => (t % period) < period * duty;

        void SetColor(Color c, float emission)
        {
            if (indicator)
            {
                if (_mpb == null) _mpb = new MaterialPropertyBlock();
                indicator.GetPropertyBlock(_mpb);
                _mpb.SetColor(BaseColor, c);
                _mpb.SetColor(EmissionColor, c * emission);
                indicator.SetPropertyBlock(_mpb);
            }
            if (indicatorLight)
            {
                indicatorLight.color = c;
                indicatorLight.intensity = emission * 0.6f;
            }
        }

        public void Configure(PassController p, AudioSource src, Renderer ind, Light l)
        {
            pass = p; audioSource = src; indicator = ind; indicatorLight = l;
        }
    }

    /// Tiny synthesiser for placeholder alert tones.
    public static class Tone
    {
        /// Sine sweep from f0 to f1; split &gt; 0 turns it into two discrete notes (f0 then f1).
        public static AudioClip Create(string name, float duration, float f0, float f1, float split)
        {
            const int rate = 44100;
            int samples = Mathf.CeilToInt(duration * rate);
            var data = new float[samples];
            double phase = 0;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float f = split > 0f ? (t < split ? f0 : f1) : Mathf.Lerp(f0, f1, t);
                phase += 2.0 * Mathf.PI * f / rate;
                float env = Mathf.Clamp01(t * 40f) * Mathf.Clamp01((1f - t) * 25f); // soft attack/release, no clicks
                // slightly square-ish for that cheap-electronics character
                float s = (float)System.Math.Sin(phase);
                data[i] = Mathf.Clamp(s * 1.6f, -1f, 1f) * 0.5f * env;
            }
            var clip = AudioClip.Create(name, samples, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
