using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;


public class GameManager : MonoBehaviour {

    const float TRAINING_SPEED = 10;

    public GameObject astar;
    public Text gameover;
    public Text endGameGoldValue;
    public int target_frame = 1;

void Start()
    {
		// Game over sets this to 0 and it survives scene loads, so every level has to set it again.
		Time.timeScale = Player.instance.training ? TRAINING_SPEED : 1;
    }

    void Update () {

        if(Input.GetKey(KeyCode.Escape))
        {
            SceneManager.LoadScene("ChooseLevel");
        }

        if (Timer.instance.timelimit <= 0)
        {
            if (Player.instance.training)
            {
                QLearning.instance.Done = true;
                endGameGoldValue.text = "Gold Collected : " + Player.instance.get_player_gold_value();
                QLearning.instance.EnvReset();
            }
            else
            {
                endGameGoldValue.text = "Gold Collected : " + Player.instance.get_player_gold_value();
                gameover.text = "GAME OVER!";
                Time.timeScale = 0;
            }
        }
    }
}
