using UnityEngine;
using TicMode = FlameAndBlame.Thermal.ThermalCameraController.TicMode;
using RangeMode = FlameAndBlame.Thermal.ThermalCameraController.RangeMode;

namespace FlameAndBlame.Thermal
{
    public class ThermalDisplay
    {
        static readonly int MinId = Shader.PropertyToID("_MinT"), MaxId = Shader.PropertyToID("_MaxT");
        static readonly int PalId = Shader.PropertyToID("_Palette"), TexId = Shader.PropertyToID("_MainTex");
        static readonly int NoiseId = Shader.PropertyToID("_Noise"), ResId = Shader.PropertyToID("_Res"), GammaId = Shader.PropertyToID("_Gamma");
        static readonly int ModeId = Shader.PropertyToID("_Mode"), C1Id = Shader.PropertyToID("_C1"), C2Id = Shader.PropertyToID("_C2"), C3Id = Shader.PropertyToID("_C3");
        static readonly int EqId = Shader.PropertyToID("_EqLut"), UseEqId = Shader.PropertyToID("_UseEq");

        readonly float _noise;
        readonly float[] _agc = new float[ThermalFrameStats.Bins];
        Texture2D _agcTex, _scaleTex;
        TicMode _mode;
        ThermalRange _range;

        public Material Material { get; }
        public FireColours Fire { get; }
        public bool UsesAgc { get; private set; }

        public ThermalDisplay(Material template, FireColours fire, float noise)
        {
            Material = new Material(template) { name = "ThermalDisplay (instance)" };
            Fire = fire;
            _noise = noise;
            for (int i = 0; i < _agc.Length; i++) _agc[i] = i / (_agc.Length - 1f);
        }

        public static ThermalPaletteType PaletteFor(TicMode m) => m == TicMode.BlackHot ? ThermalPaletteType.BlackHot : m == TicMode.Ironbow ? ThermalPaletteType.Ironbow : ThermalPaletteType.WhiteHot;

        public void Update(ThermalCameraRenderer sensor, TicMode mode, ThermalRange range)
        {
            _mode = mode;
            _range = range;
            UsesAgc = range.Mode == RangeMode.Auto && sensor.HasSceneStats && mode != TicMode.Fire;
            SetImage(sensor, mode);
            SetRange(range);
            UpdateAgc(sensor);
        }

        void SetImage(ThermalCameraRenderer sensor, TicMode mode)
        {
            Material.SetTexture(TexId, sensor.Texture);
            Material.SetTexture(PalId, ThermalPalette.Get(PaletteFor(mode)));
            Material.SetFloat(ModeId, mode == TicMode.Fire ? 1f : 0f);
            Material.SetFloat(NoiseId, _noise);
            Material.SetFloat(GammaId, 1f);
            Material.SetVector(ResId, new Vector4(sensor.Resolution.x, sensor.Resolution.y, 0, 0));
        }

        void SetRange(ThermalRange range)
        {
            Material.SetFloat(C1Id, Fire.From);
            Material.SetFloat(C2Id, Fire.OrangeFrom);
            Material.SetFloat(C3Id, Fire.RedAt);
            Material.SetFloat(MinId, range.Min);
            Material.SetFloat(MaxId, range.Max);
        }

        void UpdateAgc(ThermalCameraRenderer sensor)
        {
            Material.SetFloat(UseEqId, UsesAgc ? 1f : 0f);
            if (!UsesAgc) return;
            if (!_agcTex) _agcTex = new Texture2D(_agc.Length, 1, TextureFormat.RFloat, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            float k = 1f - Mathf.Exp(-Time.deltaTime * 3f);
            for (int i = 0; i < _agc.Length; i++) _agc[i] = Mathf.Lerp(_agc[i], sensor.EqualizationCurve[i], k);
            _agcTex.SetPixelData(_agc, 0);
            _agcTex.Apply(false);
            Material.SetTexture(EqId, _agcTex);
        }

        public Color ColourAt(float t)
        {
            float n = Mathf.Clamp01((t - _range.Min) / Mathf.Max(0.01f, _range.Max - _range.Min));
            if (UsesAgc && _agcTex) n = _agc[Mathf.Clamp(Mathf.RoundToInt(n * (_agc.Length - 1)), 0, _agc.Length - 1)];
            if (_mode != TicMode.Fire) return ThermalPalette.Get(PaletteFor(_mode)).GetPixelBilinear(n, 0.5f);
            return t >= Fire.From ? Fire.At(t) : new Color(n, n, n);
        }

        public Texture2D ScaleTexture()
        {
            if (!_scaleTex) _scaleTex = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int i = 0; i < 64; i++) _scaleTex.SetPixel(0, i, ColourAt(Mathf.Lerp(_range.Min, _range.Max, i / 63f)));
            _scaleTex.Apply(false);
            return _scaleTex;
        }

        public void Dispose()
        {
            if (Material) Object.Destroy(Material);
            if (_agcTex) Object.Destroy(_agcTex);
            if (_scaleTex) Object.Destroy(_scaleTex);
        }
    }
}
