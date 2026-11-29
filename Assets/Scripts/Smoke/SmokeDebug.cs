using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Smoke
{
    public class SmokeDebug : MonoBehaviour
    {
        [SerializeField] Transform viewer;
        [SerializeField] bool show;

        GUIStyle _style;
        Camera _cam;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.f4Key.wasPressedThisFrame) show = !show;
            var sim = SmokeSimulation.Active;
            if (!sim) return;
            if (kb.f5Key.wasPressedThisFrame) sim.ClearAll();
            if (kb.f6Key.wasPressedThisFrame) AddSmokeHere();
            if (kb.f7Key.wasPressedThisFrame) ToggleMachines();
        }

        void AddSmokeHere()
        {
            if (!viewer) return;
            var r = SmokeSimulation.RoomAt(viewer.position + Vector3.up);
            if (r) r.smoke = Mathf.Min(3f, r.smoke + 0.5f);
        }

        static void ToggleMachines()
        {
            foreach (var e in SmokeSimulation.Emitters)
                if (!e.fire) e.emitting = !e.emitting;
        }

        void OnGUI()
        {
            if (!show) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = Color.white } };
            int lines = SmokeSimulation.Rooms.Count + SmokeSimulation.Openings.Count + 2;
            GUI.Box(new Rect(10, 110, 430, 22 + 15 * lines), GUIContent.none);
            GUI.Label(new Rect(16, 112, 420, 400), Report(), _style);
        }

        string Report()
        {
            var sb = new StringBuilder("[SMOKE DEBUG] F5 clear · F6 +smoke here · F7 smoke machines\n");
            foreach (var r in SmokeSimulation.Rooms) AppendRoom(sb, r);
            foreach (var o in SmokeSimulation.Openings) AppendOpening(sb, o);
            AppendView(sb);
            return sb.ToString();
        }

        static void AppendRoom(StringBuilder sb, SmokeRoom r)
        {
            sb.Append(r.name).Append(": smoke ").Append(r.smoke.ToString("0.00"))
              .Append("  steam ").Append(r.steam.ToString("0.00"))
              .Append("  airflow ").Append(r.Airflow.magnitude.ToString("0.0")).Append('\n');
        }

        static void AppendOpening(StringBuilder sb, SmokeOpening o)
        {
            sb.Append(o.name).Append(": open ").Append((o.OpenFraction * 100f).ToString("0"))
              .Append("%  transfer ").Append(o.LastTransfer.ToString("0.00"))
              .Append("/s  forced ").Append(o.ForcedFlow.ToString("0.0")).Append('\n');
        }

        void AppendView(StringBuilder sb)
        {
            if (!_cam) _cam = Camera.main;
            if (!viewer || !_cam) return;
            Vector3 a = viewer.position + Vector3.up * 1.6f, b = a + _cam.transform.forward * 8f;
            sb.Append("ahead 8 m: visible T=").Append(SmokeSimulation.Transmittance(a, b, false).ToString("0.00"))
              .Append("  thermal T=").Append(SmokeSimulation.Transmittance(a, b, true).ToString("0.00"));
        }

        public void Configure(Transform v) => viewer = v;
    }
}
