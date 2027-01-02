using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Solving;
using Sudoku.Core.Techniques;
using Sudoku.Core.Validation;

namespace Sudoku.Core.Play;

/// <summary>Where a session is in setting up or playing a puzzle.</summary>
public enum GamePhase
{
    /// <summary>Normal play: the clues are locked and the player fills in the rest.</summary>
    Playing,

    /// <summary>Transcribing a puzzle by hand: every digit entered becomes a locked clue.</summary>
    EnteringPuzzle,
}

/// <summary>What a digit key does during normal play.</summary>
public enum EntryMode
{
    /// <summary>Place the digit as the cell's answer.</summary>
    Value,

    /// <summary>Toggle the digit as a pencil mark in the cell.</summary>
    PencilMark,
}

/// <summary>
/// The state of one game in progress: the grid (clues and player entries), pencil marks,
/// selection, input mode, undo/redo history, and the result of the last check.
/// No UI dependencies, so the whole rules layer is unit-testable.
/// </summary>
public sealed class GameSession
 
{
    private static readonly LogicalSolver HintSolver = new();

    private readonly int[] _values = new int[Board.CellCount];
    private readonly bool[] _givens = new bool[Board.CellCount];
    private readonly ushort[] _marks = new ushort[Board.CellCount];

    // Player scratch coloring: index into ColoringPalette.Pairs' colors, -1 = uncolored.
    // Cell colors live in _cellColors[cell]; candidate colors in _candidateColors[cell * 9 + digit - 1].
    private readonly int[] _cellColors = CreateUncolored(Board.CellCount);
    private readonly int[] _candidateColors = CreateUncolored(Board.CellCount * Board.Size);

    // Candidates ruled out by applied hints. Kept so later hint searches build on earlier
    // deductions instead of recomputing them from scratch; part of undo/redo history.
    private readonly ushort[] _eliminations = new ushort[Board.CellCount];
    private readonly List<Snapshot> _undo = [];
    private readonly List<Snapshot> _redo = [];
    private HashSet<int> _conflictCells = [];

    /// <summary>An empty, editable board in normal play.</summary>
    public GameSession()
    {
    }

    public GamePhase Phase { get; private set; } = GamePhase.Playing;

    public EntryMode Mode { get; private set; } = EntryMode.Value;

    /// <summary>The selected cell. Always a valid cell index; starts at r1c1.</summary>
    public int SelectedCell { get; private set; }

    public bool CanUndo => _undo.Count > 0;

    public bool CanRedo => _redo.Count > 0;

