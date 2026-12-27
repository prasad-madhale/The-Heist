# The Heist

Four AI thieves, two levels, not much time. Each agent plans its own robbery: crack the chests, dodge the cameras, and get the gold to the van before the clock runs out. Two of them learned to steal with Q-learning, one with SARSA, and one follows a decision tree. All of them find their way with A*.

Inspired by the game *Stolen in 60 Seconds*, built with Unity.

![The Tactical agent robbing the hard level and escaping with 210 gold](GIFS/HardTactical.gif)

## Quick start

1. Install [Unity Hub](https://unity.com/download).
2. Get the code:

   ```bash
   git clone https://github.com/prasad-madhale/The-Heist.git
   ```

3. In Unity Hub choose **Add > Add project from disk** and pick the `The-Heist` folder. If you don't have **Unity 6000.7.1f1** (6.7 LTS) yet, Hub offers to install it.
4. Open the project. The first time takes a few minutes while Unity imports everything.
5. Open `Assets/Scenes/ChooseLevel.unity` and press **Play**.

Pick a level, then an agent, and watch it work. **Esc** returns to the menu.

![The menu, with two levels and four agents to choose from](GIFS/Menu.gif)

## Build and test

| Task | In Unity |
|---|---|
| Build the Mac app | **Heist > Build Mac App**, written to `Builds/The Heist.app` |
| Run the tests | **Window > General > Test Runner > EditMode > Run All** |

From a terminal, with the project closed in Unity:

```bash
UNITY=/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents/MacOS/Unity

# build
"$UNITY" -batchmode -quit -projectPath "$PWD" -executeMethod HeistBuild.BuildMac -logFile -

# test: checks the learning and plays every agent on both levels, about a minute
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$PWD/Logs/tests.xml" -logFile -
```

## The agents

| Agent | Method | Style | Gold, easy (60 s) | Gold, hard (90 s) |
|---|---|---|---|---|
| Tactical | Decision tree | Plans every move, needs no training | 100 | 210 |
| Smart | Q-learning | Plans ahead, can swap its loot for better loot that doesn't fit | 100 | 210 |
| Naive | Q-learning | Only cares about the next reward, never swaps | 50 | 60 |
| Safe | SARSA | Hates cameras, returns to the van at 65% full | 100 | 210 |

All four escape in time on both levels. Naive brings home the least because it can't see trouble coming. Longer training made it worse on the hard level: it learned to grab 210 gold but not to leave in time. Getting close to a camera costs 5 seconds, once per camera.

The four agents on the easy level, sped up. The Smart, Naive and Safe clips were recorded before their latest training, so they may not match the table.

| Tactical | Smart |
|---|---|
| ![Tactical agent on the easy level](GIFS/EasyTactical.gif) | ![Smart agent on the easy level](GIFS/EasySmart.gif) |
| **Naive** | **Safe** |
| ![Naive agent on the easy level](GIFS/EasyNaive.gif) | ![Safe agent on the easy level](GIFS/EasySafe.gif) |

## How it works

At each decision the agent turns the game into one of 512 states (nine yes/no questions) and picks one of six moves.

- **State:** Is the bag full? Is the exit closer than the target? Is there too little time to rob the target and still get out? Is it time to flee? Is the target guarded? Am I at an open chest? Am I at the exit with loot? Is 80% of the time gone? Are all chests visited?
- **Moves:** go to target, go to exit, pick up treasure, drop treasure at the exit, skip target, flee. Only the ones that are possible right now are offered.
- **Rewards:** Smart and Safe are only paid for results: +1 for every 10 gold, -20 for not getting out in time, -0.1 for every move, and a penalty for each camera (-2 for Smart, -10 for Safe). They work out for themselves which moves lead there. Naive doesn't look ahead, so a teacher rewards it for each sensible move instead.

Learned values are stored as plain text in `models/`, one line per state and move.

| Path | Contents |
|---|---|
| `Assets/Scripts/Learning/` | Q-learning, SARSA, rewards, the decision tree and training |
| `Assets/Scripts/QLearning.cs` | Carrying out the chosen moves |
| `Assets/Scripts/Astar.cs`, `Grid.cs` | Pathfinding and choosing the next target |
| `Assets/Scripts/Player.cs` | The bag, the state and looting |
| `Assets/Scripts/Look/`, `Assets/Look/` | Lighting, effects, menu and display, added when a scene starts |
| `Assets/Editor/` | Mac build, training menu and tests |

The editor's Scene view shows the plain level the agents navigate; the finished look appears when you press Play.

### Q-learning or SARSA?

Q-learning assumes it will always play its best move next. SARSA counts on what it really does next, random experiments included. To compare only that difference, both learned with the Smart agent's rewards and rules, eight times each, with different luck:

![Learning curves of Q-learning and SARSA on both levels](GIFS/LearningCurves.svg)

Q-learning did better here. From game 100 on, it escaped in all 128 tests and took home 149 gold on average. SARSA escaped in 115 of 128 and took home 133. On the easy level SARSA found the best robbery more often (4 of 8 runs, against 1 of 8), but on the hard level it learned more slowly and slipped back more often, probably because it learns from its own random experiments too. Eight runs on two levels is a small sample, so don't read it as a general rule. The results of every test are in `training_info/`.

## Train an agent

Choose **Heist > Train > Smart**, **Naive** or **Safe**. The agent starts from nothing and plays 240 games as fast as your computer allows, switching between the two levels. Play mode stops when it is done.

Results depend on luck, so each included agent is the best of several runs. To do the same from a terminal, with the project closed in Unity:

```bash
# smart, naive, sarsa (the Safe agent) or smart_with_sarsa (for the comparison), five runs
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod HeistTraining.TrainFromCommandLine -recipe smart -runs 5 -logFile -
```

Training overwrites that agent's files in `models/` and `training_info/` (its test results along the way), so commit or copy the old ones first. How each agent learns is set in `Assets/Scripts/Learning/Recipe.cs`. The tests expect the scores of the included models, so update `AgentPlaythroughTests.cs` after training.

## License

[MIT](LICENSE)
