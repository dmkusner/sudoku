using Sudoku.Core.Generation;
using Sudoku.Core.Model;
using Sudoku.Core.Play;
using Sudoku.Core.Parsing;
using Sudoku.Core.Solving;

namespace Sudoku.Core.Tests;

public class SavedGameTests
{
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
    public void StartGame_records_metadata_and_manual_entry_is_marked_manual()
    {
        var session = new GameSession();
        var metadata = GameMetadata.Generated(Difficulty.Subsets);

        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic), metadata);

        Assert.Same(metadata, session.Metadata);
        Assert.Equal(TestPuzzles.Classic, session.PuzzleText);
        Assert.False(session.SolutionRevealed);

        session.StartManualEntry();
        Assert.NotNull(session.Metadata);
        Assert.Equal(PuzzleSource.Manual, session.Metadata.Source);
        session.SelectCell(0);
        session.EnterDigit(5);
        Assert.True(session.TryStartSolving(out _));
        Assert.Equal(PuzzleSource.Manual, session.Metadata!.Source);
        Assert.Equal("5........" + new string('.', 72), session.PuzzleText);

        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic));
        Assert.Null(session.Metadata);
    }

    [Fact]
    public void ExportState_and_LoadState_round_trip_all_persistent_fields()
    {
        var source = new GameSession();
        var metadata = GameMetadata.Generated(Difficulty.Subsets);
        source.StartGame(PuzzleText.Parse(TestPuzzles.Classic), metadata);
        source.SelectCell(2);
        Assert.True(source.EnterDigit(4));
        Assert.True(source.ToggleMode());
        source.SelectCell(3);
        Assert.True(source.EnterDigit(7));
        Assert.True(source.EnterDigit(9));
        Assert.True(source.ToggleMode());
        int amber = ColoringPalette.ColorIndex(0, 0);
        int pink = ColoringPalette.ColorIndex(1, 1);
        Assert.True(source.ToggleCellColor(2, amber));
        Assert.True(source.ToggleCandidateColor(3, 5, pink));
        source.SelectCell(40);

        GameState state = source.ExportState();

        // Export is a deep copy.
        Assert.True(source.EnterDigit(6));
        Assert.Equal(4, state.Values[2]);
        Assert.Equal(CandidateSet.Of(7, 9).Mask, state.Marks[3]);
        Assert.Equal(40, state.SelectedCell);
        Assert.Equal(EntryMode.Value, state.Mode);
        Assert.Equal(GamePhase.Playing, state.Phase);
        Assert.False(state.SolutionRevealed);

        var restored = new GameSession();
        restored.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked));
        restored.LoadState(state, metadata);

        Assert.Equal(TestPuzzles.Classic, restored.PuzzleText);
        Assert.Same(metadata, restored.Metadata);
        Assert.Equal(4, restored.ValueAt(2));
        Assert.False(restored.IsGiven(2));
        Assert.Equal(CandidateSet.Of(7, 9), restored.MarksAt(3));
        Assert.Equal(amber, restored.CellColorAt(2));
        Assert.Equal(pink, restored.CandidateColorAt(3, 5));
        Assert.Equal(40, restored.SelectedCell);
        Assert.Equal(EntryMode.Value, restored.Mode);
        Assert.Equal(GamePhase.Playing, restored.Phase);
        Assert.False(restored.SolutionRevealed);
        Assert.False(restored.CanUndo);
        Assert.False(restored.CanRedo);
        Assert.Null(restored.CurrentHint);
        Assert.Null(restored.LastValidation);

        // Restoring also copies arrays instead of aliasing the caller's state.
        state.Values[2] = 9;
        state.Marks[3] = 0;
        Assert.Equal(4, restored.ValueAt(2));
        Assert.Equal(CandidateSet.Of(7, 9), restored.MarksAt(3));
    }

    [Fact]
    public void ExportState_and_LoadState_preserve_pencil_mode_entry_phase_and_revealed_flag()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic), GameMetadata.Generated(Difficulty.SinglesOnly));
        Assert.True(session.ToggleMode());
        session.SelectCell(10);
        Assert.True(session.EnterDigit(3));

        GameState pencilState = session.ExportState();
        var restored = new GameSession();
        restored.StartGame(Board.Empty());
        restored.LoadState(pencilState, session.Metadata);

        Assert.Equal(EntryMode.PencilMark, restored.Mode);
        Assert.Equal(GamePhase.Playing, restored.Phase);
        Assert.Equal(CandidateSet.Of(3), restored.MarksAt(10));

        var entry = new GameSession();
        entry.StartManualEntry();
        entry.SelectCell(0);
        entry.EnterDigit(5);
        GameState entryState = entry.ExportState();
        var entryRestored = new GameSession();
        entryRestored.StartGame(Board.Empty());
        entryRestored.LoadState(entryState, entry.Metadata);

        Assert.Equal(GamePhase.EnteringPuzzle, entryRestored.Phase);
        Assert.Equal(PuzzleSource.Manual, entryRestored.Metadata!.Source);
        Assert.True(entryRestored.IsGiven(0));
        Assert.Equal(5, entryRestored.ValueAt(0));

        var revealed = new GameSession();
        revealed.StartGame(PuzzleText.Parse(TestPuzzles.Classic));
        RevealResult result = revealed.RevealSolution();
        Assert.True(result.Revealed);
        Assert.True(revealed.SolutionRevealed);

        GameState revealedState = revealed.ExportState();
        var revealedRestored = new GameSession();
        revealedRestored.StartGame(PuzzleText.Parse(TestPuzzles.Classic));
        revealedRestored.LoadState(revealedState, revealed.Metadata);
        Assert.True(revealedRestored.SolutionRevealed);
        Assert.True(revealedRestored.IsSolved);
    }

    [Fact]
    public void RevealSolution_flag_is_undoable_and_redoable()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Classic));

        Assert.True(session.RevealSolution().Revealed);
        Assert.True(session.SolutionRevealed);

        Assert.True(session.Undo());
        Assert.False(session.SolutionRevealed);
        Assert.False(session.IsSolved);

        Assert.True(session.Redo());
        Assert.True(session.SolutionRevealed);
        Assert.True(session.IsSolved);

        // Restarting clears the revealed grid and flag; undo brings the revealed state back.
        Assert.True(session.Restart());
        Assert.False(session.SolutionRevealed);
        Assert.False(session.IsSolved);
        Assert.True(session.Undo());
        Assert.True(session.SolutionRevealed);
        Assert.True(session.IsSolved);
    }

    [Fact]
    public void Saved_game_round_trip_preserves_applied_hint_elimination_ledger()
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

        var source = new GameSession();
        source.StartGame(puzzle, GameMetadata.Generated(Difficulty.LockedCandidates));
        for (int i = 0; i <= eliminationIndex; i++)
        {
            Assert.Equal(trace.Steps[i].Summary, RequestStep(source).Step!.Summary);
            Assert.True(source.ApplyHint());
        }

        SavedGame saved = source.CreateSavedGame("with-ledger", DateTimeOffset.UtcNow);
        Assert.Contains(saved.State.Eliminations, mask => mask != 0);

        var restored = new GameSession();
        restored.LoadSavedGame(saved);

        HintResult next = RequestStep(restored);
        Assert.Equal(HintAvailability.Available, next.Availability);
        Assert.Equal(trace.Steps[eliminationIndex + 1].Summary, next.Step!.Summary);
    }

    [Fact]
    public void CreateSavedGame_captures_clues_state_and_metadata_and_LoadSavedGame_restores_them()
    {
        var date = new DateOnly(2026, 12, 31);
        var metadata = GameMetadata.Daily(date, Difficulty.SinglesOnly);
        var source = new GameSession();
        source.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked), metadata);
        source.SelectCell(0);
        Assert.True(source.EnterDigit(5));
        Assert.True(source.ToggleMode());
        source.SelectCell(1);
        Assert.True(source.EnterDigit(3));
        source.SelectCell(2);
        Assert.True(source.EnterDigit(4));
        source.SelectCell(3);
        Assert.True(source.EnterDigit(6));
        Assert.True(source.EnterDigit(7));
        Assert.True(source.ToggleMode());
        Assert.True(source.ToggleCellColor(0, ColoringPalette.ColorIndex(2, 0)));
        Assert.True(source.ToggleCandidateColor(1, 3, ColoringPalette.ColorIndex(3, 1)));
        source.SelectCell(5);
        var savedAt = new DateTimeOffset(2026, 12, 31, 9, 30, 0, TimeSpan.Zero);

        SavedGame saved = source.CreateSavedGame("save-1", savedAt);

        Assert.Equal("save-1", saved.Id);
        Assert.Equal(savedAt, saved.SavedAtUtc);
        Assert.Same(metadata, saved.Metadata);
        Assert.Equal(TestPuzzles.Row1Blanked, saved.Puzzle);
        Assert.Equal(72, saved.ClueCount);
        Assert.False(saved.IsComplete);
        Assert.Equal(5, saved.State.Values[0]);
        Assert.False(saved.State.Givens[0]);
        Assert.Equal(CandidateSet.Of(6, 7).Mask, saved.State.Marks[3]);
        Assert.Equal(5, saved.State.SelectedCell);

        // Saving must not expose the live arrays to later edits.
        source.SelectCell(4);
        Assert.True(source.EnterDigit(7));
        Assert.Equal(0, saved.State.Values[4]);

        var restored = new GameSession();
        restored.StartGame(PuzzleText.Parse(TestPuzzles.Classic));
        restored.LoadSavedGame(saved);

        Assert.Equal(TestPuzzles.Row1Blanked, restored.PuzzleText);
        Assert.Equal(PuzzleSource.Daily, restored.Metadata!.Source);
        Assert.Equal(date, restored.Metadata.DailyDate);
        Assert.Equal(Difficulty.SinglesOnly, restored.Metadata.Difficulty);
        Assert.Equal(5, restored.ValueAt(0));
        Assert.Equal(CandidateSet.Of(6, 7), restored.MarksAt(3));
        Assert.Equal(ColoringPalette.ColorIndex(2, 0), restored.CellColorAt(0));
        Assert.Equal(ColoringPalette.ColorIndex(3, 1), restored.CandidateColorAt(1, 3));
        Assert.Equal(5, restored.SelectedCell);
        Assert.False(restored.CanUndo);
        Assert.False(restored.CanRedo);
        Assert.Null(restored.CurrentHint);
    }

    [Fact]
    public void SavedGame_reports_complete_state_and_clue_count()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.ClassicSolution));

        SavedGame saved = session.CreateSavedGame("solved", DateTimeOffset.UtcNow);

        Assert.True(saved.IsComplete);
        Assert.Equal(81, saved.ClueCount);
    }

    [Fact]
    public void LoadSavedGame_rejects_malformed_or_mismatched_data_without_changing_the_session()
    {
        var session = new GameSession();
        session.StartGame(PuzzleText.Parse(TestPuzzles.Row1Blanked));
        session.SelectCell(0);
        Assert.True(session.EnterDigit(5));
        session.SelectCell(2);
        Assert.True(session.EnterDigit(4));
        SavedGame valid = session.CreateSavedGame("valid", DateTimeOffset.UtcNow);
        string beforePuzzle = session.PuzzleText;
        int beforeSelected = session.SelectedCell;
        int beforeValue2 = session.ValueAt(2);

        Assert.Throws<ArgumentException>(() => session.CreateSavedGame(" ", DateTimeOffset.UtcNow));
        Assert.Throws<ArgumentNullException>(() => session.LoadSavedGame(null!));

        SavedGame badPuzzleText = valid with { Puzzle = "not-a-puzzle" };
        Assert.Throws<ArgumentException>(() => session.LoadSavedGame(badPuzzleText));

        SavedGame mismatchedPuzzle = valid with { Puzzle = TestPuzzles.Classic };
        Assert.Throws<ArgumentException>(() => session.LoadSavedGame(mismatchedPuzzle));

        SavedGame shortValues = valid with
        {
            State = valid.State with { Values = new int[10] },
        };
        Assert.Throws<ArgumentException>(() => session.LoadSavedGame(shortValues));

        SavedGame nullArrays = valid with
        {
            State = valid.State with { Values = null! },
        };
        Assert.Throws<ArgumentException>(() => session.LoadSavedGame(nullArrays));

        SavedGame badSelection = valid with
        {
            State = valid.State with { SelectedCell = Board.CellCount },
        };
        Assert.Throws<ArgumentException>(() => session.LoadSavedGame(badSelection));

        SavedGame badValue = valid with
        {
            State = valid.State with { Values = Replace(valid.State.Values, 2, 12) },
        };
        Assert.Throws<ArgumentException>(() => session.LoadSavedGame(badValue));

        SavedGame emptyGiven = valid with
        {
            State = valid.State with { Givens = Replace(valid.State.Givens, 2, true) },
        };
        Assert.Throws<ArgumentException>(() => session.LoadSavedGame(emptyGiven));

        SavedGame badMask = valid with
        {
            State = valid.State with { Marks = Replace(valid.State.Marks, 2, (ushort)0x200) },
        };
        Assert.Throws<ArgumentException>(() => session.LoadSavedGame(badMask));

        SavedGame badColor = valid with
        {
            State = valid.State with
            {
                CellColors = Replace(valid.State.CellColors, 2, ColoringPalette.ColorCount),
            },
        };
        Assert.Throws<ArgumentException>(() => session.LoadSavedGame(badColor));

        SavedGame badCandidateColor = valid with
        {
            State = valid.State with
            {
                CandidateColors = Replace(
                    valid.State.CandidateColors,
                    0,
                    ColoringPalette.ColorCount),
            },
        };
        Assert.Throws<ArgumentException>(() => session.LoadSavedGame(badCandidateColor));

        Assert.Equal(beforePuzzle, session.PuzzleText);
        Assert.Equal(beforeSelected, session.SelectedCell);
        Assert.Equal(beforeValue2, session.ValueAt(2));
    }

    private static T[] Replace<T>(T[] source, int index, T value)
    {
        var copy = (T[])source.Clone();
        copy[index] = value;
        return copy;
    }
}
