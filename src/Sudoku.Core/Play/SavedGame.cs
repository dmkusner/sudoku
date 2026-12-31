using System.Text.Json.Serialization;
using Sudoku.Core.Model;

namespace Sudoku.Core.Play;

/// <summary>A saved game in the player's list: the original clues, metadata, and full state.</summary>
public sealed record SavedGame(
    string Id,
    DateTimeOffset SavedAtUtc,
    GameMetadata? Metadata,
    string Puzzle,
    GameState State)
{
    /// <summary>Number of clue digits in the saved puzzle.</summary>
    [JsonIgnore]
    public int ClueCount
    {
        get
        {
            int count = 0;
            for (int cell = 0; cell < Board.CellCount; cell++)
            {
                if (State.Givens[cell] && State.Values[cell] != 0)
                {
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>True when every cell has a value (it may or may not be a correct completion).</summary>
    [JsonIgnore]
    public bool IsComplete
    {
        get
        {
            foreach (int value in State.Values)
            {
                if (value == 0)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
