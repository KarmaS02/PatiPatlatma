using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PatiPatlatma.Editor.Build
{
    /// <summary>
    /// Windows x64 oyuncu derlemesi. Yalnızca oyunun sahneleri girer (Boot → MainMenu → Gameplay); Level_Test/Level_01
    /// sahneleri test ve editör denemesi içindir. Pencere 480x270'in tam 3 katıyla açılır (piksel sanat keskin kalır).
    /// Komut satırından: <c>unity build --target StandaloneWindows64 --execute-method PatiPatlatma.Editor.Build.WindowsBuild.Perform</c>.
    /// </summary>
    public static class WindowsBuild
    {
        public const string DefaultOutput = "Builds/Windows/PatiPatlatma.exe";
        public static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/Boot.unity",
            "Assets/_Project/Scenes/Arena.unity",
            "Assets/_Project/Scenes/MainMenu.unity",
            "Assets/_Project/Scenes/Gameplay.unity",
        };

        [MenuItem("Tools/Cat Bomber/Build Windows x64", priority = 100)]
        public static void BuildFromMenu() => Build(DefaultOutput);

        /// <summary>-executeMethod girişi; "-buildOutput yol" verilirse onu kullanır.</summary>
        public static void Perform()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-buildOutput");
            var report = Build(i >= 0 && i + 1 < args.Length ? args[i + 1] : DefaultOutput);
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        public static BuildReport Build(string output)
        {
            var missing = Scenes.Where(s => !File.Exists(s)).ToArray();
            if (missing.Length > 0) throw new FileNotFoundException("Sahne yok: " + string.Join(", ", missing));

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1440;
            PlayerSettings.defaultScreenHeight = 810;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true; // LAN: ev sahibi penceresi arkada kalsa da oyun sürer
            PlayerSettings.productName = "Pati Arena";
            GameIcon.Apply();

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes,
                locationPathName = output,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });

            var s = report.summary;
            Debug.Log($"[Build] {s.result}: {s.outputPath} ({s.totalSize / (1024f * 1024f):0.0} MB, {s.totalErrors} hata, {s.totalTime.TotalSeconds:0} sn)");
            return report;
        }
    }
}
