using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace WaxMaxing.Editor
{
    public static class WindowsBuild
    {
        const string Scene = "Assets/WaxMaxing/Scenes/Workshop.unity";

        [MenuItem("WaxMaxing/Windows-Build erstellen")]
        public static void Build()
        {
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
                throw new BuildFailedException("Die URP-Pipeline ist nicht zugewiesen.");
            var args = Environment.GetCommandLineArgs();
            var index = Array.IndexOf(args, "-waxStage");
            int stage = index >= 0 ? int.Parse(args[index + 1]) : 6;
            if (stage < 0 || stage > 6) throw new ArgumentOutOfRangeException("stage");
            if (stage == 1) WaxColliderCheck.Run();
            PlayerSettings.productName = "WaxMaxing";
            PlayerSettings.companyName = "WaxMaxing";
            var icon=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/WaxMaxing/Brand/WorkshopStamp.png");
            if(!icon) throw new BuildFailedException("Das Werkstattemblem für die Anwendung fehlt.");
            var sizes=PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone,IconKind.Any);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone,Enumerable.Repeat(icon,sizes.Length).ToArray(),IconKind.Any);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            var rootOption = Array.IndexOf(args, "-waxDeliveryRoot");
            var delivery = rootOption >= 0 ? Path.GetFullPath(args[rootOption + 1]) : Directory.GetCurrentDirectory();
            var dir = Path.Combine(delivery, "Builds", "M"+stage, "Windows");
            Directory.CreateDirectory(dir);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { Scene }, locationPathName = Path.Combine(dir, "WaxMaxing.exe"),
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.StrictMode,
                extraScriptingDefines = new[] { "WAX_M" + stage }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new IOException("Windows-Build fehlgeschlagen: " + report.summary.result);
            foreach (var folder in Directory.GetDirectories(dir, "*DoNotShip*"))
            {
                var symbols = Path.Combine(Path.GetDirectoryName(dir), "Symbole", System.Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(symbols);
                Directory.Move(folder, Path.Combine(symbols, Path.GetFileName(folder)));
            }
            var count = Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
                .Sum(f => new FileInfo(f).Length);
            var reports = Path.Combine(delivery, "Reports");
            Directory.CreateDirectory(reports);
            File.WriteAllText(Path.Combine(reports, "M" + stage + "-Build.txt"), "WaxMaxing M" + stage + Environment.NewLine
                + "Unity " + Application.unityVersion + Environment.NewLine + "Windows x64 Mono | " + count
                + " Bytes im vollständigen auszuliefernden Windows-Ordner" + Environment.NewLine);
            if (count > 500000000) throw new IOException("Build überschreitet 500 MB.");
        }
    }
}
