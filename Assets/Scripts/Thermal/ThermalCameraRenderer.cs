using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.Thermal
{
    public class ThermalCameraRenderer : MonoBehaviour
    {
        public const float HotThreshold = ThermalFrameStats.HotThreshold;
        public const int EqBins = ThermalFrameStats.Bins;

        [SerializeField] Material surfaceMaterial;
        [SerializeField] Vector2Int resolution = new Vector2Int(256, 192);
        [SerializeField] float fieldOfView = 50f;
        [SerializeField] float nearClip = 0.1f;
        [SerializeField] float farClip = 80f;
        [SerializeField] float refreshRate = 15f;
        [SerializeField] float skyTemperature = -20f;
        [SerializeField] int maxMirrors = 2;
        [SerializeField] float environmentVariation = 1.2f;

        RenderTexture _rt;
        ThermalSceneDrawer _drawer;
        ThermalFrameStats _stats;
        ThermalFrameSampler _sampler;
        float _nextRender, _nextReadback;
        bool _readbackPending;
        Matrix4x4 _pendingVP;

        public RenderTexture Texture => _rt;
        public Vector2Int Resolution => resolution;
        public float FieldOfView { get => fieldOfView; set => fieldOfView = Mathf.Clamp(value, 15f, 90f); }
        public bool ReadbackSupported => SystemInfo.supportsAsyncGPUReadback;
        public float CenterTemperature => _stats?.Center ?? float.NaN;
        public float SceneMin => _stats?.SceneMin ?? 15f;
        public float SceneMax => _stats?.SceneMax ?? 40f;
        public bool HasSceneStats => _stats != null && _stats.HasSceneStats;
        public float HotFraction => _stats?.HotFraction ?? 0f;
        public float[] EqualizationCurve => _stats?.Curve ?? new float[EqBins];
        public float RawMin => _stats?.RawMin ?? 0f;
        public float RawMax => _stats?.RawMax ?? 0f;
        public int MirrorsActive => _drawer?.MirrorsActive ?? 0;
        public ThermalBody Owner { get; set; }
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; } = Quaternion.identity;

        public float SampleApparent(Vector3 world) => SampleApparent(world, SystemInfo.graphicsUVStartsAtTop);
        public float SampleApparent(Vector3 world, bool flipV) => SampleApparent(world, flipV, 0);
        public float SampleApparent(Vector3 world, bool flipV, int r) => _sampler?.Sample(world, flipV, r) ?? float.NaN;

        void OnEnable()
        {
            _rt = new RenderTexture(resolution.x, resolution.y, 24, RenderTextureFormat.RHalf) { name = "ThermalRT", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            _rt.Create();
            _drawer = new ThermalSceneDrawer(surfaceMaterial, skyTemperature, maxMirrors, environmentVariation);
            _stats = new ThermalFrameStats(resolution, skyTemperature);
            _sampler = new ThermalFrameSampler(resolution);
            Position = transform.position;
            Rotation = transform.rotation;
        }

        void OnDisable()
        {
            _drawer?.Dispose();
            _drawer = null;
            if (_rt) { _rt.Release(); Destroy(_rt); }
            _readbackPending = false;
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < _nextRender) return;
            _nextRender = Time.unscaledTime + 1f / Mathf.Max(1f, refreshRate);
            if (!surfaceMaterial || _drawer == null) return;
            _drawer.Render(_rt, Camera(), Owner);
            if (ReadbackDue()) RequestReadback();
        }

        ThermalView Camera() => new ThermalView(Position, Rotation, fieldOfView, resolution.x / (float)resolution.y, nearClip, farClip);

        bool ReadbackDue() => ReadbackSupported && !_readbackPending && Time.unscaledTime >= _nextReadback;

        void RequestReadback()
        {
            _nextReadback = Time.unscaledTime + 0.25f;
            _readbackPending = true;
            _pendingVP = _drawer.LastViewProjection;
            AsyncGPUReadback.Request(_rt, 0, TextureFormat.RFloat, OnReadback);
        }

        void OnReadback(AsyncGPUReadbackRequest req)
        {
            _readbackPending = false;
            if (req.hasError || !_rt) return;
            var data = req.GetData<float>();
            if (_stats.Analyse(data)) _sampler.Store(data, _pendingVP);
        }

        public static int SubmeshCount(Renderer r)
        {
            if (r is SkinnedMeshRenderer s) return s.sharedMesh ? s.sharedMesh.subMeshCount : 0;
            var mf = r.GetComponent<MeshFilter>();
            return mf && mf.sharedMesh ? mf.sharedMesh.subMeshCount : 0;
        }

        public void Configure(Material surface, Vector2Int res) { surfaceMaterial = surface; resolution = res; }
    }
}
