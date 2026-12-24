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

# test: plays every agent on both levels, which takes a few minutes
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$PWD/Logs/tests.xml" -logFile -
```

## The agents

| Agent | Method | Style | Gold, easy (60 s) | Gold, hard (90 s) |
|---|---|---|---|---|
| Tactical | Decision tree | Plans every move, needs no training | 100 | 210 |
| Smart | Q-learning | Swaps its loot for better loot when the bag is full | 70 | 180, out of time |
| Naive | Q-learning | Only cares about the next reward, never swaps | 65 | 180, out of time |
| Safe | SARSA | Skips guarded chests, returns to the van at 65% full | 100 | 180 |

The learning agents were trained on the easy level only, so the hard level shows how well that carries over. A chest in view of a camera costs time: every hit takes seconds off the clock.

The four agents on the easy level, sped up:

| Tactical | Smart |
|---|---|
| ![Tactical agent on the easy level](GIFS/EasyTactical.gif) | ![Smart agent on the easy level](GIFS/EasySmart.gif) |
| **Naive** | **Safe** |
| ![Naive agent on the easy level](GIFS/EasyNaive.gif) | ![Safe agent on the easy level](GIFS/EasySafe.gif) |

## How it works

At each decision the agent turns the game into one of 512 states (nine yes/no questions) and picks one of six moves.

- **State:** Is the bag full? Is the exit closer than the target? Is there too little time for the target? Is it time to flee? Is the target guarded? Am I at an open chest? Am I at the exit with loot? Is 80% of the time gone? Are all chests visited?
- **Moves:** go to target, go to exit, pick up treasure, drop treasure at the exit, skip target, flee.

Learned values are stored as plain text in `models/`, one line per state and move.

| Path | Contents |
|---|---|
| `Assets/Scripts/QLearning.cs` | Learning, rewards and the decision tree |
| `Assets/Scripts/Astar.cs`, `Grid.cs` | Pathfinding and choosing the next target |
| `Assets/Scripts/Player.cs` | The bag, the state and looting |
| `Assets/Scripts/Look/`, `Assets/Look/` | Lighting, effects, menu and display, added when a scene starts |
| `Assets/Editor/` | Mac build and playthrough tests |

The editor's Scene view shows the plain level the agents navigate; the finished look appears when you press Play.

## Train an agent

1. Open `Assets/Scenes/EasyLevel.unity` and select the **agent** object.
2. In the Inspector, set **Agent_type** to 2 (Smart), 3 (Naive) or 4 (Safe) and tick **Training**.
3. Press **Play**. The game runs at 10x speed and restarts by itself. 15 to 25 rounds are usually enough for Smart and Naive, and many more can make them worse. The included Safe agent had 60.
4. Stop, then untick **Training** before you play or save the scene.

Training overwrites that agent's files in `models/` and `training_info/` (the log of each round), so commit or copy the old ones first.

## License

[MIT](LICENSE)
