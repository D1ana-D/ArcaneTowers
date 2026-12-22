using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ATBridge
{
    public static class ArcaneBuild
    {
        [MenuItem("Tools/Arcane Towers/Build Windows")]
        public static void Build()
        {
            const string scene = "Assets/Pass/Duel.unity";
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog("Arcane Towers", "Спочатку вийди з режиму Play.", "OK");
                return;
            }
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            {
                EditorUtility.DisplayDialog("Arcane Towers", "Цей редактор не має підтримки Windows x64.", "OK");
                return;
            }
            string parent = EditorUtility.OpenFolderPanel("Де створити окрему папку з грою?", "", "");
            if (string.IsNullOrEmpty(parent)) return;
            string folder = Path.Combine(parent, "ArcaneTowers-" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss"));
            if (Directory.Exists(folder)) return;
            Directory.CreateDirectory(folder);
            BuildPlayerOptions options = new BuildPlayerOptions();
            options.scenes = new string[] {scene};
            options.locationPathName = Path.Combine(folder, "ArcaneTowers.exe");
            options.target = BuildTarget.StandaloneWindows64;
            options.options = BuildOptions.None;
            BuildReport result = BuildPipeline.BuildPlayer(options);
            if (result.summary.result == BuildResult.Succeeded) EditorUtility.RevealInFinder(options.locationPathName);
            else Debug.LogError("Arcane Towers — переглянь помилки у вікні Console.");
        }
    }
}
