using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Play;

namespace Sudoku.Core.Tests;

public class GameSessionColoringTests
{
    private static GameSession StartedFromClassic()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic));
        return session;
    }

    [Fact]
    public void ToggleCellColor_paints_multiple_cells_with_one_solid_color_and_toggles_them_off()
    {
        var session = new GameSession();
        session.StartGame(Board.Empty());
        int amber = ColoringPalette.ColorIndex(0, 0);
        int blue = ColoringPalette.ColorIndex(0, 1);

        Assert.Null(session.CellColorAt(0));
        Assert.False(session.HasColoring);

        Assert.True(session.ToggleCellColor(0, amber));
        Assert.True(session.ToggleCellColor(4, amber));
        Assert.True(session.ToggleCellColor(10, amber));
        Assert.Equal(amber, session.CellColorAt(0));
        Assert.Equal(amber, session.CellColorAt(4));
        Assert.Equal(amber, session.CellColorAt(10));
        Assert.True(session.HasColoring);

        // Same color again removes that cell's color without touching the others.
        Assert.True(session.ToggleCellColor(4, amber));
        Assert.Null(session.CellColorAt(4));
        Assert.Equal(amber, session.CellColorAt(0));
        Assert.Equal(amber, session.CellColorAt(10));

        // A different color replaces the current one.
        Assert.True(session.ToggleCellColor(10, blue));
        Assert.Equal(blue, session.CellColorAt(10));

        Assert.Throws<ArgumentOutOfRangeException>(() => session.CellColorAt(Board.CellCount));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ToggleCellColor(0, ColoringPalette.ColorCount));
    }

    [Fact]
    public void ClearCellColor_removes_only_the_target_and_is_undoable()
    {
        var session = new GameSession();
        session.StartGame(Board.Empty());
        int amber = ColoringPalette.ColorIndex(0, 0);
        int blue = ColoringPalette.ColorIndex(0, 1);
        session.ToggleCellColor(0, amber);
        session.ToggleCellColor(1, blue);

        Assert.True(session.ClearCellColor(0));
        Assert.Null(session.CellColorAt(0));
        Assert.Equal(blue, session.CellColorAt(1));
        Assert.False(session.ClearCellColor(0));

        Assert.True(session.Undo());
        Assert.Equal(amber, session.CellColorAt(0));
        Assert.Equal(blue, session.CellColorAt(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ClearCellColor(Board.CellCount));
    }

    [Fact]
    public void ColorCells_paints_a_group_solid_or_alternating_as_one_undoable_action()
    {
        var session = new GameSession();
        session.StartGame(Board.Empty());
        int first = ColoringPalette.ColorIndex(1, 0);
        int second = ColoringPalette.ColorIndex(1, 1);
        int[] cells = [0, 1, 2, 3];

        Assert.True(session.ColorCells(cells, 1, ColoringPattern.Solid));
        Assert.All(cells, cell => Assert.Equal(first, session.CellColorAt(cell)));
        Assert.False(session.ColorCells(cells, 1, ColoringPattern.Solid)); // no change

        Assert.True(session.Undo());
        Assert.All(cells, cell => Assert.Null(session.CellColorAt(cell)));

        Assert.True(session.ColorCells(cells, 1, ColoringPattern.Alternating));
        Assert.Equal(first, session.CellColorAt(0));
        Assert.Equal(second, session.CellColorAt(1));
        Assert.Equal(first, session.CellColorAt(2));
        Assert.Equal(second, session.CellColorAt(3));

        Assert.True(session.Undo());
        Assert.All(cells, cell => Assert.Null(session.CellColorAt(cell)));

        // Duplicate cells keep their first position in the alternating sequence.
        Assert.True(session.ColorCells([0, 1, 1, 2], 1, ColoringPattern.Alternating));
        Assert.Equal(first, session.CellColorAt(0));
        Assert.Equal(second, session.CellColorAt(1));
        Assert.Equal(first, session.CellColorAt(2));

        int undoCountBefore = CountUndoSteps(session);
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ColorCells([0, Board.CellCount], 1, ColoringPattern.Solid));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ColorCells([0], 99, ColoringPattern.Solid));
        Assert.Equal(undoCountBefore, CountUndoSteps(session));
    }

    [Fact]
    public void ToggleCandidateColor_is_independent_per_digit_and_only_works_in_empty_cells()
    {
        var session = StartedFromClassic();
        const int cell = 2; // first blank cell in the classic puzzle
        int green = ColoringPalette.ColorIndex(1, 0);
        int pink = ColoringPalette.ColorIndex(1, 1);

        Assert.Null(session.CandidateColorAt(cell, 4));
        Assert.True(session.ToggleCandidateColor(cell, 4, green));
        Assert.True(session.ToggleCandidateColor(cell, 7, pink));

        Assert.Equal(green, session.CandidateColorAt(cell, 4));
        Assert.Equal(pink, session.CandidateColorAt(cell, 7));
        Assert.Null(session.CandidateColorAt(cell, 5));
        Assert.Null(session.CandidateColorAt(cell + 1, 4));

        Assert.True(session.ToggleCandidateColor(cell, 4, green)); // toggle off
        Assert.Null(session.CandidateColorAt(cell, 4));
        Assert.Equal(pink, session.CandidateColorAt(cell, 7));

        // Filled cells have no candidates to color.
        session.SelectCell(cell);
        Assert.True(session.EnterDigit(5));
        Assert.False(session.ToggleCandidateColor(cell, 5, green));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ToggleCandidateColor(cell, 0, green));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ToggleCandidateColor(cell, 10, green));
    }

    [Fact]
    public void ClearCandidateColor_removes_only_the_target_and_is_undoable()
    {
        var session = StartedFromClassic();
        const int cell = 2;
        int green = ColoringPalette.ColorIndex(1, 0);
        int pink = ColoringPalette.ColorIndex(1, 1);
        session.ToggleCandidateColor(cell, 4, green);
        session.ToggleCandidateColor(cell, 7, pink);

        Assert.True(session.ClearCandidateColor(cell, 4));
        Assert.Null(session.CandidateColorAt(cell, 4));
        Assert.Equal(pink, session.CandidateColorAt(cell, 7));
        Assert.False(session.ClearCandidateColor(cell, 4));

        Assert.True(session.Undo());
        Assert.Equal(green, session.CandidateColorAt(cell, 4));
        Assert.Equal(pink, session.CandidateColorAt(cell, 7));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ClearCandidateColor(cell, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.ClearCandidateColor(Board.CellCount, 4));
    }

    [Fact]
    public void ToggleCandidateColor_refuses_cells_that_already_hold_a_digit()
    {
        var session = new GameSession();
        session.StartGame(Board.Empty());
        session.SelectCell(0);
        Assert.True(session.EnterDigit(5));

        Assert.False(session.ToggleCandidateColor(0, 5, 0));
        Assert.Null(session.CandidateColorAt(0, 5));
    }

    [Fact]
    public void Coloring_persists_through_edits_checks_and_hints_and_is_undoable()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked));
        int amber = ColoringPalette.ColorIndex(0, 0);
        int blue = ColoringPalette.ColorIndex(0, 1);

        session.SelectCell(2);
        Assert.True(session.ToggleCellColor(2, amber));
        Assert.True(session.ToggleCandidateColor(2, 4, blue));

        // Coloring is scratch state, not a board change, so it does not dismiss a hint.
        Assert.NotNull(session.RequestHint().Step);
        Assert.True(session.ToggleCellColor(5, amber));
        Assert.NotNull(session.CurrentHint);

        // Undoing a color-only change keeps the visible hint as well.
        Assert.True(session.Undo());
        Assert.Null(session.CellColorAt(5));
        Assert.NotNull(session.CurrentHint);

        // Editing the board clears the hint but keeps the scratch colors.
        session.SelectCell(2);
        Assert.True(session.EnterDigit(4));
        Assert.Null(session.CurrentHint);
        Assert.Equal(amber, session.CellColorAt(2));
        Assert.Equal(blue, session.CandidateColorAt(2, 4));

        session.Check();
        Assert.Equal(amber, session.CellColorAt(2));
        Assert.Equal(blue, session.CandidateColorAt(2, 4));

        Assert.True(session.Undo());
        Assert.Equal(0, session.ValueAt(2));
        Assert.Equal(amber, session.CellColorAt(2));
        Assert.Equal(blue, session.CandidateColorAt(2, 4));
    }

    [Fact]
    public void ClearColors_clears_cells_and_candidates_in_one_undoable_step()
    {
        var session = StartedFromClassic();
        int amber = ColoringPalette.ColorIndex(0, 0);
        int blue = ColoringPalette.ColorIndex(0, 1);
        session.ToggleCellColor(2, amber);
        session.ToggleCellColor(10, blue);
        session.ToggleCandidateColor(2, 4, blue);

        Assert.True(session.ClearColors());
        Assert.False(session.HasColoring);
        Assert.Null(session.CellColorAt(2));
        Assert.Null(session.CellColorAt(10));
        Assert.Null(session.CandidateColorAt(2, 4));
        Assert.False(session.ClearColors());

        Assert.True(session.Undo());
        Assert.Equal(amber, session.CellColorAt(2));
        Assert.Equal(blue, session.CellColorAt(10));
        Assert.Equal(blue, session.CandidateColorAt(2, 4));
    }

    [Fact]
    public void Restart_and_new_games_clear_colors_while_undo_can_bring_them_back()
    {
        var session = StartedFromClassic();
        int amber = ColoringPalette.ColorIndex(0, 0);
        session.ToggleCellColor(2, amber);

        // Colors count as scratch work, so Clear entries is available even with no digits placed.
        Assert.True(session.Restart());
        Assert.False(session.HasColoring);
        Assert.True(session.Undo());
        Assert.Equal(amber, session.CellColorAt(2));

        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic));
        Assert.False(session.HasColoring);
        Assert.False(session.CanUndo);
    }

    [Fact]
    public void ColoringPalette_exposes_distinct_pairs_and_validates_indices()
    {
        Assert.NotEmpty(ColoringPalette.Pairs);
        Assert.Equal(ColoringPalette.Pairs.Count * 2, ColoringPalette.ColorCount);
        Assert.Equal(ColoringPalette.ColorCount, ColoringPalette.Pairs
            .SelectMany(pair => new[] { pair.FirstArgb, pair.SecondArgb })
            .Distinct()
            .Count());

        for (int i = 0; i < ColoringPalette.ColorCount; i++)
        {
            Assert.True(ColoringPalette.IsValidColorIndex(i));
            Assert.NotEqual(0u, ColoringPalette.ArgbAt(i));
            Assert.False(string.IsNullOrWhiteSpace(ColoringPalette.NameAt(i)));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => ColoringPalette.ArgbAt(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => ColoringPalette.ColorIndex(0, 2));
    }

    private static int CountUndoSteps(GameSession session)
    {
        int count = 0;
        while (session.CanUndo)
        {
            session.Undo();
            count++;
        }

        // Restore the caller's session by redoing everything.
        while (session.CanRedo)
        {
            session.Redo();
        }

        return count;
    }
}
