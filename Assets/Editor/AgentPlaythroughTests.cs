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
        yield return null;
        yield return null;

        Assert.AreEqual(1f, Time.timeScale);
        Assert.IsFalse(Player.instance.training);
        Time.timeScale = 4;

        float deadline = Time.realtimeSinceStartup + MaxRealSeconds;
        while (Timer.instance.timelimit > 0 && Time.realtimeSinceStartup < deadline)
            yield return null;
        yield return null;

        Debug.Log("PLAYTHROUGH " + SceneManager.GetActiveScene().name + " agent " + Player.instance.agent_type
            + " gold " + Player.instance.get_player_gold_value() + " fled " + QLearning.instance.Done);
        Assert.LessOrEqual(Timer.instance.timelimit, 0f, "the timer never ran out");
        Assert.AreEqual(ExpectedGold(level, agent), Player.instance.get_player_gold_value());

        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator SecondGameIsNotFrozenAfterGameOver()
    {
        PlayerPrefs.SetInt("agent_type", 1);
        EditorSceneManager.OpenScene("Assets/Scenes/ChooseLevel.unity");
        yield return new EnterPlayMode();

        SceneManager.LoadScene("EasyLevel");
        yield return null;
        yield return null;
        Timer.instance.timelimit = 0;
        yield return null;
        yield return null;
        Assert.AreEqual(0f, Time.timeScale, "game over should stop the game");

        SceneManager.LoadScene("ChooseLevel");
        yield return null;
        SceneManager.LoadScene("EasyLevel");
        yield return null;
        yield return null;
        Assert.AreEqual(1f, Time.timeScale);

        yield return new ExitPlayMode();
    }

    [TearDown]
    public void ResetTime()
    {
        Time.timeScale = 1;
    }
}
