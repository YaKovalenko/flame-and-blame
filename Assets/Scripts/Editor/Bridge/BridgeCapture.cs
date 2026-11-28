using System.IO;
using FlameAndBlame.Thermal;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class BridgeCapture
    {
        public static void Shot(BridgeArgs a, string outDir)
        {
            var go = new GameObject("__ShotCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = ShotCamera(go, a);
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            Render(cam, a[0].StartsWith("fog"));
            Save(rt, Path.Combine(outDir, a[0] + ".png"));
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(go);
        }

        static void Render(Camera cam, bool withFog)
        {
            bool fog = RenderSettings.fog;
            RenderSettings.fog = fog && withFog;
            cam.Render();
            RenderSettings.fog = fog;
        }

        static Camera ShotCamera(GameObject go, BridgeArgs a)
        {
            var cam = go.AddComponent<Camera>();
            cam.transform.SetPositionAndRotation(a.V(1), Quaternion.Euler(a.F(4), a.F(5), 0f));
            cam.fieldOfView = a.Parts.Length > 6 ? a.F(6) : 60f;
            if (a.Parts.Length > 7) { cam.orthographic = true; cam.orthographicSize = a.F(7); }
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 2000f;
            cam.clearFlags = CameraClearFlags.Skybox;
            return cam;
        }

        public static void Save(RenderTexture rt, string path)
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        public static void ThermalShot(BridgeArgs a, string outDir)
        {
            var c = Object.FindFirstObjectByType<ThermalCameraController>();
            var rt = RenderTexture.GetTemporary(512, 384, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(c.Sensor.Texture, rt, c.DisplayMaterial);
            Save(rt, Path.Combine(outDir, a[0] + ".png"));
            RenderTexture.ReleaseTemporary(rt);
            a.Line($"tic range {c.RangeMin:0}..{c.RangeMax:0} centre {c.Sensor.CenterTemperature:0.0} equipped={c.Equipped} aim={c.Aiming}");
        }
    }
}
