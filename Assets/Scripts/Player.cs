using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

public class Player : MonoBehaviour {
	
    public static Player instance;
	public const string AGENT_TYPE_KEY = "agent_type"; // the saved choice from the menu
	public const float REACH = 1; // how close the thief must be to use a chest or the exit
	const float RUNNING_SPEED = 4;
	const float EXIT_MARGIN = 1.5f; // seconds to spare for reaching the exit
	const float RISKY_TIME_LEFT = 0.2f; // share of the time limit
	const int SAFE_PERCENT_FULL = 65;

	public int CAPACITY = 21;
	public int agent_type;

	public bool flee = false;

	public int gold_value = 10;
	private int gold_weight = 10;
	private int gold_weight_at_exit;

	private float time_to_exit;
	private float loot_time;
	private float break_time;

	private Vector3 exit_target;
    private NavMeshAgent agent;
	private Animator anim;
	private GameObject current_treasure;

	private Loot current_loot;
	private List<Loot> player_loot;
    public Image lootBar;



    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
		anim = GetComponent<Animator> ();
        instance = this;
        // Has to be in Awake: QLearning.Start picks the model file from agent_type, and Unity
        // does not guarantee which Start runs first.
        agent_type = TrainingSession.Current != null
            ? TrainingSession.Current.AgentType
            : PlayerPrefs.GetInt(AGENT_TYPE_KEY, QLearning.TACTICAL_AGENT);
    }
		
    void Start() 
	{
        exit_target = GameObject.FindGameObjectWithTag("Exit").transform.position;
        this.player_loot = new List<Loot>();
        player_reset();
    }

    void Update()
    {
		update_time_to_exit();
		update_flee_flag();
		update_player_motion();
        LootUI();
    }

	public void player_reset()
	{
		flee = false;
		gold_weight = 0;
		gold_value = 0;
		gold_weight_at_exit = 0;

		player_loot.Clear();

		time_to_exit = 0;
		break_time = 0;
		loot_time = 0;

		current_treasure = null;
		current_loot = null;

		agent.velocity = Vector3.zero;
		agent.transform.Rotate(new Vector3(0,0,0));
        resume_player_motion();
	}

	private void update_time_to_exit()
	{
		float speed = agent.speed;
		if(speed > 0) 
		{
			time_to_exit = Vector3.Distance(agent.transform.position, exit_target)/speed;
			time_to_exit += EXIT_MARGIN;
		} 
		else 
		{
			time_to_exit = 0;
		}
	}

	private void update_flee_flag() 
	{
		if (time_to_exit >= Timer.instance.timelimit) 
		{
			flee = true;
		}
	}

	private void update_player_motion() 
	{
		if (break_time > 0) {
            if(break_time <= Time.deltaTime)
            {
 
                QLearning.instance.busy = false;
                resume_player_motion();
            }
            else
            {
                stop_player_motion();
            }
            break_time -= Time.deltaTime;
		}

		else if (loot_time > 0) 
		{
            if (loot_time <= Time.deltaTime)
            {                
                if (current_loot != null)
                {
                    add_loot(current_loot);
                    destroyCoin();
                }
                resume_player_motion();
            }
            else
            {
                stop_player_motion();
            }
            loot_time -= Time.deltaTime;
        }

	}

	public void stop_player_motion()
	{
		anim.SetInteger("moving", 0);	
		agent.velocity = Vector3.zero;
		agent.speed = 0;
	}

	public void resume_player_motion()
	{
		anim.SetInteger("moving", 1);
		loot_time = 0;
		agent.speed = RUNNING_SPEED;
	}

	public void flee_player() {
		resume_player_motion ();
	}

	public void set_loot_time(float timelimit) 
	{
		loot_time = timelimit;
	}

	public void set_break_time(float timelimit) 
	{
		break_time = timelimit;
	}
		
	public int get_player_gold_weight()
	{
		return gold_weight; 
	}

	public int get_player_gold_value()
	{
		return gold_value; 
	}

	public float get_time_to_exit()
	{
		return time_to_exit; 
	}

	public float get_looting_time()
	{
		return loot_time;
	}

	public float get_break_time()
	{
		return break_time;
	}

	public int get_gold_weight_at_exit()
	{
		return gold_weight_at_exit;
	}

    public void drop_treasure_at_exit()
    {
		if (Vector3.Distance (transform.position, exit_target) <= REACH) {
			gold_weight_at_exit += gold_weight;
			gold_weight = 0;
			player_loot.Clear ();
		}
		QLearning.instance.busy = false;
   }
		
	public bool is_accepting_loot(int loot_weight)
	{
		if((gold_weight + loot_weight) <= CAPACITY) 
		{
			return true;
		}
		return false;
	}

	public bool is_full()
	{
		if(gold_weight >= CAPACITY) 
		{
			return true;
		}
		return false;
	}

	
	public int percent_full()
	{
		return ((gold_weight * 100) / CAPACITY);
	}

	public void set_current_treasure(GameObject treasure) 
	{
		current_treasure = treasure;
	}

	private void destroyCoin()
	{
		if (current_treasure != null) {
			GameObject coin = current_treasure.transform.GetChild (0).gameObject;
			Destroy (coin);
		}
		current_treasure = null;
		current_loot = null;
        QLearning.instance.busy = false;
    }

	public void add_loot(Loot treasure_loot)
	{
		if (Vector3.Distance (transform.position, current_treasure.transform.position) <= REACH) 
		{
			gold_weight += treasure_loot.loot_weight;
			gold_value += treasure_loot.loot_value;
			player_loot.Add (treasure_loot);
		}
	}

	public bool pick_new_loot()
	{
		if (current_treasure != null) {
			Loot treasure_loot = current_treasure.GetComponent<Treasure>().get_treasure_loot(); 
			if (is_accepting_loot (treasure_loot.loot_weight)) { 
				if ((current_treasure != null) && (Vector3.Distance(transform.position, current_treasure.transform.position) <= REACH)) {
					current_loot = treasure_loot;
					return true;
				}
			}
		}
		return false;
	}
		
	public bool exchange_loot() 
	{
        // Pickup the item if we have space
		Loot it_loot = new Loot();
		bool found_exchange = false; 

        if (current_treasure != null)
        {
            Loot treasure_loot = current_treasure.GetComponent<Treasure>().get_treasure_loot();

			if (is_accepting_loot (treasure_loot.loot_weight)) { 
				if ((current_treasure != null) && (Vector3.Distance(transform.position, current_treasure.transform.position) <= REACH)) {
					current_loot = treasure_loot;
					return true;
				}
			}

			foreach (Loot lu in player_loot)
            {
                if (lu.loot_worth < treasure_loot.loot_worth)
                {
                    if ((gold_weight + treasure_loot.loot_weight - lu.loot_weight) <= CAPACITY)
                    {
                        found_exchange = true;
                        if ((it_loot.loot_value == 0) || (it_loot.CompareTo(lu) == 1))
                        {
                            it_loot = lu;
                        }
                    }
                }
            }
            if (found_exchange)
            {
                if (current_treasure != null && Vector3.Distance(transform.position, current_treasure.transform.position) <= REACH) {
					current_loot = treasure_loot;
					player_loot.Remove (it_loot);
					gold_weight -= it_loot.loot_weight;
					gold_value -= it_loot.loot_value;
					return true;
				}
            }
        }
		
		return false;
	}


    public GameObject get_current_treasure()
    {
        return current_treasure;
    }

    public void remove_current_treasure()
    {
        current_treasure = null;
    }



    public Situation get_situation()
    {
        Situation situation = Situation.None;
        if (wants_to_unload())
            situation |= Situation.BagFull;
        if (is_exit_closer_than_chest())
            situation |= Situation.ExitIsCloser;
        if (next_chest_takes_too_long())
            situation |= Situation.ChestTakesTooLong;
        if (flee)
            situation |= Situation.MustFlee;
        if (is_next_chest_guarded())
            situation |= Situation.ChestIsGuarded;
        if (is_at_open_chest())
            situation |= Situation.AtOpenChest;
        if (is_at_exit_with_loot())
            situation |= Situation.AtExitWithLoot;
        if (is_time_running_out())
            situation |= Situation.TimeIsRunningOut;
        if (visited_all_chests())
            situation |= Situation.AllChestsVisited;
        return situation;
    }

    // Only moves that get something done. Doing nothing would look cheap to a learning agent, and
    // it could end up waiting for the time to run out.
    public List<int> get_possible_moves()
    {
        List<int> moves = new List<int>();
        if (Astar.instance.target != null)
            moves.Add(QLearning.GO_TO_TARGET);
        if (distance_to(exit_target) > REACH)
            moves.Add(QLearning.GO_TO_EXIT);
        if (is_at_open_chest())
            moves.Add(QLearning.PICK_UP_ITEM);
        if (is_at_exit_with_loot())
            moves.Add(QLearning.DROP_TREASURE);
        if (Astar.instance.target != null)
            moves.Add(QLearning.SKIP_TARGET);
        moves.Add(QLearning.FLEE);
        return moves;
    }

    // the Safe agent doesn't like to carry much
    bool wants_to_unload()
    {
        return agent_type == QLearning.SARSA_AGENT ? percent_full() >= SAFE_PERCENT_FULL : is_full();
    }

    bool is_exit_closer_than_chest()
    {
        Transform chest = Astar.instance.target;
        return chest == null || distance_to(exit_target) <= distance_to(chest.position);
    }

    bool next_chest_takes_too_long()
    {
        Transform chest = Astar.instance.target;
        if (chest == null)
            return true;
        Treasure treasure = chest.GetComponent<Treasure>();
        float walk = Astar.instance.walking_distance(transform.position, chest.position)
            + Astar.instance.walking_distance(chest.position, exit_target);
        float needed = walk / RUNNING_SPEED + treasure.breaking_time + treasure.looting_time;
        return needed + EXIT_MARGIN >= Timer.instance.timelimit;
    }

    bool is_next_chest_guarded()
    {
        Transform chest = Astar.instance.target;
        return chest != null && chest.GetComponent<Treasure>().secured;
    }

    bool is_at_open_chest()
    {
        return current_treasure != null
            && distance_to(current_treasure.transform.position) <= REACH
            && current_treasure.GetComponent<Treasure>().has_gold();
    }

    bool is_at_exit_with_loot()
    {
        return distance_to(exit_target) <= REACH && gold_weight > 0;
    }

    bool is_time_running_out()
    {
        return Timer.instance.timelimit <= Timer.instance.resetTimer * RISKY_TIME_LEFT;
    }

    public bool visited_all_chests()
    {
        return Astar.instance.trgts.Count == 0 && current_treasure == null;
    }

    float distance_to(Vector3 place)
    {
        return Vector3.Distance(transform.position, place);
    }

    // looting circle
    public void LootUI()
    {
        if (current_treasure != null)
        {
            if (break_time <= Time.deltaTime)
            {
                lootBar.fillAmount = 0;
            }
            else
            {
                lootBar.fillAmount = (2 - break_time) / 2;
            }
        }
    }
}

