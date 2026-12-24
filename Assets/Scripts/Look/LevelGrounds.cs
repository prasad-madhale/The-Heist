using UnityEngine;

// The floor, the lawn and trees around it, the ceiling lights and the glowing exit
public static class LevelGrounds
{
    const float LawnSize = 180;
    const float TreeSpread = 48;
    const int TreeAttempts = 190;
    const float ClearAroundExit = 8.5f;
    const float ClearAroundWalls = 2.2f, ClearBelowLevel = 3.5f;
    const float PlaneMeshSize = 10;

    static readonly Color GalleryLight = new Color(1f, 0.82f, 0.62f);

    public static void Build(Transform parent, Bounds floor, Vector3 exit, float cameraYaw)
    {
        AddFloorAndLawn(parent, floor);
        AddTrees(parent, floor, exit, cameraYaw);
        AddGalleryLights(parent, floor);
        AddExitGlow(parent, exit);
    }

    static void AddFloorAndLawn(Transform parent, Bounds floor)
    {
        const float tileSize = 5;
        Material tiles = LookKit.Tiled(LookAssets.Get.floor, new Vector2(floor.size.x, floor.size.z) / tileSize);
        LookKit.Part(parent, "Floor", LookMeshes.Plane, tiles, new Placement(
            new Vector3(floor.center.x, LevelLook.FloorHeight, floor.center.z),
            new Vector3(floor.size.x / PlaneMeshSize, 1, floor.size.z / PlaneMeshSize)));

        Material grass = LookKit.Tiled(LookAssets.Get.lawn, Vector2.one * 22);
        LookKit.Part(parent, "Lawn", LookMeshes.Plane, grass, new Placement(
            Vector3.up * (LevelLook.FloorHeight - 0.04f),
            new Vector3(LawnSize / PlaneMeshSize, 1, LawnSize / PlaneMeshSize)));
    }

    static void AddTrees(Transform parent, Bounds floor, Vector3 exit, float cameraYaw)
    {
        Material trunk = LookKit.Surface(new Color(0.12f, 0.08f, 0.07f), 0.1f);
        Material dark = LookKit.Surface(new Color(0.13f, 0.36f, 0.20f), 0.1f);
        Material light = LookKit.Surface(new Color(0.24f, 0.52f, 0.28f), 0.1f);
        Vector3 towardsCamera = Quaternion.Euler(0, cameraYaw, 0) * Vector3.back;
        System.Random random = new System.Random(11); // the same garden every time
        float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

        for (int i = 0; i < TreeAttempts; i++)
        {
            Vector3 position = new Vector3(Between(-TreeSpread, TreeSpread), LevelLook.FloorHeight, Between(-TreeSpread, TreeSpread));
            float height = Between(2.2f, 4.2f), width = Between(0.8f, 1.35f), turn = Between(0, 360);
            Material needles = random.Next(3) == 0 ? light : dark;

            // trees below the level on screen would lean over its near wall
            bool belowLevel = Vector3.Dot(position - floor.center, towardsCamera) > floor.extents.x;
            float clearance = belowLevel ? ClearBelowLevel : ClearAroundWalls;
            if (DistanceOutside(floor, position) < clearance || Vector3.Distance(position, exit) < ClearAroundExit)
                continue;

            Transform tree = new GameObject("Tree").transform;
            tree.SetParent(parent, false);
            tree.SetPositionAndRotation(position, Quaternion.Euler(0, turn, 0));
            LookKit.Part(tree, "Trunk", LookMeshes.Cylinder, trunk, new Placement(Vector3.up * 0.3f, new Vector3(0.22f, 0.3f, 0.22f)));
            AddNeedles(tree, width, height, new[] { needles, needles, light });
        }
    }

    // One cone per material, from the bottom up
    static void AddNeedles(Transform tree, float width, float height, Material[] layers)
    {
        for (int i = 0; i < layers.Length; i++)
        {
            float layerWidth = width * (1 - i * 0.25f);
            LookKit.Part(tree, "Needles", LookMeshes.Cone(8), layers[i], new Placement(
                Vector3.up * (0.4f + height * 0.27f * i),
                new Vector3(layerWidth, height * 0.38f, layerWidth),
                Quaternion.Euler(0, i * 22, 0)));
        }
    }

    static float DistanceOutside(Bounds floor, Vector3 position)
    {
        Vector3 fromCenter = position - floor.center;
        return Mathf.Max(Mathf.Abs(fromCenter.x) - floor.extents.x, Mathf.Abs(fromCenter.z) - floor.extents.z);
    }

    static void AddGalleryLights(Transform parent, Bounds floor)
    {
        const float height = 6.5f, towardsCorner = 0.55f;
        foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
            {
                Vector3 position = floor.center + new Vector3(floor.extents.x * towardsCorner * x, height, floor.extents.z * towardsCorner * z);
                LookKit.SpotLight(parent, "Gallery light", position, Quaternion.Euler(90, 0, 0),
                    new Lamp { Color = GalleryLight, Intensity = 75, Range = 14 }, 115);
            }
    }

    static void AddExitGlow(Transform parent, Vector3 exit)
    {
        LookKit.PointLight(parent, "Exit light", exit + Vector3.up * 3, new Lamp { Color = LookAssets.Green, Intensity = 22, Range = 7 });
        Color faintGreen = LookAssets.Green;
        faintGreen.a = 0.35f;
        LookKit.ShadowlessPart(parent, "Exit marker", LookMeshes.Fan(1.7f, 360, faintGreen), LookAssets.Get.additive,
            new Placement(new Vector3(exit.x, LevelLook.FloorHeight + 0.03f, exit.z), Vector3.one));
    }
}
