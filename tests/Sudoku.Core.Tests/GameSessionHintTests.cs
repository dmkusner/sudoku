using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Play;
using Sudoku.Core.Solving;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Tests;

public class GameSessionHintTests
{
    private static Board BoardFromSession(GameSession session)
    {
        Board board = Board.Empty();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            int value = session.ValueAt(cell);
            if (value != 0)
            {
                board.PlaceDigit(cell, value);
            }
        }

        return board;
    }

    private static HintResult RequestStep(GameSession session)
    {
        HintResult hint = session.RequestHint();
        if (hint.Availability == HintAvailability.PencilMarksFilled)
        {
            hint = session.RequestHint();
        }

        return hint;
    }

    [Fact]
    public void RequestHint_finds_the_simplest_step_without_touching_the_board_or_history()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked));
        session.SelectCell(40);

        HintResult hint = session.RequestHint();

        Assert.Equal(HintAvailability.Available, hint.Availability);
        Assert.True(hint.HasStep);
        TechniqueResult step = Assert.IsType<TechniqueResult>(hint.Step);
        Assert.Equal("naked-single", step.Technique.Id);
        Assert.Equal(new Placement(0, 5), Assert.Single(step.Placements));
        Assert.Empty(step.Eliminations);
        Assert.Equal(step.Summary, hint.Message);
        Assert.Same(hint, session.CurrentHint);
        Assert.Equal(0, session.ValueAt(0)); // the hint is only displayed, not placed
        Assert.Equal(40, session.SelectedCell);
        Assert.False(session.CanUndo);
        Assert.False(session.CanRedo);
        Assert.Null(session.LastValidation);
    }

    [Fact]
    public void RequestHint_agrees_with_the_logical_solver_on_a_partial_puzzle()
    {
        Board classic = PuzzleText.Parse(TestPuzzles.Classic);
        TechniqueResult? expected = new LogicalSolver().FindNextStep(classic);
        Assert.NotNull(expected);

        var session = new GameSession();
        session.StartGame(classic);
        HintResult hint = session.RequestHint();

        Assert.Equal(HintAvailability.Available, hint.Availability);
        Assert.Equal(expected.Technique.Id, hint.Step!.Technique.Id);
        Assert.Equal(expected.Summary, hint.Step.Summary);
        Assert.Equal(expected.Summary, hint.Message);
        Assert.Equal(expected.Placements, hint.Step.Placements);
    }

    [Fact]
    public void RequestHint_fills_missing_candidates_before_showing_an_elimination_and_reset_is_undoable()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.LockedCandidatesSample);
        LogicalSolveResult trace = new LogicalSolver().Solve(puzzle);
        int eliminationIndex = Array.FindIndex(trace.Steps.ToArray(), step => step.Eliminations.Count > 0);
        Assert.True(eliminationIndex > 0);

        var session = new GameSession();
        session.StartGame(puzzle);
        for (int i = 0; i < eliminationIndex; i++)
        {
            Assert.Equal(trace.Steps[i].Summary, session.RequestHint().Step!.Summary);
            Assert.True(session.ApplyHint());
        }

        HintResult filled = session.RequestHint();
        Assert.Equal(HintAvailability.PencilMarksFilled, filled.Availability);
        Assert.Null(filled.Step);
        Assert.Null(session.CurrentHint);
        Assert.True(session.CanUndo);
        Assert.Contains("Ask for a hint again", filled.Message, StringComparison.Ordinal);

        Board board = BoardFromSession(session);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.Equal(board.CandidatesAt(cell), session.MarksAt(cell));
        }

        HintResult elimination = session.RequestHint();
        Assert.Equal(HintAvailability.Available, elimination.Availability);
        Assert.Equal(trace.Steps[eliminationIndex].Summary, elimination.Step!.Summary);

        Assert.True(session.Undo());
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.Equal(CandidateSet.None, session.MarksAt(cell));
        }

        Assert.True(session.Redo());
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.Equal(board.CandidatesAt(cell), session.MarksAt(cell));
        }

        Assert.Equal(trace.Steps[eliminationIndex].Summary, session.RequestHint().Step!.Summary);
    }

    [Fact]
    public void RequestHint_silently_skips_unmarked_eliminations_and_keeps_them_permanent()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.LockedCandidatesSample);
        LogicalSolveResult trace = new LogicalSolver().Solve(puzzle);
        int eliminationIndex = Array.FindIndex(trace.Steps.ToArray(), step => step.Eliminations.Count > 0);
        Assert.InRange(eliminationIndex, 0, trace.Steps.Count - 2);
        TechniqueResult skippedStep = trace.Steps[eliminationIndex];

        var session = new GameSession();
        session.StartGame(puzzle);
        Assert.True(session.FillValidPencilMarks());
        for (int i = 0; i < eliminationIndex; i++)
        {
            HintResult hint = session.RequestHint();
            Assert.Equal(HintAvailability.Available, hint.Availability);
            Assert.Equal(trace.Steps[i].Summary, hint.Step!.Summary);
            Assert.True(session.ApplyHint());
        }

        Assert.True(session.ToggleMode());
        foreach (Elimination elimination in skippedStep.Eliminations)
        {
            Assert.True(session.MarksAt(elimination.CellIndex).Contains(elimination.Digit));
            session.SelectCell(elimination.CellIndex);
            Assert.True(session.EnterDigit(elimination.Digit));
        }

        Assert.True(session.ToggleMode());
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (session.IsEmpty(cell))
            {
                Assert.NotEqual(CandidateSet.None, session.MarksAt(cell));
            }
        }

        HintResult next = session.RequestHint();
        Assert.Equal(HintAvailability.Available, next.Availability);
        Assert.Equal(trace.Steps[eliminationIndex + 1].Summary, next.Step!.Summary);
        GameState state = session.ExportState();
        foreach (Elimination elimination in skippedStep.Eliminations)
        {
            Assert.False(session.MarksAt(elimination.CellIndex).Contains(elimination.Digit));
            Assert.True((state.Eliminations[elimination.CellIndex]
                & CandidateSet.OfDigit(elimination.Digit).Mask) != 0);
        }

        Assert.False(session.FillValidPencilMarks());
        Assert.Equal(trace.Steps[eliminationIndex + 1].Summary, session.RequestHint().Step!.Summary);

        var restored = new GameSession();
        restored.LoadSavedGame(session.CreateSavedGame("skipped-eliminations", DateTimeOffset.UtcNow));
        Assert.Equal(trace.Steps[eliminationIndex + 1].Summary, restored.RequestHint().Step!.Summary);
    }

    [Fact]
    public void RequestHint_never_shows_eliminations_for_candidates_absent_from_the_board()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.LockedCandidatesSample);
        LogicalSolveResult trace = new LogicalSolver().Solve(puzzle);
        int eliminationIndex = Array.FindIndex(trace.Steps.ToArray(), step => step.Eliminations.Count > 1);
        Assert.InRange(eliminationIndex, 0, trace.Steps.Count - 1);
        TechniqueResult stepToPartiallySkip = trace.Steps[eliminationIndex];
        Elimination visible = stepToPartiallySkip.Eliminations[^1];

        var session = new GameSession();
        session.StartGame(puzzle);
        Assert.True(session.FillValidPencilMarks());
        for (int i = 0; i < eliminationIndex; i++)
        {
            Assert.Equal(trace.Steps[i].Summary, session.RequestHint().Step!.Summary);
            Assert.True(session.ApplyHint());
        }

        Assert.True(session.ToggleMode());
        foreach (Elimination elimination in stepToPartiallySkip.Eliminations)
        {
            if (elimination != visible)
            {
                session.SelectCell(elimination.CellIndex);
                Assert.True(session.EnterDigit(elimination.Digit));
            }
        }

        Assert.True(session.ToggleMode());
        HintResult hint = session.RequestHint();

        Assert.Equal(HintAvailability.Available, hint.Availability);
        foreach (Elimination elimination in hint.Step!.Eliminations)
        {
            Assert.True(session.MarksAt(elimination.CellIndex).Contains(elimination.Digit));
        }
    }

    [Fact]
    public void FillValidPencilMarks_preserves_permanent_hint_eliminations()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.LockedCandidatesSample);
        LogicalSolveResult trace = new LogicalSolver().Solve(puzzle);
        int eliminationIndex = Array.FindIndex(trace.Steps.ToArray(), step => step.Eliminations.Count > 0);
        Assert.InRange(eliminationIndex, 0, trace.Steps.Count - 2);

        var session = new GameSession();
        session.StartGame(puzzle);
        Assert.True(session.FillValidPencilMarks());

        for (int i = 0; i <= eliminationIndex; i++)
        {
            Assert.Equal(trace.Steps[i].Summary, session.RequestHint().Step!.Summary);
            Assert.True(session.ApplyHint());
        }

        Elimination eliminated = trace.Steps[eliminationIndex].Eliminations[0];
        Assert.False(session.MarksAt(eliminated.CellIndex).Contains(eliminated.Digit));
        Assert.False(session.FillValidPencilMarks());
        Assert.False(session.MarksAt(eliminated.CellIndex).Contains(eliminated.Digit));
        Assert.Equal(trace.Steps[eliminationIndex + 1].Summary, session.RequestHint().Step!.Summary);

        Assert.True(session.Undo());
        Assert.True(session.MarksAt(eliminated.CellIndex).Contains(eliminated.Digit));
        Assert.Equal(trace.Steps[eliminationIndex].Summary, session.RequestHint().Step!.Summary);
        Assert.True(session.Redo());
        Assert.False(session.MarksAt(eliminated.CellIndex).Contains(eliminated.Digit));
        Assert.Equal(trace.Steps[eliminationIndex + 1].Summary, session.RequestHint().Step!.Summary);
    }

    [Fact]
    public void RequestHint_explains_every_situation_where_no_step_can_be_given()
    {
        var manual = new GameSession();
        manual.StartManualEntry();
        manual.SelectCell(0);
        manual.EnterDigit(5);
        HintResult notInPlay = manual.RequestHint();
        Assert.Equal(HintAvailability.NotInPlay, notInPlay.Availability);
        Assert.Null(notInPlay.Step);
        Assert.Null(manual.CurrentHint);
        Assert.NotEmpty(notInPlay.Message);
        Assert.False(manual.ApplyHint());

        var invalid = new GameSession();
        invalid.StartGame(Board.Empty());
        invalid.SelectCell(0);
        invalid.EnterDigit(5);
        invalid.SelectCell(1);
        invalid.EnterDigit(5);
        HintResult duplicate = invalid.RequestHint();
        Assert.Equal(HintAvailability.InvalidGrid, duplicate.Availability);
        Assert.Null(duplicate.Step);
        Assert.Null(invalid.CurrentHint);
        Assert.Contains("duplicate", duplicate.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Null(invalid.LastValidation); // asking for a hint is not a check
        Assert.Empty(invalid.ConflictCells);
        Assert.False(invalid.ApplyHint());

        var solved = new GameSession();
        solved.StartGame(PuzzleText.Parse(TestPuzzles.ClassicSolution));
        HintResult complete = solved.RequestHint();
        Assert.Equal(HintAvailability.AlreadySolved, complete.Availability);
        Assert.Null(complete.Step);
        Assert.Null(solved.CurrentHint);
        Assert.False(solved.ApplyHint());

        var deadEnd = new GameSession();
        deadEnd.StartGame(PuzzleText.Parse(TestPuzzles.UnsolvableConsistent));
        HintResult noSolution = deadEnd.RequestHint();
        Assert.Equal(HintAvailability.NoSolution, noSolution.Availability);
        Assert.Null(noSolution.Step);
        Assert.Null(deadEnd.CurrentHint);
        Assert.Contains("wrong", noSolution.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(deadEnd.ApplyHint());

        var empty = new GameSession();
        empty.StartGame(Board.Empty());
        HintResult stuck = empty.RequestHint();
        Assert.Equal(HintAvailability.NoTechnique, stuck.Availability);
        Assert.Null(stuck.Step);
        Assert.Null(empty.CurrentHint);
        Assert.Contains("catalogue", stuck.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(empty.ApplyHint());
    }

    [Fact]
    public void ApplyHint_places_the_digit_clears_peer_marks_and_is_undoable()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic));
        HintResult first = session.RequestHint();
        Assert.Equal(HintAvailability.Available, first.Availability);
        Placement placement = Assert.Single(first.Step!.Placements);
        int target = placement.CellIndex;
        int digit = placement.Digit;
        IReadOnlyList<int> peers = Peers.Of(target);
        int peer = Enumerable.Range(0, Board.CellCount).First(cell => cell != target && session.IsEmpty(cell) && peers.Contains(cell));
        int nonPeer = Enumerable.Range(0, Board.CellCount).First(cell => session.IsEmpty(cell) && !peers.Contains(cell));
        int otherDigit = (digit % 9) + 1;

        session.ToggleMode();
        session.SelectCell(peer);
        Assert.True(session.EnterDigit(digit));
        Assert.True(session.EnterDigit(otherDigit));
        session.SelectCell(nonPeer);
        Assert.True(session.EnterDigit(digit));
        int neutralCell = Enumerable.Range(0, Board.CellCount).First(cell => cell != target && cell != peer && cell != nonPeer);
        session.SelectCell(neutralCell);
        session.ToggleMode();

        HintResult hint = session.RequestHint();
        Assert.Equal(HintAvailability.Available, hint.Availability);
        Assert.Equal(first.Step.Summary, hint.Step!.Summary);
        Assert.Equal(placement, Assert.Single(hint.Step.Placements));

        Assert.True(session.ApplyHint());

        Assert.Equal(digit, session.ValueAt(target));
        Assert.False(session.IsGiven(target));
        Assert.Equal(CandidateSet.None, session.MarksAt(target));
        Assert.Equal(CandidateSet.Of(otherDigit), session.MarksAt(peer)); // its copy of the digit was removed
        Assert.Equal(CandidateSet.Of(digit), session.MarksAt(nonPeer)); // untouched
        Assert.Equal(target, session.SelectedCell); // moved to the placement
        Assert.Null(session.CurrentHint);
        Assert.True(session.CanUndo);
        Assert.False(session.ApplyHint()); // the hint was consumed
        Assert.Equal(digit, session.ValueAt(target));

        Assert.True(session.Undo());
        Assert.True(session.IsEmpty(target));
        Assert.Equal(CandidateSet.Of(digit, otherDigit), session.MarksAt(peer));
        Assert.Equal(CandidateSet.Of(digit), session.MarksAt(nonPeer));
        Assert.Equal(target, session.SelectedCell);
        Assert.True(session.CanRedo);

        Assert.True(session.Redo());
        Assert.Equal(digit, session.ValueAt(target));
        Assert.Equal(CandidateSet.Of(otherDigit), session.MarksAt(peer));
        Assert.Null(session.CurrentHint);
    }

    [Fact]
    public void ApplyHint_for_an_elimination_step_removes_only_the_eliminated_pencil_marks()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.LockedCandidatesSample);
        LogicalSolveResult trace = new LogicalSolver().Solve(puzzle);
        Assert.True(trace.Solved);

        int eliminationIndex = -1;
        for (int i = 0; i < trace.Steps.Count; i++)
        {
            if (trace.Steps[i].Eliminations.Count > 0)
            {
                eliminationIndex = i;
                break;
            }
        }

        Assert.True(eliminationIndex > 0, "The sample should need some eliminations after some placements.");
        TechniqueResult expectedStep = trace.Steps[eliminationIndex];

        var session = new GameSession();
        session.StartGame(puzzle);
        for (int i = 0; i < eliminationIndex; i++)
        {
            HintResult earlier = session.RequestHint();
            Assert.Equal(HintAvailability.Available, earlier.Availability);
            Assert.Equal(trace.Steps[i].Summary, earlier.Step!.Summary);
            Assert.True(session.ApplyHint());
        }

        // Give every empty cell all nine pencil marks so that every elimination is visible.
        session.ToggleMode();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (session.IsEmpty(cell))
            {
                session.SelectCell(cell);
                for (int digit = 1; digit <= 9; digit++)
                {
                    session.EnterDigit(digit);
                }
            }
        }

        session.ToggleMode();
        var eliminationCells = expectedStep.Eliminations.Select(e => e.CellIndex).ToHashSet();
        int controlCell = Enumerable.Range(0, Board.CellCount).First(cell => session.IsEmpty(cell) && !eliminationCells.Contains(cell));
        session.SelectCell(controlCell);
        var valuesBefore = new int[Board.CellCount];
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            valuesBefore[cell] = session.ValueAt(cell);
        }

        HintResult hint = session.RequestHint();
        Assert.Equal(HintAvailability.Available, hint.Availability);
        Assert.Equal(expectedStep.Summary, hint.Step!.Summary);
        Assert.Empty(hint.Step.Placements);
        Assert.NotEmpty(hint.Step.Eliminations);

        Assert.True(session.ApplyHint());

        Assert.Equal(controlCell, session.SelectedCell); // an elimination step does not move the selection
        Assert.Null(session.CurrentHint);
        Assert.True(session.CanUndo);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.Equal(valuesBefore[cell], session.ValueAt(cell));
            CandidateSet expectedMarks = CandidateSet.None;
            if (session.IsEmpty(cell))
            {
                expectedMarks = CandidateSet.All;
                foreach (Elimination elimination in expectedStep.Eliminations)
                {
                    if (elimination.CellIndex == cell)
                    {
                        expectedMarks = expectedMarks.Remove(elimination.Digit);
                    }
                }
            }

            Assert.Equal(expectedMarks, session.MarksAt(cell));
        }

        Assert.True(session.Undo());
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            CandidateSet expectedMarks = session.IsEmpty(cell) ? CandidateSet.All : CandidateSet.None;
            Assert.Equal(expectedMarks, session.MarksAt(cell));
        }
    }

    [Fact]
    public void Hint_stays_while_browsing_but_is_cleared_by_every_change_to_the_board()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked));
        Assert.NotNull(session.RequestHint().Step);
        session.SelectCell(4);
        Assert.NotNull(session.CurrentHint);
        Assert.True(session.ToggleMode());
        Assert.NotNull(session.CurrentHint); // browsing and switching mode keep the hint

        Assert.True(session.EnterDigit(7)); // pencil mark at r1c5
        Assert.Null(session.CurrentHint);
        session.ClearHint(); // harmless when already null

        Assert.NotNull(session.RequestHint().Step);
        Assert.True(session.Erase()); // erases that mark
        Assert.Null(session.CurrentHint);

        Assert.NotNull(session.RequestHint().Step);
        Assert.True(session.ToggleMode());
        session.SelectCell(2);
        Assert.True(session.EnterDigit(4)); // places a value
        Assert.Null(session.CurrentHint);

        Assert.NotNull(session.RequestHint().Step);
        Assert.True(session.Undo());
        Assert.Null(session.CurrentHint);

        Assert.NotNull(session.RequestHint().Step);
        Assert.True(session.Redo());
        Assert.Null(session.CurrentHint);

        Assert.NotNull(session.RequestHint().Step);
        Assert.True(session.Restart());
        Assert.Null(session.CurrentHint);

        Assert.NotNull(session.RequestHint().Step);
        session.ClearHint();
        Assert.Null(session.CurrentHint);
        Assert.False(session.ApplyHint());

        Assert.NotNull(session.RequestHint().Step);
        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic));
        Assert.Null(session.CurrentHint);

        Assert.NotNull(session.RequestHint().Step);
        session.StartManualEntry();
        Assert.Null(session.CurrentHint);
    }

    [Fact]
    public void ApplyHint_without_a_displayed_hint_does_nothing()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic));

        Assert.False(session.ApplyHint());
        Assert.False(session.CanUndo);
        Assert.False(session.CanRedo);

        session.StartManualEntry();
        session.SelectCell(0);
        session.EnterDigit(5);
        Assert.False(session.ApplyHint());
        Assert.Equal(5, session.ValueAt(0));
    }

    [Fact]
    public void Applying_every_hint_walks_the_logical_solver_trace_to_a_solved_grid()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.Row1Blanked);
        LogicalSolveResult trace = new LogicalSolver().Solve(puzzle);
        Assert.True(trace.Solved);
        Assert.Equal(9, trace.Steps.Count);

        var session = new GameSession();
        session.StartGame(puzzle);
        for (int i = 0; i < trace.Steps.Count; i++)
        {
            HintResult hint = session.RequestHint();
            Assert.Equal(HintAvailability.Available, hint.Availability);
            Assert.Equal(trace.Steps[i].Technique.Id, hint.Step!.Technique.Id);
            Assert.Equal(trace.Steps[i].Summary, hint.Step.Summary);
            Assert.True(session.ApplyHint());
            Assert.Null(session.CurrentHint);
        }

        Assert.True(session.IsComplete);
        Assert.True(session.IsSolved);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.Equal(trace.Board.ValueAt(cell), session.ValueAt(cell));
            Assert.Equal(cell >= 9, session.IsGiven(cell)); // only row 1 was blanked
            Assert.Equal(CandidateSet.None, session.MarksAt(cell));
        }

        HintResult after = session.RequestHint();
        Assert.Equal(HintAvailability.AlreadySolved, after.Availability);
        Assert.Null(after.Step);
        Assert.Null(session.CurrentHint);
        Assert.False(session.ApplyHint());

        Assert.True(session.Undo());
        Assert.False(session.IsComplete);
        Assert.False(session.IsSolved);
    }

    [Fact]
    public void RequestHint_reports_no_technique_when_the_catalogue_runs_out()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.BeyondCatalogueSample);
        LogicalSolveResult trace = new LogicalSolver().Solve(puzzle);
        Assert.False(trace.Solved);
        Assert.NotEmpty(trace.Steps);

        var session = new GameSession();
        session.StartGame(puzzle);
        foreach (TechniqueResult expected in trace.Steps)
        {
            HintResult hint = RequestStep(session);
            Assert.Equal(HintAvailability.Available, hint.Availability);
            Assert.Equal(expected.Summary, hint.Step!.Summary);
            Assert.True(session.ApplyHint());
        }

        HintResult stuck = session.RequestHint();
        Assert.Equal(HintAvailability.NoTechnique, stuck.Availability);
        Assert.Null(stuck.Step);
        Assert.Null(session.CurrentHint);
        Assert.Contains("more advanced technique", stuck.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(session.IsComplete);
        Assert.False(session.IsSolved);
        Assert.False(session.ApplyHint());
    }

    [Fact]
    public void Restart_clears_the_deductions_of_applied_hints_and_undo_restores_them()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.LockedCandidatesSample);
        LogicalSolveResult trace = new LogicalSolver().Solve(puzzle);
        Assert.True(trace.Solved);
        int eliminationIndex = -1;
        for (int i = 0; i < trace.Steps.Count; i++)
        {
            if (trace.Steps[i].Eliminations.Count > 0)
            {
                eliminationIndex = i;
                break;
            }
        }

        Assert.InRange(eliminationIndex, 0, trace.Steps.Count - 2);

        var session = new GameSession();
        session.StartGame(puzzle);
        for (int i = 0; i <= eliminationIndex; i++)
        {
            Assert.Equal(trace.Steps[i].Summary, RequestStep(session).Step!.Summary);
            Assert.True(session.ApplyHint());
        }

        HintResult afterDeduction = RequestStep(session);
        Assert.Equal(trace.Steps[eliminationIndex + 1].Summary, afterDeduction.Step!.Summary);

        Assert.True(session.Restart());
        Assert.Null(session.CurrentHint);
        HintResult afterRestart = session.RequestHint();
        Assert.Equal(trace.Steps[0].Summary, afterRestart.Step!.Summary);

        Assert.True(session.Undo());
        Assert.Null(session.CurrentHint);
        HintResult afterUndo = RequestStep(session);
        Assert.Equal(trace.Steps[eliminationIndex + 1].Summary, afterUndo.Step!.Summary);
    }

    [Fact]
    public void RevealSolution_fills_the_grid_with_a_valid_solution_and_can_be_undone()
    {
        Board puzzle = PuzzleText.Parse(TestPuzzles.Classic);
        Board solution = PuzzleText.Parse(TestPuzzles.ClassicSolution);
        var session = new GameSession();
        session.StartGame(puzzle);
        Assert.NotNull(session.RequestHint().Step);
        session.ToggleMode();
        session.SelectCell(2);
        session.EnterDigit(1); // a pencil mark that the reveal should wipe
        session.ToggleMode();
        session.Check(); // records a validation result

        RevealResult result = session.RevealSolution();

        Assert.Equal(RevealStatus.Revealed, result.Status);
        Assert.True(result.Revealed);
        Assert.Contains("Undo", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(session.IsComplete);
        Assert.True(session.IsSolved);
        Assert.Null(session.CurrentHint);
        Assert.Null(session.LastValidation);
        Assert.Empty(session.ConflictCells);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.Equal(solution.ValueAt(cell), session.ValueAt(cell));
            Assert.Equal(!puzzle.IsEmpty(cell), session.IsGiven(cell));
            Assert.Equal(CandidateSet.None, session.MarksAt(cell));
        }

        RevealResult again = session.RevealSolution();
        Assert.Equal(RevealStatus.AlreadySolved, again.Status);
        Assert.False(again.Revealed);

        Assert.True(session.Undo());
        Assert.False(session.IsComplete);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.Equal(puzzle.ValueAt(cell), session.ValueAt(cell));
            Assert.Equal(!puzzle.IsEmpty(cell), session.IsGiven(cell));
        }

        Assert.Equal(CandidateSet.Of(1), session.MarksAt(2));
        Assert.True(session.CanRedo);

        Assert.True(session.Redo());
        Assert.True(session.IsSolved);
        Assert.Equal(solution.ValueAt(2), session.ValueAt(2));
        Assert.Null(session.CurrentHint);
    }

    [Fact]
    public void RevealSolution_keeps_the_players_entries_and_completes_around_them()
    {
        Board solution = PuzzleText.Parse(TestPuzzles.ClassicSolution);
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked));
        session.SelectCell(0);
        Assert.True(session.EnterDigit(5));

        RevealResult result = session.RevealSolution();

        Assert.True(result.Revealed);
        Assert.True(session.IsSolved);
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Assert.Equal(solution.ValueAt(cell), session.ValueAt(cell));
        }

        Assert.False(session.IsGiven(0)); // the player's own entry stays an entry
        Assert.Equal(5, session.ValueAt(0));
        Assert.True(session.IsGiven(9)); // clues are still clues
        Assert.False(session.IsGiven(1)); // revealed blank in row 1
        Assert.True(session.IsEmpty(1) is false);
    }

    [Fact]
    public void RevealSolution_refuses_states_it_cannot_reveal_without_touching_the_board()
    {
        var manual = new GameSession();
        manual.StartManualEntry();
        manual.SelectCell(0);
        manual.EnterDigit(5);
        Assert.Equal(RevealStatus.NotInPlay, manual.RevealSolution().Status);
        Assert.Equal(5, manual.ValueAt(0));

        var invalid = new GameSession();
        invalid.StartGame(Board.Empty());
        invalid.SelectCell(0);
        invalid.EnterDigit(5);
        invalid.SelectCell(1);
        invalid.EnterDigit(5);
        RevealResult duplicates = invalid.RevealSolution();
        Assert.Equal(RevealStatus.InvalidGrid, duplicates.Status);
        Assert.Contains("duplicate", duplicates.Message, StringComparison.OrdinalIgnoreCase);
        Assert.False(invalid.IsComplete);
        Assert.Equal(5, invalid.ValueAt(1));
        Assert.Null(invalid.LastValidation); // revealing is not a check

        var solved = new GameSession();
        solved.StartGame(PuzzleText.Parse(TestPuzzles.ClassicSolution));
        Assert.Equal(RevealStatus.AlreadySolved, solved.RevealSolution().Status);
        Assert.False(solved.CanUndo);

        var deadEnd = new GameSession();
        deadEnd.StartGame(PuzzleText.Parse(TestPuzzles.UnsolvableConsistent));
        RevealResult none = deadEnd.RevealSolution();
        Assert.Equal(RevealStatus.NoSolution, none.Status);
        Assert.False(none.Revealed);
        Assert.False(deadEnd.IsComplete);
        Assert.False(deadEnd.CanUndo);
        Assert.True(deadEnd.IsEmpty(8)); // r1c9 was left untouched
        Assert.NotEmpty(none.Message);
    }

    [Fact]
    public void RevealSolution_on_an_underconstrained_grid_fills_a_solution_and_says_it_is_not_unique()
    {
        var session = new GameSession();
        session.StartManualEntry();
        session.SelectCell(0);
        session.EnterDigit(5);
        Assert.True(session.TryStartSolving(out _));

        RevealResult result = session.RevealSolution();

        Assert.True(result.Revealed);
        Assert.Contains("more than one solution", result.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(session.IsComplete);
        Assert.True(session.IsSolved);
        Assert.True(session.IsGiven(0));
        Assert.Equal(5, session.ValueAt(0));

        Assert.True(session.Undo());
        Assert.False(session.IsComplete);
        Assert.True(session.IsGiven(0));
        Assert.Equal(5, session.ValueAt(0));
        Assert.True(session.IsEmpty(1));
    }
}
