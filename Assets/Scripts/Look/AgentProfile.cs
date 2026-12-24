using UnityEngine;

// How each of QLearning's agent types is presented to the player
public class AgentProfile
{
    public readonly int Type;
    public readonly string Name;
    public readonly string Method;
    public readonly string Description;
    public readonly Color Color;

    AgentProfile(int type, string name, string method, Color color, string description)
    {
        Type = type;
        Name = name;
        Method = method;
        Color = color;
        Description = description;
    }

    public static readonly AgentProfile[] All =
    {
        new AgentProfile(QLearning.TACTICAL_AGENT, "Tactical", "DECISION TREE", LookAssets.Cyan,
            "Works out every move with a decision tree. Handles both levels without any training."),
        new AgentProfile(QLearning.SMART_AGENT, "Smart", "Q-LEARNING", new Color(0.72f, 0.5f, 1f),
            "The cunning one. Swaps what it carries for better loot when the bag is full."),
        new AgentProfile(QLearning.NAIVE_AGENT, "Naive", "Q-LEARNING", new Color(1f, 0.55f, 0.35f),
            "Short-sighted. Grabs whatever pays off right now and rarely thinks ahead."),
        new AgentProfile(QLearning.SARSA_AGENT, "Safe", "SARSA", LookAssets.Green,
            "Avoids being spotted, and heads for the van before the bag gets too heavy."),
    };

    // A level opened directly in the editor may have no saved choice; it then plays as Tactical
    public static AgentProfile Of(Player player)
    {
        foreach (AgentProfile profile in All)
            if (profile.Type == player.agent_type)
                return profile;
        return All[0];
    }
}
