using Sudoku.Core.Model;

namespace Sudoku.Core.Techniques;

/// <summary>Shared geometry and candidate helpers for Unique Rectangle techniques.</summary>
internal static class UniqueRectangleSupport
{
    public readonly record struct Rectangle(
        int TopLeft,
        int TopRight,
        int BottomLeft,
        int BottomRight,
        int Row1,
        int Row2,
        int Col1,
        int Col2)
    {
        public int[] Cells => [TopLeft, TopRight, BottomLeft, BottomRight];
    }

    public static IEnumerable<Rectangle> Enumerate()
    {
        for (int row1 = 0; row1 < Board.Size; row1++)
        {
            for (int row2 = row1 + 1; row2 < Board.Size; row2++)
            {
                for (int col1 = 0; col1 < Board.Size; col1++)
                {
                    for (int col2 = col1 + 1; col2 < Board.Size; col2++)
                    {
                        int topLeft = Board.CellIndex(row1, col1);
                        int topRight = Board.CellIndex(row1, col2);
                        int bottomLeft = Board.CellIndex(row2, col1);
                        int bottomRight = Board.CellIndex(row2, col2);
                        int boxCount = new[]
                        {
                            Units.BoxOf(topLeft),
                            Units.BoxOf(topRight),
                            Units.BoxOf(bottomLeft),
                            Units.BoxOf(bottomRight),
                        }.Distinct().Count();
                        if (boxCount != 2)
                        {
                            continue;
                        }

                        yield return new Rectangle(
                            topLeft,
                            topRight,
                            bottomLeft,
                            bottomRight,
                            row1,
                            row2,
                            col1,
                            col2);
                    }
                }
            }
        }
    }

    public static bool TryBivalue(Board board, int cell, out int first, out int second)
    {
        first = 0;
        second = 0;
        if (!board.IsEmpty(cell))
        {
            return false;
        }

        CandidateSet candidates = board.CandidatesAt(cell);
        if (candidates.Count != 2)
        {
            return false;
        }

        int[] digits = [.. candidates.Digits];
        first = digits[0];
        second = digits[1];
        return true;
    }

    public static IEnumerable<(int First, int Second)> DigitPairs()
    {
        for (int first = 1; first <= 9; first++)
        {
            for (int second = first + 1; second <= 9; second++)
            {
                yield return (first, second);
            }
        }
    }

    public static IEnumerable<int> CommonPeers(int first, int second)
    {
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (cell == first || cell == second)
            {
                continue;
            }

            if (IsPeer(cell, first) && IsPeer(cell, second))
            {
                yield return cell;
            }
        }
    }

    public static bool IsPeer(int first, int second) =>
        first != second
        && (Board.RowOf(first) == Board.RowOf(second)
            || Board.ColOf(first) == Board.ColOf(second)
            || Units.BoxOf(first) == Units.BoxOf(second));

    public static IReadOnlyList<House> CommonHouses(int first, int second)
    {
        var result = new List<House>();
        foreach (House house in Units.Of(first))
        {
            if (house.Cells.Contains(second))
            {
                result.Add(house);
            }
        }

        return result;
    }

    public static int CandidateCountInHouse(Board board, House house, int digit, List<int>? cells = null)
    {
        int count = 0;
        foreach (int cell in house.Cells)
        {
            if (board.IsEmpty(cell) && board.CandidatesAt(cell).Contains(digit))
            {
                count++;
                cells?.Add(cell);
            }
        }

        return count;
    }
}
