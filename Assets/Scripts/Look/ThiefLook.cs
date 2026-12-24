using System.Collections.Generic;
using UnityEngine;

// Animates the thief from what the agent is actually doing. A separate, larger model follows the
// agent, so its size and turning don't affect movement.
public class ThiefLook : MonoBehaviour
{
    const float ModelScale = 0.72f;
    const float WalkingSpeed = 0.6f, DustySpeed = 1.5f;
    const float TimeBetweenSteps = 0.16f;
    const float PauseBeforeStanding = 0.6f; // the agent stops this briefly between decisions

    Player player;
    Transform model;
    Animator animator;
    ParticleSystem dust;
    PlannedRoute route;
    Vector3 lastPosition;
    float speed, sinceStep, stoodStill;
    string currentClip;

    public string Activity { get; private set; } = "";

    void Start()
    {
        player = GetComponent<Player>();
        lastPosition = transform.position;
        HideOriginal();
        model = LookKit.Thief(null);
        model.SetPositionAndRotation(transform.position, transform.rotation);
        model.localScale = Vector3.one * ModelScale;
        animator = model.GetComponent<Animator>();
        route = PlannedRoute.Create(AgentProfile.Of(player).Color);
        dust = LookKit.Particles(null, "Footstep dust", Vector3.zero, new ParticleStyle
        {
            Color = new Color(0.7f, 0.8f, 1f, 0.28f), Size = 0.55f, Life = 0.6f, Speed = 0.7f, Gravity = -0.03f,
        });
        AddLight();
    }

    void HideOriginal()
    {
        foreach (SkinnedMeshRenderer renderer in GetComponentsInChildren<SkinnedMeshRenderer>())
            renderer.enabled = false;
        foreach (Canvas canvas in GetComponentsInChildren<Canvas>(true))
            canvas.enabled = false;
    }

    void AddLight()
    {
        Light spotlight = LookKit.SpotLight(null, "Thief light", Vector3.zero, Quaternion.Euler(90, 0, 0),
            new Lamp { Color = new Color(0.85f, 0.93f, 1f), Intensity = 75, Range = 12 }, 58);
        spotlight.shadows = LightShadows.Soft;
        Follow follow = spotlight.gameObject.AddComponent<Follow>();
        follow.Target = transform;
        follow.Offset = Vector3.up * 7;
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0)
            return;
        MeasureSpeed();
        model.position = transform.position;
        model.rotation = Quaternion.Slerp(model.rotation, transform.rotation, LookKit.Smoothing(14, Time.deltaTime));
        stoodStill = speed > WalkingSpeed ? 0 : stoodStill + Time.deltaTime;
        ShowActivity();
        KickUpDust();
    }

    void MeasureSpeed()
    {
        Vector3 moved = transform.position - lastPosition;
        moved.y = 0;
        lastPosition = transform.position;
        speed = Mathf.Lerp(speed, moved.magnitude / Time.deltaTime, LookKit.Smoothing(12, Time.deltaTime));
    }

    void ShowActivity()
    {
        route.Hide();
        if (QLearning.instance.Done)
        {
            Activity = "Escaped";
            Repeat("jump");
        }
        else if (player.get_break_time() > 0)
        {
            Activity = "Cracking the chest";
            stoodStill = 0;
            Repeat("crack");
        }
        else if (player.get_looting_time() > 0)
        {
            Activity = "Grabbing the loot";
            stoodStill = 0;
            Repeat("grab");
        }
        else if (speed > WalkingSpeed)
        {
            Activity = Destination();
            Play("run");
            route.Show(transform.position, Grid.instance.final_path ?? new List<Node>());
        }
        else
        {
            Play("idle");
            if (stoodStill > PauseBeforeStanding)
                Activity = "Standing still";
        }
    }

    string Destination()
    {
        switch (QLearning.instance.CurrentAction)
        {
            case QLearning.GO_TO_TARGET: return "Heading for a chest";
            case QLearning.GO_TO_EXIT: return player.get_player_gold_weight() > 0 ? "Taking loot to the van" : "Heading for the van";
            case QLearning.FLEE: return "Running for the exit";
            default: return Activity;
        }
    }

    void Play(string state)
    {
        if (currentClip == state)
            return;
        currentClip = state;
        animator.CrossFadeInFixedTime(state, 0.12f, 0, 0);
    }

    // For clips that don't loop by themselves
    void Repeat(string state)
    {
        bool finished = currentClip == state && !animator.IsInTransition(0) && animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1;
        if (finished)
            animator.Play(state, 0, 0);
        else
            Play(state);
    }

    void KickUpDust()
    {
        sinceStep += Time.deltaTime;
        if (speed < DustySpeed || sinceStep < TimeBetweenSteps)
            return;
        sinceStep = 0;
        dust.transform.position = transform.position;
        dust.Emit(2);
    }
}
