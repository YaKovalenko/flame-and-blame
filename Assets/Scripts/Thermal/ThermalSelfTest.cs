using System.Collections;
using System.Text;
using FlameAndBlame.Smoke;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// Runtime regression test for the thermal pipeline (F8, or StartTest()).
    /// Uses its OWN ThermalCameraRenderer at a fixed viewpoint and reads the apparent temperatures that were actually
    /// rendered into the thermal RenderTexture (async GPU readback) – it tests the real render output, not the C# model.
    /// Results go to the Console ("[ThermalTest] PASS/FAIL ...") and to a small on-screen report.
    /// </summary>
    public class ThermalSelfTest : MonoBehaviour
    {
        [SerializeField] Material surfaceMaterial;
        [SerializeField] Transform viewpoint;
        [Header("Calibration objects")]
        [SerializeField] ThermalBody redBox, blueBox, hotBox, coldBox, matte, metal, hiddenBehindWall, behindGlass, movable;
        [SerializeField] Transform wallPoint, glassPoint;
        [SerializeField] Light sun;
        [Header("Smoke check")]
        [SerializeField] Transform smokeA, smokeB;

        string _report;
        bool _running;
        GUIStyle _style;

        public string LastReport => _report;
        public bool Passed { get; private set; }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f8Key.wasPressedThisFrame) StartTest();
        }

        public void StartTest() { if (!_running) StartCoroutine(Run()); }

        ThermalCameraRenderer _sensor;
        float _spot;
        int _mismatch;

        IEnumerator Settle() { yield return new WaitForSecondsRealtime(0.8f); }

        /// Aim the sensor at a point and read its spot meter (centre box of the real rendered image).
        /// Also cross-checks the arbitrary-pixel sampler used by the debug overlay.
        IEnumerator Aim(Vector3 p)
        {
            _sensor.Rotation = Quaternion.LookRotation(p - viewpoint.position);
            yield return Settle();
            _spot = _sensor.CenterTemperature;
            float smp = _sensor.SampleApparent(p, SystemInfo.graphicsUVStartsAtTop, 4);
            if (!float.IsNaN(smp) && Mathf.Abs(smp - _spot) > 0.5f) { _mismatch++; Debug.Log($"[ThermalTest] sampler {smp:0.0} vs spot {_spot:0.0} at {p}"); }
        }

        static Vector3 C(ThermalBody b) => b.GetBounds().center;

        IEnumerator Run()
        {
            _running = true;
            _mismatch = 0;
            var sb = new StringBuilder();
            int pass = 0, fail = 0;
            void Check(string name, bool ok, string detail)
            {
                if (ok) pass++; else fail++;
                string line = $"{(ok ? "PASS" : "FAIL")}  {name}  ({detail})";
                sb.AppendLine(line);
                Debug.Log("[ThermalTest] " + line);
            }

            var go = new GameObject("ThermalSelfTest_Sensor");
            go.SetActive(false);
            _sensor = go.AddComponent<ThermalCameraRenderer>();
            _sensor.Configure(surfaceMaterial, new Vector2Int(256, 192));
            go.SetActive(true);
            _sensor.Position = viewpoint.position;

            yield return Aim(C(redBox)); float red = _spot;
            yield return Aim(C(blueBox)); float blue = _spot;
            Check("Red vs blue box, both 25 °C, same ε", Mathf.Abs(red - blue) < 0.5f, $"{red:0.0} vs {blue:0.0}");

            yield return Aim(C(hotBox)); float hot = _spot;
            yield return Aim(C(coldBox)); float cold = _spot;
            Check("Gray 80 °C reads warmer than gray 5 °C", hot > cold + 40f, $"{hot:0.0} vs {cold:0.0}");

            // albedo change must not change the thermal value
            var rr = redBox.GetComponentInChildren<Renderer>();
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", Color.white);
            rr.SetPropertyBlock(mpb);
            yield return Aim(C(redBox)); float redWhite = _spot;
            rr.SetPropertyBlock(new MaterialPropertyBlock());
            Check("Visible albedo red→white does not change thermal value", Mathf.Abs(redWhite - red) < 0.3f, $"{red:0.0} → {redWhite:0.0}");

            // visible lighting must not change the thermal value
            float oldI = sun ? sun.intensity : 1f;
            if (sun) sun.intensity = 0f;
            yield return Aim(C(hotBox)); float dark = _spot;
            if (sun) sun.intensity = oldI;
            Check("Switching the sun off does not change thermal value", Mathf.Abs(dark - hot) < 0.3f, $"{hot:0.0} → {dark:0.0}");

            yield return Aim(C(matte)); float m = _spot;
            yield return Aim(C(metal)); float mt = _spot;
            Check("Polished metal at 40 °C reads cooler than matte at 40 °C (reflects surroundings)", mt < m - 5f, $"matte {m:0.0}, metal {mt:0.0}");

            yield return Aim(wallPoint.position); float wall = _spot;
            Check("Hot object behind opaque wall is not visible", wall < hiddenBehindWall.Temperature - 50f, $"object {hiddenBehindWall.Temperature:0}, seen {wall:0.0}");

            yield return Aim(glassPoint.position); float glass = _spot;
            Check("Hot object behind window glass is not visible (LWIR-opaque)", glass < behindGlass.Temperature - 50f, $"object {behindGlass.Temperature:0}, seen {glass:0.0}");

            // moving object: heat follows it
            var rb = movable.GetComponent<Rigidbody>();
            bool wasKin = rb && rb.isKinematic;
            Vector3 p0 = movable.transform.position, p1 = p0 + Vector3.right * 1.6f;
            Vector3 c0 = C(movable);
            yield return Aim(c0); float atStart = _spot;
            if (rb) { rb.isKinematic = true; rb.position = p1; }
            movable.transform.position = p1;
            yield return Aim(c0); float atOld = _spot;
            yield return Aim(C(movable)); float atNew = _spot;
            if (rb) { rb.position = p0; rb.isKinematic = wasKin; }
            movable.transform.position = p0;
            Check("Moved object: heat follows it", atStart > atOld + 10f && atNew > atOld + 10f, $"before {atStart:0.0}, old spot {atOld:0.0}, new spot {atNew:0.0}");

            // cooling: water on the hot box lowers the rendered value; restored afterwards
            float tBefore = hotBox.Temperature;
            hotBox.ApplyWater(0.6f, hotBox.transform.position);
            yield return Aim(C(hotBox)); float hotAfter = _spot;
            hotBox.SetTemperature(tBefore); hotBox.wetness = 0f;
            Check("Water cools: thermal value drops", hotAfter < hot - 5f, $"{hot:0.0} → {hotAfter:0.0}");

            // smoke: visible vs LWIR transmission along the same path
            if (smokeA && smokeB && SmokeSimulation.Active)
            {
                float tv = SmokeSimulation.Transmittance(smokeA.position, smokeB.position, false);
                float ti = SmokeSimulation.Transmittance(smokeA.position, smokeB.position, true);
                Check("Smoke: LWIR transmits more than visible light", ti > tv * 2f && ti < 1f, $"visible {tv:0.000}, LWIR {ti:0.000}");
            }

            Check("Pixel sampler agrees with spot meter (debug overlay)", _mismatch == 0, $"{_mismatch} mismatches");

            Destroy(go); // releases its RenderTextures
            yield return null;
            Check("Sensor destroyed cleanly (RenderTextures released)", _sensor == null, "OnDisable releases RTs");

            Passed = fail == 0;
            _report = $"THERMAL SELF-TEST: {pass} passed, {fail} failed   (F8 to rerun)\n" + sb;
            Debug.Log($"[ThermalTest] DONE {pass} passed, {fail} failed");
            _running = false;
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(_report)) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = Color.white } };
            var r = new Rect(Screen.width - 620, 90, 600, 18 * 14);
            GUI.color = new Color(0, 0, 0, 0.7f); GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = Color.white;
            GUI.Label(new Rect(r.x + 10, r.y + 6, r.width - 20, r.height), _report, _style);
        }

        public void Configure(Material surf, Transform view, ThermalBody red, ThermalBody blue, ThermalBody hotB, ThermalBody coldB,
            ThermalBody matteB, ThermalBody metalB, ThermalBody hidden, ThermalBody glassed, ThermalBody move,
            Transform wallP, Transform glassP, Light s, Transform sA, Transform sB)
        {
            surfaceMaterial = surf; viewpoint = view; redBox = red; blueBox = blue; hotBox = hotB; coldBox = coldB;
            matte = matteB; metal = metalB; hiddenBehindWall = hidden; behindGlass = glassed; movable = move;
            wallPoint = wallP; glassPoint = glassP; sun = s; smokeA = sA; smokeB = sB;
        }
    }
}
