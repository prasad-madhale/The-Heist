using System.IO;
using NUnit.Framework;
using Random = System.Random;

public class LearningTests
{
    const int GoodMove = 0;
    const int BadMove = 1;
    const double Prize = 10;
    const double Discount = 0.5;

    static readonly int[] PossibleMoves = { GoodMove, BadMove };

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
            learner.Choose(Start, PossibleMoves);
            learner.See(new MoveOutcome());
            learner.Choose(Goal, PossibleMoves);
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
        double averagePay = 0; // good and bad moves cancel out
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
    public void TrainedThiefNeverPicksAnImpossibleMove()
    {
        ActionValues values = new ActionValues();
        values[Situation.MustFlee, QLearning.DROP_TREASURE] = Prize;
        int move = new TrainedPolicy(values).Choose(Situation.MustFlee, new[] { QLearning.FLEE });
        Assert.AreEqual(QLearning.FLEE, move);
    }

    [Test]
    public void HintRewardPaysForPickingUpLoot()
    {
        double hint = new HintReward().Of(Situation.AtOpenChest, QLearning.PICK_UP_ITEM, new MoveOutcome());
        Assert.Greater(hint, 0);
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
