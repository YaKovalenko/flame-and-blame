using UnityEngine;

namespace FlameAndBlame.Core
{
    public static class WorldText
    {
        public static TextMesh Create(string name, Transform parent, float height, int fontSize, float characterSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.up * height;
            var text = go.AddComponent<TextMesh>();
            Style(text, fontSize, characterSize);
            go.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            go.SetActive(false);
            return text;
        }

        static void Style(TextMesh t, int fontSize, float characterSize)
        {
            t.fontSize = fontSize;
            t.characterSize = characterSize;
            t.alignment = TextAlignment.Center;
            t.color = Color.white;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static void FaceCamera(Transform t)
        {
            var cam = Camera.main;
            if (cam) t.rotation = Quaternion.LookRotation(t.position - cam.transform.position);
        }
    }
}
