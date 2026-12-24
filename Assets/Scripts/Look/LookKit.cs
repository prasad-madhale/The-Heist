using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public struct Placement
{
    public Vector3 Position;
    public Quaternion Rotation;
    public Vector3 Scale;

    public Placement(Vector3 position, Vector3 scale) : this(position, scale, Quaternion.identity) { }

    public Placement(Vector3 position, Vector3 scale, Quaternion rotation)
    {
        Position = position;
        Scale = scale;
        Rotation = rotation;
    }
}

public struct Lamp
{
    public Color Color;
    public float Intensity;
    public float Range;
}

public struct ParticleStyle
{
    public Color Color;
    public float Size;
    public float Life;
    public float Speed;
    public float Rate;
    public float Gravity;
    public Vector3 Area; // zero starts every particle at one point
}

// Small builders shared by the level and menu scenes. Nothing here has a collider, so it can't
// affect pathfinding.
public static class LookKit
{
    static readonly Color Moonlight = new Color(0.62f, 0.74f, 1f);
    static readonly Quaternion MoonAngle = Quaternion.Euler(52, -38, 0);

    static Material softAdditive;

    static Material SoftAdditive
    {
        get
        {
            if (softAdditive == null)
            {
                softAdditive = new Material(LookAssets.Get.additive);
                softAdditive.SetTexture("_BaseMap", LookAssets.Get.soft.texture);
            }
            return softAdditive;
        }
    }

    public static Material Surface(Color color, float smoothness)
    {
        Material material = new Material(LookAssets.Get.surface);
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        return material;
    }

    public static Material Glow(Color color, float intensity)
    {
        Material material = new Material(LookAssets.Get.glow);
        Color bright = color * intensity;
        bright.a = 1;
        material.SetColor("_BaseColor", bright);
        return material;
    }

    public static Material Tiled(Material source, Vector2 repeats)
    {
        Material material = new Material(source);
        material.SetTextureScale("_BaseMap", repeats);
        return material;
    }

    public static Transform Part(Transform parent, string name, Mesh mesh, Material material, Placement placement)
    {
        Transform part = new GameObject(name).transform;
        part.SetParent(parent, false);
        part.localPosition = placement.Position;
        part.localRotation = placement.Rotation;
        part.localScale = placement.Scale;
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        return part;
    }

    // For things that shine or lie flat on the floor
    public static Transform ShadowlessPart(Transform parent, string name, Mesh mesh, Material material, Placement placement)
    {
        Transform part = Part(parent, name, mesh, material, placement);
        part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        return part;
    }

    public static Light PointLight(Transform parent, string name, Vector3 position, Lamp lamp)
    {
        Light light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = position;
        light.type = LightType.Point;
        light.color = lamp.Color;
        light.intensity = lamp.Intensity;
        light.range = lamp.Range;
        return light;
    }

    public static Light SpotLight(Transform parent, string name, Vector3 position, Quaternion rotation, Lamp lamp, float angle)
    {
        Light light = PointLight(parent, name, position, lamp);
        light.transform.localRotation = rotation;
        light.type = LightType.Spot;
        light.spotAngle = angle;
        light.innerSpotAngle = angle / 2;
        return light;
    }

    public static ParticleSystem Particles(Transform parent, string name, Vector3 position, ParticleStyle style)
    {
        GameObject holder = new GameObject(name);
        holder.SetActive(false); // the seed can't be changed once the system plays
        holder.transform.SetParent(parent, false);
        holder.transform.localPosition = position;
        ParticleSystem particles = holder.AddComponent<ParticleSystem>();
        // a fixed seed, so the look never draws from the random numbers the agents learn with
        particles.useAutoRandomSeed = false;
        particles.randomSeed = 1;
        ApplyMotion(particles, style);
        ApplyShape(particles, style.Area);
        ApplyFade(particles);
        ParticleSystemRenderer renderer = holder.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = SoftAdditive;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        holder.SetActive(true);
        return particles;
    }

    static void ApplyMotion(ParticleSystem particles, ParticleStyle style)
    {
        ParticleSystem.MainModule main = particles.main;
        main.startColor = style.Color;
        main.startSize = new ParticleSystem.MinMaxCurve(style.Size * 0.4f, style.Size);
        main.startLifetime = new ParticleSystem.MinMaxCurve(style.Life * 0.5f, style.Life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(style.Speed * 0.3f, style.Speed);
        main.gravityModifier = style.Gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.rateOverTime = style.Rate;
    }

    static void ApplyShape(ParticleSystem particles, Vector3 area)
    {
        ParticleSystem.ShapeModule shape = particles.shape;
        if (area == Vector3.zero)
        {
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.2f;
        }
        else
        {
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = area;
        }
    }

    static void ApplyFade(ParticleSystem particles)
    {
        Gradient inAndOut = new Gradient();
        inAndOut.SetKeys(
            new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) });
        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        fade.color = inAndOut;
    }

    public static void SetupCamera(Camera camera, Color background)
    {
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = background;
        camera.allowHDR = true;
        UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        Volume volume = new GameObject("Post processing").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = LookAssets.Get.post;
        RenderSettings.fog = false;
    }

    public static void SetupMoonlight(float intensity, Color ambient)
    {
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
        {
            if (light.type != LightType.Directional)
                continue;
            light.color = Moonlight;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.85f;
            light.transform.rotation = MoonAngle;
        }
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.reflectionIntensity = 0.35f;
    }

    // The model files carry no textures of their own
    public static Transform Thief(Transform parent)
    {
        LookAssets assets = LookAssets.Get;
        Transform thief = Object.Instantiate(assets.thief, parent).transform;
        thief.name = "Thief model";
        foreach (SkinnedMeshRenderer renderer in thief.GetComponentsInChildren<SkinnedMeshRenderer>())
            renderer.sharedMaterial = renderer.name == "GOBLIN_BASE" ? assets.thiefSkin : assets.thiefGear;
        Animator animator = thief.GetComponent<Animator>();
        animator.runtimeAnimatorController = assets.thiefAnimator;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return thief;
    }

    // Goes from 0 to 1, shooting slightly past 1 on the way
    public static float EaseOutBack(float progress)
    {
        const float overshoot = 1.70158f;
        float left = Mathf.Clamp01(progress) - 1;
        return 1 + (overshoot + 1) * left * left * left + overshoot * left * left;
    }

    // How far to move towards a target this frame, the same at any frame rate
    public static float Smoothing(float speed, float deltaTime)
    {
        return 1 - Mathf.Exp(-speed * deltaTime);
    }
}
