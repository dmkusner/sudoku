using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Unique Rectangle Type 4: a floor pair {a,b} and roof cells containing {a,b} plus
/// extras. If one of the pair digits is confined to the two roof cells within a common
/// house, the other pair digit can be removed from both roofs.
/// </summary>
public sealed class UniqueRectangleType4 : ITechnique
{
    public static UniqueRectangleType4 Instance { get; } = new();

    private UniqueRectangleType4()
    {
    }

    public string Id => "unique-rectangle-type-4";

    public string Name => "Unique Rectangle Type 4";

    public TechniqueTier Tier => TechniqueTier.Uniqueness;

    public int Rank => 730;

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

            var sides = new (int[] Floors, int[] Roofs)[]
            {
                ([rectangle.TopLeft, rectangle.TopRight], [rectangle.BottomLeft, rectangle.BottomRight]),
                ([rectangle.BottomLeft, rectangle.BottomRight], [rectangle.TopLeft, rectangle.TopRight]),
                ([rectangle.TopLeft, rectangle.BottomLeft], [rectangle.TopRight, rectangle.BottomRight]),
                ([rectangle.TopRight, rectangle.BottomRight], [rectangle.TopLeft, rectangle.BottomLeft]),
            };

            foreach ((int[] floors, int[] roofs) in sides)
            {
                foreach ((int first, int second) in UniqueRectangleSupport.DigitPairs())
                {
                    CandidateSet pair = CandidateSet.Of(first, second);
                    if (board.CandidatesAt(floors[0]) != pair || board.CandidatesAt(floors[1]) != pair)
                    {
                        continue;
                    }

                    if (!RoofContainsPair(board, roofs[0], first, second)
                        || !RoofContainsPair(board, roofs[1], first, second))
                    {
                        continue;
                    }

                    foreach (House house in UniqueRectangleSupport.CommonHouses(roofs[0], roofs[1]))
                    {
                        foreach (int confined in new[] { first, second })
                        {
                            var containing = new List<int>();
                            int count = UniqueRectangleSupport.CandidateCountInHouse(board, house, confined, containing);
                            if (count != 2 || !roofs.All(containing.Contains))
                            {
                                continue;
                            }

                            int doomed = confined == first ? second : first;
                            var eliminations = new List<Elimination>();
                            foreach (int roof in roofs)
                            {
                                if (board.CandidatesAt(roof).Contains(doomed))
                                {
                                    eliminations.Add(new Elimination(roof, doomed));
                                }
                            }

                            if (eliminations.Count == 0)
                            {
                                continue;
                            }

                            string pairText = TechniqueText.FormatDigits([first, second]);
                            string roofText = TechniqueText.JoinCells(roofs);
                            return new TechniqueResult
                            {
                                Technique = this,
                                Summary =
                                    $"Unique Rectangle Type 4: {confined} is confined to roof cells {roofText} in {house.Name}; removes {doomed} from {roofText}",
                                Explanation =
                                    $"The cells {TechniqueText.JoinCells(cells)} form a Unique Rectangle with {pairText}. The floor cells {TechniqueText.JoinCells(floors)} contain only {pairText}. " +
                                    $"In {house.Name}, the digit {confined} can only go in the roof cells {roofText}, so one roof must be {confined}. " +
                                    $"If either roof were {doomed}, the other would have to be {confined}, producing a deadly {pairText} rectangle. " +
                                    $"Therefore {doomed} is eliminated from the roofs: {TechniqueText.JoinEliminations(eliminations)}.",
                                Eliminations = eliminations,
                                HighlightCells = [.. cells],
                                HighlightCandidates =
                                [
                                    .. cells.SelectMany(cell => board.CandidatesAt(cell).Digits.Select(digit => new CandidateRef(cell, digit))),
                                ],
                                FocusCells = [.. roofs],
                                FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
                            };
                        }
                    }
                }
            }
        }

        return null;
    }

    private static bool RoofContainsPair(Board board, int cell, int first, int second)
    {
        CandidateSet candidates = board.CandidatesAt(cell);
        return candidates.Contains(first) && candidates.Contains(second);
    }
}
