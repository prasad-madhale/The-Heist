using System.Collections.Generic;
using UnityEngine;

// Draws the path the agent is following on the floor
public class PlannedRoute : MonoBehaviour
{
    const float Height = LevelLook.FloorHeight + 0.08f;

    LineRenderer line;

    public static PlannedRoute Create(Color color)
    {
        PlannedRoute route = new GameObject("Planned route").AddComponent<PlannedRoute>();
        route.transform.rotation = Quaternion.Euler(90, 0, 0); // lies flat
        route.line = route.gameObject.AddComponent<LineRenderer>();
        route.line.sharedMaterial = LookAssets.Get.additive;
        route.line.widthMultiplier = 0.11f;
        route.line.numCornerVertices = 4;
        route.line.alignment = LineAlignment.TransformZ;
        route.line.startColor = new Color(color.r, color.g, color.b, 0.75f);
        route.line.endColor = new Color(color.r, color.g, color.b, 0.15f);
        return route;
    }

    public void Hide()
    {
        line.enabled = false;
    }

    public void Show(Vector3 start, List<Node> path)
    {
        line.enabled = path.Count > 0;
        line.positionCount = path.Count + 1;
        line.SetPosition(0, OnFloor(start));
        for (int i = 0; i < path.Count; i++)
            line.SetPosition(i + 1, OnFloor(path[i].position));
    }

    static Vector3 OnFloor(Vector3 place)
    {
        return new Vector3(place.x, Height, place.z);
    }
}
