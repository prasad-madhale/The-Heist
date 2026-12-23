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
    static readonly string[] Levels = { "EasyLevel", "HardLevel" };
    // 1 Tactical, 2 Smart, 3 Naive, 4 Safe
    static readonly int[] Agents = { 1, 2, 3, 4 };

    [UnityTest]
    public IEnumerator AgentFinishesLevelWithGold([ValueSource(nameof(Levels))] string level, [ValueSource(nameof(Agents))] int agent)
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
        Assert.Greater(Player.instance.get_player_gold_value(), 0);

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
