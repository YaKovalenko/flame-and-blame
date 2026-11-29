using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using FlameAndBlame.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace FlameAndBlame.EditorTools
{
    public static class EditorCommands
    {
        public const string OutDir = "Temp/claude_out";

        public static readonly Dictionary<string, Action<BridgeArgs>> All = new Dictionary<string, Action<BridgeArgs>>
        {
            ["refresh"] = _ => AssetDatabase.Refresh(),
            ["open"] = a => EditorSceneManager.OpenScene(a.Raw),
            ["build_proto"] = _ => FirefighterPrototypeSceneBuilder.BuildNoPrompt(),
            ["build_pass"] = _ => PassShakeDemoBuilder.BuildNoPrompt(),
            ["build_thermal"] = _ => ThermalDemoBuilder.BuildNoPrompt(),
            ["build_rescue"] = _ => RescueDemoBuilder.BuildNoPrompt(),
            ["build_lab"] = _ => ThermalLabBuilder.BuildNoPrompt(),
            ["build_trailer"] = _ => ThermalTrailerBuilder.BuildNoPrompt(),
            ["record_trailer"] = _ => { File.WriteAllText("Temp/record_trailer.flag", "1"); Play(); },
            ["play"] = _ => Play(),
            ["stop"] = _ => EditorApplication.isPlaying = false,
            ["gameview"] = _ => EditorApplication.ExecuteMenuItem("Window/General/Game"),
            ["dump"] = a => Dump(a.Raw),
            ["find"] = a => FindNamed(a.Raw),
            ["tree"] = a => Tree(a.Raw),
            ["shot"] = a => BridgeCapture.Shot(a, OutDir),
            ["camshot"] = a => BridgeCapture.Shot(new BridgeArgs(CameraShotArgs(a.Raw), a.Log), OutDir),
            ["thermshot"] = a => BridgeCapture.ThermalShot(a, OutDir),
            ["grab"] = a => FrameGrab.Grab(OutPath(a.Raw + ".png")),
            ["screencap"] = a => ScreenCapture.CaptureScreenshot(OutPath(a.Raw + ".png")),
        };

        static string OutPath(string file) => Path.GetFullPath(Path.Combine(OutDir, file));
        static void Write(string file, string text) => File.WriteAllText(Path.Combine(OutDir, file), text);
        static string F(Vector3 v) => $"({v.x:0.0},{v.y:0.0},{v.z:0.0})";

        static void Play()
        {
            PlayerSettings.runInBackground = true;
            EditorApplication.isPlaying = true;
        }

        static string CameraShotArgs(string name)
        {
            var c = Camera.main.transform;
            var e = c.eulerAngles;
            return string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4} {5} {6}", name, c.position.x, c.position.y, c.position.z, e.x, e.y, Camera.main.fieldOfView);
        }

        static void Dump(string rootName)
        {
            var root = GameObject.Find(rootName);
            var targets = root ? root.transform.Cast<Transform>().Select(t => t.gameObject) : EditorSceneManager.GetActiveScene().GetRootGameObjects().AsEnumerable();
            var sb = new StringBuilder();
            foreach (var go in targets) sb.AppendLine(DumpLine(go));
            Write("dump_" + (rootName.Length > 0 ? rootName : "root") + ".txt", sb.ToString());
        }

        static string DumpLine(GameObject go)
        {
            var b = SceneKit.GetBounds(go);
            return $"{go.name}\tpos={F(go.transform.position)}\trotY={go.transform.eulerAngles.y:0}\tmin={F(b.min)}\tmax={F(b.max)}\tchildren={go.transform.childCount}";
        }

        static void FindNamed(string sub)
        {
            var sb = new StringBuilder();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.IndexOf(sub, StringComparison.OrdinalIgnoreCase) >= 0))
                sb.AppendLine($"{t.name}\tpos={F(t.position)}\tparent={(t.parent ? t.parent.name : "-")}");
            Write("find_" + sub + ".txt", sb.ToString());
        }

        static void Tree(string rootName)
        {
            var root = GameObject.Find(rootName);
            var sb = new StringBuilder();
            if (root) Walk(root.transform, 0, sb);
            Write("tree_" + rootName + ".txt", sb.ToString());
        }

        static void Walk(Transform t, int depth, StringBuilder sb)
        {
            sb.Append(new string(' ', depth * 2)).AppendLine($"{t.name} lp={F(t.localPosition)} wp={F(t.position)}");
            foreach (Transform c in t) Walk(c, depth + 1, sb);
        }
    }
}
