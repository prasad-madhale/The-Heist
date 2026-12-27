using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

// The learned value of every move in every situation (the Q table)
public class ActionValues
{
    const int Situations = 512;
    const int Moves = 6;

    readonly double[,] values = new double[Situations, Moves];

    public double this[Situation situation, int move]
    {
        get => values[(int)situation, move];
        set => values[(int)situation, move] = value;
    }

    public int BestMove(Situation situation, IReadOnlyList<int> possibleMoves)
    {
        int best = possibleMoves[0];
        foreach (int move in possibleMoves)
            if (this[situation, move] > this[situation, best])
                best = move;
        return best;
    }

    // One value per line: all moves of the first situation, then those of the second, and so on
    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllLines(path, values.Cast<double>().Select(value => value.ToString(CultureInfo.InvariantCulture)));
    }

    public static ActionValues Load(string path)
    {
        ActionValues loaded = new ActionValues();
        string[] lines = File.ReadAllLines(path);
        for (int line = 0; line < lines.Length; line++)
            loaded.values[line / Moves, line % Moves] = double.Parse(lines[line], CultureInfo.InvariantCulture);
        return loaded;
    }
}
