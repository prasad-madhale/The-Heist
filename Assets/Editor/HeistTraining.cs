using System;
using UnityEditor;
using UnityEngine;

// Trains agents from the "Heist" menu, or from the command line with
// -executeMethod HeistTraining.TrainFromCommandLine and these options:
//   -agent 2         2 is Smart, 3 is Naive, 4 is Safe
//   -recipe smart    how it learns (see Recipe.cs), by default the agent's own way
//   -seed 1 -runs 5  trains 5 times, with seeds 1 to 5
//   -games 240       games per run
public static class HeistTraining
{
    static Action<TrainingSession> setup;

    [MenuItem("Heist/Train/Smart")]
    static void TrainSmart() => Train(session => session.agentType = QLearning.SMART_AGENT);

    [MenuItem("Heist/Train/Naive")]
    static void TrainNaive() => Train(session => session.agentType = QLearning.NAIVE_AGENT);

    [MenuItem("Heist/Train/Safe")]
    static void TrainSafe() => Train(session => session.agentType = QLearning.SARSA_AGENT);

    public static void TrainFromCommandLine()
    {
        Train(session =>
        {
            session.agentType = Option("-agent", session.agentType);
            session.recipeName = Option("-recipe", session.recipeName);
            session.firstSeed = Option("-seed", session.firstSeed);
            session.runs = Option("-runs", session.runs);
            session.gamesPerRun = Option("-games", session.gamesPerRun);
        });
    }

    static T Option<T>(string name, T fallback)
    {
        string[] arguments = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(arguments, name);
        return index < 0 ? fallback : (T)Convert.ChangeType(arguments[index + 1], typeof(T));
    }

    // The session is made once the game runs, so it never ends up in a saved scene. This relies on
    // Unity not reloading scripts when play mode starts, which is its default.
    static void Train(Action<TrainingSession> sessionSetup)
    {
        setup = sessionSetup;
        EditorApplication.playModeStateChanged += StartSession;
        EditorApplication.EnterPlaymode();
    }

    static void StartSession(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode)
            return;
        EditorApplication.playModeStateChanged -= StartSession;
        TrainingSession session = new GameObject("Training").AddComponent<TrainingSession>();
        setup(session);
        session.Finished += StopPlaying;
    }

    static void StopPlaying()
    {
        if (Application.isBatchMode)
            EditorApplication.Exit(0);
        else
            EditorApplication.ExitPlaymode();
    }
}
