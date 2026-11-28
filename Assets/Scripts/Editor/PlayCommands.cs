using System.Text;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    /// Dev-only play-mode commands for ClaudeEditorBridge (drive firefighters and read their state).
    static class PlayCommands
    {
        public static void Run(string cmd, string arg, StringBuilder log)
        {
            var a = arg.Split(' ');
            switch (cmd)
            {
                case "shake": Pass(a[0]).TryShake(a[1] == "L" ? ShakeSide.Left : ShakeSide.Right); break;
                case "trigger": Pass(a[0]).TriggerAlarm(); break;
                case "off": Go(a[0]).SetActive(false); break;
                case "humanoid": Humanoid(arg, log); break;
                case "tpbody": { var rb = Go(a[0]).GetComponent<Rigidbody>(); var p = new Vector3(F(a[1]), F(a[2]), F(a[3])); rb.position = p; rb.transform.position = p; rb.linearVelocity = Vector3.zero; break; }
                case "keys": Keys(a[0], F(a[1])); break;
                case "trailer": Object.FindFirstObjectByType<FlameAndBlame.Gameplay.ThermalTrailerDirector>().JumpTo(int.Parse(a[0])); break;
                case "station": Station(int.Parse(a[0]), a.Length > 1 && a[1] == "aim"); break;
                case "selftest": Object.FindFirstObjectByType<FlameAndBlame.Thermal.ThermalSelfTest>().StartTest(); break;
                case "selfreport": log.AppendLine(Object.FindFirstObjectByType<FlameAndBlame.Thermal.ThermalSelfTest>().LastReport); break;
                case "smokeclear": FlameAndBlame.Smoke.SmokeSimulation.Active.ClearAll(); break;
                case "shaderglobals": log.AppendLine($"count={Shader.GetGlobalInt("_SmokeBoxCount")} gas={Shader.GetGlobalFloat("_SmokeGasTemp")} d0={Shader.GetGlobalVectorArray("_SmokeBoxDensity")?[0]} min0={Shader.GetGlobalVectorArray("_SmokeBoxMin")?[0]} max0={Shader.GetGlobalVectorArray("_SmokeBoxMax")?[0]}"); break;
                case "demonext": { var dd = Object.FindFirstObjectByType<FlameAndBlame.Gameplay.DemoDirector>(); typeof(FlameAndBlame.Gameplay.DemoDirector).GetMethod("Next", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(dd, null); break; }
                case "thermshot": ThermShot(a[0], log); break;
                case "interact": Go(a[0]).GetComponent<FlameAndBlame.Smoke.IInteractable>().Interact(null); break;
                case "smoke":
                    foreach (var r in FlameAndBlame.Smoke.SmokeSimulation.Rooms) log.AppendLine($"{r.name}: smoke={r.smoke:0.00} steam={r.steam:0.00}");
                    foreach (var o in FlameAndBlame.Smoke.SmokeSimulation.Openings) log.AppendLine($"{o.name}: open={o.OpenFraction:0.00} transfer={o.LastTransfer:0.00}");
                    break;
                case "tic": TicCmd(a, log); break;
                case "temp": { var tb = Go(a[0]).GetComponent<FlameAndBlame.Thermal.ThermalBody>(); log.AppendLine($"{tb.name}: {tb.Temperature:0.0}C wet={tb.wetness:0.00}"); break; }
                case "inputdbg":
                {
                    var ad = Go(a[0]).GetComponent<PassInputAdapter>();
                    foreach (var fi in typeof(PassInputAdapter).GetFields(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance))
                        if (fi.GetValue(ad) is UnityEngine.InputSystem.InputAction act)
                            log.AppendLine($"{act.name} enabled={act.enabled} bindings={act.bindings.Count} controls={act.controls.Count} phase={act.phase}");
                    var kbd = UnityEngine.InputSystem.Keyboard.current;
                    log.AppendLine($"kb={(kbd != null ? kbd.name + " enabled=" + kbd.enabled + " q=" + kbd.qKey.isPressed : "null")} adapterEnabled={ad.isActiveAndEnabled}");
                    break;
                }
                case "seq": Seq(Pass(a[0]), int.Parse(a[1]), F(a[2]), a.Length > 3 && a[3] == "same"); break;
                case "warn": Pass(a[0]).TriggerWarning(); break;
                case "grab": log.AppendLine("grab=" + Go(a[0]).GetComponent<HeldObjectHolder>().TryGrabNearest()); break;
                case "release": Go(a[0]).GetComponent<HeldObjectHolder>().Release(); break;
                case "use": Go(a[0]).GetComponent<HeldObjectHolder>().SetUsing(a[1] == "1"); break;
                case "engage": log.AppendLine("engage=" + Go(a[0]).GetComponent<BuddyShakeInteraction>().TryEngage()); break;
                case "tp":
                {
                    var go = Go(a[0]);
                    var cc = go.GetComponent<CharacterController>();
                    cc.enabled = false;
                    go.transform.SetPositionAndRotation(new Vector3(F(a[1]), F(a[2]), F(a[3])), Quaternion.Euler(0, F(a[4]), 0));
                    cc.enabled = true;
                    break;
                }
                case "state":
                    foreach (var ai in Object.FindObjectsByType<FlameAndBlame.Pass.FirefighterBuddyAI>(FindObjectsSortMode.None)) log.AppendLine($"AI {ai.name}: {ai.CurrentTask}");
                    log.AppendLine($"time={Time.time:0.00} frame={Time.frameCount} paused={UnityEditor.EditorApplication.isPaused} bg={Application.runInBackground}");
                {
                    foreach (var p in Object.FindObjectsByType<PassController>(FindObjectsSortMode.None))
                    {
                        var h = p.GetComponent<HeldObjectHolder>();
                        var b = p.GetComponent<BuddyShakeInteraction>();
                        log.AppendLine($"{p.name}: {p.State} progress={p.Progress:0.00} offset={p.Motor.Offset:0.00} pos={p.transform.position} held={(h && h.Held ? h.Held.name : "-")} cand={(h && h.Candidate ? h.Candidate.name : "-")} buddy={(b && b.Target ? b.Target.name : "-")}");
                    }
                    foreach (var f in Object.FindObjectsByType<FireSource>(FindObjectsSortMode.None))
                    { var fb = f.GetComponent<FlameAndBlame.Thermal.ThermalBody>(); log.AppendLine($"fire {f.transform.position}: {f.health:0}" + (fb ? $" core={fb.Temperature:0}C wet={fb.wetness:0.00}" : "")); }
                    break;
                }
                case "body":
                {
                    var go = GameObject.Find(a[0]);
                    var rb = go.GetComponent<Rigidbody>();
                    log.AppendLine($"{go.name}: pos={go.transform.position} rot={go.transform.eulerAngles} v={rb.linearVelocity}");
                    break;
                }
                default: throw new System.Exception("unknown command " + cmd);
            }
        }

        // press Q/E alternately (or the same side) n times at a fixed interval, driven by the editor update loop
        static void Seq(PassController p, int n, float interval, bool same)
        {
            int i = 0;
            double next = UnityEditor.EditorApplication.timeSinceStartup;
            UnityEditor.EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (!p || i >= n) { UnityEditor.EditorApplication.update -= tick; return; }
                if (UnityEditor.EditorApplication.timeSinceStartup < next) return;
                next += interval;
                p.TryShake(same || i % 2 == 0 ? ShakeSide.Left : ShakeSide.Right);
                i++;
            };
            UnityEditor.EditorApplication.update += tick;
        }

        // real keyboard input through the Input System: press each key of the sequence (e.g. "tqeqeqe") at a fixed interval
        static void Keys(string seq, float interval)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current ?? UnityEngine.InputSystem.InputSystem.AddDevice<UnityEngine.InputSystem.Keyboard>();
            // test-only: let input reach the game while the editor window is unfocused; restored when the sequence ends
            var s = UnityEngine.InputSystem.InputSystem.settings;
            var prevBg = s.backgroundBehavior; var prevPlay = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = UnityEngine.InputSystem.InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            int i = 0; bool down = false;
            double next = UnityEditor.EditorApplication.timeSinceStartup;
            UnityEditor.EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if (UnityEditor.EditorApplication.timeSinceStartup < next) return;
                if (i >= seq.Length) { UnityEditor.EditorApplication.update -= tick; s.backgroundBehavior = prevBg; s.editorInputBehaviorInPlayMode = prevPlay; return; }
                var key = seq[i] == 'q' ? UnityEngine.InputSystem.Key.Q : seq[i] == 'e' ? UnityEngine.InputSystem.Key.E : seq[i] == 't' ? UnityEngine.InputSystem.Key.T : UnityEngine.InputSystem.Key.F;
                UnityEngine.InputSystem.InputSystem.QueueStateEvent(kb, down ? new UnityEngine.InputSystem.LowLevel.KeyboardState() : new UnityEngine.InputSystem.LowLevel.KeyboardState(key));
                UnityEngine.InputSystem.InputSystem.Update();
                if (down) { i++; next += interval; } else next += 0.04;
                down = !down;
            };
            UnityEditor.EditorApplication.update += tick;
        }

        // thermal: save what the player's TIC displays (palette applied) as PNG
        static void ThermShot(string name, StringBuilder log)
        {
            var c = Object.FindFirstObjectByType<FlameAndBlame.Thermal.ThermalCameraController>();
            var rt = RenderTexture.GetTemporary(512, 384, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(c.Sensor.Texture, rt, c.DisplayMaterial);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(512, 384, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 512, 384), 0, 0); tex.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            System.IO.File.WriteAllBytes("Temp/claude_out/" + name + ".png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            log.AppendLine($"tic range {c.RangeMin:0}..{c.RangeMax:0} centre {c.Sensor.CenterTemperature:0.0} equipped={c.Equipped} aim={c.Aiming}");
        }

        // tic equip|palette|range n|aimpose (sensor follows main camera for this frame)
        static void TicCmd(string[] a, StringBuilder log)
        {
            var c = Object.FindFirstObjectByType<FlameAndBlame.Thermal.ThermalCameraController>();
            switch (a[0])
            {
                case "equip": c.SetEquipped(!c.Equipped); break;
                case "palette": c.CyclePalette(); break;
                case "range": c.SetRangeMode(int.Parse(a[1])); break;
                case "aim": c.ForceAim = a[1] == "1"; break;
                case "camyaw":
                {
                    var tpc = c.GetComponent<StarterAssets.ThirdPersonController>();
                    var fy = typeof(StarterAssets.ThirdPersonController).GetField("_cinemachineTargetYaw", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    var fp = typeof(StarterAssets.ThirdPersonController).GetField("_cinemachineTargetPitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    fy.SetValue(tpc, F(a[1])); if (a.Length > 2) fp.SetValue(tpc, F(a[2]));
                    break;
                }
            }
            log.AppendLine($"equipped={c.Equipped}");
        }

        // humanoid <assetPath>[|loop] : switch a model/clip FBX to Humanoid and report the avatar
        static void Humanoid(string arg, StringBuilder log)
        {
            var parts = arg.Split('|');
            var path = parts[0];
            var imp = (UnityEditor.ModelImporter)UnityEditor.AssetImporter.GetAtPath(path);
            imp.animationType = UnityEditor.ModelImporterAnimationType.Human;
            imp.avatarSetup = UnityEditor.ModelImporterAvatarSetup.CreateFromThisModel;
            if (parts.Length > 1 && parts[1] == "loop")
            {
                var clips = imp.defaultClipAnimations;
                foreach (var c in clips) { c.name = System.IO.Path.GetFileNameWithoutExtension(path); c.loopTime = true; c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = true; c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; }
                imp.clipAnimations = clips;
            }
            imp.SaveAndReimport();
            var av = System.Linq.Enumerable.FirstOrDefault(System.Linq.Enumerable.OfType<Avatar>(UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)));
            log.AppendLine($"{path}: avatar={(av ? av.name : "none")} valid={(av && av.isValid)} human={(av && av.isHuman)}");
            foreach (var c in System.Linq.Enumerable.OfType<AnimationClip>(UnityEditor.AssetDatabase.LoadAllAssetsAtPath(path)))
                if (!c.name.StartsWith("__preview")) log.AppendLine($"  clip {c.name} len={c.length:0.0}s human={c.humanMotion}");
        }

        /// Teleports the player 2.4 m in front of course spot i (street side), facing it; "aim" also raises the thermal camera.
        static void Station(int i, bool aim)
        {
            var guide = Object.FindFirstObjectByType<FlameAndBlame.Gameplay.ThermalStationGuide>();
            var arr = (System.Array)typeof(FlameAndBlame.Gameplay.ThermalStationGuide).GetField("stations", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(guide);
            var anchor = (Transform)arr.GetValue(i).GetType().GetField("anchor").GetValue(arr.GetValue(i));
            var pl = Go("Firefighter_Player");
            var cc = pl.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
            Vector3 p = anchor.position + new Vector3(0f, 0f, 1.7f); p.y = anchor.position.y + 0.05f;
            pl.transform.SetPositionAndRotation(p, Quaternion.LookRotation(anchor.position - p, Vector3.up));
            if (cc) cc.enabled = true;
            var tpc = pl.GetComponent("ThirdPersonController");
            var yawF = tpc ? tpc.GetType().GetField("_cinemachineTargetYaw", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance) : null;
            if (yawF != null) yawF.SetValue(tpc, pl.transform.eulerAngles.y);
            var pitchF = tpc ? tpc.GetType().GetField("_cinemachineTargetPitch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance) : null;
            if (pitchF != null) pitchF.SetValue(tpc, 15f);
            var tic = pl.GetComponent<FlameAndBlame.Thermal.ThermalCameraController>();
            if (tic) { if (!tic.Equipped) tic.SetEquipped(true); tic.ForceAim = aim; }
        }

        static float F(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        static GameObject Go(string n) => GameObject.Find(n) ?? throw new System.Exception("not found " + n);
        static PassController Pass(string n) => Go(n).GetComponent<PassController>();
    }
}
