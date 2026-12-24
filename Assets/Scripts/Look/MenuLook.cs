using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The start screen: pick a level, then an agent to play it
public class MenuLook : MonoBehaviour
{
    static readonly string[] Descriptions =
    {
        "",
        "Works out every move with a decision tree. Handles both levels without any training.",
        "The cunning one. Swaps what it carries for better loot when the bag is full.",
        "Short-sighted. Grabs whatever pays off right now and rarely thinks ahead.",
        "Avoids being spotted, and heads for the van before the bag gets too heavy.",
    };

    static bool hard;

    Camera view;
    Transform stage;
    Animator goblinAnimator;
    Image easyTab, hardTab;
    TextMeshProUGUI easyText, hardText;
    CanvasGroup group;
    float age, nextTrick = 5;

    void Start()
    {
        Time.timeScale = 1;
        if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            BuildStage();
        BuildScreen();
        SelectLevel(hard);
    }

    void BuildStage()
    {
        LookAssets a = LookAssets.Get;
        view = Camera.main;
        view.orthographic = false;
        view.fieldOfView = 30;
        view.nearClipPlane = 0.1f;
        view.farClipPlane = 80;
        view.transform.position = new Vector3(0, 2.5f, -11);
        LookKit.SetupCamera(view, LookAssets.Ink * 0.55f);
        LookKit.SetupMoonlight(0.7f, new Color(0.13f, 0.16f, 0.27f));

        stage = new GameObject("Stage").transform;
        Material floor = new Material(a.floor);
        floor.SetTextureScale("_BaseMap", Vector2.one * 8);
        LookKit.Part("Floor", LookKit.Primitive(PrimitiveType.Plane), floor, stage, Vector3.zero, Quaternion.identity, new Vector3(4, 1, 4));
        Material wall = LookKit.Tint(a.surface, new Color(0.13f, 0.17f, 0.28f), 0.5f);
        Material trim = LookKit.Glow(LookAssets.Cyan, 2.4f);
        for (int i = -4; i <= 4; i++)
        {
            LookKit.Part("Column", LookKit.Block(new Vector3(1.1f, 9, 1.1f), 0.1f), wall, stage, new Vector3(i * 3.6f, 4.5f, 6), Quaternion.identity, Vector3.one);
            if (i < 1) // none behind the agent cards
                LookKit.Part("Trim", LookKit.Primitive(PrimitiveType.Cube), trim, stage, new Vector3(i * 3.6f + 1.8f, 0.06f, 6), Quaternion.identity, new Vector3(2.3f, 0.05f, 0.05f), false);
        }
        LookKit.Part("Back wall", LookKit.Primitive(PrimitiveType.Cube), wall, stage, new Vector3(0, 4.5f, 7.5f), Quaternion.identity, new Vector3(40, 9, 1));

        Transform goblin = LookKit.Thief(stage);
        FitTo(goblin, 2.3f, new Vector3(-1.95f, 0, 0), Quaternion.Euler(0, 160, 0));
        goblinAnimator = goblin.GetComponent<Animator>();
        goblinAnimator.Play("idle");

        Transform chest = Instantiate(a.chestOpen, stage).transform;
        foreach (Renderer r in chest.GetComponentsInChildren<Renderer>())
            r.sharedMaterial = a.chest;
        FitTo(chest, 1.15f, new Vector3(-0.35f, 0, 0.35f), chest.rotation);
        for (int i = 0; i < 26; i++)
        {
            float turn = i * 2.4f, reach = 0.5f + 0.24f * Mathf.Sqrt(i);
            LookKit.Part("Coin", LookKit.Primitive(PrimitiveType.Cylinder), a.gold, stage, new Vector3(-0.75f + Mathf.Cos(turn) * reach, 0.02f + 0.012f * (i % 3), -0.5f + Mathf.Sin(turn) * reach * 0.6f),
                Quaternion.Euler(i % 5 * 2, turn * 50, 0), new Vector3(0.26f, 0.016f, 0.26f));
        }

        Light key = LookKit.AddLight("Key", stage, new Vector3(-3.5f, 6, -5), LightType.Spot, new Color(1f, 0.86f, 0.7f), 130, 20, 45);
        key.transform.rotation = Quaternion.LookRotation(new Vector3(-1.2f, 1, 0) - key.transform.position);
        key.shadows = LightShadows.Soft;
        Light rim = LookKit.AddLight("Rim", stage, new Vector3(3.5f, 4.5f, 4), LightType.Spot, LookAssets.Cyan, 170, 18, 60);
        rim.transform.rotation = Quaternion.LookRotation(new Vector3(-1.2f, 1, 0) - rim.transform.position);
        LookKit.AddLight("Treasure", stage, new Vector3(-0.35f, 1.5f, -0.5f), LightType.Point, LookAssets.Gold, 9, 4);
        LookKit.Particles("Dust", stage, new Vector3(0, 2.5f, 0), new Color(0.8f, 0.85f, 1f, 0.3f), 0.05f, 9, 0.12f, 14, new Vector3(12, 5, 6)).Play();
        LookKit.Particles("Sparkle", stage, new Vector3(-0.35f, 0.7f, -0.3f), new Color(1f, 0.8f, 0.35f, 0.8f), 0.06f, 1.8f, 0.2f, 9, new Vector3(1.6f, 0.4f, 1.2f), -0.04f).Play();
    }

    // Scale and place a model by its visible size, whatever units it was exported in
    static void FitTo(Transform model, float height, Vector3 ground, Quaternion rotation)
    {
        model.SetPositionAndRotation(Vector3.zero, rotation);
        Bounds b = Visible(model);
        model.localScale *= height / b.size.y;
        b = Visible(model);
        model.position = ground - new Vector3(b.center.x, b.min.y, b.center.z);
    }

