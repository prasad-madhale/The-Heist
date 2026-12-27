using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Dresses a level when it loads. It only adds visuals and hides the plain originals, so colliders,
// paths and scores stay as they are. Training runs keep the plain view.
public class LevelLook : MonoBehaviour
{
    public const float FloorHeight = 0.5f;

    const float WallHeight = 1.5f;
    const float PartitionHeight = 1.05f;
    const float ThinWall = 0.6f;
    const float TrimWidth = 0.07f;
    const float TrimInset = 0.16f;

    static readonly Color WallTrimColor = new Color(1f, 0.62f, 0.3f);
    static readonly Color DustColor = new Color(0.6f, 0.75f, 1f, 0.22f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void DressEveryLevel()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            return;
        Player player = FindAnyObjectByType<Player>();
        if (player != null && TrainingSession.Current == null)
            new GameObject("Level look").AddComponent<LevelLook>().Dress(player);
    }

    void Dress(Player player)
    {
        Camera view = Camera.main;
        LookKit.SetupCamera(view, LookAssets.Ink * 0.6f);
        LookKit.SetupMoonlight(1.3f, new Color(0.24f, 0.27f, 0.36f));

        Bounds floor = ReplacePlainShapes();
        Vector3 exit = GameObject.FindGameObjectWithTag("Exit").transform.position;
        LevelGrounds.Build(transform, floor, exit, view.transform.eulerAngles.y);
        Transform van = GetawayVan.Park(transform, floor, exit);
        AddDust(floor);

        LevelCamera levelCamera = view.gameObject.AddComponent<LevelCamera>();
        levelCamera.Show(floor, van.position);
        ThiefLook thief = player.gameObject.AddComponent<ThiefLook>();
        LevelHud hud = gameObject.AddComponent<LevelHud>();
        hud.Build(levelCamera, thief);

        foreach (Treasure treasure in FindObjectsByType<Treasure>(FindObjectsInactive.Exclude))
            treasure.gameObject.AddComponent<ChestLook>().Announcements = hud.Announcements;
        foreach (Turret turret in FindObjectsByType<Turret>(FindObjectsInactive.Exclude))
            turret.gameObject.AddComponent<GuardCameraLook>();
    }

    // Returns the area of the level's floor
    Bounds ReplacePlainShapes()
    {
        Material wall = LookKit.Surface(new Color(0.36f, 0.40f, 0.52f), 0.35f);
        Material wallTrim = LookKit.Glow(WallTrimColor, 1.6f);
        Material partition = LookKit.Surface(new Color(0.20f, 0.28f, 0.44f), 0.55f);
        Material partitionTrim = LookKit.Glow(LookAssets.Cyan, 2.2f);

        Bounds floor = new Bounds();
        foreach (MeshRenderer plain in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude))
        {
            string shape = plain.GetComponent<MeshFilter>().sharedMesh.name;
            string material = plain.sharedMaterial.name;
            if (shape == "Plane")
                plain.enabled = false;
            else if (shape == "Cube" && material.StartsWith("Ground"))
            {
                floor = plain.bounds;
                plain.enabled = false;
            }
            else if (shape == "Cube" && material.StartsWith("Walls"))
                ReplaceWall(plain, WallHeight, wall, wallTrim);
            else if (shape == "Cube" && material.StartsWith("Obstacles"))
                ReplaceWall(plain, PartitionHeight, partition, partitionTrim);
        }
        return floor;
    }

    void ReplaceWall(MeshRenderer plain, float height, Material body, Material trim)
    {
        plain.enabled = false;
        Transform original = plain.transform;
        Vector3 size = new Vector3(Mathf.Abs(original.lossyScale.x), height, Mathf.Abs(original.lossyScale.z));
        Vector3 position = new Vector3(original.position.x, FloorHeight + height / 2, original.position.z);
        Quaternion rotation = Quaternion.Euler(0, original.eulerAngles.y, 0);
        Transform wall = LookKit.Part(transform, "Wall", LookMeshes.Block(size, 0.06f), body, new Placement(position, Vector3.one, rotation));
        AddTrim(wall, size, trim);
    }

    // A strip of light along the top: one line on thin walls, an outline on thick ones
    static void AddTrim(Transform wall, Vector3 size, Material trim)
    {
        void Strip(float x, float z, float length, float width)
        {
            Vector3 position = new Vector3(x, size.y / 2 + 0.01f, z);
            LookKit.ShadowlessPart(wall, "Trim", LookMeshes.Cube, trim, new Placement(position, new Vector3(length, 0.03f, width)));
        }

        if (size.z < ThinWall)
        {
            Strip(0, 0, size.x - 0.12f, TrimWidth);
            return;
        }
        float x = size.x / 2 - TrimInset, z = size.z / 2 - TrimInset;
        Strip(0, z, x * 2 + TrimWidth, TrimWidth);
        Strip(0, -z, x * 2 + TrimWidth, TrimWidth);
        Strip(x, 0, TrimWidth, z * 2 + TrimWidth);
        Strip(-x, 0, TrimWidth, z * 2 + TrimWidth);
    }

    void AddDust(Bounds floor)
    {
        const float height = 5, alreadyFloating = 6;
        ParticleSystem dust = LookKit.Particles(transform, "Dust", new Vector3(floor.center.x, 4, floor.center.z), new ParticleStyle
        {
            Color = DustColor, Size = 0.14f, Life = 9, Speed = 0.25f, Rate = 14, Area = new Vector3(floor.size.x, height, floor.size.z),
        });
        dust.Simulate(alreadyFloating);
        dust.Play();
    }
}
