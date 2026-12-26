using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildTools
{
    const string GameName = "Bren e o Jardim Molhado";
    const string OutputPath = "Builds/Jogo/BrenEOJardimMolhado.exe";

    [MenuItem("Bren/Gerar build jogável")]
    public static void BuildWindows() => Build(OutputPath, false);

    [MenuItem("Bren/Gerar build da sonda de desempenho")]
    public static void BuildProbe() => Build("Builds/Sonda/BrenEOJardimMolhado.exe", true);

    [MenuItem("Bren/Gerar build das imagens")]
    public static void BuildPictures() => Build("Builds/Imagens/BrenEOJardimMolhado.exe", false, null, "BREN_SONDA");

    // Separate executable so the real game ships none of this.
    [MenuItem("Bren/Gerar playtest do final")]
    public static void BuildPlaytestFinal() => Build("Builds/PlaytestFinal/BrenPlaytestFinal.exe", false, "Assets/_Project/Scenes/Fase3.unity", "PLAYTEST_FINAL");

    static void Build(string output, bool development, string firstScene = null, params string[] defines)
    {
        var scenes = new List<string>();
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-bren-scene") scenes.Add(args[i + 1]);
        if (scenes.Count == 0)
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
                if (s.enabled) scenes.Add(s.path);

        if (firstScene != null)
        {
            scenes.Remove(firstScene);
            scenes.Insert(0, firstScene);
        }

        AtlasSetup.Ensure();
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        PlayerSettings.productName = GameName;
        PlayerSettings.enableFrameTimingStats = development;
        var options = new BuildPlayerOptions
        {
            scenes = scenes.ToArray(),
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = development ? BuildOptions.Development : BuildOptions.None,
            extraScriptingDefines = defines
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        PlayerSettings.enableFrameTimingStats = false;   // Does not leave the option enabled in the project.
        BuildSummary s2 = report.summary;
        Debug.Log($"Build {s2.result}: {s2.totalErrors} erros, {s2.totalWarnings} avisos, {s2.totalSize / 1048576} MB, {scenes.Count} cenas -> {output}");
        if (Application.isBatchMode) EditorApplication.Exit(s2.result == BuildResult.Succeeded ? 0 : 1);
    }
}
