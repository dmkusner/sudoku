using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Basic fish: choose N rows (or N columns) whose candidates for one digit are confined
/// to N columns (or rows). The digit can then be eliminated from the rest of those cover
/// lines. X-Wing, Swordfish and Jellyfish share this implementation.
/// </summary>
public abstract class BasicFishTechnique : ITechnique
{
    private protected BasicFishTechnique()
    {
    }

    public abstract string Id { get; }

    public abstract string Name { get; }

    public TechniqueTier Tier => TechniqueTier.Fish;

    public abstract int Rank { get; }

    protected abstract int Size { get; }

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        for (int digit = 1; digit <= 9; digit++)
        {
            TechniqueResult? rowResult = FindOriented(board, digit, rowsAsBase: true);
            if (rowResult is not null)
            {
                return rowResult;
            }

            TechniqueResult? columnResult = FindOriented(board, digit, rowsAsBase: false);
            if (columnResult is not null)
            {
                return columnResult;
            }
        }

        return null;
    }

    private TechniqueResult? FindOriented(Board board, int digit, bool rowsAsBase)
    {
        House[] baseHouses = rowsAsBase ? [.. Units.Rows] : [.. Units.Columns];
        House[] coverHouses = rowsAsBase ? [.. Units.Columns] : [.. Units.Rows];

        var baseIndices = new List<int>(9);
        var positions = new int[9][];
        for (int line = 0; line < 9; line++)
        {
            var cells = new List<int>();
            foreach (int cell in baseHouses[line].Cells)
            {
                if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
                {
                    cells.Add(cell);
                }
            }

            positions[line] = [.. cells];
            if (cells.Count >= 2 && cells.Count <= Size)
            {
                baseIndices.Add(line);
            }
        }

        if (baseIndices.Count < Size)
        {
            return null;
        }

        foreach (int[] baseLines in Combinations.Of(baseIndices, Size))
        {
            var coverMask = 0;
            foreach (int baseLine in baseLines)
            {
                foreach (int cell in positions[baseLine])
                {
                    coverMask |= 1 << (rowsAsBase ? Board.ColOf(cell) : Board.RowOf(cell));
                }
            }

            if (System.Numerics.BitOperations.PopCount((uint)coverMask) != Size)
            {
                continue;
            }

            int[] coverLines = [.. Enumerable.Range(0, 9).Where(line => (coverMask & (1 << line)) != 0)];
            var eliminations = new List<Elimination>();
            foreach (int coverLine in coverLines)
            {
                foreach (int cell in coverHouses[coverLine].Cells)
                {
                    int baseLine = rowsAsBase ? Board.RowOf(cell) : Board.ColOf(cell);
                    if (Array.IndexOf(baseLines, baseLine) >= 0)
                    {
                        continue;
                    }

                    if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
                    {
                        eliminations.Add(new Elimination(cell, digit));
                    }
                }
            }

            if (eliminations.Count == 0)
            {
                continue;
            }

            var fishCells = new List<int>();
            foreach (int baseLine in baseLines)
            {
                fishCells.AddRange(positions[baseLine]);
            }

            string baseLinesText = string.Join(", ", baseLines.Select(line => (line + 1).ToString()));
            string coverLinesText = string.Join(", ", coverLines.Select(line => (line + 1).ToString()));
            string baseKindPlural = rowsAsBase ? "rows" : "columns";
            string coverKindPlural = rowsAsBase ? "columns" : "rows";
            string fishCellsText = TechniqueText.JoinCells(fishCells.Distinct());

            return new TechniqueResult
            {
                Technique = this,
                Summary = $"{Name}: {digit} in {baseKindPlural} {baseLinesText} uses {coverKindPlural} {coverLinesText}; removes {digit} from {TechniqueText.JoinCells(eliminations.Select(e => e.CellIndex).Distinct())}",
                Explanation =
                    $"In {baseKindPlural} {baseLinesText}, the digit {digit} can only appear in {coverKindPlural} {coverLinesText} (fish cells {fishCellsText}). " +
                    $"Those {Size} {baseKindPlural} must place the digit once each, so they occupy those {Size} {coverKindPlural}. " +
                    $"Therefore {digit} is eliminated from the other cells in {coverKindPlural} {coverLinesText}: " +
                    $"{TechniqueText.JoinEliminations(eliminations)}.",
                Eliminations = eliminations,
                HighlightCells = [.. fishCells.Distinct()],
                HighlightCandidates = [.. fishCells.Distinct().Select(cell => new CandidateRef(cell, digit))],
                FocusCells = [.. eliminations.Select(e => e.CellIndex).Distinct()],
                FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
            };
        }

        return null;
    }
}
