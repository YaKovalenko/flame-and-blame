using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.Thermal
{
    /// <summary>
    /// Renders a thermal image: every opaque mesh is drawn into a small RHalf RenderTexture whose red channel holds
    /// APPARENT TEMPERATURE in °C (ThermalBody temperature × emissivity + reflected ambient/mirror). Colour, palette,
    /// range and noise are applied only when displaying (ThermalDisplay shader), so the image is driven by thermal data,
    /// never by visible RGB. Particles (smoke, flames) are not drawn – the sensor sees through smoke; fire cores are
    /// visible through their ThermalBody proxies.
    /// Implementation: one CommandBuffer executed at the sensor refresh rate (no extra Camera, no URP asset changes,
    /// works on WebGL). Each instance is independent; RenderTextures are released on disable.
    /// </summary>
    public class ThermalCameraRenderer : MonoBehaviour
    {
        [SerializeField] Material surfaceMaterial;
        [SerializeField] Vector2Int resolution = new Vector2Int(256, 192);
        [SerializeField] float fieldOfView = 50f;
        [SerializeField] float nearClip = 0.1f;
        [SerializeField] float farClip = 80f;
        [Tooltip("Sensor refresh (Hz). Real TICs run at 9–30 Hz; low values also give the slight response delay.")]
        [SerializeField] float refreshRate = 15f;
        [Tooltip("Temperature written where nothing is hit (open sky is cold in long-wave IR).")]
        [SerializeField] float skyTemperature = -20f;
        [SerializeField] int maxMirrors = 2;

        static readonly int TempId = Shader.PropertyToID("_ThermalTemp");
        static readonly int EmisId = Shader.PropertyToID("_ThermalEmissivity");
        static readonly int ReflId = Shader.PropertyToID("_ThermalReflectivity");
        static readonly int AmbId = Shader.PropertyToID("_ThermalAmbient");
        static readonly int UseReflId = Shader.PropertyToID("_ThermalUseReflection");
        static readonly int CamPosId = Shader.PropertyToID("_ThermalCamPos");
        static readonly int MirrorVPId = Shader.PropertyToID("_ThermalMirrorVP");
        static readonly int MirrorTexId = Shader.PropertyToID("_ThermalReflectionTex");

        struct Entry { public Renderer R; public int Subs; }

        CommandBuffer _cmd;
        RenderTexture _rt;
        readonly Dictionary<ThermalReflectionSurface, RenderTexture> _mirrors = new Dictionary<ThermalReflectionSurface, RenderTexture>();
        readonly Dictionary<ThermalReflectionSurface, Matrix4x4> _mirrorVP = new Dictionary<ThermalReflectionSurface, Matrix4x4>();
        readonly HashSet<ThermalReflectionSurface> _activeMirrors = new HashSet<ThermalReflectionSurface>();
        readonly List<Entry> _environment = new List<Entry>();
        bool _gathered;
        readonly Plane[] _planes = new Plane[6];
        float _nextRender;

        // readback (centre value + auto range), a few times per second, async – no stalls
        float _nextReadback;
        bool _readbackPending;

        public RenderTexture Texture => _rt;
        public Vector2Int Resolution => resolution;
        public float FieldOfView { get => fieldOfView; set => fieldOfView = Mathf.Clamp(value, 15f, 90f); }
        public bool ReadbackSupported => SystemInfo.supportsAsyncGPUReadback;
        /// Apparent temperature at the image centre (°C), NaN until the first readback.
        public float CenterTemperature { get; private set; } = float.NaN;
        /// 2nd/98th percentile of the last frame, for automatic gain.
        public float SceneMin { get; private set; } = 15f;
        public float SceneMax { get; private set; } = 40f;
        public bool HasSceneStats { get; private set; }
        public const int EqBins = 128;
        readonly int[] _hist = new int[EqBins];
        readonly float[] _curve = new float[EqBins];
        /// AGC brightness curve over SceneMin..SceneMax (0..1 per bin).
        public float[] EqualizationCurve => _curve;

        /// The holder's own body: not seen directly by its own sensor, but still visible in reflections.
        public ThermalBody Owner { get; set; }

        /// Pose of the sensor; set by the controller (device or eye).
        public Vector3 Position { get; set; }
        public Quaternion Rotation { get; set; } = Quaternion.identity;

        void OnEnable()
        {
            _cmd = new CommandBuffer { name = "ThermalCamera" };
            _rt = new RenderTexture(resolution.x, resolution.y, 24, RenderTextureFormat.RHalf)
            {
                name = "ThermalRT", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            _rt.Create();
            Position = transform.position;
            Rotation = transform.rotation;
        }

        void OnDisable()
        {
            _cmd?.Release();
            _cmd = null;
            if (_rt) { _rt.Release(); Destroy(_rt); }
            foreach (var m in _mirrors.Values) if (m) { m.Release(); Destroy(m); }
            _mirrors.Clear();
            _readbackPending = false;
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < _nextRender) return;
            _nextRender = Time.unscaledTime + 1f / Mathf.Max(1f, refreshRate);
            Render();
            if (ReadbackSupported && !_readbackPending && Time.unscaledTime >= _nextReadback)
            {
                _nextReadback = Time.unscaledTime + 0.25f;
                _readbackPending = true;
                AsyncGPUReadback.Request(_rt, 0, TextureFormat.RFloat, OnReadback);
            }
        }

        void OnReadback(AsyncGPUReadbackRequest req)
        {
            _readbackPending = false;
            if (req.hasError || !_rt) return;
            NativeArray<float> d = req.GetData<float>();
            int w = resolution.x, h = resolution.y;
            CenterTemperature = d[(h / 2) * w + w / 2];

            // automatic gain control, like real TICs: range = scene min..max, brightness curve = clipped histogram
            // equalisation (each temperature band gets screen contrast in proportion to how much of the image it covers,
            // but a huge uniform background can't eat the whole scale)
            float tMin = float.MaxValue, tMax = float.MinValue;
            for (int i = 0; i < d.Length; i += 2)
            {
                float t = d[i];
                if (t <= skyTemperature + 0.5f) continue; // ignore sky
                if (t < tMin) tMin = t;
                if (t > tMax) tMax = t;
            }
            if (tMin > tMax) return;
            float lo = Mathf.Min(tMin, ThermalSimulation.Ambient - 4f);
            float hi = Mathf.Max(tMax, lo + 20f);

            int bins = EqBins, count = 0;
            System.Array.Clear(_hist, 0, bins);
            for (int i = 0; i < d.Length; i += 2)
            {
                float t = d[i];
                if (t <= skyTemperature + 0.5f) continue;
                _hist[Mathf.Clamp((int)((t - lo) / (hi - lo) * (bins - 1)), 0, bins - 1)]++;
                count++;
            }
            int clip = Mathf.Max(1, Mathf.CeilToInt(count / (float)bins * 4f));
            int total = 0;
            for (int b = 0; b < bins; b++) { _hist[b] = Mathf.Min(_hist[b], clip); total += _hist[b]; }
            int acc = 0;
            for (int b = 0; b < bins; b++)
            {
                acc += _hist[b];
                float eq = acc / (float)Mathf.Max(1, total);
                float lin = b / (bins - 1f);
                _curve[b] = Mathf.Lerp(lin, eq, 0.75f);
            }
            SceneMin = lo;
            SceneMax = hi;
            HasSceneStats = true;
        }

        // ------------------------------------------------------------------ rendering

        void Render()
        {
            if (!surfaceMaterial || _cmd == null) return;
            if (!_gathered) GatherEnvironment();

            float aspect = resolution.x / (float)resolution.y;
            Matrix4x4 proj = Matrix4x4.Perspective(fieldOfView, aspect, nearClip, farClip);
            Matrix4x4 view = ViewMatrix(Position, Rotation);
            float ambient = ThermalSimulation.Ambient;

            _cmd.Clear();
            _cmd.SetGlobalFloat(AmbId, ambient);

            // 1) mirrored views for reflective surfaces facing the sensor
            int mirrors = 0;
            _activeMirrors.Clear();
            var bodies = ThermalSimulation.Bodies;
            GeometryUtility.CalculateFrustumPlanes(proj * view, _planes);
            for (int i = 0; i < bodies.Count && mirrors < maxMirrors; i++)
            {
                var surf = bodies[i].Reflection;
                if (!surf || !surf.InFront(Position) || !GeometryUtility.TestPlanesAABB(_planes, bodies[i].GetBounds())) continue;
                var rt = MirrorRT(surf);
                Matrix4x4 mView = view * surf.ReflectionMatrix;
                Vector3 mPos = surf.ReflectionMatrix.MultiplyPoint(Position);
                DrawScene(rt, mView, proj, mPos, ambient, bodies[i], invert: true, plane: surf);
                _mirrorVP[surf] = GL.GetGPUProjectionMatrix(proj, false) * mView;
                _activeMirrors.Add(surf);
                mirrors++;
            }

            // 2) main view
            DrawScene(_rt, view, proj, Position, ambient, null, invert: false, plane: null);
            Graphics.ExecuteCommandBuffer(_cmd);
        }

        void DrawScene(RenderTexture target, Matrix4x4 view, Matrix4x4 proj, Vector3 camPos, float ambient, ThermalBody skip, bool invert, ThermalReflectionSurface plane)
        {
            _cmd.SetRenderTarget(target);
            _cmd.ClearRenderTarget(true, true, new Color(skyTemperature, 0f, 0f, 1f));
            _cmd.SetViewProjectionMatrices(view, proj);
            _cmd.SetInvertCulling(invert);
            _cmd.SetGlobalVector(CamPosId, camPos);
            GeometryUtility.CalculateFrustumPlanes(proj * view, _planes);

            // environment: ambient temperature, ordinary emissivity
            _cmd.SetGlobalFloat(TempId, ambient);
            _cmd.SetGlobalFloat(EmisId, 0.95f);
            _cmd.SetGlobalFloat(ReflId, 0f);
            _cmd.SetGlobalFloat(UseReflId, 0f);
            for (int i = 0; i < _environment.Count; i++)
            {
                var e = _environment[i];
                if (!e.R || !e.R.enabled || !e.R.gameObject.activeInHierarchy) continue;
                if (!GeometryUtility.TestPlanesAABB(_planes, e.R.bounds)) continue;
                if (plane && !plane.InFront(e.R.bounds.center)) continue; // a mirror only shows what is in front of it
                for (int s = 0; s < e.Subs; s++) _cmd.DrawRenderer(e.R, surfaceMaterial, s, 0);
            }

            // thermal bodies
            var bodies = ThermalSimulation.Bodies;
            for (int i = 0; i < bodies.Count; i++)
            {
                var b = bodies[i];
                if (b == skip || (plane == null && b == Owner) || !GeometryUtility.TestPlanesAABB(_planes, b.GetBounds())) continue;
                if (plane && !plane.InFront(b.GetBounds().center)) continue;
                _cmd.SetGlobalFloat(TempId, b.Temperature);
                _cmd.SetGlobalFloat(EmisId, b.Emissivity);
                _cmd.SetGlobalFloat(ReflId, b.Reflectivity);
                bool mirror = skip == null && b.Reflection && _activeMirrors.Contains(b.Reflection);
                _cmd.SetGlobalFloat(UseReflId, mirror ? 1f : 0f);
                if (mirror)
                {
                    _cmd.SetGlobalTexture(MirrorTexId, _mirrors[b.Reflection]);
                    _cmd.SetGlobalMatrix(MirrorVPId, _mirrorVP[b.Reflection]);
                }
                var rs = b.renderers;
                for (int r = 0; r < rs.Length; r++)
                {
                    var rend = rs[r];
                    if (!rend || !rend.gameObject.activeInHierarchy) continue;
                    for (int s = 0; s < b.SubmeshCounts[r]; s++) _cmd.DrawRenderer(rend, surfaceMaterial, s, 0);
                }
                if (b.proxyMesh) _cmd.DrawMesh(b.proxyMesh, b.ProxyMatrix, surfaceMaterial, 0, 0);
            }
            _cmd.SetInvertCulling(false);
        }

        RenderTexture MirrorRT(ThermalReflectionSurface s)
        {
            if (_mirrors.TryGetValue(s, out var rt) && rt) return rt;
            rt = new RenderTexture(s.resolution, s.resolution, 24, RenderTextureFormat.RHalf) { name = "ThermalMirrorRT", filterMode = FilterMode.Bilinear };
            rt.Create();
            _mirrors[s] = rt;
            return rt;
        }

        static Matrix4x4 ViewMatrix(Vector3 pos, Quaternion rot)
        {
            // Unity cameras look down -Z in view space
            return Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(pos, rot, Vector3.one).inverse;
        }

        /// One-time collection of opaque scene meshes that are not ThermalBodies (they render at ambient).
        void GatherEnvironment()
        {
            _gathered = true;
            _environment.Clear();
            foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                if (r.GetComponentInParent<ThermalBody>() || r.GetComponentInParent<ThermalIgnore>()) continue;
                var m = r.sharedMaterial;
                if (m && m.renderQueue >= 2500) continue; // transparent: glass panes without a body, text, decals
                _environment.Add(new Entry { R = r, Subs = SubmeshCount(r) });
            }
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
