using System.Diagnostics.CodeAnalysis;
using System.Text;
using Sudoku.Core.Model;

namespace Sudoku.Core.Parsing;

/// <summary>Conversion between 81-character puzzle strings and boards.</summary>
public static class PuzzleText
{
    /// <summary>
    /// Parses 81 cells of text: digits 1-9 are givens; '.', '0', or '_' are empty cells.
    /// Whitespace is ignored. Throws <see cref="FormatException"/> on malformed text.
    /// Conflicting digits are not an error here; check the board with <c>ConsistencyChecker</c>.
    /// </summary>
    public static Board Parse(string text)
    {
        if (!TryParse(text, out Board? board, out string? error))
        {
            throw new FormatException(error);
        }

        return board;
    }

    public static bool TryParse(
        string? text,
        [NotNullWhen(true)] out Board? board,
        [NotNullWhen(false)] out string? error)
    {
        board = null;
        error = null;

        if (text is null)
        {
            error = "Puzzle text is null.";
            return false;
        }

        var cells = new List<int>(Board.CellCount);
        foreach (char ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                continue;
            }

            if (ch is '.' or '0' or '_')
            {
                cells.Add(0);
                continue;
            }

            if (ch is >= '1' and <= '9')
            {
                cells.Add(ch - '0');
                continue;
            }

            error = $"Unexpected character '{ch}'. Use digits 1-9 for givens and '.' or '0' for empty cells.";
            return false;
        }

        if (cells.Count != Board.CellCount)
        {
            error = $"Expected 81 cells but found {cells.Count}.";
            return false;
        }

        Board result = Board.Empty();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (cells[cell] != 0)
            {
                result.PlaceDigit(cell, cells[cell], asGiven: true);
            }
        }

        result.RefreshCandidates();
        board = result;
        return true;
    }

    /// <summary>Current values as 81 characters; empty cells are '.'.</summary>
    public static string Format(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        var chars = new char[Board.CellCount];
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            int value = board.ValueAt(cell);
            chars[cell] = value == 0 ? '.' : (char)('0' + value);
        }

        return new string(chars);
    }

    /// <summary>The original givens as 81 characters; empty and non-given cells are '.'.</summary>
    public static string FormatGivens(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        var chars = new char[Board.CellCount];
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            chars[cell] = board.IsGiven(cell) ? (char)('0' + board.ValueAt(cell)) : '.';
        }

        return new string(chars);
    }

    /// <summary>A 9x9 ASCII rendering with box separators, suitable for logs and tests.</summary>
    public static string ToDisplay(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);
        const string separator = "+-------+-------+-------+";
        var builder = new StringBuilder();
        builder.AppendLine(separator);
        for (int row = 0; row < Board.Size; row++)
        {
            builder.Append('|');
            for (int col = 0; col < Board.Size; col++)
            {
                int value = board.ValueAt(row, col);
                builder.Append(' ');
                builder.Append(value == 0 ? '.' : (char)('0' + value));
                if (col % 3 == 2)
                {
                    builder.Append(" |");
                }
            }

            builder.AppendLine();
            if (row % 3 == 2)
            {
                builder.AppendLine(separator);
            }
        }

        return builder.ToString();
    }
}
