using System.Collections;
using System.IO;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    public class FrameGrab : MonoBehaviour
    {
        public static void Grab(string path)
        {
            var go = new GameObject("FrameGrab") { hideFlags = HideFlags.HideAndDontSave };
            go.AddComponent<FrameGrab>().StartCoroutine(Run(go, path));
        }

        static IEnumerator Run(GameObject go, string path)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Destroy(tex);
            Destroy(go);
        }
    }
}
