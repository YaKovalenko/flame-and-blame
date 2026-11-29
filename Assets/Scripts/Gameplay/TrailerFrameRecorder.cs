using System.Collections;
using System.IO;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    [DefaultExecutionOrder(-200)]
    public class TrailerFrameRecorder : MonoBehaviour
    {
        public int fps = 30;
        public int jpgQuality = 92;
        public static bool Active { get; private set; }

        string _dir;
        int _frame;
        ThermalTrailerDirector _director;

        void Awake()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp"));
            if (!ConsumeFlag(Path.Combine(root, "record_trailer.flag"))) { enabled = false; return; }
            _dir = Path.Combine(root, "TrailerFrames");
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            Time.captureFramerate = fps;
            Active = true;
            _director = GetComponent<ThermalTrailerDirector>();
            StartCoroutine(Capture());
        }

        static bool ConsumeFlag(string flag)
        {
            if (!File.Exists(flag)) return false;
            File.Delete(flag);
            return true;
        }

        IEnumerator Capture()
        {
            var wait = new WaitForEndOfFrame();
            while (Active)
            {
                yield return wait;
                SaveFrame();
                if (_director && _director.Finished) Finish();
            }
        }

        void SaveFrame()
        {
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(_dir, $"f_{_frame++:00000}.jpg"), tex.EncodeToJPG(jpgQuality));
            Destroy(tex);
        }

        void Finish()
        {
            Stop();
            File.WriteAllText(Path.Combine(_dir, "done.txt"), $"{_frame} frames @ {fps} fps");
        }

        void Stop()
        {
            Active = false;
            Time.captureFramerate = 0;
        }

        void OnDisable() { if (Active) Stop(); }
    }
}
