using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The start screen: pick a level, then an agent to play it
public class MenuLook : MonoBehaviour
{
    const float FadeSpeed = 2.5f;
    const float CardHeight = 130, CardSpacing = 146, CardsTop = 84;

    static readonly Vector2 ColumnSize = new Vector2(480, 660);
    static readonly Vector2 TabSize = new Vector2(226, 48);
    static readonly Color UnselectedTab = new Color(1, 1, 1, 0.05f);

    // kept while a level is played, so the menu reopens on the same one
    static string selectedLevel = "EasyLevel";

    CanvasGroup group;
    LevelTab[] tabs;

    class LevelTab
    {
        public string Level;
        public Image Background;
        public TextMeshProUGUI Text;
    }

    void Start()
    {
        Time.timeScale = 1; // game over stops time, and that outlives the level
        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            new GameObject("Stage").AddComponent<MenuStage>().Build(Camera.main);

        RectTransform canvas = UiKit.NewCanvas("Menu");
        group = canvas.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0;
        AddTitle(canvas);
        RectTransform choices = UiKit.Box(canvas, "Choices", UiKit.Right, new Vector2(-60, 0), ColumnSize);
        AddLevelTabs(choices);
        for (int i = 0; i < AgentProfile.All.Length; i++)
            AddAgentCard(choices, AgentProfile.All[i], CardsTop + i * CardSpacing);
        SelectLevel(selectedLevel);
    }

    static void AddTitle(RectTransform canvas)
    {
        RectTransform column = UiKit.Box(canvas, "Intro", UiKit.Left, new Vector2(70, 0), ColumnSize);
        RectTransform titleBox = UiKit.Box(column, "Title", UiKit.TopLeft, Vector2.zero, new Vector2(480, 100));
        UiKit.Heading(titleBox, "THE HEIST", 88, Color.white, TextAlignmentOptions.TopLeft).characterSpacing = 2;
        UiKit.Body(UiKit.Box(column, "Instructions", UiKit.TopLeft, new Vector2(4, -134), new Vector2(430, 60)),
            "Four AI thieves against the clock.\nPick a level, then pick who goes in.", 19, UiKit.Muted, TextAlignmentOptions.TopLeft);
    }

    void AddLevelTabs(RectTransform column)
    {
        RectTransform bar = UiKit.Box(column, "Levels", UiKit.TopLeft, Vector2.zero, new Vector2(ColumnSize.x, 64));
        UiKit.Panel(bar, UiKit.FaintEdge, 20);
        tabs = new[] { AddTab(bar, "EasyLevel", "EASY LEVEL", -117), AddTab(bar, "HardLevel", "HARD LEVEL", 117) };
    }

    LevelTab AddTab(RectTransform bar, string level, string title, float x)
    {
        RectTransform box = UiKit.Box(bar, title, UiKit.Middle, new Vector2(x, 0), TabSize);
        Image background = UiKit.RoundedBox(box, Color.white, 14);
        TextMeshProUGUI text = UiKit.TextButton(box, title, 21, () => SelectLevel(level));
        return new LevelTab { Level = level, Background = background, Text = text };
    }

    void AddAgentCard(RectTransform column, AgentProfile agent, float fromTop)
    {
        Vector2 size = new Vector2(ColumnSize.x, CardHeight);
        // placed by its middle, so it grows evenly under the pointer
        RectTransform card = UiKit.Box(column, agent.Name, UiKit.Middle, Vector2.zero, size);
        card.anchorMin = card.anchorMax = UiKit.Top;
        card.anchoredPosition = Vector2.down * (fromTop + CardHeight / 2);

        Color edge = agent.Color;
        edge.a = 0.45f;
        UiKit.Panel(card, edge, 22);
        UiKit.RoundedBox(UiKit.Box(card, "Bar", UiKit.Left, new Vector2(18, 0), new Vector2(6, 86)), agent.Color, 3);
        UiKit.Heading(UiKit.Box(card, "Name", UiKit.TopLeft, new Vector2(42, -16), new Vector2(220, 38)),
            agent.Name.ToUpper(), 29, Color.white, TextAlignmentOptions.Left);
        UiKit.Body(UiKit.Box(card, "Method", UiKit.TopRight, new Vector2(-22, -20), new Vector2(190, 28)),
            agent.Method, 13, agent.Color, TextAlignmentOptions.Right);
        UiKit.Body(UiKit.Box(card, "Description", UiKit.TopLeft, new Vector2(42, -58), new Vector2(400, 58)),
            agent.Description, 15.5f, UiKit.Muted, TextAlignmentOptions.TopLeft);
        UiKit.MakeClickable(card, () => Play(agent));
    }

    void SelectLevel(string level)
    {
        selectedLevel = level;
        foreach (LevelTab tab in tabs)
        {
            bool selected = tab.Level == level;
            tab.Background.color = selected ? LookAssets.Gold : UnselectedTab;
            tab.Text.color = selected ? LookAssets.Ink : UiKit.Muted;
        }
    }

    static void Play(AgentProfile agent)
    {
        PlayerPrefs.SetInt(Player.AGENT_TYPE_KEY, agent.Type);
        SceneManager.LoadScene(selectedLevel);
    }

    void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, 1, FadeSpeed * Time.deltaTime);
    }
}
