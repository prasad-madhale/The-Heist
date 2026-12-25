// Scores a move. This is all that a learning agent knows about being a good thief.
public interface IReward
{
    double Of(Situation situation, int move, MoveOutcome outcome);
}

// Pays for results and leaves it to the agent to find out which moves lead to them
public class ResultReward : IReward
{
    const double GoldPerPoint = 10;
    const double Caught = -20;
    const double Move = -0.1; // so that pointless moves are never free

    readonly double cameraHit;

    public ResultReward(double cameraHit)
    {
        this.cameraHit = cameraHit;
    }

    public double Of(Situation situation, int move, MoveOutcome outcome)
    {
        return Move
            + outcome.GoldGained / GoldPerPoint
            + outcome.CameraHits * cameraHit
            + (outcome.Caught ? Caught : 0);
    }
}

// Pays at once for the move a teacher would make, for an agent that doesn't look ahead
public class HintReward : IReward
{
    public double Of(Situation situation, int move, MoveOutcome outcome)
    {
        if (situation.HasFlag(Situation.MustFlee) || situation.HasFlag(Situation.AllChestsVisited))
            return move == QLearning.FLEE ? 10 : -5;
        if (situation.HasFlag(Situation.AtExitWithLoot))
            return move == QLearning.DROP_TREASURE ? 10 : -5;
        if (situation.HasFlag(Situation.BagFull))
            return move == QLearning.GO_TO_EXIT ? 5 : -5;
        if (situation.HasFlag(Situation.AtOpenChest))
            return move == QLearning.PICK_UP_ITEM ? 10 : -5;
        return 0;
    }
}
