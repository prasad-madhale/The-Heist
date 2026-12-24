using System.Collections.Generic;
using UnityEngine;

// Animates the thief from what it is actually doing, and draws the route it has planned
public class ThiefLook : MonoBehaviour
{
    const float ModelScale = 0.72f;

    Player player;
    Transform model;
    Animator animator;
    ParticleSystem dust;
    LineRenderer route;
    Vector3 last;
    float speed, sinceStep, stoodStill;
    string playing;
    readonly List<Vector3> points = new List<Vector3>();

    public string Activity { get; private set; } = "";

    void Start()
    {
        player = GetComponent<Player>();
        // a separate, larger model follows the agent, so its size and turning don't affect movement
        model = LookKit.Thief(null);
        model.SetPositionAndRotation(transform.position, transform.rotation);
        model.localScale = Vector3.one * ModelScale;
        foreach (SkinnedMeshRenderer old in GetComponentsInChildren<SkinnedMeshRenderer>())
            old.enabled = false;
        animator = model.GetComponent<Animator>();
        foreach (Canvas c in GetComponentsInChildren<Canvas>(true))
            c.enabled = false;
        last = transform.position;

        Light pool = LookKit.AddLight("Thief light", null, Vector3.zero, LightType.Spot, new Color(0.85f, 0.93f, 1f), 75, 12, 58);
        pool.shadows = LightShadows.Soft;
        pool.transform.rotation = Quaternion.Euler(90, 0, 0);
        pool.gameObject.AddComponent<Follow>().Target(transform, new Vector3(0, 7, 0));
        dust = LookKit.Particles("Footstep dust", null, Vector3.zero, new Color(0.7f, 0.8f, 1f, 0.28f), 0.55f, 0.6f, 0.7f, 0, Vector3.zero, -0.03f);

        route = new GameObject("Planned route").AddComponent<LineRenderer>();
        route.sharedMaterial = LookAssets.Get.additive;
        route.widthMultiplier = 0.11f;
        route.numCornerVertices = 4;
        route.alignment = LineAlignment.TransformZ;
        route.transform.rotation = Quaternion.Euler(90, 0, 0);
        Color c1 = LookAssets.AgentColors[player.agent_type];
        route.startColor = new Color(c1.r, c1.g, c1.b, 0.75f);
        route.endColor = new Color(c1.r, c1.g, c1.b, 0.15f);
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0)
            return;
        Vector3 moved = transform.position - last;
        moved.y = 0;
        last = transform.position;
        speed = Mathf.Lerp(speed, moved.magnitude / Time.deltaTime, 1 - Mathf.Exp(-12 * Time.deltaTime));
        model.position = transform.position;
        model.rotation = Quaternion.Slerp(model.rotation, transform.rotation, 1 - Mathf.Exp(-14 * Time.deltaTime));
        bool escaped = QLearning.instance.Done;

        if (escaped) { Activity = "Escaped"; Show("jump", true); }
        else if (player.get_break_time() > 0) { Activity = "Cracking the chest"; Show("crack", true); }
        else if (player.get_looting_time() > 0) { Activity = "Grabbing the loot"; Show("grab", true); }
        else if (speed > 0.6f) { Activity = Destination(); Show("run", false); }
        else
        {
            Show("idle", false);
            stoodStill += Time.deltaTime;
            if (stoodStill > 0.6f)
                Activity = "Standing still";
        }
        if (speed > 0.6f || Working)
            stoodStill = 0;

        sinceStep += Time.deltaTime;
        if (speed > 1.5f && sinceStep > 0.16f)
        {
            sinceStep = 0;
            dust.transform.position = transform.position;
            dust.Emit(2);
        }
        DrawRoute(!escaped && speed > 0.6f);
    }

    string Destination()
    {
        switch (QLearning.instance.CurrentAction)
        {
            case QLearning.GO_TO_EXIT: return player.get_player_gold_weight() > 0 ? "Taking loot to the van" : "Heading for the van";
            case QLearning.FLEE: return "Running for the exit";
            case QLearning.GO_TO_TARGET: return "Heading for a chest";
            default: return Activity;
        }
    }

    bool Working => player.get_break_time() > 0 || player.get_looting_time() > 0;

    void Show(string state, bool repeat)
    {
        if (playing != state)
        {
            playing = state;
            animator.CrossFadeInFixedTime(state, 0.12f, 0, 0);
        }
        else if (repeat && !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1)
            animator.Play(state, 0, 0);
    }

    void DrawRoute(bool visible)
    {
        List<Node> path = Grid.instance != null ? Grid.instance.final_path : null;
        route.enabled = visible && path != null && path.Count > 0;
        if (!route.enabled)
            return;
        points.Clear();
        points.Add(Floor(transform.position));
        foreach (Node n in path)
            points.Add(Floor(n.position));
        route.positionCount = points.Count;
        for (int i = 0; i < points.Count; i++)
            route.SetPosition(i, points[i]);
    }

    static Vector3 Floor(Vector3 p) => new Vector3(p.x, 0.58f, p.z);
}

public class Follow : MonoBehaviour
{
    Transform target;
    Vector3 offset;

    public void Target(Transform t, Vector3 o)
    {
        target = t;
        offset = o;
    }

    void LateUpdate()
    {
        if (target != null)
            transform.position = target.position + offset;
    }
}
