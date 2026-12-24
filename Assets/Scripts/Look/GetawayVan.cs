using UnityEngine;

// The van waiting outside the exit with its engine running
public static class GetawayVan
{
    const float DistanceFromExit = 2.6f;

    static readonly Color HeadlightColor = new Color(1f, 0.9f, 0.7f);
    static readonly int[] BothSides = { -1, 1 };

    public static Transform Park(Transform parent, Bounds floor, Vector3 exit)
    {
        Vector3 outward = OutwardFrom(floor, exit);
        Transform van = new GameObject("Getaway van").transform;
        van.SetParent(parent, false);
        van.position = new Vector3(exit.x, LevelLook.FloorHeight, exit.z) + outward * DistanceFromExit;
        van.rotation = Quaternion.LookRotation(Vector3.Cross(Vector3.up, outward));

        AddBody(van);
        AddWheels(van);
        AddLights(van);
        AddExhaust(van);
        return van;
    }

    // The direction out of the wall the exit is closest to
    static Vector3 OutwardFrom(Bounds floor, Vector3 exit)
    {
        Vector3 fromCenter = exit - floor.center;
        bool throughSide = Mathf.Abs(fromCenter.x) / floor.extents.x > Mathf.Abs(fromCenter.z) / floor.extents.z;
        return throughSide ? new Vector3(Mathf.Sign(fromCenter.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(fromCenter.z));
    }

    static void AddBody(Transform van)
    {
        Material paint = LookKit.Surface(new Color(0.13f, 0.14f, 0.2f), 0.8f);
        Material glass = LookKit.Surface(new Color(0.04f, 0.07f, 0.12f), 0.95f);
        LookKit.Part(van, "Body", LookMeshes.Block(new Vector3(1.8f, 1.5f, 3.1f), 0.16f), paint,
            new Placement(new Vector3(0, 1.15f, -0.5f), Vector3.one));
        LookKit.Part(van, "Bonnet", LookMeshes.Block(new Vector3(1.75f, 0.75f, 1.3f), 0.14f), paint,
            new Placement(new Vector3(0, 0.78f, 1.55f), Vector3.one));
        LookKit.Part(van, "Windscreen", LookMeshes.Block(new Vector3(1.55f, 0.72f, 0.5f), 0.1f), glass,
            new Placement(new Vector3(0, 1.42f, 1.0f), Vector3.one, Quaternion.Euler(-28, 0, 0)));
        LookKit.ShadowlessPart(van, "Stripe", LookMeshes.Cube, LookKit.Glow(LookAssets.Gold, 0.7f),
            new Placement(new Vector3(0, 1.0f, -0.5f), new Vector3(1.83f, 0.09f, 2.7f)));
    }

    static void AddWheels(Transform van)
    {
        const float axle = 1.35f;
        Material tyre = LookKit.Surface(new Color(0.02f, 0.02f, 0.025f), 0.2f);
        foreach (int side in BothSides)
            foreach (int end in BothSides)
                LookKit.Part(van, "Wheel", LookMeshes.Cylinder, tyre,
                    new Placement(new Vector3(0.88f * side, 0.38f, axle * end), new Vector3(0.76f, 0.14f, 0.76f), Quaternion.Euler(0, 0, 90)));
    }

    static void AddLights(Transform van)
    {
        Material headlight = LookKit.Glow(HeadlightColor, 5);
        Material tailLight = LookKit.Glow(LookAssets.Red, 4);
        foreach (int side in BothSides)
        {
            LookKit.ShadowlessPart(van, "Headlight", LookMeshes.Sphere, headlight,
                new Placement(new Vector3(0.6f * side, 0.8f, 2.2f), new Vector3(0.3f, 0.24f, 0.12f)));
            LookKit.ShadowlessPart(van, "Tail light", LookMeshes.Cube, tailLight,
                new Placement(new Vector3(0.7f * side, 0.95f, -2.06f), new Vector3(0.18f, 0.3f, 0.05f)));
        }

        Color faintBeam = HeadlightColor;
        faintBeam.a = 0.35f;
        LookKit.ShadowlessPart(van, "Beam", LookMeshes.Fan(6.5f, 42, faintBeam), LookAssets.Get.additive,
            new Placement(new Vector3(0, 0.06f, 2.2f), Vector3.one));
        LookKit.SpotLight(van, "Headlights", new Vector3(0, 0.9f, 2.3f), Quaternion.Euler(12, 0, 0),
            new Lamp { Color = HeadlightColor, Intensity = 60, Range = 10 }, 65);
    }

    static void AddExhaust(Transform van)
    {
        LookKit.Particles(van, "Exhaust", new Vector3(0.6f, 0.35f, -2.2f), new ParticleStyle
        {
            Color = new Color(0.7f, 0.8f, 1f, 0.10f), Size = 0.9f, Life = 1.8f, Speed = 0.5f, Rate = 9, Gravity = -0.05f,
        });
    }
}
