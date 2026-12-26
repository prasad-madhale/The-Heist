using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Plays the real scenes: each trained agent on each level until the timer runs out.
// The test framework fails a test on any logged error or exception.
public class AgentPlaythroughTests
{
    const int MaxFrames = 10000; // the hard level takes 5400
    const float SecondsPerFrame = 1f / 60; // of game time, so that every run plays out the same

    // What the models in models/ achieve. Update this after retraining.
    static (int gold, bool escaped) ExpectedResult(string level, int agent)
    {
        bool easy = level == "EasyLevel";
        switch (agent)
        {
            case QLearning.TACTICAL_AGENT: return easy ? (100, true) : (210, true);
            case QLearning.SMART_AGENT: return easy ? (100, true) : (210, true);
            case QLearning.NAIVE_AGENT: return easy ? (50, true) : (60, true);
            case QLearning.SARSA_AGENT: return easy ? (100, true) : (210, true);
            default: throw new System.ArgumentException("no agent " + agent);
        }
    }

    [UnityTest]
    public IEnumerator AgentGetsExpectedResult(
        [Values("EasyLevel", "HardLevel")] string level,
        [Values(QLearning.TACTICAL_AGENT, QLearning.SMART_AGENT, QLearning.NAIVE_AGENT, QLearning.SARSA_AGENT)] int agent)
    {
        PlayerPrefs.SetInt(Player.AGENT_TYPE_KEY, agent);
        EditorSceneManager.OpenScene("Assets/Scenes/" + level + ".unity");
        yield return new EnterPlayMode();
        yield return SceneStart();
        yield return PlayUntilTimeIsUp();

        (int gold, bool escaped) result = (Player.instance.get_player_gold_value(), QLearning.instance.Done);
        Assert.AreEqual(ExpectedResult(level, agent), result);
    }

    [UnityTest]
    public IEnumerator EscapedThiefStopsStealing()
    {
        PlayerPrefs.SetInt(Player.AGENT_TYPE_KEY, QLearning.TACTICAL_AGENT);
        EditorSceneManager.OpenScene("Assets/Scenes/EasyLevel.unity");
        yield return new EnterPlayMode();
        QLearning.instance.Done = true;
        yield return SceneStart();
        yield return PlayUntilTimeIsUp();

        Assert.AreEqual(0, Player.instance.get_player_gold_value());
    }

    [UnityTest]
    public IEnumerator SecondGameIsNotFrozenAfterGameOver()
    {
        PlayerPrefs.SetInt(Player.AGENT_TYPE_KEY, QLearning.TACTICAL_AGENT);
        EditorSceneManager.OpenScene("Assets/Scenes/EasyLevel.unity");
        yield return new EnterPlayMode();
        yield return SceneStart();
        Timer.instance.timelimit = 0;
        yield return new WaitUntil(() => Time.timeScale == 0); // game over stops the game

        SceneManager.LoadScene("EasyLevel");
        yield return SceneStart();

        Assert.AreEqual(1f, Time.timeScale);
    }

    static IEnumerator SceneStart()
    {
        yield return null;
        yield return null;
    }

    static IEnumerator PlayUntilTimeIsUp()
    {
        Time.captureDeltaTime = SecondsPerFrame;
        int lastFrame = Time.frameCount + MaxFrames;
        while (Timer.instance.timelimit > 0)
        {
            if (Time.frameCount > lastFrame)
                Assert.Fail("the timer never ran out");
            yield return null;
        }
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator LeavePlayMode()
    {
        Time.timeScale = 1;
        Time.captureDeltaTime = 0;
        yield return new ExitPlayMode();
    }
}
