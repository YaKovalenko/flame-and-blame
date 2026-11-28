using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace FlameAndBlame.EditorTools
{
    public static class RebuildAllScenes
    {
        static readonly Action[] Builders =
        {
            PassShakeDemoBuilder.BuildNoPrompt,
            ThermalDemoBuilder.BuildNoPrompt,
            RescueDemoBuilder.BuildNoPrompt,
            ThermalTrailerBuilder.BuildNoPrompt,
            FirefighterPrototypeSceneBuilder.BuildNoPrompt,
        };

        [MenuItem("Tools/Flame And Blame/Rebuild All Scenes")]
        public static void Menu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Run();
        }

        public static void Run()
        {
            foreach (var build in Builders) build();
            AssetDatabase.SaveAssets();
            Debug.Log("[Rebuild] all scenes rebuilt");
        }
    }
}
