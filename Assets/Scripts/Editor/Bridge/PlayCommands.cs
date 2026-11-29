using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FlameAndBlame.Core;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace FlameAndBlame.EditorTools
{
    public static class PlayCommands
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        public static readonly Dictionary<string, Action<BridgeArgs>> All = new Dictionary<string, Action<BridgeArgs>>
        {
            ["shake"] = a => a.Get<PassController>().TryShake(a[1] == "L" ? ShakeSide.Left : ShakeSide.Right),
            ["trigger"] = a => a.Get<PassController>().TriggerAlarm(),
            ["warn"] = a => a.Get<PassController>().TriggerWarning(),
            ["seq"] = a => new ShakeSequence(a.Get<PassController>(), a.I(1), a.F(2), a.Is(3, "same")).Start(),
            ["keys"] = a => new KeySequence(a[0], a.F(1)).Start(),
            ["off"] = a => a.Go().SetActive(false),
            ["tp"] = a => Teleport(a.Go(), a.V(1), Quaternion.Euler(0, a.F(4), 0)),
            ["tpbody"] = a => MoveBody(a.Get<Rigidbody>(), a.V(1)),
            ["pickup"] = a => a.Line("pickup=" + a.Get<HeldObjectHolder>().TryGrabNearest()),
            ["release"] = a => a.Get<HeldObjectHolder>().Release(),
            ["use"] = a => a.Get<HeldObjectHolder>().SetUsing(a[1] == "1"),
            ["engage"] = a => a.Line("engage=" + a.Get<BuddyShakeInteraction>().TryEngage()),
            ["interact"] = a => a.Go().GetComponent<IInteractable>().Interact(null),
            ["trailer"] = a => Object.FindFirstObjectByType<ThermalTrailerDirector>().JumpTo(a.I(0)),
            ["station"] = a => Station(a.I(0), a.Is(1, "aim")),
            ["selftest"] = _ => Object.FindFirstObjectByType<ThermalSelfTest>().StartTest(),
            ["selfreport"] = a => a.Line(Object.FindFirstObjectByType<ThermalSelfTest>().LastReport),
            ["demonext"] = _ => typeof(DemoDirector).GetMethod("Next", Private).Invoke(Object.FindFirstObjectByType<DemoDirector>(), null),
            ["smokeclear"] = _ => SmokeSimulation.Active.ClearAll(),
            ["smoke"] = SmokeReport,
            ["shaderglobals"] = a => a.Line($"count={Shader.GetGlobalInt("_SmokeBoxCount")} gas={Shader.GetGlobalFloat("_SmokeGasTemp")} d0={Shader.GetGlobalVectorArray("_SmokeBoxDensity")?[0]} min0={Shader.GetGlobalVectorArray("_SmokeBoxMin")?[0]} max0={Shader.GetGlobalVectorArray("_SmokeBoxMax")?[0]}"),
            ["tic"] = TicCommand,
            ["temp"] = a => { var tb = a.Get<ThermalBody>(); a.Line($"{tb.name}: {tb.Temperature:0.0}C wet={tb.wetness:0.00}"); },
            ["body"] = a => { var rb = a.Get<Rigidbody>(); a.Line($"{rb.name}: pos={rb.transform.position} rot={rb.transform.eulerAngles} v={rb.linearVelocity}"); },
            ["state"] = StateReport,
            ["inputdbg"] = InputReport,
            ["humanoid"] = HumanoidImport.Run,
        };

        static void Teleport(GameObject go, Vector3 pos, Quaternion rot)
        {
            var cc = go.GetComponent<CharacterController>();
            if (cc) cc.enabled = false;
            go.transform.SetPositionAndRotation(pos, rot);
            if (cc) cc.enabled = true;
        }

        static void MoveBody(Rigidbody rb, Vector3 p)
        {
            rb.position = p;
            rb.transform.position = p;
            rb.linearVelocity = Vector3.zero;
        }

        static void AimCamera(Component player, float yaw, float? pitch)
        {
            var tpc = player.GetComponent("ThirdPersonController");
            if (!tpc) return;
            tpc.GetType().GetField("_cinemachineTargetYaw", Private)?.SetValue(tpc, yaw);
            if (pitch.HasValue) tpc.GetType().GetField("_cinemachineTargetPitch", Private)?.SetValue(tpc, pitch.Value);
        }

        static void TicCommand(BridgeArgs a)
        {
            var c = Object.FindFirstObjectByType<ThermalCameraController>();
            if (a[0] == "equip") c.SetEquipped(!c.Equipped);
            if (a[0] == "palette") c.CyclePalette();
            if (a[0] == "range") c.SetRangeMode(a.I(1));
            if (a[0] == "aim") c.ForceAim = a[1] == "1";
            if (a[0] == "camyaw") AimCamera(c, a.F(1), a.Parts.Length > 2 ? a.F(2) : (float?)null);
            a.Line($"equipped={c.Equipped}");
        }

        static void Station(int i, bool aim)
        {
            var guide = Object.FindFirstObjectByType<ThermalStationGuide>();
            var stations = (ThermalStationGuide.Station[])typeof(ThermalStationGuide).GetField("stations", Private).GetValue(guide);
            var anchor = stations[i].anchor.position;
            var player = GameObject.Find("Firefighter_Player");
            var p = new Vector3(anchor.x, anchor.y + 0.05f, anchor.z + 1.7f);
            Teleport(player, p, Quaternion.LookRotation(anchor - p, Vector3.up));
            AimCamera(player.transform, player.transform.eulerAngles.y, 15f);
            var tic = player.GetComponent<ThermalCameraController>();
            if (tic) { if (!tic.Equipped) tic.SetEquipped(true); tic.ForceAim = aim; }
        }

        static void SmokeReport(BridgeArgs a)
        {
            foreach (var r in SmokeSimulation.Rooms) a.Line($"{r.name}: smoke={r.smoke:0.00} steam={r.steam:0.00}");
            foreach (var o in SmokeSimulation.Openings) a.Line($"{o.name}: open={o.OpenFraction:0.00} transfer={o.LastTransfer:0.00}");
        }

        static void StateReport(BridgeArgs a)
        {
            foreach (var ai in Object.FindObjectsByType<FirefighterBuddyAI>(FindObjectsSortMode.None)) a.Line($"AI {ai.name}: {ai.CurrentTask}");
            a.Line($"time={Time.time:0.00} frame={Time.frameCount} paused={EditorApplication.isPaused} bg={Application.runInBackground}");
            foreach (var p in Object.FindObjectsByType<PassController>(FindObjectsSortMode.None)) a.Line(PassLine(p));
            foreach (var f in Object.FindObjectsByType<FireSource>(FindObjectsSortMode.None)) a.Line(FireLine(f));
        }

        static string Name(Component c) => c ? c.name : "-";

        static string PassLine(PassController p)
        {
            var h = p.GetComponent<HeldObjectHolder>();
            var b = p.GetComponent<BuddyShakeInteraction>();
            return $"{p.name}: {p.State} progress={p.Progress:0.00} offset={p.Motor.Offset:0.00} pos={p.transform.position} held={(h ? Name(h.Held) : "-")} cand={(h ? Name(h.Candidate) : "-")} buddy={(b ? Name(b.Target) : "-")}";
        }

        static string FireLine(FireSource f)
        {
            var fb = f.GetComponent<ThermalBody>();
            return $"fire {f.transform.position}: {f.health:0}" + (fb ? $" core={fb.Temperature:0}C wet={fb.wetness:0.00}" : "");
        }

        static void InputReport(BridgeArgs a)
        {
            var ad = a.Get<PassInputAdapter>();
            foreach (var act in typeof(PassInputAdapter).GetFields(Private).Select(fi => fi.GetValue(ad)).OfType<InputAction>())
                a.Line($"{act.name} enabled={act.enabled} bindings={act.bindings.Count} controls={act.controls.Count} phase={act.phase}");
            var kbd = Keyboard.current;
            a.Line($"kb={(kbd != null ? kbd.name + " enabled=" + kbd.enabled + " q=" + kbd.qKey.isPressed : "null")} adapterEnabled={ad.isActiveAndEnabled}");
        }
    }
}
