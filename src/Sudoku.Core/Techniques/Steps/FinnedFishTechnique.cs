using System.Numerics;
using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Shared finder for finned and sashimi fish of sizes 2 to 4. A base set of N rows
/// (or columns) has N cover lines plus one or more fin candidates for the same digit.
/// All fins must lie in one box; cells in that box and in a cover line outside the base
/// set can then be eliminated.
/// </summary>
public abstract class FinnedFishTechnique : ITechnique
{
    private protected FinnedFishTechnique()
    {
    }

    public abstract string Id { get; }

    public abstract string Name { get; }

    public TechniqueTier Tier => TechniqueTier.Fish;

    public abstract int Rank { get; }

    protected abstract bool Sashimi { get; }

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        for (int digit = 1; digit <= 9; digit++)
        {
            for (int size = 2; size <= 4; size++)
            {
                TechniqueResult? rowResult = FindOriented(board, digit, size, rowsAsBase: true);
                if (rowResult is not null)
                {
                    return rowResult;
                }

                TechniqueResult? columnResult = FindOriented(board, digit, size, rowsAsBase: false);
                if (columnResult is not null)
                {
                    return columnResult;
                }
            }
        }

        return null;
    }

    private TechniqueResult? FindOriented(Board board, int digit, int size, bool rowsAsBase)
    {
        House[] baseHouses = rowsAsBase ? [.. Units.Rows] : [.. Units.Columns];
        House[] coverHouses = rowsAsBase ? [.. Units.Columns] : [.. Units.Rows];

        var positions = new int[9][];
        var baseIndices = new List<int>(9);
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

            // All fins must lie in one box, and a line meets that box in at most three
            // cells, so a base line can hold at most Size core candidates plus 3 fins.
            if (cells.Count >= 2 && cells.Count <= size + 3)
            {
                baseIndices.Add(line);
            }
        }

        if (baseIndices.Count < size)
        {
            return null;
        }

        foreach (int[] baseLines in Combinations.Of(baseIndices, size))
        {
            var allColumns = new List<int>();
            foreach (int baseLine in baseLines)
            {
                foreach (int cell in positions[baseLine])
                {
                    int line = rowsAsBase ? Board.ColOf(cell) : Board.RowOf(cell);
                    if (!allColumns.Contains(line))
                    {
                        allColumns.Add(line);
                    }
                }
            }

            if (allColumns.Count <= size)
            {
                continue; // no fin candidates outside a potential cover set
            }

            foreach (int[] coverLines in Combinations.Of(allColumns, size))
            {
                var coverSet = new HashSet<int>(coverLines);
                var fins = new List<int>();
                bool everyRowHasCore = true;
                foreach (int baseLine in baseLines)
                {
                    bool hasCore = false;
                    foreach (int cell in positions[baseLine])
                    {
                        int line = rowsAsBase ? Board.ColOf(cell) : Board.RowOf(cell);
                        if (coverSet.Contains(line))
                        {
                            hasCore = true;
                        }
                        else
                        {
                            fins.Add(cell);
                        }
                    }

                    if (!hasCore)
                    {
                        everyRowHasCore = false;
                        break;
                    }
                }

                if (!everyRowHasCore || fins.Count == 0)
                {
                    continue;
                }

                int finBox = Units.BoxOf(fins[0]);
                if (!fins.TrueForAll(cell => Units.BoxOf(cell) == finBox))
                {
                    continue;
                }

                bool fullCore = true;
                foreach (int baseLine in baseLines)
                {
                    int coreCount = 0;
                    foreach (int cell in positions[baseLine])
                    {
                        int line = rowsAsBase ? Board.ColOf(cell) : Board.RowOf(cell);
                        if (coverSet.Contains(line))
                        {
                            coreCount++;
                        }
                    }

                    if (coreCount != size)
                    {
                        fullCore = false;
                        break;
                    }
                }

                // Sashimi fish are the finned patterns with at least one missing corner;
                // fully populated base rows are ordinary finned fish.
                if (fullCore == Sashimi)
                {
                    continue;
                }

                House finBoxHouse = Units.Boxes[finBox];
                var eliminations = new List<Elimination>();
                foreach (int cell in finBoxHouse.Cells)
                {
                    int coverLine = rowsAsBase ? Board.ColOf(cell) : Board.RowOf(cell);
                    int baseLine = rowsAsBase ? Board.RowOf(cell) : Board.ColOf(cell);
                    if (!coverSet.Contains(coverLine) || Array.IndexOf(baseLines, baseLine) >= 0)
                    {
                        continue;
                    }

                    if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
                    {
                        eliminations.Add(new Elimination(cell, digit));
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

                string fishName = size switch
                {
                    2 => "X-Wing",
                    3 => "Swordfish",
                    _ => "Jellyfish",
                };
                string baseKindPlural = rowsAsBase ? "rows" : "columns";
                string coverKindPlural = rowsAsBase ? "columns" : "rows";
                string baseLinesText = string.Join(", ", baseLines.Select(line => (line + 1).ToString()));
                string coverLinesText = string.Join(", ", coverLines.Select(line => (line + 1).ToString()));
                string finCellsText = TechniqueText.JoinCells(fins);

                return new TechniqueResult
                {
                    Technique = this,
                    Summary =
                        $"{Name} ({fishName}): {digit} in {baseKindPlural} {baseLinesText} with fin {finCellsText}; removes {digit} from {TechniqueText.JoinCells(eliminations.Select(e => e.CellIndex).Distinct())}",
                    Explanation =
                        $"In {baseKindPlural} {baseLinesText}, the digit {digit} is confined to {coverKindPlural} {coverLinesText} except for the fin candidate(s) in {finCellsText}. " +
                        $"If no fin is true, the {size} {baseKindPlural} must occupy all {size} {coverKindPlural}. If a fin is true, it removes {digit} from its box. " +
                        $"Either way, {digit} can be eliminated from the cover-line cells in {Units.Boxes[finBox].Name}: " +
                        $"{TechniqueText.JoinEliminations(eliminations)}.",
                    Eliminations = eliminations,
                    HighlightCells = [.. fishCells.Distinct()],
                    HighlightCandidates = [.. fishCells.Distinct().Select(cell => new CandidateRef(cell, digit))],
                    FocusCells = [.. eliminations.Select(e => e.CellIndex).Distinct()],
                    FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
                };
            }
        }

        return null;
    }
}
