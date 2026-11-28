using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Dev helper: polls Temp/claude_cmd.txt and runs editor commands (build scene, take screenshots, dump hierarchy),
    /// writing results to Temp/claude_out/. Lets external tools drive the editor without focus.
    /// </summary>
    [InitializeOnLoad]
    public static class ClaudeEditorBridge
    {
        const string CmdFile = "Temp/claude_cmd.txt";
        const string OutDir = "Temp/claude_out";
        static double _next;

        static ClaudeEditorBridge()
        {
            EditorApplication.update += Poll;
            Application.logMessageReceivedThreaded += (msg, stack, type) =>
            {
                if (type == LogType.Log && !msg.StartsWith("[")) return;
                try { File.AppendAllText("Temp/claude_console.txt", "[" + type + "] " + msg + "\n" + (type == LogType.Log ? "" : stack) + "\n"); } catch { }
            };
        }

        static void Poll()
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            if (EditorApplication.isPlaying && !EditorApplication.isPaused) EditorApplication.QueuePlayerLoopUpdate(); // keep play mode ticking while the editor is unfocused
            PollInner();
        }

        static void PollInner()
        {
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + (EditorApplication.isPlaying ? 0.05 : 1.0);
            if (!File.Exists(CmdFile) || EditorApplication.isCompiling) return;
            var lines = File.ReadAllLines(CmdFile);
            File.Delete(CmdFile);
            Directory.CreateDirectory(OutDir);
            var log = new StringBuilder();
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.Length == 0) continue;
                try { Run(line, log); log.AppendLine("OK " + line); }
                catch (System.Exception e) { log.AppendLine("FAIL " + line + "\n" + e); }
            }
            File.WriteAllText(Path.Combine(OutDir, "result.txt"), log.ToString());
        }

        static void Run(string line, StringBuilder log)
        {
            var parts = line.Split(new[] { ' ' }, 2);
            var arg = parts.Length > 1 ? parts[1] : "";
            switch (parts[0])
            {
                case "refresh": AssetDatabase.Refresh(); break;
                case "open": EditorSceneManager.OpenScene(arg); break;
                case "build_proto": FirefighterPrototypeSceneBuilder.BuildNoPrompt(); break;
                case "build_pass": PassShakeDemoBuilder.BuildNoPrompt(); break;
                case "build_thermal": ThermalDemoBuilder.BuildNoPrompt(); break;
                case "build_rescue": RescueDemoBuilder.BuildNoPrompt(); break;
                case "build_lab": ThermalLabBuilder.BuildNoPrompt(); break;
                case "build_trailer": ThermalTrailerBuilder.BuildNoPrompt(); break;
                case "record_trailer": File.WriteAllText("Temp/record_trailer.flag", "1"); PlayerSettings.runInBackground = true; EditorApplication.isPlaying = true; break;
                case "dump": Dump(arg, log); break;
                case "shot": Shot(arg); break;
                case "camshot": { var c = Camera.main.transform; var e = c.eulerAngles; Shot(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5} {6}", arg, c.position.x, c.position.y, c.position.z, e.x, e.y, Camera.main.fieldOfView)); break; }
                case "find": FindNamed(arg); break;
                case "tree": Tree(arg); break;
                case "play": PlayerSettings.runInBackground = true; EditorApplication.isPlaying = true; break;
                case "grab": FlameAndBlame.Gameplay.FrameGrab.Grab(Path.GetFullPath(Path.Combine(OutDir, arg + ".png"))); break;
                case "screencap": ScreenCapture.CaptureScreenshot(Path.GetFullPath(Path.Combine(OutDir, arg + ".png"))); break;
                case "stop": EditorApplication.isPlaying = false; break;
                case "gameview": EditorApplication.ExecuteMenuItem("Window/General/Game"); break;
                default: PlayCommands.Run(parts[0], arg, log); break;
            }
        }

        // dump <rootName> : list direct children with world bounds
        static void Dump(string rootName, StringBuilder log)
        {
            var root = GameObject.Find(rootName);
            var sb = new StringBuilder();
            var targets = root ? Enumerable.Range(0, root.transform.childCount).Select(i => root.transform.GetChild(i).gameObject)
                               : EditorSceneManager.GetActiveScene().GetRootGameObjects().AsEnumerable();
            foreach (var go in targets)
            {
                var b = FirefighterFPSceneBuilder.GetBounds(go);
                sb.AppendLine($"{go.name}\tpos={F(go.transform.position)}\trotY={go.transform.eulerAngles.y:0}\tmin={F(b.min)}\tmax={F(b.max)}\tchildren={go.transform.childCount}");
            }
            File.WriteAllText(Path.Combine(OutDir, "dump_" + (rootName.Length > 0 ? rootName : "root") + ".txt"), sb.ToString());
        }

        static void FindNamed(string sub)
        {
            var sb = new StringBuilder();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (t.name.IndexOf(sub, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    sb.AppendLine($"{t.name}	pos={F(t.position)}	parent={(t.parent ? t.parent.name : "-")}");
            File.WriteAllText(Path.Combine(OutDir, "find_" + sub + ".txt"), sb.ToString());
        }

        static void Tree(string rootName)
        {
            var root = GameObject.Find(rootName);
            var sb = new StringBuilder();
            void Walk(Transform t, int d) { sb.Append(new string(' ', d * 2)).AppendLine($"{t.name} lp={F(t.localPosition)} wp={F(t.position)}"); foreach (Transform c in t) Walk(c, d + 1); }
            if (root) Walk(root.transform, 0);
            File.WriteAllText(Path.Combine(OutDir, "tree_" + rootName + ".txt"), sb.ToString());
        }

        static string F(Vector3 v) => $"({v.x:0.0},{v.y:0.0},{v.z:0.0})";

        // shot name px py pz rx ry [fov] [ortho_size]
        static void Shot(string arg)
        {
            var a = arg.Split(' ');
            var name = a[0];
            var pos = new Vector3(float.Parse(a[1]), float.Parse(a[2]), float.Parse(a[3]));
            var rot = Quaternion.Euler(float.Parse(a[4]), float.Parse(a[5]), 0f);
            var go = new GameObject("__ShotCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(pos, rot);
            cam.fieldOfView = a.Length > 6 ? float.Parse(a[6]) : 60f;
            if (a.Length > 7) { cam.orthographic = true; cam.orthographicSize = float.Parse(a[7]); }
            cam.nearClipPlane = 0.1f; cam.farClipPlane = 2000f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            bool fog = RenderSettings.fog; if (!name.StartsWith("fog")) RenderSettings.fog = false;
            cam.Render();
            RenderSettings.fog = fog;
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(OutDir, name + ".png"), tex.EncodeToPNG());
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
        }
    }
}
