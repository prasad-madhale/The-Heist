using System.IO;
using UnityEngine;

public static class GameFiles
{
    // In the editor, models live in the project root. A built app only plays: it reads the models
    // packed into it (see Assets/Editor/HeistBuild.cs).
    public static string Model(Recipe recipe)
    {
        string file = "models/" + recipe.Name + "_model.txt";
        return Application.isEditor ? InProject(file) : Path.Combine(Application.streamingAssetsPath, file);
    }

    public static string InProject(string file)
    {
        return Path.Combine(Path.GetDirectoryName(Application.dataPath), file);
    }
}
