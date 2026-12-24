using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The in-game display. It reads the same timer and bag the old one did, which stays in the scene
// (hidden) because the game's scripts write to it.
public class LevelHud : MonoBehaviour
{
    const float SmallestPenalty = 2; // seconds; the clock never loses this much in a frame by itself
    const float UrgentTime = 10;
    const float CornerRadius = 18;
    const float BagBarWidth = 258, BagBarHeight = 8;
    const float RingSize = 74;

    static readonly Vector2 PanelSize = new Vector2(290, 66);
    static readonly Vector2 ClockSize = new Vector2(170, 66);
    static readonly Color FlashColor = new Color(1, 0.1f, 0.12f, 0.15f);

    Player player;
    AgentProfile agent;
    LevelCamera levelCamera;
    ThiefLook thief;
    RectTransform clock, bagBar;
    TextMeshProUGUI status, time, gold, bag;
    Image clockEdge, flash;
    WorkRing workRing;
    EndCard endCard;
    float lastTime, shownGold;
    bool ended;

    public FloatingTexts Announcements { get; private set; }

    public void Build(LevelCamera camera, ThiefLook thiefLook)
    {
        levelCamera = camera;
        thief = thiefLook;
        player = thief.GetComponent<Player>();
        agent = AgentProfile.Of(player);
        lastTime = FindAnyObjectByType<Timer>().timelimit;
        HideOldDisplay();

        RectTransform canvas = UiKit.NewCanvas("Level display");
        BuildFlash(canvas);
        BuildWorkRing(canvas);
        BuildAnnouncements(canvas);
        BuildAgentPanel(canvas);
        BuildClock(canvas);
        BuildLootPanel(canvas);
        endCard = UiKit.Box(canvas, "End", UiKit.Middle, Vector2.zero, Vector2.zero).gameObject.AddComponent<EndCard>();
        endCard.Build(agent.Color);
    }

    static void HideOldDisplay()
    {
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            if (canvas.isRootCanvas && canvas.renderMode != RenderMode.WorldSpace)
                canvas.enabled = false;
    }

    void BuildFlash(RectTransform canvas)
    {
        RectTransform box = UiKit.Box(canvas, "Flash", UiKit.Middle, Vector2.zero, Vector2.zero);
        UiKit.Stretch(box);
        flash = UiKit.Picture(box, null, Color.clear);
    }

    void BuildWorkRing(RectTransform canvas)
    {
        workRing = UiKit.Box(canvas, "Work", UiKit.Middle, Vector2.zero, Vector2.one * RingSize).gameObject.AddComponent<WorkRing>();
        workRing.Build();
    }

    void BuildAnnouncements(RectTransform canvas)
    {
        RectTransform box = UiKit.Box(canvas, "Announcements", UiKit.Middle, Vector2.zero, Vector2.zero);
        Announcements = box.gameObject.AddComponent<FloatingTexts>();
        Announcements.Build(canvas, levelCamera.View);
    }

    void BuildAgentPanel(RectTransform canvas)
    {
        RectTransform panel = UiKit.Box(canvas, "Agent", UiKit.TopLeft, new Vector2(20, -16), PanelSize);
        UiKit.Panel(panel, HalfVisible(agent.Color), CornerRadius);
        UiKit.Picture(UiKit.Box(panel, "Dot", UiKit.Left, new Vector2(18, 0), Vector2.one * 14), LookAssets.Get.circle, agent.Color);
        UiKit.Heading(UiKit.Box(panel, "Name", UiKit.TopLeft, new Vector2(46, -8), new Vector2(236, 28)),
            agent.Name.ToUpper() + " AGENT", 21, Color.white, TextAlignmentOptions.Left);
        status = UiKit.Body(UiKit.Box(panel, "Status", UiKit.TopLeft, new Vector2(46, -35), new Vector2(236, 22)),
            "", 14, UiKit.Muted, TextAlignmentOptions.Left);
    }

    void BuildClock(RectTransform canvas)
    {
        clock = UiKit.Box(canvas, "Clock", UiKit.Top, new Vector2(0, -16), ClockSize);
        clockEdge = UiKit.Panel(clock, UiKit.FaintEdge, CornerRadius);
        time = UiKit.Heading(UiKit.Box(clock, "Time", UiKit.Middle, Vector2.zero, ClockSize), "", 40, Color.white);
    }

