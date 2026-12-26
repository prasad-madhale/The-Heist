using System.Collections.Generic;

// Decides what the thief does next. Moves are the action numbers in QLearning.
public abstract class Policy
{
    public abstract int Choose(Situation now, IReadOnlyList<int> possibleMoves);

    // Only a policy that is still learning cares how its moves turned out.
    public virtual void See(MoveOutcome outcome) { }
    public virtual void EndGame() { }
}

public class DecisionTree : Policy
{
    public override int Choose(Situation now, IReadOnlyList<int> possibleMoves)
    {
        if (now.HasFlag(Situation.MustFlee) || now.HasFlag(Situation.AllChestsVisited))
            return QLearning.FLEE;
        if (now.HasFlag(Situation.AtExitWithLoot))
            return QLearning.DROP_TREASURE;
        if (now.HasFlag(Situation.BagFull))
            return QLearning.GO_TO_EXIT;
        if (now.HasFlag(Situation.AtOpenChest))
            return QLearning.PICK_UP_ITEM;
        if (now.HasFlag(Situation.ChestIsGuarded))
            return QLearning.SKIP_TARGET;
        return QLearning.GO_TO_TARGET;
    }
}

public class TrainedPolicy : Policy
{
    readonly ActionValues values;

    public TrainedPolicy(ActionValues values)
    {
        this.values = values;
    }

    public override int Choose(Situation now, IReadOnlyList<int> possibleMoves)
    {
        return values.BestMove(now, possibleMoves);
    }
}
