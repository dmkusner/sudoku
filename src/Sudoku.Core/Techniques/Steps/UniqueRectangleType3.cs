using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>
/// Unique Rectangle Type 3: the roof cells contain the floor pair plus extra guardian
/// candidates. Those guardians act like one virtual cell; when that virtual cell and
/// helper cells form a naked subset in a common house, the subset digits can be
/// eliminated from the other cells in that house.
/// </summary>
public sealed class UniqueRectangleType3 : ITechnique
{
    public static UniqueRectangleType3 Instance { get; } = new();

    private UniqueRectangleType3()
    {
    }

    public string Id => "unique-rectangle-type-3";

    public string Name => "Unique Rectangle Type 3";

    public TechniqueTier Tier => TechniqueTier.Uniqueness;

    public int Rank => 720;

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

                    CandidateSet guardians = CandidateSet.None;
                    bool validRoofs = true;
                    foreach (int roof in roofs)
                    {
                        CandidateSet roofCandidates = board.CandidatesAt(roof);
                        if (!roofCandidates.Contains(first) || !roofCandidates.Contains(second))
                        {
                            validRoofs = false;
                            break;
                        }

                        CandidateSet extras = roofCandidates.Remove(first).Remove(second);
                        if (extras.IsEmpty)
                        {
                            validRoofs = false;
                            break;
                        }

                        guardians = guardians.Union(extras);
                    }

                    // A single guardian digit is Unique Rectangle Type 2's job, and a naked
                    // subset cannot be larger than a quad.
                    if (!validRoofs || guardians.Count < 2 || guardians.Count > 4)
                    {
                        continue;
                    }

                    foreach (House house in UniqueRectangleSupport.CommonHouses(roofs[0], roofs[1]))
                    {
                        List<int> helpers = [.. house.Cells.Where(cell =>
                            board.IsEmpty(cell)
                            && !cells.Contains(cell)
                            && !board.CandidatesAt(cell).IsEmpty)];

                        for (int subsetSize = 2; subsetSize <= 4; subsetSize++)
                        {
                            foreach (int[] combo in Combinations(helpers, subsetSize - 1))
                            {
                                CandidateSet union = guardians;
                                foreach (int helper in combo)
                                {
                                    union = union.Union(board.CandidatesAt(helper));
                                }

                                if (union.Count != subsetSize)
                                {
                                    continue;
                                }

                                HashSet<int> subsetCells = [.. combo];
                                var targets = new List<int>();
                                var eliminations = new List<Elimination>();
                                foreach (int cell in house.Cells)
                                {
                                    if (cells.Contains(cell) || subsetCells.Contains(cell) || !board.IsEmpty(cell))
                                    {
                                        continue;
                                    }

                                    CandidateSet candidates = board.CandidatesAt(cell);
                                    bool hadElimination = false;
                                    foreach (int digit in union.Digits)
                                    {
                                        if (candidates.Contains(digit))
                                        {
                                            eliminations.Add(new Elimination(cell, digit));
                                            hadElimination = true;
                                        }
                                    }

                                    if (hadElimination)
                                    {
                                        targets.Add(cell);
                                    }
                                }

                                if (eliminations.Count == 0)
                                {
                                    continue;
                                }

                                string kind = subsetSize switch
                                {
                                    2 => "pair",
                                    3 => "triple",
                                    4 => "quad",
                                    _ => throw new InvalidOperationException(),
                                };
                                string pairText = TechniqueText.FormatDigits([first, second]);
                                string floorText = TechniqueText.JoinCells(floors);
                                string roofText = TechniqueText.JoinCells(roofs);
                                string helperText = TechniqueText.JoinCells(combo);
                                string unionText = TechniqueText.FormatDigits(union.Digits);
                                int[] highlightCells =
                                [
                                    .. cells.Concat(combo).Distinct().OrderBy(cell => cell),
                                ];
                                return new TechniqueResult
                                {
                                    Technique = this,
                                    Summary =
                                        $"Unique Rectangle Type 3 ({kind}): roof guardians with {helperText} form a naked {kind} on {unionText} in {house.Name}; " +
                                        $"removes {TechniqueText.JoinEliminations(eliminations)}",
                                    Explanation =
                                        $"The cells {TechniqueText.JoinCells(cells)} form a Unique Rectangle with {pairText}. " +
                                        $"The floor cells {floorText} contain only {pairText}; the roof cells {roofText} contain {pairText} plus guardian digits {TechniqueText.FormatDigits(guardians.Digits)}. " +
                                        $"Those roof guardians act like one virtual cell, which together with {helperText} forms a naked {kind} on {unionText} in {house.Name}. " +
                                        $"Therefore {unionText} can be eliminated from the other cells in {house.Name}: {TechniqueText.JoinEliminations(eliminations)}.",
                                    Eliminations = eliminations,
                                    HighlightCells = highlightCells,
                                    HighlightCandidates =
                                    [
                                        .. highlightCells.SelectMany(cell => board.CandidatesAt(cell).Digits.Select(digit => new CandidateRef(cell, digit))),
                                    ],
                                    FocusCells = targets,
                                    FocusCandidates = [.. eliminations.Select(e => new CandidateRef(e.CellIndex, e.Digit))],
                                };
                            }
                        }
                    }
                }
            }
        }

        return null;
    }

    private static IEnumerable<int[]> Combinations(List<int> cells, int count)
    {
        if (count == 0)
        {
            yield return [];
            yield break;
        }

        if (cells.Count < count)
        {
            yield break;
        }

        var current = new int[count];
        foreach (int[] combo in Choose(cells, count, 0, current, 0))
        {
            yield return combo;
        }
    }

    private static IEnumerable<int[]> Choose(List<int> cells, int count, int start, int[] current, int depth)
    {
        if (depth == count)
        {
            yield return [.. current];
            yield break;
        }

        for (int i = start; i <= cells.Count - (count - depth); i++)
        {
            current[depth] = cells[i];
            foreach (int[] combo in Choose(cells, count, i + 1, current, depth + 1))
            {
                yield return combo;
            }
        }
    }
}
