using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Play;
using Sudoku.Core.Validation;

namespace Sudoku.Core.Tests;

public class GameSessionTests
{
    private static GameSession StartedFromClassic()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic));
        return session;
    }

    [Fact]
    public void StartGame_locks_the_clues_and_selects_the_first_empty_cell()
    {
        Board classic = PuzzleText.Parse(TestPuzzles.Classic);
        var session = new GameSession();

        session.StartGame(classic);

        Assert.Equal(GamePhase.Playing, session.Phase);
        Assert.Equal(EntryMode.Value, session.Mode);
        Assert.Equal(2, session.SelectedCell); // r1c3 is the first blank cell
        Assert.False(session.CanUndo);
        Assert.False(session.CanRedo);
        Assert.False(session.HasPlayerWork);
        Assert.Null(session.LastValidation);
        Assert.Empty(session.ConflictCells);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.Equal(classic.ValueAt(cell), session.ValueAt(cell));
            Assert.Equal(!classic.IsEmpty(cell), session.IsGiven(cell));
            Assert.Equal(CandidateSet.None, session.MarksAt(cell));
        }
    }

    [Fact]
    public void StartGame_locks_every_prefilled_digit_even_if_the_board_did_not_flag_it_as_a_given()
    {
        Board board = Board.Empty();
        board.PlaceDigit(0, 5); // not marked as a given
        var session = new GameSession();

        session.StartGame(board);

        Assert.True(session.IsGiven(0));
        Assert.Equal(5, session.ValueAt(0));
        session.SelectCell(0);
        Assert.False(session.EnterDigit(6));
        Assert.Equal(5, session.ValueAt(0));
        Assert.False(session.Erase());
    }

    [Fact]
    public void StartGame_resets_a_previous_game_or_manual_entry()
    {
        var session = StartedFromClassic();
        session.SelectCell(2);
        session.EnterDigit(4);
        session.Check();
        session.StartManualEntry();
        session.SelectCell(0);
        session.EnterDigit(9);

        session.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked));

        Assert.Equal(GamePhase.Playing, session.Phase);
        Assert.Equal(0, session.SelectedCell);
        Assert.True(session.IsEmpty(0));
        Assert.True(session.IsGiven(9));
        Assert.Equal(6, session.ValueAt(9)); // r2c1 from Row1Blanked
        Assert.False(session.CanUndo);
        Assert.Null(session.LastValidation);
        Assert.Empty(session.ConflictCells);
    }

    [Fact]
    public void EnterDigit_places_a_user_value_and_undo_redo_replay_changes()
    {
        var session = StartedFromClassic();
        session.SelectCell(2);

        Assert.True(session.EnterDigit(4));
        Assert.Equal(4, session.ValueAt(2));
        Assert.False(session.IsGiven(2));
        Assert.True(session.CanUndo);
        Assert.Equal(2, session.SelectedCell);

        Assert.False(session.EnterDigit(4)); // same value: no-op, no extra undo step
        Assert.True(session.EnterDigit(6)); // overwrite the entry
        Assert.Equal(6, session.ValueAt(2));

        Assert.True(session.Undo());
        Assert.Equal(4, session.ValueAt(2));
        Assert.True(session.Redo());
        Assert.Equal(6, session.ValueAt(2));

        Assert.True(session.Undo());
        Assert.True(session.Undo());
        Assert.True(session.IsEmpty(2));
        Assert.False(session.Undo());
        Assert.True(session.CanRedo);

        Assert.True(session.Redo());
        Assert.Equal(4, session.ValueAt(2));
        Assert.True(session.Redo());
        Assert.Equal(6, session.ValueAt(2));
        Assert.False(session.Redo());
        Assert.False(session.CanRedo);
    }

    [Fact]
    public void EnterDigit_ignores_locked_clues_and_rejects_digits_outside_one_to_nine()
    {
        var session = StartedFromClassic();

        session.SelectCell(0); // r1c1 is a given (5)
        Assert.False(session.EnterDigit(1));
        Assert.Equal(5, session.ValueAt(0));
        Assert.False(session.CanUndo);

        Assert.Throws<ArgumentOutOfRangeException>(() => { session.EnterDigit(0); });
        Assert.Throws<ArgumentOutOfRangeException>(() => { session.EnterDigit(10); });
        Assert.Equal(5, session.ValueAt(0));
    }

    [Fact]
    public void A_new_edit_clears_the_redo_stack()
    {
        var session = StartedFromClassic();
        session.SelectCell(2);
        session.EnterDigit(4);
        session.Undo();
        Assert.True(session.CanRedo);

        session.EnterDigit(6);

        Assert.False(session.CanRedo);
        Assert.Equal(6, session.ValueAt(2));
    }

    [Fact]
    public void Pencil_mode_toggles_marks_without_placing_values()
    {
        var session = new GameSession();
        session.StartGame(Board.Empty());

        Assert.True(session.ToggleMode());
        Assert.Equal(EntryMode.PencilMark, session.Mode);
        session.SelectCell(0);

        Assert.True(session.EnterDigit(5));
        Assert.True(session.IsEmpty(0));
        Assert.Equal(CandidateSet.Of(5), session.MarksAt(0));

        Assert.True(session.EnterDigit(7));
        Assert.Equal(CandidateSet.Of(5, 7), session.MarksAt(0));

        Assert.True(session.EnterDigit(5));
        Assert.Equal(CandidateSet.Of(7), session.MarksAt(0));

        // A cell holding a value cannot take pencil marks.
        session.ToggleMode();
        session.SelectCell(1);
        session.EnterDigit(3);
        session.ToggleMode();
        session.SelectCell(1);
        Assert.False(session.EnterDigit(9));
        Assert.Equal(CandidateSet.None, session.MarksAt(1));
        Assert.Equal(3, session.ValueAt(1));
    }

    [Fact]
    public void Placing_a_value_clears_its_own_marks_and_removes_the_digit_from_peer_marks_only()
    {
        var session = new GameSession();
        session.StartGame(Board.Empty());
        session.ToggleMode();

        session.SelectCell(0); // r1c1
        session.EnterDigit(1);
        session.EnterDigit(2);
        session.SelectCell(1); // r1c2, a peer of r1c1
        session.EnterDigit(2);
        session.EnterDigit(3);
        session.SelectCell(40); // r5c5, not a peer of r1c1
        session.EnterDigit(2);

        session.ToggleMode();
        session.SelectCell(0);
        Assert.True(session.EnterDigit(2));

        Assert.Equal(2, session.ValueAt(0));
        Assert.Equal(CandidateSet.None, session.MarksAt(0));
        Assert.Equal(CandidateSet.Of(3), session.MarksAt(1)); // its 2 was removed
        Assert.Equal(CandidateSet.Of(2), session.MarksAt(40)); // untouched
        Assert.Equal(CandidateSet.None, session.MarksAt(10)); // marks were never placed there

        Assert.True(session.Undo());
        Assert.True(session.IsEmpty(0));
        Assert.Equal(CandidateSet.Of(1, 2), session.MarksAt(0));
        Assert.Equal(CandidateSet.Of(2, 3), session.MarksAt(1));
    }

    [Fact]
    public void Erase_clears_a_value_first_then_marks_and_never_clears_clues()
    {
        var session = new GameSession();
        session.StartGame(Board.Empty());
        session.SelectCell(0);

        Assert.False(session.Erase()); // nothing to erase

        session.EnterDigit(5);
        Assert.True(session.Erase());
        Assert.True(session.IsEmpty(0));

        session.ToggleMode();
        session.EnterDigit(3);
        session.EnterDigit(4);
        Assert.True(session.Erase());
        Assert.Equal(CandidateSet.None, session.MarksAt(0));
        Assert.False(session.Erase());

        Assert.True(session.Undo()); // the marks come back
        Assert.Equal(CandidateSet.Of(3, 4), session.MarksAt(0));
        Assert.True(session.Erase());
        Assert.Equal(CandidateSet.None, session.MarksAt(0));

        var classic = StartedFromClassic();
        classic.SelectCell(0);
        Assert.False(classic.Erase());
        Assert.Equal(5, classic.ValueAt(0));
    }

    [Fact]
    public void Check_reports_conflicts_and_highlights_only_the_conflicting_cells()
    {
        var session = new GameSession();
        session.StartGame(Board.Empty());
        session.SelectCell(0);
        session.EnterDigit(5);
        session.SelectCell(1);
        session.EnterDigit(5);

        Assert.Null(session.LastValidation);
        Assert.Empty(session.ConflictCells);

        ValidationReport report = session.Check();

        Assert.False(report.IsConsistent);
        Assert.Equal(2, report.Conflicts.Count); // once for row 1 and once for box 1
        Assert.Same(report, session.LastValidation);
        Assert.Equal(new HashSet<int> { 0, 1 }, session.ConflictCells);
    }

    [Fact]
    public void Editing_the_board_clears_the_previous_validation_result()
    {
        var session = new GameSession();
        session.StartGame(Board.Empty());
        session.SelectCell(0);
        session.EnterDigit(5);
        session.SelectCell(1);
        session.EnterDigit(5);
        session.Check();
        Assert.NotEmpty(session.ConflictCells);

        session.SelectCell(2);
        session.EnterDigit(3);

        Assert.Null(session.LastValidation);
        Assert.Empty(session.ConflictCells);
    }

    [Fact]
    public void Check_on_a_clean_partial_grid_is_consistent_but_not_complete()
    {
        var session = StartedFromClassic();

        ValidationReport report = session.Check();

        Assert.True(report.IsConsistent);
        Assert.False(report.IsComplete);
        Assert.False(report.IsSolved);
        Assert.Same(report, session.LastValidation);
        Assert.Empty(session.ConflictCells);
        Assert.False(session.IsSolved);
    }

    [Fact]
    public void Completing_the_row_with_the_right_digits_solves_the_puzzle()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked));

        int[] digits = [5, 3, 4, 6, 7, 8, 9, 1, 2];
        for (int cell = 0; cell < 9; cell++)
        {
            session.SelectCell(cell);
            session.EnterDigit(digits[cell]);
            if (cell < 8)
            {
                Assert.False(session.IsComplete);
                Assert.False(session.IsSolved);
            }
            else
            {
                Assert.True(session.IsComplete);
                Assert.True(session.IsSolved);
            }
        }

        Assert.True(session.IsComplete);
        Assert.True(session.IsSolved);
        Assert.Null(session.LastValidation); // IsSolved does not register a check

        ValidationReport report = session.Check();
        Assert.True(report.IsSolved);
        Assert.Empty(session.ConflictCells);
    }

    [Fact]
    public void A_completed_grid_with_a_duplicate_is_not_solved_and_check_reports_it()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked));
        int[] digits = [5, 3, 4, 6, 7, 8, 9, 1, 1]; // r1c9 = 1 duplicates row/column/box digits
        for (int cell = 0; cell < 9; cell++)
        {
            session.SelectCell(cell);
            session.EnterDigit(digits[cell]);
        }

        Assert.True(session.IsComplete);
        Assert.False(session.IsSolved);

        ValidationReport report = session.Check();
        Assert.False(report.IsConsistent);
        Assert.False(report.IsSolved);
        Assert.Contains(8, session.ConflictCells);
        Assert.Contains(7, session.ConflictCells);
        Assert.Contains(44, session.ConflictCells); // the existing 1 in column 9 at r5c9
        Assert.DoesNotContain(0, session.ConflictCells);
    }

    [Fact]
    public void Restart_clears_player_work_keeps_clues_and_can_be_undone()
    {
        var session = StartedFromClassic();

        Assert.False(session.HasPlayerWork);
        Assert.False(session.Restart()); // nothing to clear yet

        session.SelectCell(2);
        session.EnterDigit(4);
        Assert.True(session.HasPlayerWork);
        session.ToggleMode();
        session.SelectCell(3);
        session.EnterDigit(7);
        session.EnterDigit(9);

        Assert.True(session.Restart());

        Assert.True(session.IsEmpty(2));
        Assert.Equal(CandidateSet.None, session.MarksAt(3));
        Assert.Equal(5, session.ValueAt(0)); // clue untouched
        Assert.True(session.IsGiven(0));
        Assert.False(session.HasPlayerWork);
        Assert.Equal(EntryMode.PencilMark, session.Mode); // mode is not part of the board state

        Assert.True(session.Undo());
        Assert.Equal(4, session.ValueAt(2));
        Assert.Equal(CandidateSet.Of(7, 9), session.MarksAt(3));
        Assert.True(session.HasPlayerWork);
        Assert.True(session.Redo());
        Assert.True(session.IsEmpty(2));
        Assert.False(session.HasPlayerWork);
        Assert.True(session.CanUndo); // the earlier moves are still in history
        Assert.False(session.CanRedo);
    }

    [Fact]
    public void HasPlayerWork_counts_pencil_marks_but_not_clues_or_manual_entry_digits()
    {
        var session = new GameSession();
        session.StartGame(Board.Empty());
        Assert.False(session.HasPlayerWork);

        session.ToggleMode();
        session.SelectCell(10);
        session.EnterDigit(4);
        Assert.True(session.HasPlayerWork);

        session.SelectCell(10);
        session.Erase();
        Assert.False(session.HasPlayerWork);

        session.StartManualEntry();
        session.SelectCell(0);
        session.EnterDigit(5);
        Assert.False(session.HasPlayerWork);
    }

    [Fact]
    public void Restart_is_not_available_during_manual_entry()
    {
        var session = new GameSession();
        session.StartManualEntry();
        session.EnterDigit(5);

        Assert.False(session.Restart());
        Assert.Equal(5, session.ValueAt(0));
    }

    [Fact]
    public void Manual_entry_makes_digits_clues_that_can_be_replaced_and_erased()
    {
        var session = new GameSession();

        session.StartManualEntry();

        Assert.Equal(GamePhase.EnteringPuzzle, session.Phase);
        Assert.Equal(EntryMode.Value, session.Mode);
        Assert.Equal(0, session.SelectedCell);
        Assert.False(session.ToggleMode());
        Assert.Equal(EntryMode.Value, session.Mode); // pencil marks are not available while entering

        session.SelectCell(4);
        Assert.True(session.EnterDigit(7));
        Assert.True(session.IsGiven(4));
        Assert.Equal(7, session.ValueAt(4));

        Assert.True(session.EnterDigit(8)); // replacing a clue
        Assert.Equal(8, session.ValueAt(4));

        Assert.True(session.Undo());
        Assert.Equal(7, session.ValueAt(4));
        Assert.True(session.Redo());
        Assert.Equal(8, session.ValueAt(4));
        Assert.True(session.Undo());
        Assert.Equal(7, session.ValueAt(4));

        Assert.True(session.Erase());
        Assert.True(session.IsEmpty(4));
        Assert.False(session.IsGiven(4));
        Assert.False(session.Erase());
    }

    [Fact]
    public void StartManualEntry_switches_from_a_running_game_to_an_empty_entry_grid()
    {
        var session = StartedFromClassic();
        session.SelectCell(2);
        session.EnterDigit(4);
        session.ToggleMode();
        session.SelectCell(3);
        session.EnterDigit(7);
        session.Check();

        session.StartManualEntry();

        Assert.Equal(GamePhase.EnteringPuzzle, session.Phase);
        Assert.Equal(EntryMode.Value, session.Mode);
        Assert.Equal(0, session.SelectedCell);
        Assert.False(session.CanUndo);
        Assert.Null(session.LastValidation);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.True(session.IsEmpty(cell));
            Assert.False(session.IsGiven(cell));
            Assert.Equal(CandidateSet.None, session.MarksAt(cell));
        }
    }

    [Fact]
    public void TryStartSolving_refuses_a_grid_with_duplicate_clues_and_keeps_entry_mode()
    {
        var session = new GameSession();
        session.StartManualEntry();
        session.SelectCell(0);
        session.EnterDigit(1);
        session.SelectCell(1);
        session.EnterDigit(1); // duplicate in row 1 and box 1

        Assert.False(session.TryStartSolving(out string? error));

        Assert.NotNull(error);
        Assert.Contains("duplicate", error, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(GamePhase.EnteringPuzzle, session.Phase);
        Assert.NotNull(session.LastValidation);
        Assert.False(session.LastValidation.IsConsistent);
        Assert.Contains(0, session.ConflictCells);
        Assert.Contains(1, session.ConflictCells);

        session.SelectCell(1);
        session.Erase(); // fix the duplicate

        Assert.True(session.TryStartSolving(out error));
        Assert.Null(error);
        Assert.Equal(GamePhase.Playing, session.Phase);
        Assert.Null(session.LastValidation);
        Assert.Empty(session.ConflictCells);
        Assert.False(session.CanUndo);
        Assert.False(session.CanRedo);
        Assert.True(session.IsGiven(0));
        Assert.Equal(1, session.ValueAt(0));
        Assert.Equal(1, session.SelectedCell); // still on the cell that was just cleared
    }

    [Fact]
    public void TryStartSolving_keeps_an_empty_selection_and_moves_off_a_filled_one()
    {
        var session = new GameSession();
        session.StartManualEntry();
        session.SelectCell(0);
        session.EnterDigit(5);
        session.SelectCell(40);

        Assert.True(session.TryStartSolving(out _));
        Assert.Equal(40, session.SelectedCell);

        Assert.False(session.TryStartSolving(out string? error));
        Assert.NotNull(error);

        // Entering clues 1-5 into r1c1-r1c5 leaves the selection on the last clue (r1c5).
        session.StartManualEntry();
        for (int cell = 0; cell < 5; cell++)
        {
            session.SelectCell(cell);
            session.EnterDigit(cell + 1);
        }

        Assert.Equal(4, session.SelectedCell);
        Assert.True(session.TryStartSolving(out _));
        Assert.Equal(5, session.SelectedCell); // jumped to the first empty cell
    }

    [Fact]
    public void A_started_manual_puzzle_plays_like_a_generated_one()
    {
        var session = new GameSession();
        session.StartManualEntry();
        session.SelectCell(0);
        session.EnterDigit(5);
        session.SelectCell(1);
        session.EnterDigit(3);
        session.SelectCell(1);
        session.Erase();

        Assert.True(session.TryStartSolving(out _));

        session.SelectCell(0);
        Assert.False(session.EnterDigit(6)); // clue is locked now
        session.SelectCell(1);
        Assert.True(session.EnterDigit(3));
        Assert.True(session.Undo());
        Assert.True(session.IsEmpty(1));
        Assert.Equal(5, session.ValueAt(0));
    }

    [Fact]
    public void Selection_and_accessors_validate_cell_indices()
    {
        var session = new GameSession();

        session.SelectCell(80);
        Assert.Equal(80, session.SelectedCell);

        Assert.Throws<ArgumentOutOfRangeException>(() => session.SelectCell(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => session.SelectCell(81));
        Assert.Throws<ArgumentOutOfRangeException>(() => { _ = session.ValueAt(81); });
        Assert.Throws<ArgumentOutOfRangeException>(() => { _ = session.IsGiven(-1); });
        Assert.Throws<ArgumentOutOfRangeException>(() => { _ = session.IsEmpty(81); });
        Assert.Throws<ArgumentOutOfRangeException>(() => { _ = session.MarksAt(81); });
        Assert.Equal(80, session.SelectedCell);
    }
}
