using System;
using System.Collections.Generic;

// Learns from the moves it really made: each value moves towards the reward of that move plus the
// discounted value of the situation it led to. The two algorithms differ only in that last value.
public abstract class Learner : Policy
{
    readonly LearningSettings settings;
    readonly IReward reward;
    readonly Random random;
    double exploration;

    // the move that is still waiting for its result
    bool hasLastMove;
    Situation lastSituation;
    int lastMove;
    double lastReward;

    public ActionValues Values { get; } = new ActionValues();

    protected Learner(LearningSettings settings, IReward reward, Random random)
    {
        this.settings = settings;
        this.reward = reward;
        this.random = random;
        exploration = settings.FirstExploration;
    }

    protected abstract double ValueOfNext(Situation next, IReadOnlyList<int> possibleMoves, int nextMove);

    public override int Choose(Situation now, IReadOnlyList<int> possibleMoves)
    {
        int move = random.NextDouble() < exploration
            ? possibleMoves[random.Next(possibleMoves.Count)]
            : Values.BestMove(now, possibleMoves);
        LearnLastMove(settings.Discount * ValueOfNext(now, possibleMoves, move));
        hasLastMove = true;
        lastSituation = now;
        lastMove = move;
        return move;
    }

    public override void See(MoveOutcome outcome)
    {
        lastReward = reward.Of(lastSituation, lastMove, outcome);
    }

    public override void EndGame()
    {
        LearnLastMove(0);
        hasLastMove = false;
        exploration = Math.Max(settings.LeastExploration, exploration * settings.ExplorationDecay);
    }

    void LearnLastMove(double futureValue)
    {
        if (!hasLastMove)
            return;
        double surprise = lastReward + futureValue - Values[lastSituation, lastMove];
        Values[lastSituation, lastMove] += settings.LearningRate * surprise;
    }
}

// Assumes the best move comes next, whatever the thief does then
public class QLearner : Learner
{
    public QLearner(LearningSettings settings, IReward reward, Random random) : base(settings, reward, random) { }

    protected override double ValueOfNext(Situation next, IReadOnlyList<int> possibleMoves, int nextMove)
    {
        return Values[next, Values.BestMove(next, possibleMoves)];
    }
}

// Counts on the move the thief really makes next, including its random ones
public class SarsaLearner : Learner
{
    public SarsaLearner(LearningSettings settings, IReward reward, Random random) : base(settings, reward, random) { }

    protected override double ValueOfNext(Situation next, IReadOnlyList<int> possibleMoves, int nextMove)
    {
        return Values[next, nextMove];
    }
}
