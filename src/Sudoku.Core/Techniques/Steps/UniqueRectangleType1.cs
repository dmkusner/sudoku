using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Unique Rectangle Type 1: three corners of a two-box rectangle are restricted to the
/// same pair {a,b}, while the fourth corner has extra candidate(s). To avoid a deadly
/// rectangle, a and b cannot occur in the fourth corner.
/// </summary>
public sealed class UniqueRectangleType1 : ITechnique
{
    public static UniqueRectangleType1 Instance { get; } = new();

    private UniqueRectangleType1()
    {
    }

    public string Id => "unique-rectangle-type-1";

    public string Name => "Unique Rectangle Type 1";

    public TechniqueTier Tier => TechniqueTier.Uniqueness;

    public int Rank => 700;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        foreach (UniqueRectangleSupport.Rectangle rectangle in UniqueRectangleSupport.Enumerate())
        {
            int[] cells = rectangle.Cells;
            if (cells.Any(cell => !board.IsEmpty(cell)))
            {
                continue;
            }

            foreach ((int first, int second) in UniqueRectangleSupport.DigitPairs())
            {
                CandidateSet pair = CandidateSet.Of(first, second);
                int guardianCell = -1;
                int pairCount = 0;
                foreach (int cell in cells)
                {
                    CandidateSet candidates = board.CandidatesAt(cell);
                    if (candidates == pair)
                    {
                        pairCount++;
                    }
                    else if (candidates.Contains(first) && candidates.Contains(second))
                    {
                        guardianCell = cell;
                    }
                }

                if (pairCount != 3 || guardianCell < 0)
                {
                    continue;
                }

                CandidateSet guardianCandidates = board.CandidatesAt(guardianCell);
                if (guardianCandidates.Count <= 2)
                {
                    continue;
                }

                var eliminations = new List<Elimination>
                {
                    new(guardianCell, first),
                    new(guardianCell, second),
                };
                string pairText = TechniqueText.FormatDigits([first, second]);
                string guardianName = Board.CellName(guardianCell);
                string cornerNames = TechniqueText.JoinCells(cells.Where(cell => cell != guardianCell));
                return new TechniqueResult
                {
                    Technique = this,
                    Summary =
                        $"Unique Rectangle Type 1: {pairText} in {cornerNames} and {guardianName}; removes {first} and {second} from {guardianName}",
                    Explanation =
                        $"The cells {TechniqueText.JoinCells(cells)} form a rectangle in two boxes. Three of them ({cornerNames}) contain only {pairText}. " +
                        $"If {guardianName} were {first} or {second}, all four corners would be {pairText}, which could be swapped to give a second solution. " +
                        $"Because the puzzle has a unique solution, {first} and {second} are eliminated from {guardianName}.",
                    Eliminations = eliminations,
                    HighlightCells = [.. cells],
                    HighlightCandidates =
                    [
                        .. cells.SelectMany(cell => board.CandidatesAt(cell).Digits.Select(digit => new CandidateRef(cell, digit))),
                    ],
                    FocusCells = [guardianCell],
                    FocusCandidates =
                    [
                        new CandidateRef(guardianCell, first),
                        new CandidateRef(guardianCell, second),
                    ],
                };
            }
        }

        return null;
    }
}
