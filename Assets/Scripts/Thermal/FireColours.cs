using UnityEngine;

namespace FlameAndBlame.Thermal
{
    public readonly struct FireColours
    {
        static readonly Color Yellow = new Color(1f, 0.95f, 0.2f);
        static readonly Color Orange = new Color(1f, 0.55f, 0.05f);
        static readonly Color Red = new Color(0.95f, 0.05f, 0.02f);

        public readonly float From, OrangeFrom, RedAt;

        public FireColours(float from, float orange, float red)
        {
            From = from;
            OrangeFrom = orange;
            RedAt = red;
        }

        public Color At(float t) => t < OrangeFrom
            ? Color.Lerp(Yellow, Orange, (t - From) / (OrangeFrom - From))
            : Color.Lerp(Orange, Red, (t - OrangeFrom) / (RedAt - OrangeFrom));
    }
}
