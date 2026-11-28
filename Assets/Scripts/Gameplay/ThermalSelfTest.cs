using System.Collections;
using System.Collections.Generic;
using FlameAndBlame.Smoke;
using FlameAndBlame.Thermal;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FlameAndBlame.Gameplay
{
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
        ThermalCameraRenderer _sensor;
        SelfTestReport _result;
        float _spot, _red, _hot;
        int _mismatch;

        public string LastReport => _report;
        public bool Passed { get; private set; }

        void Update()
        {
            if (Keyboard.current?.f8Key.wasPressedThisFrame == true) StartTest();
        }

        public void StartTest() { if (!_running) StartCoroutine(Run()); }

        static Vector3 C(ThermalBody b) => b.GetBounds().center;
        void Check(string name, bool ok, string detail) => _result.Check(name, ok, detail);

        IEnumerator Run()
        {
            _running = true;
            _mismatch = 0;
            _result = new SelfTestReport();
            var go = CreateSensor();
            foreach (var test in Tests()) yield return test;
            Check("Pixel sampler agrees with spot meter (debug overlay)", _mismatch == 0, $"{_mismatch} mismatches");
            Destroy(go);
            yield return null;
            Finish();
        }

        IEnumerable<IEnumerator> Tests()
        {
            yield return SameTemperature();
            yield return HotVsCold();
            yield return AlbedoIgnored();
            yield return SunIgnored();
            yield return MetalReflects();
            yield return WallBlocks();
            yield return GlassBlocks();
            yield return HeatFollows();
            yield return WaterCools();
        }

        GameObject CreateSensor()
        {
            var go = new GameObject("ThermalSelfTest_Sensor");
            go.SetActive(false);
            _sensor = go.AddComponent<ThermalCameraRenderer>();
            _sensor.Configure(surfaceMaterial, new Vector2Int(256, 192));
            go.SetActive(true);
            _sensor.Position = viewpoint.position;
            return go;
        }

        void Finish()
        {
            Check("Sensor destroyed cleanly (RenderTextures released)", _sensor == null, "OnDisable releases RTs");
            CheckSmoke();
            Passed = _result.Failed == 0;
            _report = _result.ToString();
            Debug.Log($"[ThermalTest] DONE {_result.Passed} passed, {_result.Failed} failed");
            _running = false;
        }

        IEnumerator Aim(Vector3 p)
        {
            _sensor.Rotation = Quaternion.LookRotation(p - viewpoint.position);
            yield return new WaitForSecondsRealtime(0.8f);
            _spot = _sensor.CenterTemperature;
            float smp = _sensor.SampleApparent(p, SystemInfo.graphicsUVStartsAtTop, 4);
            if (float.IsNaN(smp) || Mathf.Abs(smp - _spot) <= 0.5f) yield break;
            _mismatch++;
            Debug.Log($"[ThermalTest] sampler {smp:0.0} vs spot {_spot:0.0} at {p}");
        }

        IEnumerator SameTemperature()
        {
            yield return Aim(C(redBox)); _red = _spot;
            yield return Aim(C(blueBox));
            Check("Red vs blue box, both 25 °C, same ε", Mathf.Abs(_red - _spot) < 0.5f, $"{_red:0.0} vs {_spot:0.0}");
        }

        IEnumerator HotVsCold()
        {
            yield return Aim(C(hotBox)); _hot = _spot;
            yield return Aim(C(coldBox));
            Check("Gray 80 °C reads warmer than gray 5 °C", _hot > _spot + 40f, $"{_hot:0.0} vs {_spot:0.0}");
        }

        IEnumerator AlbedoIgnored()
        {
            var rr = redBox.GetComponentInChildren<Renderer>();
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", Color.white);
            rr.SetPropertyBlock(mpb);
            yield return Aim(C(redBox));
            rr.SetPropertyBlock(new MaterialPropertyBlock());
            Check("Visible albedo red→white does not change thermal value", Mathf.Abs(_spot - _red) < 0.3f, $"{_red:0.0} → {_spot:0.0}");
        }

        IEnumerator SunIgnored()
        {
            float oldI = sun ? sun.intensity : 1f;
            if (sun) sun.intensity = 0f;
            yield return Aim(C(hotBox));
            if (sun) sun.intensity = oldI;
            Check("Switching the sun off does not change thermal value", Mathf.Abs(_spot - _hot) < 0.3f, $"{_hot:0.0} → {_spot:0.0}");
        }

        IEnumerator MetalReflects()
        {
            yield return Aim(C(matte)); float m = _spot;
            yield return Aim(C(metal));
            Check("Polished metal at 40 °C reads cooler than matte at 40 °C (reflects surroundings)", _spot < m - 5f, $"matte {m:0.0}, metal {_spot:0.0}");
        }

        IEnumerator WallBlocks()
        {
            yield return Aim(wallPoint.position);
            Check("Hot object behind opaque wall is not visible", _spot < hiddenBehindWall.Temperature - 50f, $"object {hiddenBehindWall.Temperature:0}, seen {_spot:0.0}");
        }

        IEnumerator GlassBlocks()
        {
            yield return Aim(glassPoint.position);
            Check("Hot object behind window glass is not visible (LWIR-opaque)", _spot < behindGlass.Temperature - 50f, $"object {behindGlass.Temperature:0}, seen {_spot:0.0}");
        }

        IEnumerator HeatFollows()
        {
            Vector3 c0 = C(movable), p0 = movable.transform.position;
            yield return Aim(c0); float atStart = _spot;
            bool wasKinematic = PlaceMovable(p0 + Vector3.right * 1.6f, true);
            yield return Aim(c0); float atOld = _spot;
            yield return Aim(C(movable)); float atNew = _spot;
            PlaceMovable(p0, wasKinematic);
            Check("Moved object: heat follows it", atStart > atOld + 10f && atNew > atOld + 10f, $"before {atStart:0.0}, old spot {atOld:0.0}, new spot {atNew:0.0}");
        }

        bool PlaceMovable(Vector3 p, bool kinematic)
        {
            var rb = movable.GetComponent<Rigidbody>();
            bool was = rb && rb.isKinematic;
            if (rb) { rb.isKinematic = kinematic; rb.position = p; }
            movable.transform.position = p;
            return was;
        }

        IEnumerator WaterCools()
        {
            float tBefore = hotBox.Temperature;
            hotBox.ApplyWater(0.6f, hotBox.transform.position);
            yield return Aim(C(hotBox));
            hotBox.SetTemperature(tBefore);
            hotBox.wetness = 0f;
            Check("Water cools: thermal value drops", _spot < _hot - 5f, $"{_hot:0.0} → {_spot:0.0}");
        }

        void CheckSmoke()
        {
            if (!smokeA || !smokeB || !SmokeSimulation.Active) return;
            float tv = SmokeSimulation.Transmittance(smokeA.position, smokeB.position, false);
            float ti = SmokeSimulation.Transmittance(smokeA.position, smokeB.position, true);
            Check("Smoke: LWIR transmits more than visible light", ti > tv * 2f && ti < 1f, $"visible {tv:0.000}, LWIR {ti:0.000}");
        }

        void OnGUI()
        {
            if (string.IsNullOrEmpty(_report)) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 12, normal = { textColor = Color.white } };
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