    /// <summary>True when the player has placed a value or pencil mark (clues entered in manual entry do not count).&lt;/summary&gt;
    public bool HasPlayerWork
    {
        get
        {
            for (int cell = 0; cell < Board.CellCount; cell++)
            {
                if (MarkedOrFilledByPlayer(cell))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>The result of the last <see cref="Check"/>, or null if no check is current.</summary>
    public ValidationReport? LastValidation { get; private set; }

    /// <summary>Cells taking part in a conflict reported by the last <see cref="Check"/>.</summary>
    public IReadOnlySet<int> ConflictCells => _conflictCells;

    /// <summary>
    /// The hint currently on display, or null. Only ever holds an available step; it is
    /// cleared by any board change, by undo/redo, by <see cref="ApplyHint"/>, and by
    /// <see cref="ClearHint"/>. Changing the selection or the entry mode keeps it.
    /// </summary>
    public HintResult? CurrentHint { get; private set; }

    public bool IsComplete
    {
        get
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
    }

    /// <summary>True when every cell is filled and no digit is duplicated. Does not affect <see cref="LastValidation"/>.</summary>
    public bool IsSolved => IsComplete && ConsistencyChecker.Check(BuildBoard()).IsSolved;

    /// <summary>What puzzle is being played (generated, daily, or manual), or null for a bare session.</summary>
    public GameMetadata? Metadata { get; private set; }

    /// <summary>True once <see cref="RevealSolution"/> has filled the grid; undo restores the previous value.</summary>
    public bool SolutionRevealed { get; private set; }

    /// <summary>The original clues as an 81-character puzzle string; player entries and marks are omitted.</summary>
    public string PuzzleText
    {
        get
        {
            var chars = new char[Board.CellCount];
            for (int cell = 0; cell < Board.CellCount; cell++)
            {
                chars[cell] = _givens[cell] && _values[cell] != 0
                    ? (char)('0' + _values[cell])
                    : '.';
            }

            return new string(chars);
        }
    }

    public int ValueAt(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return _values[cellIndex];
    }

    public bool IsGiven(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return _givens[cellIndex];
    }

    /// <summary>The player's palette color index for a cell, or null when the cell is uncolored.</summary>
    public int? CellColorAt(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return _cellColors[cellIndex] < 0 ? null : _cellColors[cellIndex];
    }

    /// <summary>The player's palette color index for a candidate, or null when it is uncolored.</summary>
    public int? CandidateColorAt(int cellIndex, int digit)
    {
        ValidateCellIndex(cellIndex);
        ValidateDigit(digit);
        int color = _candidateColors[CandidateColorSlot(cellIndex, digit)];
        return color < 0 ? null : color;
    }

    /// <summary>True when at least one cell or candidate has a player color.</summary>
    public bool HasColoring
    {
        get
        {
            foreach (int color in _cellColors)
            {
                if (color >= 0)
                {
                    return true;
                }
            }

            foreach (int color in _candidateColors)
            {
                if (color >= 0)
                {
                    return true;
                }
            }

            return false;
        }
    }

    public bool IsEmpty(int cellIndex) => ValueAt(cellIndex) == 0;

    /// <summary>The player's pencil marks in a cell.</summary>
    public CandidateSet MarksAt(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return new CandidateSet(_marks[cellIndex]);
    }

    /// <summary>Starts a game from a puzzle: every placed digit in <paramref name="puzzle"/> becomes a locked clue.</summary>
    public void StartGame(Board puzzle, GameMetadata? metadata = null)
    {
        ArgumentNullException.ThrowIfNull(puzzle);

        Array.Clear(_values);
        Array.Clear(_givens);
        Array.Clear(_marks);
        Array.Clear(_eliminations);
        Metadata = metadata;
        SolutionRevealed = false;
        ClearColoringArrays();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            int value = puzzle.ValueAt(cell);
            if (value != 0)
            {
                _values[cell] = value;
                _givens[cell] = true;
            }
        }

        Phase = GamePhase.Playing;
        Mode = EntryMode.Value;
        ResetHistory();
        ClearTransientState();
        SelectedCell = FindFirstEmptyCell() ?? 0;
    }

    /// <summary>Switches to an empty grid for typing in a puzzle. Digits entered become locked clues.</summary>
    public void StartManualEntry()
    {
        Array.Clear(_values);
        Array.Clear(_givens);
        Array.Clear(_marks);
        Array.Clear(_eliminations);
        ClearColoringArrays();
        Metadata = GameMetadata.Manual;
        SolutionRevealed = false;
        Phase = GamePhase.EnteringPuzzle;
        Mode = EntryMode.Value;
        ResetHistory();
        ClearTransientState();
        SelectedCell = 0;
    }

    /// <summary>
    /// Leaves manual entry and starts playing. Fails (keeping entry mode and recording the
    /// validation report) if the entered clues contain duplicate digits.
    /// </summary>
    public bool TryStartSolving(out string? error)
    {
        if (Phase != GamePhase.EnteringPuzzle)
        {
            error = "The grid is not in manual entry mode.";
            return false;
        }

        ValidationReport report = ConsistencyChecker.Check(BuildBoard());
        if (!report.IsConsistent)
        {
            SetValidation(report);
            error = report.Conflicts.Count == 1
                ? "There is a duplicate digit in the grid. Fix it before starting."
                : $"There are {report.Conflicts.Count} duplicate conflicts in the grid. Fix them before starting.";
            return false;
        }

        Phase = GamePhase.Playing;
        Mode = EntryMode.Value;
        Array.Clear(_eliminations);
        SolutionRevealed = false;
        ResetHistory();
        ClearTransientState();
        if (!IsEmpty(SelectedCell))
        {
            SelectedCell = FindFirstEmptyCell() ?? SelectedCell;
        }

        error = null;
        return true;
    }

    public void SelectCell(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        SelectedCell = cellIndex;
    }

    /// <summary>
    /// Applies a digit to the selected cell, according to the phase and mode:
    /// in manual entry it becomes a clue; in normal play it toggles a pencil mark in
    /// pencil mode, or places the value in value mode (clearing that digit's marks from
    /// the cell and its peers). Returns false when the input has no effect.
    /// </summary>
    public bool EnterDigit(int digit)
    {
        if (digit is < 1 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(digit), digit, "A digit must be between 1 and 9.");
        }

        int cell = SelectedCell;

        if (Phase == GamePhase.EnteringPuzzle)
        {
            if (_values[cell] == digit)
            {
                return false;
            }

            PushUndo();
            _values[cell] = digit;
            _givens[cell] = true;
            _marks[cell] = 0;
            ClearTransientState();
            return true;
        }

        if (_givens[cell])
        {
            return false;
        }

        if (Mode == EntryMode.PencilMark)
        {
            if (_values[cell] != 0)
            {
                return false;
            }

            PushUndo();
            _marks[cell] ^= CandidateSet.OfDigit(digit).Mask;
            ClearTransientState();
            return true;
        }

        if (_values[cell] == digit)
        {
            return false;
        }

        PushUndo();
        _values[cell] = digit;
        _marks[cell] = 0;
        ushort bit = CandidateSet.OfDigit(digit).Mask;
        foreach (int peer in Peers.Of(cell))
        {
            _marks[peer] &= (ushort)~bit;
        }

        ClearTransientState();
        return true;
    }

    /// <summary>
    /// Erases at the selected cell: a clue during manual entry, or (during play) the
    /// player's value, or failing that all pencil marks. Locked clues are never erased.
    /// </summary>
    public bool Erase()
    {
        int cell = SelectedCell;

        if (Phase == GamePhase.EnteringPuzzle)
        {
            if (_values[cell] == 0)
            {
                return false;
            }

            PushUndo();
            _values[cell] = 0;
            _givens[cell] = false;
            _marks[cell] = 0;
            ClearTransientState();
            return true;
        }

        if (_givens[cell])
        {
            return false;
        }

        if (_values[cell] != 0)
        {
            PushUndo();
            _values[cell] = 0;
            _marks[cell] = 0;
            ClearTransientState();
            return true;
        }

        if (_marks[cell] != 0)
        {
            PushUndo();
            _marks[cell] = 0;
            ClearTransientState();
            return true;
        }

        return false;
    }

    /// <summary>Toggles between entering values and pencil marks. Only available during normal play.</summary>
    public bool ToggleMode()
    {
        if (Phase != GamePhase.Playing)
        {
            return false;
        }

        Mode = Mode == EntryMode.Value ? EntryMode.PencilMark : EntryMode.Value;
        return true;
    }

    /// <summary>Clears all player entries and pencil marks, keeping the clues. Undoable.</summary>
    public bool Restart()
    {
        if (Phase != GamePhase.Playing)
        {
            return false;
        }

        if (!HasPlayerWork && !HasColoring)
        {
            return false;
        }

        PushUndo();
        Array.Clear(_eliminations);
        ClearColoringArrays();
        SolutionRevealed = false;
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!_givens[cell])
            {
                _values[cell] = 0;
            }

            _marks[cell] = 0;
        }

