using UnityEngine;
using UnityEngine.AI;

// Carries out the moves of the thief. What to do next is up to its Policy.
public class QLearning : MonoBehaviour {

    // ACTIONS:
    public const int GO_TO_TARGET = 0;
    public const int GO_TO_EXIT = 1;
    public const int PICK_UP_ITEM = 2;
    public const int DROP_TREASURE = 3;
    public const int SKIP_TARGET = 4;
    public const int FLEE = 5;

    public const int SARSA_AGENT = 4;
    public const int NAIVE_AGENT = 3;
    public const int SMART_AGENT = 2;
    public const int TACTICAL_AGENT = 1;

    public static QLearning instance;

    public bool Done; // escaped
    public bool busy;
    public int CurrentAction { get { return action; } }

    Transform target;
    NavMeshAgent agent;
    Policy policy;
    int action;
    int seen_gold;
    int seen_camera_hits;

    void Awake()
    {
        instance = this;
        agent = GetComponent<NavMeshAgent>();
    }

    void Start()
    {
        policy = TrainingSession.Current != null
            ? TrainingSession.Current.CurrentPolicy
            : PolicyOf(Player.instance.agent_type);
    }

    static Policy PolicyOf(int agent_type)
    {
        if (agent_type == TACTICAL_AGENT)
            return new DecisionTree();
        return new TrainedPolicy(ActionValues.Load(GameFiles.Model(Recipe.Of(agent_type))));
    }

    void Update()
    {
        if (Done || is_caught())
        {
            end_game();
            return;
        }

        if (Player.instance.visited_all_chests())
            Player.instance.flee = true;

        if (!busy)
        {
            action = next_action();
            busy = true;
            Tasks(action);
        }

        if (action == GO_TO_TARGET || action == GO_TO_EXIT || action == FLEE)
            Tasks(action);
    }

    int next_action()
    {
        target = Astar.instance.targetSelector();
        policy.See(outcome_of_last_action());
        return policy.Choose(Player.instance.get_situation(), Player.instance.get_possible_moves());
    }

    MoveOutcome outcome_of_last_action()
    {
        int gold = Player.instance.get_player_gold_value();
        int camera_hits = Timer.instance.penalties;
        MoveOutcome outcome = new MoveOutcome(gold - seen_gold, camera_hits - seen_camera_hits, is_caught());
        seen_gold = gold;
        seen_camera_hits = camera_hits;
        return outcome;
    }

    bool is_caught()
    {
        return !Done && Timer.instance.timelimit <= 0;
    }

    void end_game()
    {
        enabled = false;
        if (TrainingSession.Current != null)
            end_training_game();
    }

    void end_training_game()
    {
        policy.See(outcome_of_last_action());
        policy.EndGame();
        TrainingSession.Current.EndGame(new GameResult(Player.instance.get_player_gold_value(), Done,
            Timer.instance.timelimit, Timer.instance.penalties));
    }

    void Tasks(int selected_action)
    {
        // go to selected target and collect gold
        if (selected_action == GO_TO_TARGET)
        {
            if (target != null)
            {
                Player.instance.set_current_treasure(target.gameObject);
                Grid.instance.final_path = Astar.instance.pathfinder(agent.transform.position, target.position);
                move.instance.autoMove(Grid.instance.final_path);
            }
            else
            {
                Player.instance.flee = true;
                busy = false;
            }
        }

        // go to exit
        if (selected_action == GO_TO_EXIT)
        {
            target = Astar.instance.exit.transform;
            Grid.instance.final_path = Astar.instance.pathfinder(agent.transform.position, target.position);
            move.instance.autoMove(Grid.instance.final_path);

            if (Vector3.Distance(agent.transform.position, target.position) <= Player.REACH)
            {
                busy = false; 
            }
        }

        // pick items with smart exchange behavior
        if (selected_action == PICK_UP_ITEM)
        {
			if(Player.instance.agent_type == NAIVE_AGENT) {
				Astar.instance.pick_up_loot(); 
			} else {
				Astar.instance.exchange_loot();
			}
        }

        // drops treasure
        if(selected_action == DROP_TREASURE)
        {
            Player.instance.drop_treasure_at_exit();
        }

        // skip target
        if (selected_action == SKIP_TARGET)
        {
            Astar.instance.skip_target();
        }

        if(selected_action == FLEE)
        {
            target = Astar.instance.exit.transform;
            Grid.instance.final_path = Astar.instance.pathfinder(agent.transform.position, target.position);
            move.instance.autoMove(Grid.instance.final_path);

            if (Vector3.Distance(agent.transform.position, target.position) <= Player.REACH)
            { 
                Player.instance.drop_treasure_at_exit();
                Done = true; 
            }
        }
    }
}
