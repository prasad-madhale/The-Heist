using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds the Mac app, from the "Heist" menu or from the command line with
// -executeMethod HeistBuild.BuildMac
public static class HeistBuild
{
    const string OutputPath = "Builds/The Heist.app";

    [MenuItem("Heist/Build Mac App")]
    public static void BuildMac()
    {
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = OutputPath,
            target = BuildTarget.StandaloneOSX,
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Mac build failed: " + report.summary.result);

        Debug.Log("Built " + Path.GetFullPath(OutputPath));
    }
}

// Packs the trained models into every build, where GameFiles.cs looks for them.
class PackTrainedModels : BuildPlayerProcessor
{
    public override void PrepareForBuild(BuildPlayerContext context)
    {
        // File by file, so a stray .DS_Store doesn't get in and invalidate the app's signature.
        foreach (string model in Directory.GetFiles("models", "*.txt"))
            context.AddAdditionalPathToStreamingAssets(Path.GetFullPath(model), "models/" + Path.GetFileName(model));
    }
}
