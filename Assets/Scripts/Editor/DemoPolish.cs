using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FlameAndBlame.EditorTools
{
    /// <summary>
    /// Presentation layer for demo scenes: pooled particle FX, fire flicker/embers, water splashes, post-processing
    /// (bloom, vignette, grading), mission guide HUD. Pure add-ons – gameplay systems stay untouched.
    /// </summary>
    public static class DemoPolish
    {
        const string Dir = "Assets/Thermal/";

        public static void Apply(GameObject player, RescueZone zone, Transform hoseArea, Transform searchArea, string title)
        {
            var fx = new GameObject("FxLibrary").AddComponent<FxLibrary>();
            fx.Configure(ParticleMaterial());

            foreach (var f in Object.FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!f.GetComponent<FireFlicker>()) f.gameObject.AddComponent<FireFlicker>();

            foreach (var n in Object.FindObjectsByType<HoseNozzle>(FindObjectsSortMode.None))
                if (!n.GetComponent<SprayFX>()) n.gameObject.AddComponent<SprayFX>().Configure(n.transform.Find("Muzzle"), n.name.Contains("Hose") ? 9f : 5.5f);

            // the old controls box of the PASS HUD is replaced by the guide's controls strip
            foreach (var ui in Object.FindObjectsByType<PassProgressUI>(FindObjectsSortMode.None))
            {
                var so = new SerializedObject(ui);
                so.FindProperty("showControls").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            var guide = new GameObject("MissionGuide").AddComponent<MissionGuide>();
            guide.Configure(player, zone, hoseArea, searchArea);
            var gso = new SerializedObject(guide);
            gso.FindProperty("missionTitle").stringValue = title;
            gso.ApplyModifiedPropertiesWithoutUndo();

            AddPostProcessing();
        }

        static void AddPostProcessing()
        {
            System.IO.Directory.CreateDirectory(Dir);
            const string path = Dir + "PP_Demo.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                var bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(0.8f); bloom.threshold.Override(1.0f); bloom.scatter.Override(0.65f);
                var vig = profile.Add<Vignette>(true);
                vig.intensity.Override(0.28f); vig.smoothness.Override(0.45f);
                var ca = profile.Add<ColorAdjustments>(true);
                ca.contrast.Override(12f); ca.saturation.Override(14f); ca.postExposure.Override(0.1f);
                var tm = profile.Add<Tonemapping>(true);
                tm.mode.Override(TonemappingMode.ACES);
                foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
                EditorUtility.SetDirty(profile);
                AssetDatabase.SaveAssets();
            }
            var go = new GameObject("PostProcessVolume");
            var v = go.AddComponent<Volume>();
            v.isGlobal = true; v.priority = 1f; v.sharedProfile = profile;

            var cam = Object.FindFirstObjectByType<CinemachineBrain>();
            if (cam && cam.TryGetComponent(out Camera c2))
            {
                var data = c2.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            }
        }

        static Material ParticleMaterial()
        {
            const string path = Dir + "M_FxParticle.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(m, path);
            }
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            var tex = AssetDatabase.GetBuiltinExtraResource<Texture2D>("Default-Particle.psd");
            if (tex) m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}
