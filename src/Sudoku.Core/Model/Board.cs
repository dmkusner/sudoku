using System.Globalization;
using System.Text;

namespace Sudoku.Core.Model;

/// <summary>
/// The mutable state of a grid: placed digits and remaining candidates per cell.
/// Invalid positions (e.g. duplicate givens) can be represented; use
/// <c>ConsistencyChecker</c> to report them.
/// </summary>
public sealed class Board
{
    public const int Size = 9;
    public const int CellCount = Size * Size;

    private readonly int[] _values;       // 0 = empty, 1-9 = placed digit
    private readonly ushort[] _candidates; // 9-bit mask per cell (empty for filled cells)
    private readonly bool[] _givens;

    private Board(int[] values, ushort[] candidates, bool[] givens)
    {
        _values = values;
        _candidates = candidates;
        _givens = givens;
    }

    /// <summary>An empty board with all nine candidates in every cell.</summary>
    public static Board Empty()
    {
        var board = new Board(new int[CellCount], new ushort[CellCount], new bool[CellCount]);
        board.RefreshCandidates();
        return board;
    }

    public int ValueAt(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return _values[cellIndex];
    }

    public int ValueAt(int row, int col) => ValueAt(CellIndex(row, col));

    public CandidateSet CandidatesAt(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return new CandidateSet(_candidates[cellIndex]);
    }

    public CandidateSet CandidatesAt(int row, int col) => CandidatesAt(CellIndex(row, col));

    public bool IsGiven(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return _givens[cellIndex];
    }

    public bool IsEmpty(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return _values[cellIndex] == 0;
    }

    public bool IsComplete()
    {
        foreach (int value in _values)
        {
            if (value == 0)
            {
                return false;
            }
        }

        return true;
    }

    public static int CellIndex(int row, int col)
    {
        if (row is < 0 or >= Size)
        {
            throw new ArgumentOutOfRangeException(nameof(row), row, "A row must be between 0 and 8.");
        }

        if (col is < 0 or >= Size)
        {
            throw new ArgumentOutOfRangeException(nameof(col), col, "A column must be between 0 and 8.");
        }

        return (row * Size) + col;
    }

    public static int RowOf(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return cellIndex / Size;
    }

    public static int ColOf(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return cellIndex % Size;
    }

    /// <summary>Display name of a cell: r1c1 through r9c9.</summary>
    public static string CellName(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return $"r{(cellIndex / Size) + 1}c{(cellIndex % Size) + 1}";
    }

    /// <summary>
    /// Places a digit in an empty cell, clears that cell's candidates, and removes the
    /// digit from the candidates of all peers.
    /// </summary>
    public void PlaceDigit(int cellIndex, int digit, bool asGiven = false)
    {
        ValidateCellIndex(cellIndex);
        if (digit is < 1 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(digit), digit, "A placed digit must be between 1 and 9.");
        }

        if (_values[cellIndex] != 0)
        {
            throw new InvalidOperationException($"{CellName(cellIndex)} already contains {_values[cellIndex]}.");
        }

        _values[cellIndex] = digit;
        _givens[cellIndex] = asGiven;
        _candidates[cellIndex] = 0;

        ushort bit = CandidateSet.OfDigit(digit).Mask;
        foreach (int peer in Peers.Of(cellIndex))
        {
            _candidates[peer] &= (ushort)~bit;
        }
    }

    /// <summary>Removes a candidate from an empty cell. Returns false if it was not a candidate.</summary>
    public bool EliminateCandidate(int cellIndex, int digit)
    {
        ValidateCellIndex(cellIndex);
        if (digit is < 1 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(digit), digit, "A digit must be between 1 and 9.");
        }

        if (_values[cellIndex] != 0)
        {
            return false;
        }

        ushort bit = CandidateSet.OfDigit(digit).Mask;
        if ((_candidates[cellIndex] & bit) == 0)
        {
            return false;
        }

        _candidates[cellIndex] = (ushort)(_candidates[cellIndex] & ~bit);
        return true;
    }

    /// <summary>Recomputes candidates from the placed digits: filled cells get none, empty cells get the digits absent from their peers.</summary>
    public void RefreshCandidates()
    {
        for (int cell = 0; cell < CellCount; cell++)
        {
            if (_values[cell] != 0)
            {
                _candidates[cell] = 0;
                continue;
            }

            CandidateSet candidates = CandidateSet.All;
            foreach (int peer in Peers.Of(cell))
            {
                int value = _values[peer];
                if (value != 0)
                {
                    candidates = candidates.Remove(value);
                }
            }

            _candidates[cell] = candidates.Mask;
        }
    }

    public Board Clone() => new((int[])_values.Clone(), (ushort[])_candidates.Clone(), (bool[])_givens.Clone());

    /// <summary>Builds a board from 81 values where 0 means empty; optionally marks the placed digits as givens.</summary>
    internal static Board FromValues(int[] values, bool asGiven = false)
    {
        if (values.Length != CellCount)
        {
            throw new ArgumentException("Expected 81 values.", nameof(values));
        }

        Board board = Empty();
        for (int cell = 0; cell < CellCount; cell++)
        {
            if (values[cell] != 0)
            {
                board.PlaceDigit(cell, values[cell], asGiven);
            }
        }

        return board;
    }

    /// <summary>A compact signature of values and candidates, used to detect no-op solver steps.</summary>
    internal string StateSignature()
    {
        var builder = new StringBuilder(CellCount * 5);
        for (int cell = 0; cell < CellCount; cell++)
        {
            builder.Append(_values[cell]);
            builder.Append(',');
            builder.Append(_candidates[cell].ToString("X3", CultureInfo.InvariantCulture));
        }

        return builder.ToString();
    }

    private static void ValidateCellIndex(int cellIndex)
    {
        if (cellIndex is < 0 or >= CellCount)
        {
            throw new ArgumentOutOfRangeException(nameof(cellIndex), cellIndex, "A cell index must be between 0 and 80.");
        }
    }
}
