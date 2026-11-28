using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class HumanoidImport
    {
        public static void Run(BridgeArgs a)
        {
            var parts = a.Raw.Split('|');
            var path = parts[0];
            Configure(path, parts.Length > 1 && parts[1] == "loop");
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            var av = assets.OfType<Avatar>().FirstOrDefault();
            a.Line($"{path}: avatar={(av ? av.name : "none")} valid={av && av.isValid} human={av && av.isHuman}");
            foreach (var c in assets.OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")))
                a.Line($"  clip {c.name} len={c.length:0.0}s human={c.humanMotion}");
        }

        static void Configure(string path, bool loop)
        {
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            if (loop) imp.clipAnimations = imp.defaultClipAnimations.Select(c => Looping(c, Path.GetFileNameWithoutExtension(path))).ToArray();
            imp.SaveAndReimport();
        }

        static ModelImporterClipAnimation Looping(ModelImporterClipAnimation c, string name)
        {
            c.name = name;
            c.loopTime = true;
            c.lockRootRotation = true;
            c.lockRootHeightY = true;
            c.lockRootPositionXZ = true;
            c.keepOriginalOrientation = true;
            c.keepOriginalPositionY = true;
            return c;
        }
    }
}
