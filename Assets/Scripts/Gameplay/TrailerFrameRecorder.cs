using System.Collections;
using System.IO;
using UnityEngine;

namespace FlameAndBlame.Gameplay
{
    /// Offline recording of the trailer: locks game time to a fixed frame rate (Time.captureFramerate) and writes every
    /// final frame (3D + OnGUI) as JPG to Temp/TrailerFrames, so the video is smooth no matter how fast the editor runs.
    /// Enabled when the file Temp/record_trailer.flag exists at Play start (the editor bridge creates it); stops by itself
    /// when the director reaches the end card and writes Temp/TrailerFrames/done.txt.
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
            string flag = Path.Combine(root, "record_trailer.flag");
            if (!File.Exists(flag)) { enabled = false; return; }
            File.Delete(flag);
            _dir = Path.Combine(root, "TrailerFrames");
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            Directory.CreateDirectory(_dir);
            Time.captureFramerate = fps;
            Active = true;
            _director = GetComponent<ThermalTrailerDirector>();
            StartCoroutine(Capture());
        }

        IEnumerator Capture()
        {
            var wait = new WaitForEndOfFrame();
            while (Active)
            {
                yield return wait;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(_dir, $"f_{_frame:00000}.jpg"), tex.EncodeToJPG(jpgQuality));
                Destroy(tex);
                _frame++;
                if (_director && _director.Finished)
                {
                    Active = false;
                    Time.captureFramerate = 0;
                    File.WriteAllText(Path.Combine(_dir, "done.txt"), $"{_frame} frames @ {fps} fps");
                }
            }
        }

        void OnDisable() { if (Active) { Active = false; Time.captureFramerate = 0; } }
    }
}
