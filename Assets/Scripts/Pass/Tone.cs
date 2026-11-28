using UnityEngine;

namespace FlameAndBlame.Pass
{
    public static class Tone
    {
        const int Rate = 44100;

        public static AudioClip Create(string name, float duration, float f0, float f1, float split)
        {
            var data = Samples(Mathf.CeilToInt(duration * Rate), f0, f1, split);
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float[] Samples(int count, float f0, float f1, float split)
        {
            var data = new float[count];
            double phase = 0;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                phase += 2.0 * Mathf.PI * Frequency(t, f0, f1, split) / Rate;
                data[i] = Sample(phase, t);
            }
            return data;
        }

        static float Frequency(float t, float f0, float f1, float split) => split > 0f ? (t < split ? f0 : f1) : Mathf.Lerp(f0, f1, t);

        static float Sample(double phase, float t)
        {
            float env = Mathf.Clamp01(t * 40f) * Mathf.Clamp01((1f - t) * 25f);
            return Mathf.Clamp((float)System.Math.Sin(phase) * 1.6f, -1f, 1f) * 0.5f * env;
        }
    }
}
