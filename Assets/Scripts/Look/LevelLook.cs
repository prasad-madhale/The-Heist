using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Dresses a level when it loads: night lighting, floor, walls, garden, getaway van and camera.
// It only adds visuals and hides the plain originals, so colliders, paths and scores stay as they
// are. Training runs keep the plain view.
public class LevelLook : MonoBehaviour
{
    const float FloorHeight = 0.5f;

    Camera view;
    float yaw, aspect, shake;
    Vector3 viewPosition;
    Bounds area;
    Transform van;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (LookAssets.Get == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            return;
        Player player = FindAnyObjectByType<Player>();
        if (player != null && !player.training)
            new GameObject("Level look").AddComponent<LevelLook>().Dress(player);
    }

    void Dress(Player player)
    {
        LookAssets assets = LookAssets.Get;
        view = Camera.main;
        yaw = view.transform.eulerAngles.y;
        LookKit.SetupCamera(view, LookAssets.Ink * 0.6f);
        LookKit.SetupMoonlight(1.3f, new Color(0.24f, 0.27f, 0.36f));

        Material wall = LookKit.Tint(assets.surface, new Color(0.36f, 0.40f, 0.52f), 0.35f);
        Material partition = LookKit.Tint(assets.surface, new Color(0.20f, 0.28f, 0.44f), 0.55f);
        Material wallTrim = LookKit.Glow(new Color(1f, 0.62f, 0.3f), 1.6f);
        Material partitionTrim = LookKit.Glow(LookAssets.Cyan, 2.2f);

        foreach (MeshRenderer r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            Mesh mesh = r.GetComponent<MeshFilter>()?.sharedMesh;
            string material = r.sharedMaterial != null ? r.sharedMaterial.name : "";
            if (mesh == null)
                continue;
            if (mesh.name == "Plane")
                r.enabled = false;
            else if (mesh.name == "Cube" && material.StartsWith("Ground"))
            {
                area = r.bounds;
                r.enabled = false;
            }
            else if (mesh.name == "Cube" && material.StartsWith("Walls"))
                Replace(r, wall, wallTrim, 1.5f);
            else if (mesh.name == "Cube" && material.StartsWith("Obstacles"))
                Replace(r, partition, partitionTrim, 1.05f);
        }

        Vector3 exit = GameObject.FindGameObjectWithTag("Exit").transform.position;
        BuildGrounds(exit);
        BuildVan(exit);

        foreach (Treasure t in FindObjectsByType<Treasure>(FindObjectsInactive.Exclude))
            t.gameObject.AddComponent<ChestLook>();
        foreach (Turret t in FindObjectsByType<Turret>(FindObjectsInactive.Exclude))
            t.gameObject.AddComponent<GuardCameraLook>();
        player.gameObject.AddComponent<ThiefLook>();
        gameObject.AddComponent<LevelHud>().Build(this, view);

        LookKit.Particles("Dust", transform, new Vector3(area.center.x, 4, area.center.z), new Color(0.6f, 0.75f, 1f, 0.22f), 0.14f, 9, 0.25f, 14, new Vector3(area.size.x, 5, area.size.z)).Simulate(6, true, true);
        foreach (ParticleSystem ps in GetComponentsInChildren<ParticleSystem>())
            ps.Play();
        FrameLevel();
    }

    void Replace(MeshRenderer original, Material body, Material trim, float height)
    {
        original.enabled = false;
        Transform t = original.transform;
        Vector3 size = t.lossyScale;
        size = new Vector3(Mathf.Abs(size.x), height, Mathf.Abs(size.z));
        Transform block = LookKit.Part("Wall", LookKit.Block(size, 0.06f), body, transform,
            new Vector3(t.position.x, FloorHeight + height / 2, t.position.z), Quaternion.Euler(0, t.eulerAngles.y, 0), Vector3.one).transform;

        // a light strip along the top: one line on thin walls, an outline on thick ones
        const float strip = 0.07f;
        float top = height / 2 + 0.01f;
        void Strip(float x, float z, float length, float width)
        {
            LookKit.Part("Trim", LookKit.Primitive(PrimitiveType.Cube), trim, block, new Vector3(x, top, z), Quaternion.identity, new Vector3(length, 0.03f, width), false);
        }
        if (size.z < 0.6f)
            Strip(0, 0, size.x - 0.12f, strip);
        else
        {
            float x = size.x / 2 - 0.16f, z = size.z / 2 - 0.16f;
            Strip(0, z, x * 2 + strip, strip);
            Strip(0, -z, x * 2 + strip, strip);
            Strip(x, 0, strip, z * 2 + strip);
            Strip(-x, 0, strip, z * 2 + strip);
        }
    }

