using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Small builders shared by the level and menu scenes. Nothing here has a collider, so it can't
// affect pathfinding.
public static class LookKit
{
    static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

    public static Material Tint(Material source, Color color, float smoothness = -1)
    {
        Material m = new Material(source);
        m.SetColor("_BaseColor", color);
        if (smoothness >= 0)
            m.SetFloat("_Smoothness", smoothness);
        return m;
    }

    public static Material Glow(Color color, float intensity)
    {
        Material m = new Material(LookAssets.Get.glow);
        m.SetColor("_BaseColor", new Color(color.r * intensity, color.g * intensity, color.b * intensity, 1));
        return m;
    }

    public static GameObject Part(string name, Mesh mesh, Material material, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale, bool shadows = true)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = rotation;
        go.transform.localScale = scale;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return go;
    }

    public static Light AddLight(string name, Transform parent, Vector3 position, LightType type, Color color, float intensity, float range, float angle = 60)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        Light l = go.AddComponent<Light>();
        l.type = type;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.spotAngle = angle;
        l.innerSpotAngle = angle * 0.5f;
        l.shadows = LightShadows.None;
        return l;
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
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude))
            if (l.type == LightType.Directional)
            {
                l.color = new Color(0.62f, 0.74f, 1f);
                l.intensity = intensity;
                l.shadows = LightShadows.Soft;
                l.shadowStrength = 0.85f;
                l.transform.rotation = Quaternion.Euler(52, -38, 0);
            }
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.reflectionIntensity = 0.35f;
    }

    // Unit cube whose edges are cut at a fixed world size, so stretched walls keep crisp edges
    public static Mesh Block(Vector3 size, float cut)
    {
        string key = "block" + size.ToString("F2") + cut;
        if (meshes.TryGetValue(key, out Mesh cached) && cached != null)
            return cached;

        Vector3 h = size / 2;
        cut = Mathf.Min(cut, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.6f);
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Vector3 middle = (a + b + c + d) / 4;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), middle) < 0)
                (b, d) = (d, b);
            int i = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        for (int axis = 0; axis < 3; axis++)
        {
            int u = (axis + 1) % 3, w = (axis + 2) % 3;
            Vector3 P(float a, float b, float c)
            {
                Vector3 p = Vector3.zero;
                p[axis] = a; p[u] = b; p[w] = c;
                return p;
            }
            foreach (int s in new[] { -1, 1 })
            {
                float a = h[axis] * s, b = h[u] - cut, c = h[w] - cut;
                Quad(P(a, -b, -c), P(a, b, -c), P(a, b, c), P(a, -b, c));
                foreach (int s2 in new[] { -1, 1 })
                    Quad(P(a, b * s2, -c), P(a, b * s2, c), P((h[axis] - cut) * s, h[u] * s2, c), P((h[axis] - cut) * s, h[u] * s2, -c));
            }
        }
        foreach (int x in new[] { -1, 1 })
            foreach (int y in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                {
                    Vector3 a = new Vector3(h.x * x, (h.y - cut) * y, (h.z - cut) * z);
                    Vector3 b = new Vector3((h.x - cut) * x, h.y * y, (h.z - cut) * z);
                    Vector3 c = new Vector3((h.x - cut) * x, (h.y - cut) * y, h.z * z);
                    if (Vector3.Dot(Vector3.Cross(b - a, c - a), a) < 0)
                        (b, c) = (c, b);
                    int i = v.Count;
                    v.Add(a); v.Add(b); v.Add(c);
                    t.AddRange(new[] { i, i + 1, i + 2 });
                }
        return Finish(key, v, t);
    }

    public static Mesh Cone(int sides)
    {
        string key = "cone" + sides;
        if (meshes.TryGetValue(key, out Mesh cached) && cached != null)
            return cached;
        List<Vector3> v = new List<Vector3>();
        List<int> t = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2 / sides, b = (i + 1) * Mathf.PI * 2 / sides;
            v.Add(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
            v.Add(Vector3.up);
            v.Add(new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)));
            t.AddRange(new[] { i * 3, i * 3 + 1, i * 3 + 2 });
        }
        return Finish(key, v, t);
    }

    // Flat fan on the floor pointing along +z, brightest at its origin
    public static Mesh Fan(float radius, float degrees, Color color)
    {
        const int steps = 40, rings = 8;
        List<Vector3> v = new List<Vector3>();
        List<Color> c = new List<Color>();
        List<int> t = new List<int>();
        for (int r = 0; r <= rings; r++)
            for (int i = 0; i <= steps; i++)
            {
                float side = i / (float)steps * 2 - 1, k = r / (float)rings;
                float a = side * degrees / 2 * Mathf.Deg2Rad;
                v.Add(new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius * k);
                Color shade = color;
                shade.a *= Mathf.Pow(1 - k, 0.8f) * Mathf.Clamp01((1 - Mathf.Abs(side)) * 5);
                c.Add(shade);
                if (r < rings && i < steps)
                {
                    int p = r * (steps + 1) + i;
                    t.AddRange(new[] { p, p + steps + 1, p + 1, p + 1, p + steps + 1, p + steps + 2 });
                }
            }
        Mesh m = new Mesh { name = "Fan" };
        m.SetVertices(v);
        m.SetColors(c);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        return m;
    }

    public static Mesh Primitive(PrimitiveType type)
    {
        string key = type.ToString();
        if (meshes.TryGetValue(key, out Mesh cached) && cached != null)
            return cached;
        GameObject temp = GameObject.CreatePrimitive(type);
        temp.SetActive(false);
        Mesh m = temp.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(temp);
        return meshes[key] = m;
    }

    static Mesh Finish(string key, List<Vector3> v, List<int> t)
    {
        Mesh m = new Mesh { name = key };
        m.SetVertices(v);
        m.SetTriangles(t, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return meshes[key] = m;
    }

    public static ParticleSystem Particles(string name, Transform parent, Vector3 position, Color color, float size, float life, float speed, float rate, Vector3 area, float gravity = 0)
    {
        GameObject go = new GameObject(name);
        go.SetActive(false);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        // fixed seed: the look must not draw from the random numbers the agents learn with
        ps.useAutoRandomSeed = false;
        ps.randomSeed = 1;
        ParticleSystem.MainModule main = ps.main;
        main.startColor = color;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size);
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
        main.gravityModifier = gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Shape;
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = rate;
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = area == Vector3.zero ? ParticleSystemShapeType.Sphere : ParticleSystemShapeType.Box;
        shape.radius = 0.2f;
        if (area != Vector3.zero)
            shape.scale = area;
        ParticleSystem.ColorOverLifetimeModule fade = ps.colorOverLifetime;
        fade.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.2f), new GradientAlphaKey(0, 1) });
        fade.color = g;
        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = SoftAdditive;
        r.shadowCastingMode = ShadowCastingMode.Off;
        go.SetActive(true);
        return ps;
    }

    static Material softAdditive;
    public static Material SoftAdditive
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

    // The model files carry no textures of their own
    public static Transform Thief(Transform parent)
    {
        LookAssets a = LookAssets.Get;
        Transform thief = Object.Instantiate(a.thief, parent).transform;
        thief.name = "Thief model";
        foreach (SkinnedMeshRenderer r in thief.GetComponentsInChildren<SkinnedMeshRenderer>())
            r.sharedMaterial = r.name == "GOBLIN_BASE" ? a.thiefSkin : a.thiefGear;
        Animator animator = thief.GetComponent<Animator>();
        animator.runtimeAnimatorController = a.thiefAnimator;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        return thief;
    }

    public static float EaseOutBack(float t)
    {
        t = Mathf.Clamp01(t) - 1;
        return 1 + 2.70158f * t * t * t + 1.70158f * t * t;
    }
}
