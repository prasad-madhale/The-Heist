using System;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

// Trains one agent from nothing, as often as planned, and keeps the best model it ever had.
// It plays every game in a freshly loaded level, changing levels each time. Every few games the
// agent plays each level once without random moves, which is what the log records.
public class TrainingSession : MonoBehaviour
{
    static readonly string[] Levels = { "EasyLevel", "HardLevel" };
    const int GamesBetweenTests = 20;
    const float SecondsPerFrame = 1f / 60; // of game time, however fast the computer is

    // Training games start with this share of the time limit or more, so that the agent also
    // learns what to do when time is short.
    const float ShortestGame = 0.3f;

    public static TrainingSession Current { get; private set; } // null when nobody is training
    public Policy CurrentPolicy { get; private set; }
    public int AgentType => plan.Recipe.AgentType;
    public event Action Finished;

    TrainingPlan plan;
    Learner learner;
    System.Random random;
    int run;
    int games;
    int testsLeft;
    int testGold;
    int bestGold = -1;

    int Seed => plan.FirstSeed + run;
    bool IsTesting => testsLeft > 0;
    string LogPath => GameFiles.InProject("training_info/" + plan.Recipe.Name + "_training_info.csv");

    public static TrainingSession Begin(TrainingPlan plan)
    {
        TrainingSession session = new GameObject("Training").AddComponent<TrainingSession>();
        session.StartTraining(plan);
        return session;
    }

    void Awake()
    {
        Current = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += PrepareLevel;
    }

    void OnDestroy()
    {
        Current = null;
        SceneManager.sceneLoaded -= PrepareLevel;
        Time.captureDeltaTime = 0;
    }

    void StartTraining(TrainingPlan newPlan)
    {
        plan = newPlan;
        Time.captureDeltaTime = SecondsPerFrame;
        Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
        File.WriteAllText(LogPath, "seed,games,level,gold,escaped,seconds_left,camera_hits\n");
        StartRun();
    }

    void StartRun()
    {
        games = 0;
        learner = plan.Recipe.CreateLearner(Seed);
        random = new System.Random(Seed);
        StartTrainingGame();
    }

    void StartTrainingGame()
    {
        CurrentPolicy = learner;
        SceneManager.LoadScene(Levels[games % Levels.Length]);
    }

    void StartTest()
    {
        CurrentPolicy = new TrainedPolicy(learner.Values);
        SceneManager.LoadScene(TestLevel);
    }

    string TestLevel => Levels[Levels.Length - testsLeft];

    void PrepareLevel(Scene level, LoadSceneMode mode)
    {
        if (Application.isBatchMode)
            StopDrawing();
        if (!IsTesting)
            FindAnyObjectByType<Timer>().StartLate(Mathf.Lerp(ShortestGame, 1, (float)random.NextDouble()));
    }

    static void StopDrawing()
    {
        foreach (Camera view in Camera.allCameras)
            view.enabled = false;
    }

    public void EndGame(GameResult result)
    {
        if (IsTesting)
            EndTest(result);
        else
            EndTrainingGame();
    }

    void EndTrainingGame()
    {
        games++;
        if (games % GamesBetweenTests > 0)
        {
            StartTrainingGame();
            return;
        }
        testGold = 0;
        testsLeft = Levels.Length;
        StartTest();
    }

    void EndTest(GameResult result)
    {
        Record(result);
        testGold += result.Escaped ? result.Gold : 0; // gold only counts for a thief that got away
        testsLeft--;
        if (IsTesting)
        {
            StartTest();
            return;
        }
        KeepModelIfBest();
        if (games < plan.GamesPerRun)
            StartTrainingGame();
        else
            EndRun();
    }

    void Record(GameResult result)
    {
        File.AppendAllText(LogPath, string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5:f1},{6}\n",
            Seed, games, TestLevel, result.Gold, result.Escaped ? 1 : 0, result.TimeLeft, result.CameraHits));
    }

    void EndRun()
    {
        run++;
        if (run < plan.Runs)
            StartRun();
        else
            Finished?.Invoke();
    }

    void KeepModelIfBest()
    {
        if (testGold <= bestGold)
            return;
        bestGold = testGold;
        learner.Values.Save(GameFiles.Model(plan.Recipe));
    }
}