    void BuildGrounds(Vector3 exit)
    {
        LookAssets assets = LookAssets.Get;
        Mesh plane = LookKit.Primitive(PrimitiveType.Plane);
        Material floor = new Material(assets.floor);
        floor.SetTextureScale("_BaseMap", new Vector2(area.size.x, area.size.z) / 5f);
        LookKit.Part("Floor", plane, floor, transform, new Vector3(area.center.x, FloorHeight, area.center.z), Quaternion.identity, new Vector3(area.size.x / 10, 1, area.size.z / 10));
        Material lawn = new Material(assets.lawn);
        lawn.SetTextureScale("_BaseMap", Vector2.one * 22);
        LookKit.Part("Lawn", plane, lawn, transform, new Vector3(0, FloorHeight - 0.04f, 0), Quaternion.identity, new Vector3(18, 1, 18));

        Material needles = LookKit.Tint(assets.surface, new Color(0.13f, 0.36f, 0.20f), 0.1f);
        Material needlesLight = LookKit.Tint(assets.surface, new Color(0.24f, 0.52f, 0.28f), 0.1f);
        Material trunk = LookKit.Tint(assets.surface, new Color(0.12f, 0.08f, 0.07f), 0.1f);
        System.Random random = new System.Random(11);
        float R(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());
        Vector3 toCamera = Quaternion.Euler(0, yaw, 0) * Vector3.back;
        for (int i = 0; i < 190; i++)
        {
            Vector3 p = new Vector3(R(-48, 48), FloorHeight, R(-48, 48));
            float height = R(2.2f, 4.2f), spread = R(0.8f, 1.35f), turn = R(0, 360);
            bool light = random.Next(3) == 0;
            float outside = Mathf.Max(Mathf.Abs(p.x - area.center.x) - area.extents.x, Mathf.Abs(p.z - area.center.z) - area.extents.z);
            bool inFront = Vector3.Dot(p - area.center, toCamera) > area.extents.x;
            if (outside < (inFront ? 3.5f : 2.2f) || Vector3.Distance(p, exit) < 8.5f)
                continue;
            Transform tree = new GameObject("Tree").transform;
            tree.SetParent(transform, false);
            tree.SetPositionAndRotation(p, Quaternion.Euler(0, turn, 0));
            LookKit.Part("Trunk", LookKit.Primitive(PrimitiveType.Cylinder), trunk, tree, Vector3.up * 0.3f, Quaternion.identity, new Vector3(0.22f, 0.3f, 0.22f));
            for (int k = 0; k < 3; k++)
                LookKit.Part("Needles", LookKit.Cone(8), light || k == 2 ? needlesLight : needles, tree, Vector3.up * (0.4f + height * 0.27f * k), Quaternion.Euler(0, k * 22, 0),
                    new Vector3(spread * (1 - k * 0.25f), height * 0.38f, spread * (1 - k * 0.25f)));
        }

        foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                Vector3 corner = area.center + new Vector3(area.extents.x * 0.55f * x, 6.5f, area.extents.z * 0.55f * z);
                Light l = LookKit.AddLight("Gallery light", transform, corner, LightType.Spot, new Color(1f, 0.82f, 0.62f), 75, 14, 115);
                l.transform.rotation = Quaternion.Euler(90, 0, 0);
            }
        Light way = LookKit.AddLight("Exit light", transform, exit + Vector3.up * 3f, LightType.Point, LookAssets.Green, 22, 7);
        way.transform.SetParent(transform, true);
        LookKit.Part("Exit marker", FanFull(1.7f, new Color(0.3f, 1f, 0.6f, 0.35f)), LookAssets.Get.additive, transform, new Vector3(exit.x, FloorHeight + 0.03f, exit.z), Quaternion.identity, Vector3.one, false);
    }

    static Mesh FanFull(float radius, Color color) => LookKit.Fan(radius, 360, color);

    void BuildVan(Vector3 exit)
    {
        // parked beyond the exit, side on, engine running
        Vector3 outward = exit - area.center;
        outward = Mathf.Abs(outward.x) / area.extents.x > Mathf.Abs(outward.z) / area.extents.z ? new Vector3(Mathf.Sign(outward.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(outward.z));
        van = new GameObject("Getaway van").transform;
        van.SetParent(transform, false);
        van.position = new Vector3(exit.x, FloorHeight, exit.z) + outward * 2.6f;
        Vector3 along = Vector3.Cross(Vector3.up, outward);
        van.rotation = Quaternion.LookRotation(along);

        LookAssets assets = LookAssets.Get;
        Material paint = LookKit.Tint(assets.surface, new Color(0.13f, 0.14f, 0.2f), 0.8f);
        Material glass = LookKit.Tint(assets.surface, new Color(0.04f, 0.07f, 0.12f), 0.95f);
        Material tyre = LookKit.Tint(assets.surface, new Color(0.02f, 0.02f, 0.025f), 0.2f);
        LookKit.Part("Body", LookKit.Block(new Vector3(1.8f, 1.5f, 3.1f), 0.16f), paint, van, new Vector3(0, 1.15f, -0.5f), Quaternion.identity, Vector3.one);
        LookKit.Part("Bonnet", LookKit.Block(new Vector3(1.75f, 0.75f, 1.3f), 0.14f), paint, van, new Vector3(0, 0.78f, 1.55f), Quaternion.identity, Vector3.one);
        LookKit.Part("Windscreen", LookKit.Block(new Vector3(1.55f, 0.72f, 0.5f), 0.1f), glass, van, new Vector3(0, 1.42f, 1.0f), Quaternion.Euler(-28, 0, 0), Vector3.one);
        LookKit.Part("Stripe", LookKit.Primitive(PrimitiveType.Cube), LookKit.Glow(LookAssets.Gold, 0.7f), van, new Vector3(0, 1.0f, -0.5f), Quaternion.identity, new Vector3(1.83f, 0.09f, 2.7f), false);
        foreach (int x in new[] { -1, 1 })
        {
            foreach (float z in new[] { -1.35f, 1.35f })
                LookKit.Part("Wheel", LookKit.Primitive(PrimitiveType.Cylinder), tyre, van, new Vector3(0.88f * x, 0.38f, z), Quaternion.Euler(0, 0, 90), new Vector3(0.76f, 0.14f, 0.76f));
            LookKit.Part("Headlight", LookKit.Primitive(PrimitiveType.Sphere), LookKit.Glow(new Color(1f, 0.93f, 0.75f), 5), van, new Vector3(0.6f * x, 0.8f, 2.2f), Quaternion.identity, new Vector3(0.3f, 0.24f, 0.12f), false);
            LookKit.Part("Tail light", LookKit.Primitive(PrimitiveType.Cube), LookKit.Glow(LookAssets.Red, 4), van, new Vector3(0.7f * x, 0.95f, -2.06f), Quaternion.identity, new Vector3(0.18f, 0.3f, 0.05f), false);
        }
        Mesh beam = LookKit.Fan(6.5f, 42, new Color(1f, 0.9f, 0.65f, 0.35f));
        LookKit.Part("Beam", beam, assets.additive, van, new Vector3(0, 0.06f, 2.2f), Quaternion.identity, Vector3.one, false);
        Light lamps = LookKit.AddLight("Headlights", van, new Vector3(0, 0.9f, 2.3f), LightType.Spot, new Color(1f, 0.9f, 0.7f), 60, 10, 65);
        lamps.transform.localRotation = Quaternion.Euler(12, 0, 0);
        ParticleSystem smoke = LookKit.Particles("Exhaust", van, new Vector3(0.6f, 0.35f, -2.2f), new Color(0.7f, 0.8f, 1f, 0.10f), 0.9f, 1.8f, 0.5f, 9, Vector3.zero, -0.05f);
        smoke.Play();
    }

    // Pull the camera back along a fixed angle until the whole level fits below the display
    void FrameLevel()
    {
        aspect = view.aspect;
        view.fieldOfView = 24;
        view.nearClipPlane = 1;
        view.farClipPlane = 260;
        Quaternion rotation = Quaternion.Euler(64, yaw, 0);
        view.transform.rotation = rotation;
        Bounds fit = area;
        fit.Encapsulate(van.position + (van.position - area.center).normalized * 1.2f);
        float near = 30, far = 200;
        for (int i = 0; i < 24; i++)
        {
            float distance = (near + far) / 2;
            view.transform.position = fit.center - rotation * Vector3.forward * distance;
            bool fits = true;
            for (int c = 0; c < 4; c++)
            {
                Vector3 p = view.WorldToViewportPoint(fit.center + new Vector3(fit.extents.x * (c % 2 * 2 - 1), 0, fit.extents.z * (c / 2 * 2 - 1)));
                fits &= p.x > 0.02f && p.x < 0.98f && p.y > 0.035f && p.y < 0.88f;
            }
            if (fits) far = distance; else near = distance;
        }
        viewPosition = view.transform.position;
    }

    public void Shake(float amount)
    {
        shake = amount;
    }

    void LateUpdate()
    {
        if (!Mathf.Approximately(aspect, view.aspect))
            FrameLevel();
        shake = Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * 1.4f);
        float t = Time.unscaledTime;
        Vector3 drift = new Vector3(Mathf.Sin(t * 0.21f), 0, Mathf.Sin(t * 0.17f)) * 0.18f;
        Vector3 jolt = new Vector3(Mathf.Sin(t * 71), 0, Mathf.Cos(t * 83)) * shake * shake;
        view.transform.position = viewPosition + drift + jolt;
    }
}
