using System.Collections.Generic;
using TMPro;
using UnityEngine;

// A chest starts closed, rattles while it is being cracked, bursts open and sends its coins to the thief
public class ChestLook : MonoBehaviour
{
    const float FlightTime = 0.55f;

    Treasure treasure;
    MeshFilter lid;
    Mesh openMesh;
    Renderer coins;
    Light shine;
    ParticleSystem sparkle;
    TextMeshPro label;
    Vector3 position, scale;
    Quaternion rotation;
    float cracking = -1, opened = -1, emptied = -1;
    readonly List<Transform> flying = new List<Transform>();
    readonly List<Vector3> starts = new List<Vector3>();

    void Start()
    {
        treasure = GetComponent<Treasure>();
        lid = GetComponent<MeshFilter>();
        openMesh = lid.sharedMesh;
        position = transform.position;
        rotation = transform.rotation;
        scale = transform.localScale * 1.3f;
        transform.localScale = scale;
        foreach (Canvas c in GetComponentsInChildren<Canvas>(true))
            c.enabled = false;
        coins = transform.GetChild(0).GetComponent<Renderer>();
        coins.enabled = false;
        lid.sharedMesh = LookAssets.Get.chestClosed;
        shine = LookKit.AddLight("Shine", null, position + Vector3.up * 1.6f, LightType.Point, LookAssets.Gold, 5, 4.5f);
        sparkle = LookKit.Particles("Sparkle", null, position + Vector3.up * 0.5f, new Color(1f, 0.8f, 0.35f, 0.9f), 0.13f, 1.6f, 0.4f, 5, new Vector3(1.2f, 0.4f, 1.2f), -0.06f);

        label = new GameObject("Value").AddComponent<TextMeshPro>();
        label.font = LookAssets.Get.heading;
        label.text = "<color=#FFC247>" + treasure.gold_value + "</color>\n<size=55%>weight " + treasure.gold_weight;
        label.fontSize = 8.5f;
        label.lineSpacing = -22;
        label.alignment = TextAlignmentOptions.Center;
        label.rectTransform.sizeDelta = new Vector2(6, 2);
        label.outlineWidth = 0.2f;
        label.outlineColor = LookAssets.Ink;
        Transform view = Camera.main.transform;
        label.transform.SetPositionAndRotation(position + Vector3.up * 1.6f + Vector3.ProjectOnPlane(view.up, Vector3.up).normalized * 1.0f, view.rotation);
    }

    void Update()
    {
        if (cracking < 0 && treasure.breaking_time <= 0)
        {
            cracking = 0;
            label.enabled = false;
        }
        if (cracking >= 0 && opened < 0)
        {
            cracking += Time.deltaTime;
            float force = Mathf.Clamp01(cracking / 2);
            transform.rotation = Quaternion.Euler(0, Mathf.Sin(cracking * 55) * 3.5f * force, 0) * rotation;
            shine.intensity = 5 + 14 * force;
            if (Player.instance.get_break_time() <= 0)
                Open();
        }
        else if (opened >= 0 && opened < 1)
        {
            opened += Time.deltaTime * 2.6f;
            transform.localScale = scale * Mathf.LerpUnclamped(0.72f, 1, LookKit.EaseOutBack(opened));
        }

        // the game destroys the coin pile once the loot is in the bag
        if (opened >= 0 && emptied < 0 && transform.childCount > 0 && coins == null)
            Empty();
        if (emptied >= 0)
            Fly();
    }

    void Open()
    {
        opened = 0;
        transform.rotation = rotation;
        lid.sharedMesh = openMesh;
        if (coins != null)
            coins.enabled = true;
        shine.intensity = 26;
        sparkle.Emit(45);
        LevelHud.Popup(position + Vector3.up * 1.7f, treasure.gold_value + " gold", LookAssets.Gold);
    }

    void Empty()
    {
        emptied = 0;
        Destroy(label.gameObject);
        ParticleSystem.EmissionModule emission = sparkle.emission;
        emission.rateOverTime = 0;
        System.Random random = new System.Random(treasure.gold_value);
        for (int i = 0; i < 12; i++)
        {
            Transform coin = LookKit.Part("Coin", LookKit.Primitive(PrimitiveType.Cylinder), LookAssets.Get.gold, null, position, Quaternion.identity, new Vector3(0.3f, 0.035f, 0.3f)).transform;
            coin.position += new Vector3((float)random.NextDouble() - 0.5f, 0.5f, (float)random.NextDouble() - 0.5f) * 0.9f;
            flying.Add(coin);
            starts.Add(coin.position);
        }
    }

    void Fly()
    {
        emptied += Time.deltaTime;
        shine.intensity = Mathf.MoveTowards(shine.intensity, 0, Time.deltaTime * 40);
        for (int i = flying.Count - 1; i >= 0; i--)
        {
            float t = (emptied - i * 0.035f) / FlightTime;
            if (t >= 1)
            {
                Destroy(flying[i].gameObject);
                flying.RemoveAt(i);
                starts.RemoveAt(i);
                continue;
            }
            t = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(starts[i], Player.instance.transform.position + Vector3.up * 1.1f, t * t);
            flying[i].SetPositionAndRotation(p + Vector3.up * Mathf.Sin(t * Mathf.PI) * 1.6f, Quaternion.Euler(t * 720, i * 40, t * 500));
        }
    }
}
