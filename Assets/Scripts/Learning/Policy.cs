// Decides what the thief does next. Moves are the action numbers in QLearning.
public abstract class Policy
{
    public abstract int Choose(Situation now);

    // Only a policy that is still learning cares how its moves turned out.
    public virtual void See(MoveOutcome outcome) { }
    public virtual void EndGame() { }
}

public class DecisionTree : Policy
{
    public override int Choose(Situation now)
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

    public override int Choose(Situation now)
    {
        int move = values.BestMove(now);

        // A model that rarely met this situation in training may still want a chest when all are
        // gone. The thief would then stand still until the time is up.
        bool needsChest = move == QLearning.GO_TO_TARGET || move == QLearning.SKIP_TARGET;
        return needsChest && now.HasFlag(Situation.AllChestsVisited) ? QLearning.FLEE : move;
    }
}
