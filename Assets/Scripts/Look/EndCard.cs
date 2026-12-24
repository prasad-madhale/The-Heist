using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Shown when the time is up: whether the thief got away, and with how much
public class EndCard : MonoBehaviour
{
    const float FadeSpeed = 4;
    const float CountDelay = 0.2f, CountTime = 0.8f;

    static readonly Vector2 ButtonSize = new Vector2(204, 56);

    CanvasGroup group;
    RectTransform card;
    TextMeshProUGUI title, note, goldText;
    int gold;
    float age;

    public void Build(Color accent)
    {
        RectTransform shade = (RectTransform)transform;
        UiKit.Stretch(shade);
        UiKit.Picture(shade, null, new Color(0.01f, 0.015f, 0.04f, 0.72f));
        group = gameObject.AddComponent<CanvasGroup>();

        card = UiKit.Box(shade, "Card", UiKit.Middle, Vector2.zero, new Vector2(520, 380));
        UiKit.Panel(card, UiKit.FaintEdge, 28);
        title = UiKit.Heading(Row("Title", 34, 70), "", 58, Color.white);
        note = UiKit.Body(Row("Note", 110, 26), "", 17, UiKit.Muted);
        goldText = UiKit.Heading(Row("Gold", 146, 88), "", 74, LookAssets.Gold);
        UiKit.Body(Row("Caption", 234, 24), "GOLD COLLECTED", 15, UiKit.Muted);

        RectTransform replay = UiKit.Box(card, "Replay", UiKit.Bottom, new Vector2(-112, 34), ButtonSize);
        UiKit.RoundedBox(replay, accent, 16);
        UiKit.TextButton(replay, "PLAY AGAIN", 22, Replay).color = LookAssets.Ink;
        RectTransform menu = UiKit.Box(card, "Menu", UiKit.Bottom, new Vector2(112, 34), ButtonSize);
        UiKit.RoundedBox(menu, new Color(0.2f, 0.25f, 0.38f), 16);
        UiKit.TextButton(menu, "MENU", 22, OpenMenu);
        gameObject.SetActive(false);
    }

    RectTransform Row(string name, float fromTop, float height)
    {
        return UiKit.Box(card, name, UiKit.Top, Vector2.down * fromTop, new Vector2(480, height));
    }

    static void Replay()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    static void OpenMenu()
    {
        SceneManager.LoadScene("ChooseLevel");
    }

    public void ShowEscape(string agent, int goldCollected)
    {
        Show("ESCAPED", LookAssets.Green, "The " + agent + " agent got away in time", goldCollected);
    }

    public void ShowOutOfTime(string agent, int goldCollected)
    {
        Show("OUT OF TIME", LookAssets.Red, "The " + agent + " agent did not get away in time", goldCollected);
    }

    void Show(string result, Color color, string explanation, int goldCollected)
    {
        title.text = result;
        title.color = color;
        note.text = explanation;
        gold = goldCollected;
        Animate();
        gameObject.SetActive(true);
    }

    void Update()
    {
        age += Time.unscaledDeltaTime;
        Animate();
    }

    void Animate()
    {
        group.alpha = Mathf.Clamp01(age * FadeSpeed);
        card.localScale = Vector3.one * Mathf.LerpUnclamped(0.86f, 1, LookKit.EaseOutBack(age * 2.6f));
        float counted = Mathf.Clamp01((age - CountDelay) / CountTime);
        goldText.text = Mathf.RoundToInt(gold * counted).ToString();
    }
}
