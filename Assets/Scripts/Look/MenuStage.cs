using UnityEngine;

// The scene behind the menu: the thief next to an open chest
public class MenuStage : MonoBehaviour
{
    const float TimeBetweenCheers = 7;
    const float ColumnSpacing = 3.6f;
    const int ColumnsPerSide = 4;

    static readonly Vector3 LookingAt = new Vector3(0, 1.45f, 0);
    static readonly Vector3 LitSpot = new Vector3(-1.2f, 1, 0);
    static readonly Vector3 ChestPosition = new Vector3(-0.35f, 0, 0.35f);

    Camera view;
    Animator thief;
    float age, nextCheer = 5;

    public void Build(Camera camera)
    {
        view = camera;
        view.orthographic = false;
        view.fieldOfView = 30;
        view.nearClipPlane = 0.1f;
        view.farClipPlane = 80;
        LookKit.SetupCamera(view, LookAssets.Ink * 0.55f);
        LookKit.SetupMoonlight(0.7f, new Color(0.13f, 0.16f, 0.27f));

        AddRoom();
        AddThief();
        AddChest();
        AddCoins();
        AddLights();
        AddParticles();
    }

    void AddRoom()
    {
        Material floor = LookKit.Tiled(LookAssets.Get.floor, Vector2.one * 8);
        LookKit.Part(transform, "Floor", LookMeshes.Plane, floor, new Placement(Vector3.zero, new Vector3(4, 1, 4)));

        Material wall = LookKit.Surface(new Color(0.13f, 0.17f, 0.28f), 0.5f);
        LookKit.Part(transform, "Back wall", LookMeshes.Cube, wall, new Placement(new Vector3(0, 4.5f, 7.5f), new Vector3(40, 9, 1)));
        Mesh column = LookMeshes.Block(new Vector3(1.1f, 9, 1.1f), 0.1f);
        for (int i = -ColumnsPerSide; i <= ColumnsPerSide; i++)
            LookKit.Part(transform, "Column", column, wall, new Placement(new Vector3(i * ColumnSpacing, 4.5f, 6), Vector3.one));

        // light strips between the columns, only on the left: they would show through the agent cards
        Material trim = LookKit.Glow(LookAssets.Cyan, 2.4f);
        for (int i = -ColumnsPerSide; i < 0; i++)
            LookKit.ShadowlessPart(transform, "Trim", LookMeshes.Cube, trim,
                new Placement(new Vector3((i + 0.5f) * ColumnSpacing, 0.06f, 6), new Vector3(2.3f, 0.05f, 0.05f)));
    }

    void AddThief()
    {
        Transform model = LookKit.Thief(transform);
        model.rotation = Quaternion.Euler(0, 160, 0);
        FitTo(model, 2.3f, new Vector3(-1.95f, 0, 0));
        thief = model.GetComponent<Animator>();
        thief.Play("idle");
    }

    void AddChest()
    {
        Transform chest = Instantiate(LookAssets.Get.chestOpen, transform).transform;
        foreach (Renderer renderer in chest.GetComponentsInChildren<Renderer>())
            renderer.sharedMaterial = LookAssets.Get.chest;
        FitTo(chest, 1.15f, ChestPosition);
    }

    // Scales and places a model by its visible size, whatever units it was exported in
    static void FitTo(Transform model, float height, Vector3 ground)
    {
        model.localScale *= height / VisibleBounds(model).size.y;
        Bounds bounds = VisibleBounds(model);
        Vector3 foot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        model.position += ground - foot;
    }

    static Bounds VisibleBounds(Transform model)
    {
        Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
        Bounds bounds = renderers[0].bounds;
        foreach (Renderer renderer in renderers)
            bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    // Spilled in a spiral in front of the chest
    void AddCoins()
    {
        const int count = 26;
        Vector3 middle = new Vector3(-0.75f, 0.02f, -0.5f);
        for (int i = 0; i < count; i++)
        {
            float turn = i * 2.4f, reach = 0.5f + 0.24f * Mathf.Sqrt(i);
            Vector3 position = middle + new Vector3(Mathf.Cos(turn) * reach, 0.012f * (i % 3), Mathf.Sin(turn) * reach * 0.6f);
            LookKit.Part(transform, "Coin", LookMeshes.Cylinder, LookAssets.Get.gold,
                new Placement(position, new Vector3(0.26f, 0.016f, 0.26f), Quaternion.Euler(i % 5 * 2, turn * 50, 0)));
        }
    }

    void AddLights()
    {
        Light key = AddSpot("Key light", new Vector3(-3.5f, 6, -5), new Lamp { Color = new Color(1f, 0.86f, 0.7f), Intensity = 130, Range = 20 }, 45);
        key.shadows = LightShadows.Soft;
        AddSpot("Rim light", new Vector3(3.5f, 4.5f, 4), new Lamp { Color = LookAssets.Cyan, Intensity = 170, Range = 18 }, 60);
        LookKit.PointLight(transform, "Treasure light", ChestPosition + new Vector3(0, 1.5f, -0.85f),
            new Lamp { Color = LookAssets.Gold, Intensity = 9, Range = 4 });
    }

    Light AddSpot(string name, Vector3 position, Lamp lamp, float angle)
    {
        return LookKit.SpotLight(transform, name, position, Quaternion.LookRotation(LitSpot - position), lamp, angle);
    }

    void AddParticles()
    {
        LookKit.Particles(transform, "Dust", new Vector3(0, 2.5f, 0), new ParticleStyle
        {
            Color = new Color(0.8f, 0.85f, 1f, 0.3f), Size = 0.05f, Life = 9, Speed = 0.12f, Rate = 14, Area = new Vector3(12, 5, 6),
        });
        LookKit.Particles(transform, "Sparkle", ChestPosition + new Vector3(0, 0.7f, -0.65f), new ParticleStyle
        {
            Color = new Color(1f, 0.8f, 0.35f, 0.8f), Size = 0.06f, Life = 1.8f, Speed = 0.2f, Rate = 9, Gravity = -0.04f,
            Area = new Vector3(1.6f, 0.4f, 1.2f),
        });
    }

    void Update()
    {
        age += Time.deltaTime;
        MoveCamera();
        Cheer();
    }

    void MoveCamera()
    {
        view.transform.position = new Vector3(Mathf.Sin(age * 0.18f) * 0.5f, 2.3f + Mathf.Sin(age * 0.13f) * 0.12f, -11);
        view.transform.LookAt(LookingAt);
    }

    void Cheer()
    {
        AnimatorStateInfo state = thief.GetCurrentAnimatorStateInfo(0);
        if (age > nextCheer)
        {
            nextCheer = age + TimeBetweenCheers;
            thief.CrossFadeInFixedTime("cheer", 0.15f, 0, 0);
        }
        else if (state.IsName("cheer") && state.normalizedTime >= 0.95f && !thief.IsInTransition(0))
            thief.CrossFadeInFixedTime("idle", 0.2f);
    }
}
