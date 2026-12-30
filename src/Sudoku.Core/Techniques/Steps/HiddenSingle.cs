using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// A digit that can go in only one cell of a row, column, or box. Houses are scanned
/// in the order rows, columns, boxes, and digits 1-9 inside each house.
/// </summary>
public sealed class HiddenSingle : ITechnique
{
    public static HiddenSingle Instance { get; } = new();

    private HiddenSingle()
    {
    }

    public string Id => "hidden-single";

    public string Name => "Hidden Single";

    public TechniqueTier Tier => TechniqueTier.Singles;

    public int Rank => 200;

    public TechniqueResult? Find(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        foreach (House house in Units.All)
        {
            for (int digit = 1; digit <= 9; digit++)
            {
                int target = -1;
                int positionCount = 0;
                foreach (int cell in house.Cells)
                {
                    if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
                    {
                        target = cell;
                        positionCount++;
                        if (positionCount > 1)
                        {
                            break;
                        }
                    }
                }

                if (positionCount != 1)
                {
                    continue;
                }

                string cellName = Board.CellName(target);
                var evidenceCandidates = new List<CandidateRef>();
                foreach (int cell in house.Cells)
                {
                    if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
                    {
                        evidenceCandidates.Add(new CandidateRef(cell, digit));
                    }
                }

                return new TechniqueResult
                {
                    Technique = this,
                    Summary = $"Hidden single: {digit} in {house.Name} can only go in {cellName}",
                    Explanation =
                        $"In {house.Name}, {digit} can only go in {cellName}: every other empty cell in the {house.Name} " +
                        $"has {digit} ruled out by a {digit} placed in its row, column, or box. " +
                        $"Therefore {cellName} = {digit}.",
                    Placements = [new Placement(target, digit)],
                    HighlightCells = house.Cells,
                    HighlightCandidates = evidenceCandidates,
                    FocusCells = [target],
                    FocusCandidates = [new CandidateRef(target, digit)],
                };
            }
        }

        return null;
    }
}
