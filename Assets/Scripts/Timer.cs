using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Timer : MonoBehaviour {

    public static Timer instance;
    public Text timer;
    public float timelimit = 60f;
    public float resetTimer;
    public int penalties;
    float share_left = 1;

    private void Awake()
    {
    }
    // Use this for initialization
    void Start () {
        instance = this;
        resetTimer = timelimit;
        timelimit *= share_left;
    }

    // call this before the level starts
    public void StartLate(float share)
    {
        share_left = share;
    }
	
	// Update is called once per frame
	void Update () {
        if (timelimit > 0)
			timelimit -= Time.deltaTime;
        else
            timer.color = Color.red;
           
        string timertext = timelimit.ToString("f1");
        timer.text = "Timer - " + timertext;
    }

    // being caught by a camera costs time
    public void penalize(float seconds)
    {
        timelimit -= seconds;
        penalties++;
    }
}
