using System;

public class LearningSettings
{
    public double LearningRate = 0.1;
    public double Discount = 0.95; // how much the future counts, 0 for not at all
    public double FirstExploration = 1; // chance of a random move in the first game
    public double ExplorationDecay = 0.98; // per game
    public double LeastExploration = 0.05;
}

// How an agent learns. Its name is also the name of its files in models/ and training_info/.
public class Recipe
{
    const double SmartCameraHit = -2;
    const double SafeCameraHit = -10;

    public readonly string Name;
    public readonly int AgentType; // whose rules the thief plays by
    readonly Func<Random, Learner> createLearner;

    Recipe(string name, int agentType, Func<Random, Learner> createLearner)
    {
        Name = name;
        AgentType = agentType;
        this.createLearner = createLearner;
    }

    public static readonly Recipe Smart = new Recipe("smart", QLearning.SMART_AGENT,
        random => new QLearner(new LearningSettings(), new ResultReward(SmartCameraHit), random));

    public static readonly Recipe Naive = new Recipe("naive", QLearning.NAIVE_AGENT,
        random => new QLearner(new LearningSettings { Discount = 0 }, new HintReward(), random));

    public static readonly Recipe Safe = new Recipe("sarsa", QLearning.SARSA_AGENT,
        random => new SarsaLearner(new LearningSettings(), new ResultReward(SafeCameraHit), random));

    // The Smart agent in every way but the algorithm, to compare SARSA with Q-learning
    public static readonly Recipe SmartWithSarsa = new Recipe("smart_with_sarsa", QLearning.SMART_AGENT,
        random => new SarsaLearner(new LearningSettings(), new ResultReward(SmartCameraHit), random));

    static readonly Recipe[] Agents = { Smart, Naive, Safe };
    static readonly Recipe[] All = { Smart, Naive, Safe, SmartWithSarsa };

    public static Recipe Named(string name)
    {
        return Array.Find(All, recipe => recipe.Name == name) ?? throw new ArgumentException("no recipe " + name);
    }

    public static Recipe Of(int agentType)
    {
        return Array.Find(Agents, recipe => recipe.AgentType == agentType)
            ?? throw new ArgumentException("agent " + agentType + " does not learn");
    }

    public Learner CreateLearner(int seed)
    {
        return createLearner(new Random(seed));
    }
}
