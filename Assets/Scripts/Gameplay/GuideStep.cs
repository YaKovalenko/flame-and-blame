using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public readonly struct GuideStep
    {
        public readonly string Title, Key, Text, ArrowLabel;
        public readonly Vector3? Arrow;

        public GuideStep(string title, string key, string text, Vector3? arrow = null, string arrowLabel = null)
        {
            Title = title;
            Key = key;
            Text = text;
            Arrow = arrow;
            ArrowLabel = arrowLabel;
        }

        public GuideStep Pointing(Vector3? arrow, string label) => new GuideStep(Title, Key, Text, arrow, label);

        public static Vector3? At(Component c) => c ? c.transform.position : (Vector3?)null;
    }
}
