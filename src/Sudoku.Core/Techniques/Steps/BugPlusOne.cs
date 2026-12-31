using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// BUG+1: all unsolved cells have two candidates except one cell with three. If the
/// board would otherwise be a Bivalue Universal Grave (each unplaced digit appears
/// exactly twice in every unit), the candidate that appears three times in each of the
/// trivalue cell's units must be placed in that cell.
/// </summary>
public sealed class BugPlusOne : ITechnique
{
    public static BugPlusOne Instance { get; } = new();

    private BugPlusOne()
    {
    }

    public string Id => "bug-plus-one";

    public string Name => "BUG+1";

    public TechniqueTier Tier => TechniqueTier.Uniqueness;

    public int Rank => 740;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        int trivalueCell = -1;
        var bivalueCells = new List<int>();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (board.IsEmpty(cell))
            {
                int count = board.CandidatesAt(cell).Count;
                if (count == 3)
                {
                    if (trivalueCell >= 0)
                    {
                        return null;
                    }

                    trivalueCell = cell;
                }
                else if (count == 2)
                {
                    bivalueCells.Add(cell);
                }
                else
                {
                    return null;
                }
            }
        }

        if (trivalueCell < 0)
        {
            return null;
        }

        CandidateSet triCandidates = board.CandidatesAt(trivalueCell);
        int forced = 0;
        foreach (int candidate in triCandidates.Digits)
        {
            bool appearsThree = true;
            foreach (House house in Units.Of(trivalueCell))
            {
                int count = UniqueRectangleSupport.CandidateCountInHouse(board, house, candidate);
                if (count != 3)
                {
                    appearsThree = false;
                    break;
                }
            }

            if (!appearsThree)
            {
                continue;
            }

            bool othersAreTwo = true;
            foreach (int other in triCandidates.Digits)
            {
                if (other == candidate)
                {
                    continue;
                }

                foreach (House house in Units.Of(trivalueCell))
                {
                    if (UniqueRectangleSupport.CandidateCountInHouse(board, house, other) != 2)
                    {
                        othersAreTwo = false;
                        break;
                    }
                }

                if (!othersAreTwo)
                {
                    break;
                }
            }

            if (!othersAreTwo)
            {
                continue;
            }

            if (ValidateRemainingBugPattern(board, trivalueCell, candidate, bivalueCells))
            {
                if (forced != 0)
                {
                    return null; // ambiguous, not a clean BUG+1
                }

                forced = candidate;
            }
        }

        if (forced == 0)
        {
            return null;
        }

        string cellName = Board.CellName(trivalueCell);
        int[] triDigits = [.. triCandidates.Digits];
        return new TechniqueResult
        {
            Technique = this,
            Summary = $"BUG+1: {cellName} must be {forced}",
            Explanation =
                $"All unsolved cells except {cellName} have exactly two candidates, and {cellName} has three: {TechniqueText.FormatDigits(triDigits)}. " +
                $"Every candidate except {forced} appears exactly twice in each unit, forming a Bivalue Universal Grave if {cellName} also had only two candidates. " +
                $"The digit {forced} appears three times in the row, column and box of {cellName}; placing it there breaks the deadly pattern. Therefore {cellName} = {forced}.",
            Placements = [new Placement(trivalueCell, forced)],
            HighlightCells = [trivalueCell],
            HighlightCandidates = [new CandidateRef(trivalueCell, forced)],
            FocusCells = [trivalueCell],
            FocusCandidates = [new CandidateRef(trivalueCell, forced)],
        };
    }

    private static bool ValidateRemainingBugPattern(
        Board board,
        int trivalueCell,
        int forced,
        List<int> bivalueCells)
    {
        if (bivalueCells.Count == 0)
        {
            return false;
        }

        foreach (House house in Units.All)
        {
            for (int digit = 1; digit <= 9; digit++)
            {
                bool placed = false;
                foreach (int cell in house.Cells)
                {
                    if (board.ValueAt(cell) == digit)
                    {
                        placed = true;
                        break;
                    }
                }

                if (placed)
                {
                    continue;
                }

                int count = UniqueRectangleSupport.CandidateCountInHouse(board, house, digit);
                bool containsTrivalue = house.Cells.Contains(trivalueCell);
                if (containsTrivalue && digit == forced)
                {
                    if (count != 3)
                    {
                        return false;
                    }
                }
                else if (count != 2)
                {
                    return false;
                }
            }
        }

        return true;
    }
}