        ClearTransientState();
        return true;
    }

    public bool Undo()
    {
        if (_undo.Count == 0)
        {
            return false;
        }

        _redo.Add(Capture());
        Snapshot previous = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        bool boardChanged = ChangesBoard(previous);
        Restore(previous);
        if (boardChanged)
        {
            ClearTransientState();
        }

        return true;
    }

    public bool Redo()
    {
        if (_redo.Count == 0)
        {
            return false;
        }

        _undo.Add(Capture());
        Snapshot next = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        bool boardChanged = ChangesBoard(next);
        Restore(next);
        if (boardChanged)
        {
            ClearTransientState();
        }

        return true;
    }

    /// <summary>
    /// Checks the current grid for duplicate digits on demand. The conflicting cells stay
    /// available via <see cref="ConflictCells"/> until the next board change.
    /// </summary>
    public ValidationReport Check()
    {
        ValidationReport report = ConsistencyChecker.Check(BuildBoard());
        SetValidation(report);
        return report;
    }

    /// <summary>
    /// Finds the simplest next step and puts it on display (<see cref="CurrentHint"/>).
    /// Candidate-elimination steps are shown only when all their targets are currently
    /// marked. Missing eliminations are recorded and skipped; if an empty cell has no
    /// marks, valid candidates are filled first. Placement steps are shown regardless
    /// of pencil marks. When no step is available, the returned result explains why.
    /// </summary>
    public HintResult RequestHint()
    {
        if (Phase != GamePhase.Playing)
        {
            CurrentHint = null;
            return new HintResult(
                HintAvailability.NotInPlay,
                null,
                "Finish entering the puzzle and start solving before asking for a hint.");
        }

        Board board = BuildBoard();
        if (!ConsistencyChecker.Check(board).IsConsistent)
        {
            CurrentHint = null;
            return new HintResult(
                HintAvailability.InvalidGrid,
                null,
                "The grid has duplicate digits. Use Check for mistakes to find them, then fix them before asking for a hint.");
        }

        if (board.IsComplete())
        {
            CurrentHint = null;
            return new HintResult(HintAvailability.AlreadySolved, null, "The puzzle is already solved - nothing left to hint.");
        }

        if (ExactSolver.Solve(board).Count == SolutionCount.None)
        {
            CurrentHint = null;
            return new HintResult(
                HintAvailability.NoSolution,
                null,
                "No valid solution can be reached from this grid, so some entries must be wrong. Undo recent entries or use Check for mistakes.");
        }

        CurrentHint = null;
        while (true)
        {
            TechniqueResult? step = HintSolver.FindNextStep(BuildHintBoard());
            if (step is null)
            {
                return new HintResult(
                    HintAvailability.NoTechnique,
                    null,
                    "No technique in the current hint catalogue applies here. This position needs a more advanced technique than the app knows yet.");
            }

            if (step.Placements.Count > 0 || step.Eliminations.Count == 0)
            {
                CurrentHint = new HintResult(HintAvailability.Available, step, step.Summary);
                return CurrentHint;
            }

            if (HasEmptyCellWithoutMarks())
            {
                FillValidPencilMarks();
                return new HintResult(
                    HintAvailability.PencilMarksFilled,
                    null,
                    "Filled in missing valid pencil marks across the puzzle. Ask for a hint again.");
            }

            Elimination[] missing = step.Eliminations
                .Where(elimination =>
                    !new CandidateSet(_marks[elimination.CellIndex]).Contains(elimination.Digit))
                .ToArray();
            if (missing.Length == 0)
            {
                CurrentHint = new HintResult(HintAvailability.Available, step, step.Summary);
                return CurrentHint;
            }

            foreach (Elimination elimination in missing)
            {
                _eliminations[elimination.CellIndex] |= CandidateSet.OfDigit(elimination.Digit).Mask;
            }
        }
    }

    /// <summary>
    /// Replaces pencil marks with every candidate allowed by the placed digits and
    /// permanent hint deductions. The change is a single undoable move.
    /// </summary>
    public bool FillValidPencilMarks()
    {
        if (Phase != GamePhase.Playing)
        {
            return false;
        }

        Board board = BuildHintBoard();
        var marks = new ushort[Board.CellCount];
        bool changed = false;
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            marks[cell] = board.CandidatesAt(cell).Mask;
            changed |= _marks[cell] != marks[cell];
        }

        if (!changed)
        {
            return false;
        }

        PushUndo();
        Array.Copy(marks, _marks, Board.CellCount);
        ClearTransientState();
        return true;
    }

    /// <summary>Removes the hint on display, if any. Does not touch the board or history.</summary>
    public void ClearHint() => CurrentHint = null;

    /// <summary>
    /// Applies the hint on display as a single undoable move: placements are written to
    /// the grid (clearing the digit from peers' pencil marks, as manual entry does) and
    /// eliminations remove the eliminated candidates from the affected pencil marks.
    /// The selection moves to the first placement, if the step places anything. Returns
    /// false when there is no hint on display (or manual entry is in progress).
    /// </summary>
    public bool ApplyHint()
    {
        if (Phase != GamePhase.Playing || CurrentHint is not { Step: { HasEffect: true } step })
        {
            return false;
        }

        PushUndo();
        foreach (Placement placement in step.Placements)
        {
            int cell = placement.CellIndex;
            if (_values[cell] != 0)
            {
                continue;
            }

            _values[cell] = placement.Digit;
            _marks[cell] = 0;
            ushort bit = CandidateSet.OfDigit(placement.Digit).Mask;
            foreach (int peer in Peers.Of(cell))
            {
                _marks[peer] &= (ushort)~bit;
            }
        }

        foreach (Elimination elimination in step.Eliminations)
        {
            if (_values[elimination.CellIndex] == 0)
            {
                ushort bit = CandidateSet.OfDigit(elimination.Digit).Mask;
                _marks[elimination.CellIndex] &= (ushort)~bit;
                _eliminations[elimination.CellIndex] |= bit;
            }
        }

        if (step.Placements.Count > 0)
        {
            SelectedCell = step.Placements[0].CellIndex;
        }

        ClearTransientState();
        return true;
    }

    /// <summary>Validates that a cell index is within bounds.</summary>
    private void ValidateCellIndex(int cell)
    {
        if (cell < 0 || cell >= Board.CellCount)
        {
            throw new ArgumentOutOfRangeException(nameof(cell));
        }
    }

    /// <summary>
    /// Fills every empty cell from a valid completion of the current grid, as one
    /// undoable move. Works from the grid as it stands (player entries are kept), refuses
    /// grids with duplicate digits or no completion, and clears all pencil marks, the
    /// current hint, and any validation result. The revealed digits are player entries,
    /// not clues.
    /// </summary>
    public RevealResult RevealSolution()
    {
        if (Phase != GamePhase.Playing)
        {
            return new RevealResult(RevealStatus.NotInPlay, "Finish entering the puzzle and start solving before revealing the solution.");
        }

        Board board = BuildBoard();
        if (!ConsistencyChecker.Check(board).IsConsistent)
        {
            return new RevealResult(RevealStatus.InvalidGrid, "The grid has duplicate digits. Use Check for mistakes to find them, then fix them before revealing the solution.");
        }

        if (board.IsComplete())
        {
            return new RevealResult(RevealStatus.AlreadySolved, "The puzzle is already solved.");
        }

        SolveResult solved = ExactSolver.Solve(board);
        if (solved.Count == SolutionCount.None || solved.Solution is null)
        {
            return new RevealResult(RevealStatus.NoSolution, "No valid solution can be reached from this grid, so some entries must be wrong. Undo recent entries or use Check for mistakes.");
        }

        PushUndo();
        Array.Clear(_eliminations);
        ClearColoringArrays();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            _marks[cell] = 0;
            if (_values[cell] == 0)
            {
                _values[cell] = solved.Solution.ValueAt(cell);
            }
        }

        SolutionRevealed = true;
        ClearTransientState();
        return solved.Count == SolutionCount.Multiple
            ? new RevealResult(RevealStatus.Revealed, "Solution revealed - note that this grid has more than one solution. Undo brings your grid back.")
            : new RevealResult(RevealStatus.Revealed, "Solution revealed. Undo brings your grid back.");
    }

    /// <summary>A deep copy of the full persistent game state.</summary>
    public GameState ExportState() => new(
        (int[])_values.Clone(),
        (bool[])_givens.Clone(),
        (ushort[])_marks.Clone(),
        (ushort[])_eliminations.Clone(),
        (int[])_cellColors.Clone(),
        (int[])_candidateColors.Clone(),
        SelectedCell,
        Mode,
        Phase,
        SolutionRevealed);

    /// <summary>
    /// Replaces the session with a previously exported state. Undo/redo history and
    /// transient state (hint, validation) are cleared. Throws <see cref="ArgumentException"/>
    /// when the state is malformed.
    /// </summary>
    public void LoadState(GameState state, GameMetadata? metadata)
    {
        ArgumentNullException.ThrowIfNull(state);
        ValidateState(state);

        Array.Copy(state.Values, _values, Board.CellCount);
        Array.Copy(state.Givens, _givens, Board.CellCount);
        Array.Copy(state.Marks, _marks, Board.CellCount);
        Array.Copy(state.Eliminations, _eliminations, Board.CellCount);
        Array.Copy(state.CellColors, _cellColors, Board.CellCount);
        Array.Copy(state.CandidateColors, _candidateColors, _candidateColors.Length);
        SelectedCell = state.SelectedCell;
        Mode = state.Mode;
        Phase = state.Phase;
        SolutionRevealed = state.SolutionRevealed;
        Metadata = metadata;
        ResetHistory();
        ClearTransientState();
    }

    /// <summary>Captures the current game for saving under an id and timestamp.</summary>
    public SavedGame CreateSavedGame(string id, DateTimeOffset savedAtUtc)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("A saved game needs a non-empty id.", nameof(id));
        }

        return new SavedGame(id, savedAtUtc, Metadata, PuzzleText, ExportState());
    }

    /// <summary>
    /// Restores a saved game, validating its state and that the stored puzzle clues match.
    /// Throws <see cref="ArgumentException"/> for malformed or inconsistent data.
    /// </summary>
    public void LoadSavedGame(SavedGame savedGame)
    {
        ArgumentNullException.ThrowIfNull(savedGame);
        ValidateState(savedGame.State);

        if (!Sudoku.Core.Parsing.PuzzleText.TryParse(savedGame.Puzzle, out Board? clues, out string? error))
        {
            throw new ArgumentException($"Saved game puzzle is invalid: {error}", nameof(savedGame));
        }

        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            int expected = savedGame.State.Givens[cell] ? savedGame.State.Values[cell] : 0;
            if (clues.ValueAt(cell) != expected)
            {
                throw new ArgumentException("Saved game puzzle clues do not match its state.", nameof(savedGame));
            }
        }

        LoadState(savedGame.State, savedGame.Metadata);
    }

    private static void ValidateState(GameState state)
    {
        if (state.Values is null
            || state.Givens is null
            || state.Marks is null
            || state.Eliminations is null
            || state.CellColors is null
            || state.CandidateColors is null)
        {
            throw new ArgumentException("Saved game state is missing arrays.", nameof(state));
        }

        if (state.Values.Length != Board.CellCount
            || state.Givens.Length != Board.CellCount
            || state.Marks.Length != Board.CellCount
            || state.Eliminations.Length != Board.CellCount
            || state.CellColors.Length != Board.CellCount)
        {
            throw new ArgumentException("Saved game state has an invalid cell array length.", nameof(state));
        }

        if (state.CandidateColors.Length != Board.CellCount * Board.Size)
        {
            throw new ArgumentException("Saved game state has an invalid candidate color array length.", nameof(state));
        }

        if (state.SelectedCell is < 0 or >= Board.CellCount)
        {
            throw new ArgumentException("Saved game state has an invalid selected cell.", nameof(state));
        }

        if (!Enum.IsDefined(state.Mode))
        {
            throw new ArgumentException("Saved game state has an invalid entry mode.", nameof(state));
        }

        if (!Enum.IsDefined(state.Phase))
        {
            throw new ArgumentException("Saved game state has an invalid phase.", nameof(state));
        }

        const ushort digitMask = 0x1FF;
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            int value = state.Values[cell];
            if (value is < 0 or > 9)
            {
                throw new ArgumentException("Saved game state has an invalid cell value.", nameof(state));
            }

            if (state.Givens[cell] && value == 0)
            {
                throw new ArgumentException("Saved game state marks an empty cell as a clue.", nameof(state));
            }

            if ((state.Marks[cell] & ~digitMask) != 0 || (state.Eliminations[cell] & ~digitMask) != 0)
            {
                throw new ArgumentException("Saved game state has an invalid candidate mask.", nameof(state));
            }

            int cellColor = state.CellColors[cell];
            if (cellColor != -1 && !ColoringPalette.IsValidColorIndex(cellColor))
            {
                throw new ArgumentException("Saved game state has an invalid cell color.", nameof(state));
            }
        }

        foreach (int candidateColor in state.CandidateColors)
        {
            if (candidateColor != -1 && !ColoringPalette.IsValidColorIndex(candidateColor))
            {
                throw new ArgumentException("Saved game state has an invalid candidate color.", nameof(state));
            }
        }
    }

    private bool MarkedOrFilledByPlayer(int cell) =>
        _marks[cell] != 0 || (!_givens[cell] && _values[cell] != 0);

    private Board BuildBoard() => Board.FromValues(_values);

    /// <summary>The board hint searches run on: candidates from the placed digits minus eliminations of applied hints.</summary>
    private Board BuildHintBoard()
    {
        Board board = BuildBoard();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            ushort eliminated = _eliminations[cell];
            if (eliminated == 0)
            {
                continue;
            }

            for (int digit = 1; digit <= 9; digit++)
            {
                if ((eliminated & (1 << (digit - 1))) != 0)
                {
                    board.EliminateCandidate(cell, digit);
                }
            }
        }

        return board;
    }

    private int? FindFirstEmptyCell()
    {
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (_values[cell] == 0)
            {
                return cell;
            }
        }

        return null;
    }

    private bool HasEmptyCellWithoutMarks()
    {
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (_values[cell] == 0 && _marks[cell] == 0)
            {
                return true;
            }
        }

        return false;
    }

    private Snapshot Capture() => new(
        (int[])_values.Clone(),
        (bool[])_givens.Clone(),
        (ushort[])_marks.Clone(),
        (ushort[])_eliminations.Clone(),
        (int[])_cellColors.Clone(),
        (int[])_candidateColors.Clone(),
        SolutionRevealed);

    private void Restore(Snapshot snapshot)
    {
        Array.Copy(snapshot.Values, _values, Board.CellCount);
        Array.Copy(snapshot.Givens, _givens, Board.CellCount);
        Array.Copy(snapshot.Marks, _marks, Board.CellCount);
        Array.Copy(snapshot.Eliminations, _eliminations, Board.CellCount);
        Array.Copy(snapshot.CellColors, _cellColors, Board.CellCount);
        Array.Copy(snapshot.CandidateColors, _candidateColors, _candidateColors.Length);
        SolutionRevealed = snapshot.SolutionRevealed;
    }

    /// <summary>True when restoring the snapshot would change the puzzle state (not just scratch colors).</summary>
    private bool ChangesBoard(Snapshot snapshot)
    {
        if (SolutionRevealed != snapshot.SolutionRevealed)
        {
            return true;
        }

        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (_values[cell] != snapshot.Values[cell]
                || _givens[cell] != snapshot.Givens[cell]
                || _marks[cell] != snapshot.Marks[cell]
                || _eliminations[cell] != snapshot.Eliminations[cell])
            {
                return true;
            }
        }

        return false;
    }

    private void PushUndo()
    {
        _undo.Add(Capture());
        _redo.Clear();
    }

    private void ResetHistory()
    {
        _undo.Clear();
        _redo.Clear();
    }

    private void SetValidation(ValidationReport report)
    {
        LastValidation = report;
        _conflictCells = [.. report.Conflicts.SelectMany(conflict => conflict.Cells)];
    }

    private void ClearValidation()
    {
        LastValidation = null;
        _conflictCells.Clear();
    }

    private void ClearTransientState()
    {
        ClearValidation();
        ClearHint();
    }

    /// <summary>
    /// Paints (or unpaints, when the cell already has this color) one cell with a palette
    /// color. A different existing color is replaced. Undoable.
    /// </summary>
    public bool ToggleCellColor(int cellIndex, int colorIndex)
    {
        ValidateCellIndex(cellIndex);
        ColoringPalette.ValidateColorIndex(colorIndex);

        int next = _cellColors[cellIndex] == colorIndex ? -1 : colorIndex;
        if (next == _cellColors[cellIndex])
        {
            return false;
        }

        PushUndo();
        _cellColors[cellIndex] = next;
        return true;
    }

    /// <summary>Removes a cell's color as one undoable action.</summary>
    public bool ClearCellColor(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        if (_cellColors[cellIndex] < 0)
        {
            return false;
        }

        PushUndo();
        _cellColors[cellIndex] = -1;
        return true;
    }

    /// <summary>
    /// Paints (or unpaints, when the candidate already has this color) one candidate in an
    /// empty cell with a palette color. A different existing color is replaced. Undoable.
    /// Colored candidates are drawn even when the player has not added a pencil mark for them.
    /// </summary>
    public bool ToggleCandidateColor(int cellIndex, int digit, int colorIndex)
    {
        ValidateCellIndex(cellIndex);
        ValidateDigit(digit);
        ColoringPalette.ValidateColorIndex(colorIndex);

        if (_values[cellIndex] != 0)
        {
            return false;
        }

        int slot = CandidateColorSlot(cellIndex, digit);
        int next = _candidateColors[slot] == colorIndex ? -1 : colorIndex;
        if (next == _candidateColors[slot])
        {
            return false;
        }

        PushUndo();
        _candidateColors[slot] = next;
        return true;
    }

    /// <summary>Removes a candidate's color as one undoable action.</summary>
    public bool ClearCandidateColor(int cellIndex, int digit)
    {
        ValidateCellIndex(cellIndex);
        ValidateDigit(digit);

        if (_values[cellIndex] != 0)
        {
            return false;
        }

        int slot = CandidateColorSlot(cellIndex, digit);
        if (_candidateColors[slot] < 0)
        {
            return false;
        }

        PushUndo();
        _candidateColors[slot] = -1;
        return true;
    }

    /// <summary>
    /// Paints a group of cells as one undoable action. <see cref="ColoringPattern.Solid"/>
    /// gives every cell the first color of the pair; <see cref="ColoringPattern.Alternating"/>
    /// alternates the pair's two colors in the order the cells are supplied. Duplicate cells
    /// are ignored (after validation) and keep their first position in the sequence.
    /// </summary>
    public bool ColorCells(IReadOnlyList<int> cells, int pairIndex, ColoringPattern pattern)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ColoringPalette.ValidatePairIndex(pairIndex);
        if (cells.Count == 0)
        {
            return false;
        }

        var distinctCells = new List<int>(cells.Count);
        var seen = new HashSet<int>();
        foreach (int cell in cells)
        {
            ValidateCellIndex(cell);
            if (seen.Add(cell))
            {
                distinctCells.Add(cell);
            }
        }

        int first = ColoringPalette.ColorIndex(pairIndex, 0);
        int second = ColoringPalette.ColorIndex(pairIndex, 1);
        var targets = new int[distinctCells.Count];
        bool changes = false;
        for (int i = 0; i < distinctCells.Count; i++)
        {
            int target = pattern == ColoringPattern.Alternating && i % 2 == 1 ? second : first;
            targets[i] = target;
            if (_cellColors[distinctCells[i]] != target)
            {
                changes = true;
            }
        }

        if (!changes)
        {
            return false;
        }

        PushUndo();
        for (int i = 0; i < distinctCells.Count; i++)
        {
            _cellColors[distinctCells[i]] = targets[i];
        }

        return true;
    }

    /// <summary>Removes all cell and candidate colors as one undoable action.</summary>
    public bool ClearColors()
    {
        if (!HasColoring)
        {
            return false;
        }

        PushUndo();
        ClearColoringArrays();
        return true;
    }

    private static int[] CreateUncolored(int length)
    {
        var colors = new int[length];
        Array.Fill(colors, -1);
        return colors;
    }

    private void ClearColoringArrays()
    {
        Array.Fill(_cellColors, -1);
        Array.Fill(_candidateColors, -1);
    }

    private static int CandidateColorSlot(int cellIndex, int digit) =>
        (cellIndex * Board.Size) + (digit - 1);

    private static void ValidateDigit(int digit)
    {
        if (digit is < 1 or > 9)
        {
            throw new ArgumentOutOfRangeException(nameof(digit), digit, "A digit must be between 1 and 9.");
        }
    }
}

/// <summary>A snapshot of the board state for undo/redo history.</summary>
public sealed record Snapshot(
    int[] Values,
    bool[] Givens,
    ushort[] Marks,
    ushort[] Eliminations,
    int[] CellColors,
    int[] CandidateColors,
    bool SolutionRevealed = false);
