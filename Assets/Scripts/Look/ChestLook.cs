using TMPro;
using UnityEngine;

// A chest starts closed, rattles while it is being cracked, bursts open, and sends its coins to
// the thief once they are looted
public class ChestLook : MonoBehaviour
{
    enum State { Closed, Cracking, Open, Empty }

    const float Enlargement = 1.3f;
    const float OpeningSpeed = 2.6f;
    const float TimeToFullRattle = 2;
    const float IdleShine = 5, CrackingShine = 19, OpenShine = 26;

    public FloatingTexts Announcements;

    State state = State.Closed;
    Treasure treasure;
    MeshFilter shape;
    Mesh openShape;
    Renderer coins;
    TextMeshPro label;
    Light shine;
    ParticleSystem sparkle;
    Vector3 position, scale;
    Quaternion rotation;
    float crackingTime, opening;

    void Start()
    {
        treasure = GetComponent<Treasure>();
        shape = GetComponent<MeshFilter>();
        openShape = shape.sharedMesh;
        shape.sharedMesh = LookAssets.Get.chestClosed;
        coins = transform.GetChild(0).GetComponent<Renderer>();
        coins.enabled = false;
        foreach (Canvas oldLabel in GetComponentsInChildren<Canvas>(true))
            oldLabel.enabled = false;

        position = transform.position;
        rotation = transform.rotation;
        scale = transform.localScale * Enlargement;
        transform.localScale = scale;

        shine = LookKit.PointLight(null, "Shine", position + Vector3.up * 1.6f,
            new Lamp { Color = LookAssets.Gold, Intensity = IdleShine, Range = 4.5f });
        sparkle = LookKit.Particles(null, "Sparkle", position + Vector3.up * 0.5f, new ParticleStyle
        {
            Color = new Color(1f, 0.8f, 0.35f, 0.9f), Size = 0.13f, Life = 1.6f, Speed = 0.4f, Rate = 5, Gravity = -0.06f,
            Area = new Vector3(1.2f, 0.4f, 1.2f),
        });
        AddLabel();
    }

    void AddLabel()
    {
        label = new GameObject("Value").AddComponent<TextMeshPro>();
        label.font = LookAssets.Get.heading;
        label.text = "<color=#" + ColorUtility.ToHtmlStringRGB(LookAssets.Gold) + ">" + treasure.gold_value + "</color>\n<size=55%>weight " + treasure.gold_weight;
        label.fontSize = 8.5f;
        label.lineSpacing = -22;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(6, 2);
        label.outlineWidth = 0.2f;
        label.outlineColor = LookAssets.Ink;

        Transform view = Camera.main.transform;
        Vector3 upOnScreen = Vector3.ProjectOnPlane(view.up, Vector3.up).normalized;
        label.transform.SetPositionAndRotation(position + Vector3.up * 1.6f + upOnScreen, view.rotation);
    }

    void Update()
    {
        switch (state)
        {
            case State.Closed:
                if (treasure.breaking_time <= 0)
                    StartCracking();
                break;
            case State.Cracking:
                Rattle();
                if (Player.instance.get_break_time() <= 0)
                    Open();
                break;
            case State.Open:
                PopOpen();
                if (coins == null) // the game destroys the pile once it is in the bag
                    Empty();
                break;
            case State.Empty:
                PopOpen();
                shine.intensity = Mathf.MoveTowards(shine.intensity, 0, Time.deltaTime * 40);
                break;
        }
    }

    void StartCracking()
    {
        state = State.Cracking;
        label.gameObject.SetActive(false);
    }

    void Rattle()
    {
        crackingTime += Time.deltaTime;
        float force = Mathf.Clamp01(crackingTime / TimeToFullRattle);
        transform.rotation = Quaternion.Euler(0, Mathf.Sin(crackingTime * 55) * 3.5f * force, 0) * rotation;
        shine.intensity = Mathf.Lerp(IdleShine, CrackingShine, force);
    }

    void Open()
    {
        state = State.Open;
        transform.rotation = rotation;
        shape.sharedMesh = openShape;
        if (coins != null)
            coins.enabled = true;
        shine.intensity = OpenShine;
        sparkle.Emit(45);
        Announcements.Show(position + Vector3.up * 1.7f, treasure.gold_value + " gold", LookAssets.Gold);
    }

    void PopOpen()
    {
        opening += Time.deltaTime * OpeningSpeed;
        transform.localScale = scale * Mathf.LerpUnclamped(0.72f, 1, LookKit.EaseOutBack(opening));
    }

    void Empty()
    {
        state = State.Empty;
        ParticleSystem.EmissionModule emission = sparkle.emission;
        emission.rateOverTime = 0;
        CoinFlight.Launch(position, Player.instance.transform);
    }
}