    void BuildLootPanel(RectTransform canvas)
    {
        RectTransform panel = UiKit.Box(canvas, "Loot", UiKit.TopRight, new Vector2(-20, -16), PanelSize);
        UiKit.Panel(panel, HalfVisible(LookAssets.Gold), CornerRadius);
        UiKit.Picture(UiKit.Box(panel, "Coin", UiKit.TopLeft, new Vector2(16, -10), Vector2.one * 22), LookAssets.Get.circle, LookAssets.Gold);
        gold = UiKit.Heading(UiKit.Box(panel, "Gold", UiKit.TopLeft, new Vector2(48, -6), new Vector2(100, 30)),
            "", 25, LookAssets.Gold, TextAlignmentOptions.Left);
        bag = UiKit.Body(UiKit.Box(panel, "Bag", UiKit.TopRight, new Vector2(-16, -10), new Vector2(140, 22)),
            "", 14, UiKit.Muted, TextAlignmentOptions.Right);

        Vector2 barPosition = new Vector2(16, 14);
        RectTransform track = UiKit.Box(panel, "Bag track", UiKit.BottomLeft, barPosition, new Vector2(BagBarWidth, BagBarHeight));
        UiKit.RoundedBox(track, new Color(1, 1, 1, 0.14f), BagBarHeight / 2);
        bagBar = UiKit.Box(panel, "Bag bar", UiKit.BottomLeft, barPosition, new Vector2(0, BagBarHeight));
        UiKit.RoundedBox(bagBar, LookAssets.Gold, BagBarHeight / 2);
    }

    static Color HalfVisible(Color color)
    {
        color.a = 0.5f;
        return color;
    }

    void LateUpdate()
    {
        float timeLeft = Mathf.Max(0, Timer.instance.timelimit);
        ShowPenalty(timeLeft);
        ShowTime(timeLeft);
        ShowLoot();
        status.text = thief.Activity;
        if (timeLeft > 0)
            ShowWork();
        else if (!ended)
            End();
    }

    // Being caught by a camera takes several seconds off the clock at once
    void ShowPenalty(float timeLeft)
    {
        float lost = lastTime - timeLeft;
        lastTime = timeLeft;
        flash.color = Color.Lerp(flash.color, Color.clear, LookKit.Smoothing(5, Time.unscaledDeltaTime));
        if (lost < SmallestPenalty || timeLeft <= 0)
            return;
        Announcements.Show(thief.transform.position + Vector3.up * 2.4f, "-" + Mathf.RoundToInt(lost) + "s", LookAssets.Red);
        flash.color = FlashColor;
        levelCamera.Shake(0.75f);
    }

    void ShowTime(float timeLeft)
    {
        bool urgent = timeLeft <= UrgentTime;
        time.text = timeLeft.ToString("f1");
        time.color = urgent ? LookAssets.Red : Color.white;
        clockEdge.color = urgent ? LookAssets.Red : UiKit.FaintEdge;
        float heartbeat = urgent ? Mathf.Abs(Mathf.Sin(timeLeft * Mathf.PI)) : 0;
        clock.localScale = Vector3.one * (1 + 0.06f * heartbeat);
    }

    void ShowLoot()
    {
        int collected = player.get_player_gold_value();
        float countSpeed = Mathf.Max(30, Mathf.Abs(collected - shownGold) * 5);
        shownGold = Mathf.MoveTowards(shownGold, collected, countSpeed * Time.unscaledDeltaTime);
        gold.text = Mathf.RoundToInt(shownGold).ToString();

        int weight = player.get_player_gold_weight();
        bag.text = "Bag " + weight + " / " + player.CAPACITY;
        float fullWidth = BagBarWidth * Mathf.Clamp01(weight / (float)player.CAPACITY);
        float width = Mathf.Lerp(bagBar.sizeDelta.x, fullWidth, LookKit.Smoothing(9, Time.unscaledDeltaTime));
        bagBar.sizeDelta = new Vector2(width, BagBarHeight);
        bagBar.gameObject.SetActive(width > BagBarHeight); // narrower than its rounded ends
    }

    void ShowWork()
    {
        Vector2 position = Announcements.OnCanvas(thief.transform.position + Vector3.up);
        if (player.get_break_time() > 0)
            workRing.Show(position, player.get_break_time(), LookAssets.Cyan);
        else if (player.get_looting_time() > 0)
            workRing.Show(position, player.get_looting_time(), LookAssets.Gold);
        else
            workRing.Hide();
    }

    void End()
    {
        ended = true;
        workRing.Hide();
        if (QLearning.instance.Done)
            endCard.ShowEscape(agent.Name, player.get_player_gold_value());
        else
            endCard.ShowOutOfTime(agent.Name, player.get_player_gold_value());
    }
}
