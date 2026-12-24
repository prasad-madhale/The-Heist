using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The in-game display. It reads the same timer and bag the old one did, which stays in the scene
// (hidden) because the game's scripts write to it.
public class LevelHud : MonoBehaviour
{
    class Floating
    {
        public TextMeshProUGUI text;
        public Vector3 world;
        public float age;
    }

    const float FloatTime = 1.3f;

    static LevelHud current;

    LevelLook level;
    Camera view;
    ThiefLook thief;
    RectTransform canvas, clock, end;
    CanvasGroup endGroup;
    TextMeshProUGUI status, time, gold, bag, endTitle, endGold, endNote;
    Image clockEdge, bagBar, flash, ring, ringBack;
    float lastTime, shownGold, workTotal, endAge = -1;
    readonly List<Floating> floating = new List<Floating>();

    public void Build(LevelLook owner, Camera camera)
    {
        current = this;
        level = owner;
        view = camera;
        LookAssets a = LookAssets.Get;

        foreach (Canvas old in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            if (old.isRootCanvas && old.renderMode != RenderMode.WorldSpace)
                old.enabled = false;

        canvas = UiKit.NewCanvas("Level display", 10);
        int agent = Mathf.Clamp(Player.instance.agent_type, 1, 4);
        Color accent = LookAssets.AgentColors[agent];
        Vector2 topLeft = new Vector2(0, 1), topRight = Vector2.one, top = new Vector2(0.5f, 1), middle = Vector2.one / 2;

        flash = UiKit.Picture("Flash", canvas, middle, Vector2.zero, Vector2.zero, null, Color.clear);
        UiKit.Stretch(flash.rectTransform);

        ringBack = UiKit.Picture("Work back", canvas, middle, Vector2.zero, Vector2.one * 74, a.ring, new Color(0, 0, 0, 0.55f));
        ring = UiKit.Picture("Work", ringBack.transform, middle, Vector2.zero, Vector2.one * 74, a.ring, LookAssets.Gold);
        ring.type = Image.Type.Filled;
        ring.fillMethod = Image.FillMethod.Radial360;
        ring.fillOrigin = (int)Image.Origin360.Top;

        Transform who = UiKit.Panel("Agent", canvas, topLeft, new Vector2(20, -16), new Vector2(290, 66), accent * new Color(1, 1, 1, 0.5f)).transform;
        UiKit.Picture("Dot", who, new Vector2(0, 0.5f), new Vector2(18, 0), Vector2.one * 14, a.circle, accent);
        UiKit.Label("Name", who, topLeft, new Vector2(46, -8), new Vector2(236, 28), LookAssets.AgentNames[agent].ToUpper() + " AGENT", a.heading, 21, Color.white, TextAlignmentOptions.Left);
        status = UiKit.Label("Status", who, topLeft, new Vector2(46, -35), new Vector2(236, 22), "", a.body, 14, UiKit.Muted, TextAlignmentOptions.Left);

        Image clockPanel = UiKit.Panel("Clock", canvas, top, new Vector2(0, -16), new Vector2(170, 66), new Color(1, 1, 1, 0.25f));
        clock = clockPanel.rectTransform;
        clockEdge = clockPanel.transform.GetChild(0).GetComponent<Image>();
        time = UiKit.Label("Time", clock, middle, Vector2.zero, new Vector2(170, 60), "", a.heading, 40, Color.white, TextAlignmentOptions.Center);

        Transform loot = UiKit.Panel("Loot", canvas, topRight, new Vector2(-20, -16), new Vector2(290, 66), LookAssets.Gold * new Color(1, 1, 1, 0.5f)).transform;
        UiKit.Picture("Coin", loot, topLeft, new Vector2(16, -10), Vector2.one * 22, a.circle, LookAssets.Gold);
        gold = UiKit.Label("Gold", loot, topLeft, new Vector2(48, -6), new Vector2(100, 30), "0", a.heading, 25, LookAssets.Gold, TextAlignmentOptions.Left);
        bag = UiKit.Label("Bag", loot, topRight, new Vector2(-16, -10), new Vector2(140, 22), "", a.body, 14, UiKit.Muted, TextAlignmentOptions.Right);
        UiKit.Picture("Bar back", loot, new Vector2(0, 0), new Vector2(16, 14), new Vector2(258, 8), a.panel, new Color(1, 1, 1, 0.14f), 4);
        bagBar = UiKit.Picture("Bar", loot, new Vector2(0, 0), new Vector2(16, 14), new Vector2(258, 8), a.panel, LookAssets.Gold, 4);

        BuildEnd(a, accent);
    }

    void BuildEnd(LookAssets a, Color accent)
    {
        Vector2 middle = Vector2.one / 2, top = new Vector2(0.5f, 1), bottom = new Vector2(0.5f, 0);
        Image shade = UiKit.Picture("End", canvas, middle, Vector2.zero, Vector2.zero, null, new Color(0.01f, 0.015f, 0.04f, 0.72f));
        end = shade.rectTransform;
        UiKit.Stretch(end);
        endGroup = end.gameObject.AddComponent<CanvasGroup>();
        Transform card = UiKit.Panel("Card", end, middle, Vector2.zero, new Vector2(520, 380), new Color(1, 1, 1, 0.25f), 28).transform;
        endTitle = UiKit.Label("Title", card, top, new Vector2(0, -34), new Vector2(480, 70), "", a.heading, 58, Color.white, TextAlignmentOptions.Center);
        endNote = UiKit.Label("Note", card, top, new Vector2(0, -110), new Vector2(460, 26), "", a.body, 17, UiKit.Muted, TextAlignmentOptions.Center);
        endGold = UiKit.Label("Gold", card, top, new Vector2(0, -146), new Vector2(480, 88), "0", a.heading, 74, LookAssets.Gold, TextAlignmentOptions.Center);
        UiKit.Label("Caption", card, top, new Vector2(0, -234), new Vector2(480, 24), "GOLD COLLECTED", a.body, 15, UiKit.Muted, TextAlignmentOptions.Center);
        Image again = UiKit.Picture("Replay", card, bottom, new Vector2(-112, 34), new Vector2(204, 56), a.panel, accent, 16);
        UiKit.Label("Text", again.transform, middle, Vector2.zero, new Vector2(204, 56), "PLAY AGAIN", a.heading, 22, LookAssets.Ink, TextAlignmentOptions.Center);
        UiKit.Clickable(again, () => SceneManager.LoadScene(SceneManager.GetActiveScene().name));
        Image menu = UiKit.Picture("Menu", card, bottom, new Vector2(112, 34), new Vector2(204, 56), a.panel, new Color(0.2f, 0.25f, 0.38f), 16);
        UiKit.Label("Text", menu.transform, middle, Vector2.zero, new Vector2(204, 56), "MENU", a.heading, 22, Color.white, TextAlignmentOptions.Center);
        UiKit.Clickable(menu, () => SceneManager.LoadScene("ChooseLevel"));
        end.gameObject.SetActive(false);
    }

    public static void Popup(Vector3 world, string text, Color color)
    {
        if (current == null)
            return;
        TextMeshProUGUI t = UiKit.Label("Popup", current.canvas, Vector2.one / 2, Vector2.zero, new Vector2(300, 50), text, LookAssets.Get.heading, 30, color, TextAlignmentOptions.Center);
        t.transform.SetSiblingIndex(1);
        current.floating.Add(new Floating { text = t, world = world });
    }

    Vector2 OnScreen(Vector3 world)
    {
        Vector3 p = view.WorldToViewportPoint(world);
        return new Vector2((p.x - 0.5f) * canvas.rect.width, (p.y - 0.5f) * canvas.rect.height);
    }

    void LateUpdate()
    {
        if (thief == null)
        {
            thief = Player.instance.GetComponent<ThiefLook>();
            lastTime = Timer.instance.timelimit;
            shownGold = Player.instance.get_player_gold_value();
        }
        float dt = Time.unscaledDeltaTime;
        float left = Mathf.Max(0, Timer.instance.timelimit);

        // a camera hit takes seconds off the clock in one go
        if (lastTime - left > 2 && endAge < 0 && left > 0)
        {
            Popup(Player.instance.transform.position + Vector3.up * 2.4f, "-" + Mathf.RoundToInt(lastTime - left) + "s", LookAssets.Red);
            flash.color = new Color(1, 0.1f, 0.12f, 0.15f);
            level.Shake(0.75f);
        }
        lastTime = left;
        flash.color = Color.Lerp(flash.color, Color.clear, 1 - Mathf.Exp(-5 * dt));

        bool urgent = left <= 10;
        time.text = left.ToString("f1");
        time.color = urgent ? LookAssets.Red : Color.white;
        clockEdge.color = urgent ? LookAssets.Red : new Color(1, 1, 1, 0.25f);
        clock.localScale = Vector3.one * (urgent && left > 0 ? 1 + 0.06f * Mathf.Abs(Mathf.Sin(left * Mathf.PI)) : 1);

        int value = Player.instance.get_player_gold_value();
        shownGold = Mathf.MoveTowards(shownGold, value, dt * Mathf.Max(30, Mathf.Abs(value - shownGold) * 5));
        gold.text = Mathf.RoundToInt(shownGold).ToString();
        gold.transform.localScale = Vector3.one * (Mathf.Abs(shownGold - value) > 0.5f ? 1.12f : 1);
        int weight = Player.instance.get_player_gold_weight();
        bag.text = "Bag " + weight + " / " + Player.instance.CAPACITY;
        float full = Mathf.Clamp01(weight / (float)Player.instance.CAPACITY);
        Vector2 size = bagBar.rectTransform.sizeDelta;
        size.x = Mathf.Lerp(size.x, 258 * full, 1 - Mathf.Exp(-9 * dt));
        bagBar.rectTransform.sizeDelta = size;
        bagBar.enabled = size.x > 8;
        status.text = thief.Activity;

        ShowWork();
        for (int i = floating.Count - 1; i >= 0; i--)
        {
            Floating f = floating[i];
            f.age += dt;
            float t = f.age / FloatTime;
            if (t >= 1)
            {
                Destroy(f.text.gameObject);
                floating.RemoveAt(i);
                continue;
            }
            f.text.rectTransform.anchoredPosition = OnScreen(f.world) + Vector2.up * (18 + 46 * (1 - (1 - t) * (1 - t)));
            f.text.alpha = Mathf.Clamp01((1 - t) * 2.5f);
            f.text.transform.localScale = Vector3.one * LookKit.EaseOutBack(t * 5);
        }
        ShowEnd(dt, value);
    }

    void ShowWork()
    {
        float work = Player.instance.get_break_time() > 0 ? Player.instance.get_break_time() : Mathf.Max(0, Player.instance.get_looting_time());
        bool busy = work > 0 && endAge < 0;
        workTotal = busy ? Mathf.Max(workTotal, work) : 0;
        ringBack.gameObject.SetActive(busy);
        if (!busy)
            return;
        ring.fillAmount = 1 - work / workTotal;
        ring.color = Player.instance.get_break_time() > 0 ? LookAssets.Cyan : LookAssets.Gold;
        ringBack.rectTransform.anchoredPosition = OnScreen(Player.instance.transform.position + Vector3.up);
    }

    void ShowEnd(float dt, int value)
    {
        if (endAge < 0)
        {
            if (Timer.instance.timelimit > 0)
                return;
            endAge = 0;
            bool escaped = QLearning.instance.Done;
            endTitle.text = escaped ? "ESCAPED" : "OUT OF TIME";
            endTitle.color = escaped ? LookAssets.Green : LookAssets.Red;
            endNote.text = "The " + LookAssets.AgentNames[Mathf.Clamp(Player.instance.agent_type, 1, 4)] + " agent " + (escaped ? "got away in time" : "never made it to the van");
            end.gameObject.SetActive(true);
        }
        endAge += dt;
        endGroup.alpha = Mathf.Clamp01(endAge * 4);
        end.GetChild(0).localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1, LookKit.EaseOutBack(endAge * 2.6f));
        endGold.text = Mathf.RoundToInt(value * Mathf.Clamp01((endAge - 0.2f) / 0.8f)).ToString();
    }

    void OnDestroy()
    {
        if (current == this)
            current = null;
    }
}
