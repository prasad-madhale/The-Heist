using System.IO;
using NUnit.Framework;
using Random = System.Random;

public class LearningTests
{
    const int GoodMove = 0;
    const double Prize = 10;
    const double Discount = 0.5;

    // Two moves a game: any move leads from Start to Goal, where only the good move pays.
    const Situation Start = Situation.None;
    const Situation Goal = Situation.AtOpenChest;

    class GoodMoveReward : IReward
    {
        public double Of(Situation situation, int move, MoveOutcome outcome)
        {
            if (situation == Start)
                return 0;
            return move == GoodMove ? Prize : -Prize;
        }
    }

    static LearningSettings AlwaysExploring => new LearningSettings
    {
        LearningRate = 0.05,
        Discount = Discount,
        FirstExploration = 1,
        LeastExploration = 1,
    };

    static double LearnedValueOfStart(Learner learner)
    {
        for (int game = 0; game < 2000; game++)
        {
            learner.Choose(Start);
            learner.See(new MoveOutcome());
            learner.Choose(Goal);
            learner.See(new MoveOutcome());
            learner.EndGame();
        }
        return learner.Values[Start, GoodMove];
    }

    [Test]
    public void QLearningExpectsTheBestMoveNext()
    {
        double value = LearnedValueOfStart(new QLearner(AlwaysExploring, new GoodMoveReward(), new Random(1)));
        Assert.AreEqual(Discount * Prize, value, 0.1);
    }

    [Test]
    public void SarsaExpectsItsOwnRandomMovesNext()
    {
        double value = LearnedValueOfStart(new SarsaLearner(AlwaysExploring, new GoodMoveReward(), new Random(1)));
        double averagePay = Prize * (1 - 5) / 6; // one good move, five bad ones
        Assert.AreEqual(Discount * averagePay, value, 1.5);
    }

    [Test]
    public void ResultRewardPunishesGettingCaught()
    {
        ResultReward reward = new ResultReward(-2);
        double caught = reward.Of(Start, GoodMove, new MoveOutcome(0, 0, true));
        double free = reward.Of(Start, GoodMove, new MoveOutcome(0, 0, false));
        Assert.Less(caught, free);
    }

    [Test]
    public void UntrainedThiefStillLeavesWhenAllChestsAreVisited()
    {
        Policy policy = new TrainedPolicy(new ActionValues());
        Assert.AreEqual(QLearning.FLEE, policy.Choose(Situation.AllChestsVisited));
    }

    [Test]
    public void SavedValuesAreReadBackUnchanged()
    {
        ActionValues values = new ActionValues();
        values[Situation.AllChestsVisited, QLearning.FLEE] = -1.25;
        string path = Path.GetTempFileName();
        values.Save(path);
        double loaded = ActionValues.Load(path)[Situation.AllChestsVisited, QLearning.FLEE];
        File.Delete(path);
        Assert.AreEqual(-1.25, loaded);
    }
}
