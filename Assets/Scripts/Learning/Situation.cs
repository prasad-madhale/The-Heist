using System;

// What the thief knows when it decides on a move: nine yes/no questions, so 512 combinations.
// The values are the row numbers in models/*.txt, so changing one means training again.
[Flags]
public enum Situation
{
    None = 0,
    BagFull = 1,
    ExitIsCloser = 2, // closer than the next chest
    ChestTakesTooLong = 4, // no time to rob the next chest and still reach the exit
    MustFlee = 8,
    ChestIsGuarded = 16,
    AtOpenChest = 32,
    AtExitWithLoot = 64,
    TimeIsRunningOut = 128,
    AllChestsVisited = 256,
}
