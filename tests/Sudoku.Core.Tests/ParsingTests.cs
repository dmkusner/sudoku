using Sudoku.Core.Model;
using Sudoku.Core.Parsing;

namespace Sudoku.Core.Tests;

public class ParsingTests
{
    [Fact]
    public void Parse_reads_givens_and_formats_back_to_the_same_string()
    {
        Board board = PuzzleText.Parse(TestPuzzles.Classic);

        Assert.Equal(TestPuzzles.Classic, PuzzleText.Format(board));
        Assert.Equal(TestPuzzles.Classic, PuzzleText.FormatGivens(board));
        Assert.Equal(30, Enumerable.Range(0, Board.CellCount).Count(board.IsGiven));
        Assert.Equal(5, board.ValueAt(0, 0));
        Assert.True(board.IsGiven(0));
        Assert.False(board.IsGiven(2));
        Assert.True(board.IsEmpty(2));
    }

    [Fact]
    public void Parse_computes_initial_candidates()
    {
        Board board = PuzzleText.Parse(TestPuzzles.Classic);
        Assert.Equal(CandidateSet.Of(1, 2, 4), board.CandidatesAt(0, 2)); // r1c3: 3,5,6,7,8,9 are all placed in its peers
        Assert.True(board.CandidatesAt(0, 0).IsEmpty);                   // filled cells have no candidates
    }

    [Fact]
    public void Parse_accepts_zeros_underscores_newlines_and_padding()
    {
        string rowsWithZeros = string.Join(
            "\n",
            Enumerable.Range(0, 9).Select(r => TestPuzzles.Classic.Substring(r * 9, 9).Replace('.', '0')));
        Board fromZeros = PuzzleText.Parse("  \n" + rowsWithZeros + "\n  ");
        Assert.Equal(TestPuzzles.Classic, PuzzleText.Format(fromZeros));
        Assert.Equal(TestPuzzles.Classic, PuzzleText.FormatGivens(fromZeros));

        Board fromUnderscores = PuzzleText.Parse(TestPuzzles.Classic.Replace('.', '_'));
        Assert.Equal(TestPuzzles.Classic, PuzzleText.Format(fromUnderscores));
    }

    [Fact]
    public void TryParse_rejects_malformed_text_with_a_message()
    {
        Assert.False(PuzzleText.TryParse(null, out Board? nullBoard, out string? nullError));
        Assert.Null(nullBoard);
        Assert.False(string.IsNullOrWhiteSpace(nullError));

        Assert.False(PuzzleText.TryParse(new string('.', 80), out _, out string? shortError));
        Assert.Contains("81", shortError, StringComparison.Ordinal);

        Assert.False(PuzzleText.TryParse(new string('.', 82), out _, out string? longError));
        Assert.Contains("82", longError, StringComparison.Ordinal);

        Assert.False(PuzzleText.TryParse("x" + new string('.', 80), out _, out string? charError));
        Assert.Contains("'x'", charError, StringComparison.Ordinal);

        Assert.Throws<FormatException>(() => PuzzleText.Parse("not a puzzle"));
    }

    [Fact]
    public void Parse_allows_conflicting_givens_so_validation_can_report_them()
    {
        Board board = PuzzleText.Parse(TestPuzzles.RowConflict);
        Assert.Equal(1, board.ValueAt(0));
        Assert.Equal(1, board.ValueAt(1));
        Assert.Equal(CandidateSet.None, board.CandidatesAt(0));
    }

    [Fact]
    public void FormatGivens_ignores_digits_placed_after_parsing()
    {
        Board board = PuzzleText.Parse(TestPuzzles.Classic);
        board.PlaceDigit(2, 4);

        Assert.Equal("534.7....", PuzzleText.Format(board)[..9]);
        Assert.Equal(TestPuzzles.Classic, PuzzleText.FormatGivens(board));
    }

    [Fact]
    public void ToDisplay_draws_a_nine_by_nine_grid_with_box_separators()
    {
        string display = PuzzleText.ToDisplay(PuzzleText.Parse(TestPuzzles.Classic));
        string[] lines = display.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(13, lines.Length);
        Assert.Equal("+-------+-------+-------+", lines[0]);
        Assert.Equal("| 5 3 . | . 7 . | . . . |", lines[1]);
        Assert.Equal("| 6 . . | 1 9 5 | . . . |", lines[2]);
        Assert.Equal("+-------+-------+-------+", lines[4]);
        Assert.All(lines, line => Assert.Equal(25, line.Length));
    }
}
