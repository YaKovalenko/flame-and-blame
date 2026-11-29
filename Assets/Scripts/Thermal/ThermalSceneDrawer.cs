using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace FlameAndBlame.Thermal
{
    public class ThermalSceneDrawer
    {
        static readonly int TempId = Shader.PropertyToID("_ThermalTemp");
        static readonly int EmisId = Shader.PropertyToID("_ThermalEmissivity");
        static readonly int ReflId = Shader.PropertyToID("_ThermalReflectivity");
        static readonly int AmbId = Shader.PropertyToID("_ThermalAmbient");
        static readonly int UseReflId = Shader.PropertyToID("_ThermalUseReflection");
        static readonly int CamPosId = Shader.PropertyToID("_ThermalCamPos");
        static readonly int MirrorVPId = Shader.PropertyToID("_ThermalMirrorVP");
        static readonly int MirrorTexId = Shader.PropertyToID("_ThermalReflectionTex");

        readonly Material _material;
        readonly float _sky;
        readonly int _maxMirrors;
        readonly CommandBuffer _cmd = new CommandBuffer { name = "ThermalCamera" };
        readonly ThermalEnvironment _environment;
        readonly ThermalMirrors _mirrors = new ThermalMirrors();
        readonly Plane[] _planes = new Plane[6];

        ThermalBody _owner;

        public Matrix4x4 LastViewProjection { get; private set; }
        public int MirrorsActive => _mirrors.ActiveCount;

        public ThermalSceneDrawer(Material material, float sky, int maxMirrors, float variation)
        {
            _material = material;
            _sky = sky;
            _maxMirrors = maxMirrors;
            _environment = new ThermalEnvironment(variation);
        }

        public void Dispose()
        {
            _cmd.Release();
            _mirrors.Dispose();
        }

        public void Render(RenderTexture target, ThermalView view, ThermalBody owner)
        {
            LastViewProjection = view.ViewProjection;
            _owner = owner;
            _cmd.Clear();
            _cmd.SetGlobalFloat(AmbId, ThermalSimulation.Ambient);
            RenderMirrors(view);
            DrawScene(target, view.View, view.Projection, view.Position, owner, null);
            Graphics.ExecuteCommandBuffer(_cmd);
        }

        void RenderMirrors(ThermalView view)
        {
            _mirrors.BeginFrame();
            GeometryUtility.CalculateFrustumPlanes(view.ViewProjection, _planes);
            foreach (var b in ThermalSimulation.Bodies)
                if (_mirrors.ActiveCount < _maxMirrors && Reflects(b, view.Position)) RenderMirror(b, view);
        }

        bool Reflects(ThermalBody b, Vector3 eye) => b.Reflection && b.Reflection.InFront(eye) && GeometryUtility.TestPlanesAABB(_planes, b.GetBounds());

        void RenderMirror(ThermalBody b, ThermalView view)
        {
            var surf = b.Reflection;
            Matrix4x4 mView = view.View * surf.ReflectionMatrix;
            DrawScene(_mirrors.Target(surf), mView, view.Projection, surf.ReflectionMatrix.MultiplyPoint(view.Position), b, surf);
            _mirrors.Activate(surf, GL.GetGPUProjectionMatrix(view.Projection, false) * mView);
            GeometryUtility.CalculateFrustumPlanes(view.ViewProjection, _planes);
        }

        void DrawScene(RenderTexture target, Matrix4x4 view, Matrix4x4 proj, Vector3 eye, ThermalBody skip, ThermalReflectionSurface plane)
        {
            Begin(target, view, proj, eye, plane != null);
            DrawEnvironment(plane);
            foreach (var b in ThermalSimulation.Bodies)
                if (Visible(b, skip, plane)) DrawBody(b, plane == null);
            _cmd.SetInvertCulling(false);
        }

        void Begin(RenderTexture target, Matrix4x4 view, Matrix4x4 proj, Vector3 eye, bool invert)
        {
            _cmd.SetRenderTarget(target);
            _cmd.ClearRenderTarget(true, true, new Color(_sky, 0f, 0f, 1f));
            _cmd.SetViewProjectionMatrices(view, proj);
            _cmd.SetInvertCulling(invert);
            _cmd.SetGlobalVector(CamPosId, eye);
            GeometryUtility.CalculateFrustumPlanes(proj * view, _planes);
        }

        void DrawEnvironment(ThermalReflectionSurface plane)
        {
            SetSurface(ThermalSimulation.Ambient, 0.95f, 0f, false);
            foreach (var e in _environment.Entries)
                if (InView(e.Renderer, plane)) DrawEntry(e);
        }

        bool InView(Renderer r, ThermalReflectionSurface plane)
        {
            if (!r || !r.enabled || !r.gameObject.activeInHierarchy) return false;
            if (!GeometryUtility.TestPlanesAABB(_planes, r.bounds)) return false;
            return !plane || plane.InFront(r.bounds.center);
        }

        void DrawEntry(ThermalEnvironment.Entry e)
        {
            _cmd.SetGlobalFloat(TempId, ThermalSimulation.Ambient + e.Offset);
            _cmd.SetGlobalFloat(EmisId, e.Emissivity);
            for (int s = 0; s < e.Submeshes; s++) _cmd.DrawRenderer(e.Renderer, _material, s, 0);
        }

        bool Visible(ThermalBody b, ThermalBody skip, ThermalReflectionSurface plane)
        {
            if (b == skip || (plane == null && b == _owner) || !GeometryUtility.TestPlanesAABB(_planes, b.GetBounds())) return false;
            return !plane || plane.InFront(b.GetBounds().center);
        }

        void DrawBody(ThermalBody b, bool primary)
        {
            bool mirror = primary && b.Reflection && _mirrors.IsActive(b.Reflection);
            SetSurface(b.Temperature, b.Emissivity, b.Reflectivity, mirror);
            if (mirror) BindMirror(b.Reflection);
            DrawRenderers(b);
            _cmd.SetGlobalFloat(TempId, b.Temperature);
            if (b.proxyMesh) _cmd.DrawMesh(b.proxyMesh, b.ProxyMatrix, _material, 0, 0);
        }

        void BindMirror(ThermalReflectionSurface s)
        {
            _cmd.SetGlobalTexture(MirrorTexId, _mirrors.Target(s));
            _cmd.SetGlobalMatrix(MirrorVPId, _mirrors.ViewProjection(s));
        }

        void DrawRenderers(ThermalBody b)
        {
            for (int r = 0; r < b.renderers.Length; r++)
            {
                var rend = b.renderers[r];
                if (!rend || !rend.gameObject.activeInHierarchy) continue;
                _cmd.SetGlobalFloat(TempId, b.RegionTemperature(r));
                for (int s = 0; s < b.SubmeshCounts[r]; s++) _cmd.DrawRenderer(rend, _material, s, 0);
            }
        }

        void SetSurface(float temperature, float emissivity, float reflectivity, bool mirror)
        {
            _cmd.SetGlobalFloat(TempId, temperature);
            _cmd.SetGlobalFloat(EmisId, emissivity);
            _cmd.SetGlobalFloat(ReflId, reflectivity);
            _cmd.SetGlobalFloat(UseReflId, mirror ? 1f : 0f);
        }
    }
}
