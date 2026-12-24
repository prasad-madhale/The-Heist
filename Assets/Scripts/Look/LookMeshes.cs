using System;
using System.Collections.Generic;
using UnityEngine;

// Shapes made in code. Primitive, Block and Cone are shared by everything that asks for the same
// one. A Fan carries its own colours, so it is always new.
public static class LookMeshes
{
    static readonly Dictionary<string, Mesh> shared = new Dictionary<string, Mesh>();
    static readonly int[] BothSides = { -1, 1 };

    public static Mesh Cube => Primitive(PrimitiveType.Cube);
    public static Mesh Cylinder => Primitive(PrimitiveType.Cylinder);
    public static Mesh Plane => Primitive(PrimitiveType.Plane);
    public static Mesh Sphere => Primitive(PrimitiveType.Sphere);

    static Mesh Primitive(PrimitiveType type)
    {
        return Shared(type.ToString(), () =>
        {
            GameObject temporary = GameObject.CreatePrimitive(type);
            temporary.SetActive(false);
            Mesh mesh = temporary.GetComponent<MeshFilter>().sharedMesh;
            UnityEngine.Object.Destroy(temporary);
            return mesh;
        });
    }

    // A box with its edges cut at a fixed size, so long walls and small parts look equally crisp
    public static Mesh Block(Vector3 size, float cut)
    {
        return Shared("Block " + size.ToString("F2") + " " + cut, () => BuildBlock(size / 2, cut));
    }

    static Mesh BuildBlock(Vector3 half, float cut)
    {
        SolidBuilder solid = new SolidBuilder();
        for (int axis = 0; axis < 3; axis++)
            foreach (int side in BothSides)
                AddFaceAndEdges(solid, half, cut, axis, side);
        foreach (int x in BothSides)
            foreach (int y in BothSides)
                foreach (int z in BothSides)
                    AddCorner(solid, half, cut, new Vector3(x, y, z));
        return solid.ToMesh();
    }

    // One face, plus the two cut edges it shares with the faces on the next axis
    static void AddFaceAndEdges(SolidBuilder solid, Vector3 half, float cut, int axis, int side)
    {
        int next = (axis + 1) % 3, last = (axis + 2) % 3;
        Vector3 At(float alongAxis, float alongNext, float alongLast)
        {
            Vector3 point = Vector3.zero;
            point[axis] = alongAxis;
            point[next] = alongNext;
            point[last] = alongLast;
            return point;
        }

        float face = half[axis] * side, width = half[next] - cut, length = half[last] - cut;
        solid.Quad(At(face, -width, -length), At(face, width, -length), At(face, width, length), At(face, -width, length));

        float inset = (half[axis] - cut) * side;
        foreach (int edge in BothSides)
            solid.Quad(At(face, width * edge, -length), At(face, width * edge, length),
                At(inset, half[next] * edge, length), At(inset, half[next] * edge, -length));
    }

    static void AddCorner(SolidBuilder solid, Vector3 half, float cut, Vector3 direction)
    {
        Vector3 inner = half - Vector3.one * cut;
        solid.Triangle(
            Vector3.Scale(new Vector3(half.x, inner.y, inner.z), direction),
            Vector3.Scale(new Vector3(inner.x, half.y, inner.z), direction),
            Vector3.Scale(new Vector3(inner.x, inner.y, half.z), direction));
    }

    // Radius 1 at the bottom, height 1, open underneath
    public static Mesh Cone(int sides)
    {
        return Shared("Cone " + sides, () =>
        {
            SolidBuilder solid = new SolidBuilder();
            for (int i = 0; i < sides; i++)
                solid.Triangle(OnCircle(i, sides), Vector3.up, OnCircle(i + 1, sides));
            return solid.ToMesh();
        });
    }

    static Vector3 OnCircle(int step, int steps)
    {
        float angle = step * Mathf.PI * 2 / steps;
        return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
    }

    // Lies on the floor pointing along +z, brightest at its origin and fading at the edges
    public static Mesh Fan(float radius, float degrees, Color color)
    {
        const int steps = 40, rings = 8, pointsPerRing = steps + 1;
        List<Vector3> points = new List<Vector3>();
        List<Color> colors = new List<Color>();
        List<int> triangles = new List<int>();
        for (int ring = 0; ring <= rings; ring++)
            for (int step = 0; step <= steps; step++)
            {
                float outward = ring / (float)rings;
                float sideways = step / (float)steps * 2 - 1;
                float angle = sideways * degrees / 2 * Mathf.Deg2Rad;
                points.Add(new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius * outward);

                Color shade = color;
                shade.a *= Mathf.Pow(1 - outward, 0.8f) * Mathf.Clamp01((1 - Mathf.Abs(sideways)) * 5);
                colors.Add(shade);

                if (ring == rings || step == steps)
                    continue;
                int here = ring * pointsPerRing + step, above = here + pointsPerRing;
                triangles.AddRange(new[] { here, above, here + 1, here + 1, above, above + 1 });
            }
        Mesh fan = new Mesh { name = "Fan" };
        fan.SetVertices(points);
        fan.SetColors(colors);
        fan.SetTriangles(triangles, 0);
        fan.RecalculateNormals();
        return fan;
    }

    static Mesh Shared(string key, Func<Mesh> build)
    {
        if (!shared.TryGetValue(key, out Mesh mesh) || mesh == null)
            shared[key] = mesh = build();
        return mesh;
    }

    // Collects flat faces of a solid around the origin and turns each one to face outwards
    class SolidBuilder
    {
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<int> triangles = new List<int>();

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Triangle(a, b, c);
            Triangle(a, c, d);
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c)
        {
            bool facesInwards = Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0;
            int first = points.Count;
            points.AddRange(facesInwards ? new[] { a, c, b } : new[] { a, b, c });
            triangles.AddRange(new[] { first, first + 1, first + 2 });
        }

        public Mesh ToMesh()
        {
            Mesh mesh = new Mesh();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
