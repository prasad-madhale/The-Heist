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
    const float MaxRealSeconds = 60f;

    // Scores of the models in models/, so an agent playing with another agent's model is caught.
    // Update them after retraining.
    static int ExpectedGold(string level, int agent)
    {
        bool easy = level == "EasyLevel";
        switch (agent)
        {
            case QLearning.SMART_AGENT: return easy ? 70 : 180;
            case QLearning.NAIVE_AGENT: return easy ? 65 : 180;
            case QLearning.SARSA_AGENT: return easy ? 100 : 180;
            default: return easy ? 100 : 210; // Tactical
        }
    }

    [UnityTest]
    public IEnumerator AgentCollectsExpectedGold([Values("EasyLevel", "HardLevel")] string level, [Values(1, 2, 3, 4)] int agent)
    {
        PlayerPrefs.SetInt("agent_type", agent);
        EditorSceneManager.OpenScene("Assets/Scenes/" + level + ".unity");
        yield return new EnterPlayMode();
        yield return SceneStart();
        yield return PlayUntilTimeIsUp();

        Assert.AreEqual(ExpectedGold(level, agent), Player.instance.get_player_gold_value());
    }

    [UnityTest]
    public IEnumerator SecondGameIsNotFrozenAfterGameOver()
    {
        PlayerPrefs.SetInt("agent_type", QLearning.TACTICAL_AGENT);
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
        Time.timeScale = 4;
        float deadline = Time.realtimeSinceStartup + MaxRealSeconds;
        while (Timer.instance.timelimit > 0)
        {
            if (Time.realtimeSinceStartup > deadline)
                Assert.Fail("the timer never ran out");
            yield return null;
        }
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator LeavePlayMode()
    {
        Time.timeScale = 1;
        yield return new ExitPlayMode();
    }
}
