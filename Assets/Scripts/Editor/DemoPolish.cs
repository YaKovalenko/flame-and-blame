using FlameAndBlame.Core;
using FlameAndBlame.Gameplay;
using FlameAndBlame.Pass;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FlameAndBlame.EditorTools
{
    public static class DemoPolish
    {
        const string ProfilePath = "Assets/Thermal/PP_Demo.asset";

        public static void Apply(GameObject player, RescueZone zone, Transform hoseArea, Transform searchArea, string title)
        {
            new GameObject("FxLibrary").AddComponent<FxLibrary>().Configure(MaterialKit.SoftParticle("Assets/Thermal/M_FxParticle.mat"));
            foreach (var f in Object.FindObjectsByType<FireSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!f.GetComponent<FireFlicker>()) f.gameObject.AddComponent<FireFlicker>();
            foreach (var n in Object.FindObjectsByType<HoseNozzle>(FindObjectsSortMode.None))
                if (!n.GetComponent<SprayFX>()) n.gameObject.AddComponent<SprayFX>().Configure(n.transform.Find("Muzzle"), n.name.Contains("Hose") ? 9f : 5.5f);
            var guide = new GameObject("MissionGuide").AddComponent<MissionGuide>();
            guide.Configure(player, zone, hoseArea, searchArea);
            SceneKit.SetProperty(guide, "missionTitle", title);
            AddPostProcessing();
        }

        static void AddPostProcessing()
        {
            var v = new GameObject("PostProcessVolume").AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 1f;
            v.sharedProfile = Profile();
            var brain = Object.FindFirstObjectByType<CinemachineBrain>();
            if (!brain || !brain.TryGetComponent(out Camera cam)) return;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
        }

        static VolumeProfile Profile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            return profile ? profile : CreateProfile();
        }

        static VolumeProfile CreateProfile()
        {
            System.IO.Directory.CreateDirectory("Assets/Thermal");
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            AddEffects(profile);
            foreach (var c in profile.components) { c.name = c.GetType().Name; AssetDatabase.AddObjectToAsset(c, profile); }
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        static void AddEffects(VolumeProfile profile)
        {
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.8f); bloom.threshold.Override(1.0f); bloom.scatter.Override(0.65f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.28f); vig.smoothness.Override(0.45f);
            var ca = profile.Add<ColorAdjustments>(true);
            ca.contrast.Override(12f); ca.saturation.Override(14f); ca.postExposure.Override(0.1f);
            profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.ACES);
        }
    }
}
