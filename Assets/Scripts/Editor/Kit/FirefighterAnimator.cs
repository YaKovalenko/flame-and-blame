using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class FirefighterAnimator
    {
        public const string Fbx = "Assets/Assets/Jucho/FirefightersPack/Models/Exports/Characters/Firefighter.fbx";
        const string ControllerPath = "Assets/Animations/Firefighter_FP.controller";
        const string MixamoDir = "Assets/Animations/Mixamo";

        public static AnimatorController Build()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Fbx);
            if (importer == null) { Debug.LogError("[FirefighterFP] Firefighter.fbx not found"); return null; }
            EnsureLooping(importer);
            var clips = AssetDatabase.LoadAllAssetsAtPath(Fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToArray();
            Debug.Log("[FirefighterFP] Clips found: " + string.Join(", ", clips.Select(c => c.name)));
            return Create(clips);
        }

        static void EnsureLooping(ModelImporter importer)
        {
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            if (clips.All(c => c.loopTime)) return;
            foreach (var c in clips) c.loopTime = true;
            importer.clipAnimations = clips;
            importer.SaveAndReimport();
        }

        static AnimatorController Create(AnimationClip[] clips)
        {
            AnimationClip idle = Pick(clips, "idle"), walk = Pick(clips, "walk"), sprint = Pick(clips, "sprint");
            var run = clips.FirstOrDefault(c => c.name.ToLower().Contains("run") && c != sprint);
            if (!idle && !walk && !run) { Debug.LogError("[FirefighterFP] No idle/walk/run clips found in Firefighter.fbx"); return null; }
            System.IO.Directory.CreateDirectory("Assets/Animations");
            var controller = ResetController(ControllerPath);
            AddLocomotion(controller, idle, walk, run, sprint);
            AddMixamoLayers(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        static AnimationClip Pick(AnimationClip[] clips, params string[] keys) => clips.FirstOrDefault(c => keys.Any(k => c.name.ToLower().Contains(k)));

        public static AnimatorController ResetController(string path)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (!c) return AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
                if (sub && sub != c) Object.DestroyImmediate(sub, true);
            c.parameters = new AnimatorControllerParameter[0];
            c.layers = new AnimatorControllerLayer[0];
            c.AddLayer("Base Layer");
            EditorUtility.SetDirty(c);
            return c;
        }

        static void AddLocomotion(AnimatorController c, AnimationClip idle, AnimationClip walk, AnimationClip run, AnimationClip sprint)
        {
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var state = c.CreateBlendTreeInController("Locomotion", out var tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            foreach (var (clip, threshold) in new[] { (idle, 0f), (walk, 2f), (run, 4f), (sprint, 6f) })
                if (clip) tree.AddChild(clip, threshold);
            c.layers[0].stateMachine.defaultState = state;
        }

        static void AddMixamoLayers(AnimatorController c)
        {
            var clips = MixamoClips();
            if (clips.Length == 0) return;
            var carry = Pick(clips, "carry", "holding");
            var dances = clips.Where(x => x.name.ToLower().Contains("dance")).ToArray();
            var panic = Pick(clips, "terrified", "panic", "scared");
            if (carry) AddCarryLayer(c, carry, UpperBodyMask());
            if (dances.Length > 0 || panic) AddDanceLayer(c, dances, panic);
            Debug.Log($"[FirefighterFP] Mixamo layers: carry={(carry ? carry.name : "-")} dances={dances.Length} panic={(panic ? panic.name : "-")}");
        }

        static AnimationClip[] MixamoClips()
        {
            if (!AssetDatabase.IsValidFolder(MixamoDir)) return new AnimationClip[0];
            return AssetDatabase.FindAssets("t:AnimationClip", new[] { MixamoDir })
                .SelectMany(g => AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g)).OfType<AnimationClip>())
                .Where(c => !c.name.StartsWith("__preview__")).Distinct().ToArray();
        }

        static AvatarMask UpperBodyMask()
        {
            string path = MixamoDir + "/UpperBody.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask) return mask;
            mask = new AvatarMask();
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                mask.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, IsUpperBody((AvatarMaskBodyPart)i));
            AssetDatabase.CreateAsset(mask, path);
            return mask;
        }

        static bool IsUpperBody(AvatarMaskBodyPart p) => p == AvatarMaskBodyPart.Head || p == AvatarMaskBodyPart.LeftArm || p == AvatarMaskBodyPart.RightArm
                                                       || p == AvatarMaskBodyPart.LeftFingers || p == AvatarMaskBodyPart.RightFingers;

        static AnimatorControllerLayer[] NewLayer(AnimatorController c, string name, float weight, AvatarMask mask)
        {
            c.AddLayer(name);
            var layers = c.layers;
            layers[^1].defaultWeight = weight;
            layers[^1].avatarMask = mask;
            return layers;
        }

        public static void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string parameter, float? duration = null)
        {
            var t = from.AddTransition(to);
            t.AddCondition(mode, threshold, parameter);
            if (duration.HasValue) t.duration = duration.Value;
            t.hasExitTime = false;
        }

        static void AddCarryLayer(AnimatorController c, AnimationClip carry, AvatarMask mask)
        {
            c.AddParameter("Carrying", AnimatorControllerParameterType.Bool);
            var layers = NewLayer(c, "Carry", 1f, mask);
            var sm = layers[^1].stateMachine;
            var empty = sm.AddState("Empty");
            var hold = sm.AddState("Hold"); hold.motion = carry;
            Link(empty, hold, AnimatorConditionMode.If, 0, "Carrying", 0.15f);
            Link(hold, empty, AnimatorConditionMode.IfNot, 0, "Carrying", 0.2f);
            c.layers = layers;
        }

        static void AddDanceLayer(AnimatorController c, AnimationClip[] dances, AnimationClip panic)
        {
            AddDanceParameters(c, dances.Length);
            var layers = NewLayer(c, "Dance", 0f, null);
            var sm = layers[^1].stateMachine;
            var idle = sm.AddState("Idle");
            if (panic) AddPanic(sm, idle, panic);
            for (int i = 0; i < dances.Length; i++) AddDance(sm, idle, dances[i], i);
            c.layers = layers;
        }

        static void AddDanceParameters(AnimatorController c, int count)
        {
            c.AddParameter("Shake", AnimatorControllerParameterType.Float);
            c.AddParameter("Alarm", AnimatorControllerParameterType.Bool);
            c.AddParameter("DanceIndex", AnimatorControllerParameterType.Int);
            c.AddParameter(new AnimatorControllerParameter { name = "DanceCount", type = AnimatorControllerParameterType.Int, defaultInt = count });
        }

        static void AddPanic(AnimatorStateMachine sm, AnimatorState idle, AnimationClip panic)
        {
            var p = sm.AddState("Panic");
            p.motion = panic;
            Link(idle, p, AnimatorConditionMode.If, 0, "Alarm");
            Link(p, idle, AnimatorConditionMode.IfNot, 0, "Alarm");
        }

        static void AddDance(AnimatorStateMachine sm, AnimatorState idle, AnimationClip dance, int index)
        {
            var s = sm.AddState(dance.name);
            s.motion = dance;
            var any = sm.AddAnyStateTransition(s);
            any.AddCondition(AnimatorConditionMode.Greater, 0.5f, "Shake");
            any.AddCondition(AnimatorConditionMode.Equals, index, "DanceIndex");
            any.canTransitionToSelf = false; any.duration = 0.1f; any.hasExitTime = false;
            Link(s, idle, AnimatorConditionMode.Less, 0.1f, "Shake", 0.25f);
        }
    }
}
