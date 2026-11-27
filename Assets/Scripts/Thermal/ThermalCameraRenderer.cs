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
        [Tooltip("± °C of per-object temperature variation for non-simulated scenery (gives indoor scenes structure).")]
        [SerializeField] float environmentVariation = 1.2f;

        static readonly int TempId = Shader.PropertyToID("_ThermalTemp");
        static readonly int EmisId = Shader.PropertyToID("_ThermalEmissivity");
        static readonly int ReflId = Shader.PropertyToID("_ThermalReflectivity");
        static readonly int AmbId = Shader.PropertyToID("_ThermalAmbient");
        static readonly int UseReflId = Shader.PropertyToID("_ThermalUseReflection");
        static readonly int CamPosId = Shader.PropertyToID("_ThermalCamPos");
        static readonly int MirrorVPId = Shader.PropertyToID("_ThermalMirrorVP");
        static readonly int MirrorTexId = Shader.PropertyToID("_ThermalReflectionTex");

        // Offset: small per-object temperature difference (°C). Real rooms are never perfectly isothermal – materials,
        // sun, drafts – and the camera's gain makes those 0.5–2 °C differences into readable edges.
        struct Entry { public Renderer R; public int Subs; public float Offset; public float Emissivity; }

        CommandBuffer _cmd;
        RenderTexture _rt;
        readonly Dictionary<ThermalReflectionSurface, RenderTexture> _mirrors = new Dictionary<ThermalReflectionSurface, RenderTexture>();
        readonly Dictionary<ThermalReflectionSurface, Matrix4x4> _mirrorVP = new Dictionary<ThermalReflectionSurface, Matrix4x4>();
        readonly HashSet<ThermalReflectionSurface> _activeMirrors = new HashSet<ThermalReflectionSurface>();
        readonly List<Entry> _environment = new List<Entry>();
        bool _gathered;
        float _nextGather;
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
        /// Fraction of (non-sky) pixels above HotThreshold – drives the automatic HIGH / LOW sensitivity switch.
        public float HotFraction { get; private set; }
        public const float HotThreshold = 150f;
        public const int EqBins = 128;
        readonly int[] _hist = new int[EqBins];
        readonly float[] _curve = new float[EqBins];
        /// AGC brightness curve over SceneMin..SceneMax (0..1 per bin).
        public float[] EqualizationCurve => _curve;

        /// Raw (un-clipped) min/max of the last frame, for diagnostics.
        public float RawMin { get; private set; }
        public float RawMax { get; private set; }
        public int MirrorsActive => _activeMirrors.Count;

        float[] _last;
        Matrix4x4 _lastVP, _pendingVP, _renderVP;

        /// Apparent temperature the sensor recorded at a world point (last readback), NaN if off-screen / no data.
        /// Reads the thermal data itself – used by debug tools and regression tests.
        // AsyncGPUReadback returns rows in GPU memory order: top row first on D3D/Metal/Vulkan (UV starts at top)
        public float SampleApparent(Vector3 world) => SampleApparent(world, SystemInfo.graphicsUVStartsAtTop);

        public float SampleApparent(Vector3 world, bool flipV) => SampleApparent(world, flipV, 0);

        /// Max over a (2r+1)² pixel window – the same thing the spot meter does.
        public float SampleApparent(Vector3 world, bool flipV, int r)
        {
            if (_last == null) return float.NaN;
            Vector4 c = _lastVP * new Vector4(world.x, world.y, world.z, 1f);
            if (c.w <= 0f) return float.NaN;
            float u = c.x / c.w * 0.5f + 0.5f, v = c.y / c.w * 0.5f + 0.5f;
            if (flipV) v = 1f - v;
            if (u < 0f || u > 1f || v < 0f || v > 1f) return float.NaN;
            int x = Mathf.Clamp((int)(u * resolution.x), 0, resolution.x - 1);
            int y = Mathf.Clamp((int)(v * resolution.y), 0, resolution.y - 1);
            float best = float.MinValue;
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int xx = Mathf.Clamp(x + dx, 0, resolution.x - 1), yy = Mathf.Clamp(y + dy, 0, resolution.y - 1);
                    best = Mathf.Max(best, _last[yy * resolution.x + xx]);
                }
            return best;
        }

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
                _pendingVP = _renderVP;
                AsyncGPUReadback.Request(_rt, 0, TextureFormat.RFloat, OnReadback);
            }
        }

        void OnReadback(AsyncGPUReadbackRequest req)
        {
            _readbackPending = false;
            if (req.hasError || !_rt) return;
            NativeArray<float> d = req.GetData<float>();
            int w = resolution.x, h = resolution.y;
            // spot meter: hottest value in a small window around the crosshair (like real TICs' spot box)
            float spot = float.MinValue;
            for (int sy = -4; sy <= 4; sy++)
                for (int sx = -4; sx <= 4; sx++)
                    spot = Mathf.Max(spot, d[(h / 2 + sy) * w + w / 2 + sx]);
            CenterTemperature = spot;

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
            int hot = 0, valid = 0;
            for (int i = 0; i < d.Length; i += 2)
            {
                if (d[i] <= skyTemperature + 0.5f) continue;
                valid++;
                if (d[i] >= HotThreshold) hot++;
            }
            HotFraction = valid > 0 ? hot / (float)valid : 0f;
            if (tMin > tMax) return;

            // keep a copy for spot/diagnostic sampling (4 Hz, ~50k floats – no per-frame readback)
            if (_last == null || _last.Length != d.Length) _last = new float[d.Length];
            d.CopyTo(_last);
            _lastVP = _pendingVP;

            // robust range: 1st / 99th percentile (isolated extreme pixels can't blow the scale)
            float lo0 = tMin, hi0 = Mathf.Max(tMax, tMin + 1f);
            System.Array.Clear(_hist, 0, EqBins);
            int n0 = 0;
            for (int i = 0; i < d.Length; i += 2)
            {
                float t = d[i];
                if (t <= skyTemperature + 0.5f) continue;
                _hist[Mathf.Clamp((int)((t - lo0) / (hi0 - lo0) * (EqBins - 1)), 0, EqBins - 1)]++;
                n0++;
            }
            int a0 = 0, pLo = 0, pHi = EqBins - 1;
            bool foundLo = false;
            for (int b = 0; b < EqBins; b++)
            {
                a0 += _hist[b];
                if (!foundLo && a0 >= n0 * 0.01f) { pLo = b; foundLo = true; }
                if (a0 >= n0 * 0.99f) { pHi = b; break; }
            }
            float pctLo = lo0 + (hi0 - lo0) * pLo / (EqBins - 1f);
            float pctHi = lo0 + (hi0 - lo0) * (pHi + 1) / (EqBins - 1f);
            RawMin = tMin; RawMax = tMax;
            float lo = Mathf.Min(pctLo, ThermalSimulation.Ambient - 4f);
            float hi = Mathf.Max(pctHi, lo + 20f);
            // hysteresis: ignore small range wobble (prevents the image from "breathing")
            if (HasSceneStats && Mathf.Abs(hi - SceneMax) < (SceneMax - SceneMin) * 0.08f) hi = SceneMax;
            if (HasSceneStats && Mathf.Abs(lo - SceneMin) < 1.5f) lo = SceneMin;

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
            // scenery list is refreshed every few seconds (objects spawned/enabled later must show up too)
            if (!_gathered || Time.unscaledTime >= _nextGather) { _nextGather = Time.unscaledTime + 3f; GatherEnvironment(); }

            float aspect = resolution.x / (float)resolution.y;
            Matrix4x4 proj = Matrix4x4.Perspective(fieldOfView, aspect, nearClip, farClip);
            Matrix4x4 view = ViewMatrix(Position, Rotation);
            _renderVP = proj * view;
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
                _cmd.SetGlobalFloat(TempId, ambient + e.Offset);
                _cmd.SetGlobalFloat(EmisId, e.Emissivity);
                for (int s = 0; s < e.Subs; s++) _cmd.DrawRenderer(e.R, surfaceMaterial, s, 0);
            }

            // thermal bodies
            var bodies = ThermalSimulation.Bodies;
            for (int i = 0; i < bodies.Count; i++)
            {
                var b = bodies[i];
                if (b == skip || (plane == null && b == Owner) || !GeometryUtility.TestPlanesAABB(_planes, b.GetBounds())) continue;
                if (plane && !plane.InFront(b.GetBounds().center)) continue;
                float bodyT = b.Temperature;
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
                    _cmd.SetGlobalFloat(TempId, b.RegionTemperature(r));
                    for (int s = 0; s < b.SubmeshCounts[r]; s++) _cmd.DrawRenderer(rend, surfaceMaterial, s, 0);
                }
                _cmd.SetGlobalFloat(TempId, bodyT);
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
                if (r.GetComponent<TextMesh>()) continue; // world labels
                // transparent meshes (window glass) are NOT see-through in LWIR: drawn as opaque glass (e≈0.85)
                var m = r.sharedMaterial;
                bool glass = m && m.renderQueue >= 2500;
                // deterministic per object (position hash) so the image is stable frame to frame
                Vector3 c = r.bounds.center;
                float h = Mathf.Sin(c.x * 12.9898f + c.y * 78.233f + c.z * 37.719f) * 43758.5453f;
                h -= Mathf.Floor(h);
                _environment.Add(new Entry { R = r, Subs = SubmeshCount(r), Offset = glass ? 0f : (h - 0.5f) * 2f * environmentVariation, Emissivity = glass ? 0.85f : 0.95f });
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
