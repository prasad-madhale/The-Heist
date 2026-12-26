using System;
using UnityEditor;
using UnityEngine;

// Trains agents from the "Heist" menu, or from the command line with
// -executeMethod HeistTraining.TrainFromCommandLine and these options:
//   -recipe smart    smart, naive, sarsa (the Safe agent) or smart_with_sarsa, see Recipe.cs
//   -seed 1 -runs 5  trains 5 times, with seeds 1 to 5
//   -games 240       games per run, rounded up to a multiple of 20
public static class HeistTraining
{
    static TrainingPlan plan;

    [MenuItem("Heist/Train/Smart")]
    static void TrainSmart() => Train(new TrainingPlan { Recipe = Recipe.Smart });

    [MenuItem("Heist/Train/Naive")]
    static void TrainNaive() => Train(new TrainingPlan { Recipe = Recipe.Naive });

    [MenuItem("Heist/Train/Safe")]
    static void TrainSafe() => Train(new TrainingPlan { Recipe = Recipe.Safe });

    public static void TrainFromCommandLine()
    {
        TrainingPlan plan = new TrainingPlan { Recipe = Recipe.Named(Option("-recipe", Recipe.Smart.Name)) };
        plan.FirstSeed = Option("-seed", plan.FirstSeed);
        plan.Runs = Option("-runs", plan.Runs);
        plan.GamesPerRun = Option("-games", plan.GamesPerRun);
        Train(plan);
    }

    static T Option<T>(string name, T fallback)
    {
        string[] arguments = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(arguments, name);
        return index < 0 ? fallback : (T)Convert.ChangeType(arguments[index + 1], typeof(T));
    }

    // The session is made once the game runs, so it never ends up in a saved scene. This relies on
    // Unity not reloading scripts when play mode starts, which is its default.
    static void Train(TrainingPlan newPlan)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Stop the game before you train an agent.");
            return;
        }
        plan = newPlan;
        EditorApplication.playModeStateChanged += StartSession;
        EditorApplication.EnterPlaymode();
    }

    static void StartSession(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode)
            return;
        EditorApplication.playModeStateChanged -= StartSession;
        TrainingSession.Begin(plan).Finished += StopPlaying;
    }

    static void StopPlaying()
    {
        if (Application.isBatchMode)
            EditorApplication.Exit(0);
        else
            EditorApplication.ExitPlaymode();
    }
}
