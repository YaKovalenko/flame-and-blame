using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    [InitializeOnLoad]
    public static class ClaudeEditorBridge
    {
        const string CmdFile = "Temp/claude_cmd.txt";
        const string ConsoleFile = "Temp/claude_console.txt";
        static readonly Dictionary<string, Action<BridgeArgs>> Commands = EditorCommands.All.Concat(PlayCommands.All).ToDictionary(kv => kv.Key, kv => kv.Value);
        static double _next;

        static ClaudeEditorBridge()
        {
            EditorApplication.update += Poll;
            Application.logMessageReceivedThreaded += Mirror;
        }

        static void Mirror(string msg, string stack, LogType type)
        {
            if (type == LogType.Log && !msg.StartsWith("[")) return;
            try { File.AppendAllText(ConsoleFile, "[" + type + "] " + msg + "\n" + (type == LogType.Log ? "" : stack) + "\n"); }
            catch (Exception) { }
        }

        static void Poll()
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            if (EditorApplication.isPlaying && !EditorApplication.isPaused) EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.timeSinceStartup < _next) return;
            _next = EditorApplication.timeSinceStartup + (EditorApplication.isPlaying ? 0.05 : 1.0);
            if (File.Exists(CmdFile) && !EditorApplication.isCompiling) Execute(ReadCommands());
        }

        static string[] ReadCommands()
        {
            var lines = File.ReadAllLines(CmdFile);
            File.Delete(CmdFile);
            Directory.CreateDirectory(EditorCommands.OutDir);
            return lines.Select(l => l.Trim()).Where(l => l.Length > 0).ToArray();
        }

        static void Execute(string[] lines)
        {
            var log = new StringBuilder();
            foreach (var line in lines)
            {
                try { Run(line, log); log.AppendLine("OK " + line); }
                catch (Exception e) { log.AppendLine("FAIL " + line + "\n" + e); }
            }
            File.WriteAllText(Path.Combine(EditorCommands.OutDir, "result.txt"), log.ToString());
        }

        static void Run(string line, StringBuilder log)
        {
            var parts = line.Split(new[] { ' ' }, 2);
            if (!Commands.TryGetValue(parts[0], out var command)) throw new Exception("unknown command " + parts[0]);
            command(new BridgeArgs(parts.Length > 1 ? parts[1] : "", log));
        }
    }
}