    static Bounds Visible(Transform model)
    {
        Renderer[] all = model.GetComponentsInChildren<Renderer>();
        Bounds b = all[0].bounds;
        foreach (Renderer r in all)
            b.Encapsulate(r.bounds);
        return b;
    }

    void BuildScreen()
    {
        LookAssets a = LookAssets.Get;
        RectTransform canvas = UiKit.NewCanvas("Menu", 0);
        group = canvas.gameObject.AddComponent<CanvasGroup>();
        Vector2 left = new Vector2(0, 0.5f), right = new Vector2(1, 0.5f), middle = Vector2.one / 2, topLeft = new Vector2(0, 1);

        RectTransform intro = UiKit.Box("Intro", canvas, left, new Vector2(70, 0), new Vector2(480, 660));
        TextMeshProUGUI title = UiKit.Label("Title", intro, topLeft, Vector2.zero, new Vector2(480, 100), "THE HEIST", a.heading, 88, Color.white, TextAlignmentOptions.TopLeft);
        title.characterSpacing = 2;
        UiKit.Label("Line", intro, topLeft, new Vector2(4, -134), new Vector2(430, 60), "Four AI thieves against the clock.\nPick a level, then pick who goes in.", a.body, 19, UiKit.Muted, TextAlignmentOptions.TopLeft);

        RectTransform side = UiKit.Box("Choices", canvas, right, new Vector2(-60, 0), new Vector2(480, 660));
        Transform tabs = UiKit.Panel("Levels", side, topLeft, Vector2.zero, new Vector2(480, 64), new Color(1, 1, 1, 0.18f), 20).transform;
        easyTab = Tab(tabs, "EASY LEVEL", new Vector2(-117, 0), false, out easyText);
        hardTab = Tab(tabs, "HARD LEVEL", new Vector2(117, 0), true, out hardText);

        for (int agent = 1; agent <= 4; agent++)
        {
            int choice = agent;
            Color accent = LookAssets.AgentColors[agent];
            Image card = UiKit.Panel(LookAssets.AgentNames[agent], side, topLeft, new Vector2(0, -84 - (agent - 1) * 146), new Vector2(480, 130), accent * new Color(1, 1, 1, 0.45f), 22);
            card.rectTransform.pivot = middle;
            card.rectTransform.anchoredPosition += new Vector2(240, -65);
            Transform c = card.transform;
            UiKit.Picture("Bar", c, left, new Vector2(18, 0), new Vector2(6, 86), a.panel, accent, 3);
            UiKit.Label("Name", c, topLeft, new Vector2(42, -16), new Vector2(220, 38), LookAssets.AgentNames[agent].ToUpper(), a.heading, 29, Color.white, TextAlignmentOptions.Left);
            UiKit.Label("Method", c, Vector2.one, new Vector2(-22, -20), new Vector2(190, 28), LookAssets.AgentMethods[agent], a.body, 13, accent, TextAlignmentOptions.Right);
            UiKit.Label("About", c, topLeft, new Vector2(42, -58), new Vector2(400, 58), Descriptions[agent], a.body, 15.5f, UiKit.Muted, TextAlignmentOptions.TopLeft);
            UiKit.Clickable(card, () => Play(choice));
        }
    }

    Image Tab(Transform parent, string name, Vector2 position, bool isHard, out TextMeshProUGUI text)
    {
        Image tab = UiKit.Picture(name, parent, Vector2.one / 2, position, new Vector2(226, 48), LookAssets.Get.panel, Color.white, 14);
        text = UiKit.Label("Text", tab.transform, Vector2.one / 2, Vector2.zero, new Vector2(226, 48), name, LookAssets.Get.heading, 21, Color.white, TextAlignmentOptions.Center);
        UiKit.Clickable(tab, () => SelectLevel(isHard));
        return tab;
    }

    public void SelectLevel(bool isHard)
    {
        hard = isHard;
        easyTab.color = hard ? new Color(1, 1, 1, 0.05f) : LookAssets.Gold;
        hardTab.color = hard ? LookAssets.Gold : new Color(1, 1, 1, 0.05f);
        easyText.color = hard ? UiKit.Muted : LookAssets.Ink;
        hardText.color = hard ? LookAssets.Ink : UiKit.Muted;
    }

    public void Play(int agent)
    {
        PlayerPrefs.SetInt("agent_type", agent);
        SceneManager.LoadScene(hard ? "HardLevel" : "EasyLevel");
    }

    void Update()
    {
        age += Time.deltaTime;
        group.alpha = Mathf.Clamp01(age * 2.5f);
        if (stage == null)
            return;
        float t = Time.time;
        view.transform.position = new Vector3(Mathf.Sin(t * 0.18f) * 0.5f, 2.3f + Mathf.Sin(t * 0.13f) * 0.12f, -11);
        view.transform.rotation = Quaternion.LookRotation(new Vector3(0, 1.45f, 0) - view.transform.position);
        if (age > nextTrick)
        {
            nextTrick = age + 7;
            goblinAnimator.CrossFadeInFixedTime("cheer", 0.15f, 0, 0);
        }
        AnimatorStateInfo state = goblinAnimator.GetCurrentAnimatorStateInfo(0);
        if (state.IsName("cheer") && state.normalizedTime >= 0.95f && !goblinAnimator.IsInTransition(0))
            goblinAnimator.CrossFadeInFixedTime("idle", 0.2f);
    }
}
