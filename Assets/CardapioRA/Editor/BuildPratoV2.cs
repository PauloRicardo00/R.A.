using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal static class BuildPratoV2
{
    [MenuItem("Cardapio RA/Gerar APK V2")]
    private static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw new InvalidOperationException("Selecione Android antes do build.");
        var output = Path.GetFullPath(Path.Combine("Builds", "AR_Luminaria_Apresentacao.apk"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new[] {"Assets/Scenes/SampleScene.unity"}, output, BuildTarget.Android, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Build do prato V2: " + report.summary.result);
        Debug.Log("APK do prato V2 gerado: " + output);
    }
}