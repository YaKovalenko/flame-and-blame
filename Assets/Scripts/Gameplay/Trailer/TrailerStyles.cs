using FlameAndBlame.Core;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public static class TrailerStyles
    {
        public static GUIStyle Title { get; private set; }
        public static GUIStyle Body { get; private set; }
        public static GUIStyle Chapter { get; private set; }
        public static GUIStyle ChapterCentered { get; private set; }
        public static GUIStyle Card { get; private set; }
        public static GUIStyle CardSub { get; private set; }
        public static GUIStyle Hint { get; private set; }
        public static GUIStyle BigTemp { get; private set; }

        public static void Ensure()
        {
            if (Title != null) return;
            Title = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            Body = new GUIStyle(GUI.skin.label) { fontSize = 19, alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = new Color(1f, 1f, 1f, 0.9f) } };
            Chapter = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, normal = { textColor = HudStyle.Accent } };
            ChapterCentered = new GUIStyle(Chapter) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } };
            Card = new GUIStyle(Title) { fontSize = 64 };
            CardSub = new GUIStyle(Body) { fontSize = 24 };
            Hint = new GUIStyle(GUI.skin.label) { fontSize = 11, alignment = TextAnchor.MiddleRight, normal = { textColor = new Color(1, 1, 1, 0.45f) } };
            BigTemp = new GUIStyle(Card) { fontSize = 54, alignment = TextAnchor.MiddleLeft };
        }
    }
}
