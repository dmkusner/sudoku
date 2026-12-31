using Sudoku.Core.Model;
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

    // Cell background colors for inference chains (0xff808080 by default for uncolored)
    private readonly uint[] _cellColors = [.. Array.ConvertAll(new uint[Board.CellCount], _ => 0xff808080u)];
    private uint _selectedCellColor { get; set; } = 0xff2563eb;

    // Candidates ruled out by applied hints. Kept so later hint searches build on earlier
    // deductions instead of recomputing them from scratch; part of undo/redo history.
    private readonly ushort[] _eliminations = new ushort[Board.CellCount];
    private readonly List<Snapshot> _undo = [];
    private readonly List<Snapshot> _redo = [];
    private HashSet<int> _conflictCells = [];

    /// <summary>Tracks which coloring mode is active and which cells are colored.</summary>
    private ColoringState? _coloring;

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

    /// <summary>Current coloring state, or null when no color is being used.</summary>
    public ColoringState? Coloring { get => _coloring; set => _coloring = value; }

    /// <summary>True if some cells are being highlighted for coloring.</summary>
    public bool IsHighlighted => _coloring is not null;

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

    /// <summary>The player-applied background color for a cell (or default if uncolored).&gt;/summary&gt;
    public uint CellColorAt(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return _cellColors[cellIndex];
    }

    public bool IsEmpty(int cellIndex) => ValueAt(cellIndex) == 0;

    /// <summary>The player's pencil marks in a cell.</summary>
    public CandidateSet MarksAt(int cellIndex)
    {
        ValidateCellIndex(cellIndex);
        return new CandidateSet(_marks[cellIndex]);
    }

    /// <summary>Starts a game from a puzzle: every placed digit in <paramref name="puzzle"/> becomes a locked clue.</summary>
    public void StartGame(Board puzzle)
    {
        ArgumentNullException.ThrowIfNull(puzzle);

        Array.Clear(_values);
        Array.Clear(_givens);
        Array.Clear(_marks);
        Array.Clear(_eliminations);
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

        if (!HasPlayerWork)
        {
            return false;
        }

        PushUndo();
        Array.Clear(_eliminations);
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
        Restore(previous);
        ClearTransientState();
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
        Restore(next);
        ClearTransientState();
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
    /// Candidates for the search are derived from the placed digits minus the
    /// eliminations of hints already applied; the player's own pencil marks are not
    /// consulted. When no step is available nothing is put on display and the returned
    /// result explains why.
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

        TechniqueResult? step = HintSolver.FindNextStep(BuildHintBoard());
        if (step is null)
        {
            CurrentHint = null;
            return new HintResult(
                HintAvailability.NoTechnique,
                null,
                "No technique in the current hint catalogue applies here. This position needs a more advanced technique than the app knows yet.");
        }

        CurrentHint = new HintResult(HintAvailability.Available, step, step.Summary);
        return CurrentHint;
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
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            _marks[cell] = 0;
            if (_values[cell] == 0)
            {
                _values[cell] = solved.Solution.ValueAt(cell);
            }
        }

        ClearTransientState();
        return solved.Count == SolutionCount.Multiple
            ? new RevealResult(RevealStatus.Revealed, "Solution revealed - note that this grid has more than one solution. Undo brings your grid back.")
            : new RevealResult(RevealStatus.Revealed, "Solution revealed. Undo brings your grid back.");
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

    private Snapshot Capture() => new(
        (int[])_values.Clone(),
        (bool[])_givens.Clone(),
        (ushort[])_marks.Clone(),
        (ushort[])_eliminations.Clone());

    private void Restore(Snapshot snapshot)
    {
        Array.Copy(snapshot.Values, _values, Board.CellCount);
        Array.Copy(snapshot.Givens, _givens, Board.CellCount);
        Array.Copy(snapshot.Marks, _marks, Board.CellCount);
        Array.Copy(snapshot.Eliminations, _eliminations, Board.CellCount);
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
        ResetColoring();
    }

    /// <summary>Color pairs for highlighting groups (each pair defines two alternating colors).</summary>
    private static readonly IReadOnlyList<(uint Background, uint Foreground)> _staticCollection = new[]
    {
        ((uint)0xFFE5C1, (uint)0xFF9E36), // Peach/Orange (yellow/orange-ish)
        ((uint)0xFFBDE8, (uint)0xFF40E0), // Pink/Purple
        ((uint)0xFFD4F5, (uint)0xFF00AA), // Mint/Purple
        ((uint)0xB5EAD7, (uint)0x69C0FF), // Teal/Blue
        ((uint)0xC1F0C1, (uint)0x32CD32), // Green/Lime
        ((uint)0xF5D5B5, (uint)0x8B4513), // Brown/Tan
        ((uint)0xD8BFD8, (uint)0x9400D3), // Plum/Violet
    };

    /// <summary>Default color for groups (when not explicitly set, used for Same mode or first phase of Alternating).</summary>
    private static readonly uint DefaultHighlightColor = _staticCollection[0].Background;

    /// <summary>
    /// Represents a cell highlighting group where cells share the same color or alternate colors.
    /// </summary>
    public sealed class CellHighlightGroup
    {


        /// <summary>The list of cell indices in this highlight group.&lt;/summary&gt;
        private List<int> _cells = [];
        
        /// <summary>The highlight color to use for this group. Can be overridden by HighlightColorIndex.</summary>
        public uint? Color { get; set; } = DefaultHighlightColor;
        
        /// <summary>Index into HighlightColorPairs to use as default color (0-based). -1 means use Color or DefaultHighlightColor.</summary>
        public int HighlightColorIndex { get; set; } = -1;

        public HighlightMode Mode { get; init; }
        public List<int> Cells { get => _cells; set => _cells = value.ToList(); }
    }

    private List<CellHighlightGroup> _highlightGroups = [];
    public IReadOnlyList<CellHighlightGroup> HighlightGroups => _highlightGroups;

    /// <summary>Cleans up temporary state after a board change.</summary>

    /// <summary>
    /// Toggles highlighting on the selected cell. If already highlighted, removes it.
    /// Default mode is alternating (for trap coloring and advanced techniques).
    /// </summary>
    public bool ToggleCellHighlighting()
    {
        if (_highlightGroups.Count == 0)
        {
            // Start new alternating highlighting on the selected cell (Enjoy Sudoku style for traps)
            SelectedCell = Math.Min(Math.Max(SelectedCell, 0), Board.CellCount - 1);
            _highlightGroups.Add(new CellHighlightGroup 
            { 
                Mode = HighlightMode.Alternating, 
                Color = DefaultHighlightColor,
                HighlightColorIndex = 0,
                Cells = [SelectedCell] 
            });
            return true;
        }

        // Check if selected cell is already highlighted
        var hasGroup = _highlightGroups.Any(g => g.Cells.Contains(SelectedCell));
        if (!hasGroup)
        {
            // Add to existing alternating group (proper ABAB pattern based on cell parity)
            var alternationGroup = _highlightGroups.FirstOrDefault(g => g.Mode == HighlightMode.Alternating);
            
            if (alternationGroup != null && alternationGroup.Cells.Count > 0)
            {
                // Add cell to the alternating group with opposite phase
                int firstCell = alternationGroup.Cells.First();
                
                // Cell parity determines which "phase" it belongs to in the alternating pattern
                bool addToExisting = (SelectedCell / 9 + SelectedCell % 9) % 2 != 
                                     (firstCell / 9 + firstCell % 9) % 2;

                if (addToExisting && alternationGroup.Cells.Count < Board.CellCount)
                {
                    // Add to existing alternating group
                    alternationGroup.Cells.Add(SelectedCell);
                    return true;
                }
                else
                {
                    // Create new same-color group
                    _highlightGroups.Add(new CellHighlightGroup 
                    { 
                        Mode = HighlightMode.Same, 
                        Color = DefaultHighlightColor,
                        HighlightColorIndex = -1,
                        Cells = [SelectedCell] 
                    });
                    return true;
                }
            }
            else
            {
                // No alternating group exists, create one with this cell
                _highlightGroups.Add(new CellHighlightGroup 
                { 
                    Mode = HighlightMode.Alternating, 
                    Color = DefaultHighlightColor,
                    HighlightColorIndex = 0,
                    Cells = [SelectedCell] 
                });
                return true;
            }
        }
        else
        {
            // Remove the selected cell from its group
            var groupToModify = _highlightGroups.Find(g => g.Cells.Contains(SelectedCell))!;
            groupToModify.Cells.Remove(SelectedCell);

            // If group is now empty, remove it
            if (groupToModify.Cells.Count == 0)
            {
                _highlightGroups.Remove(groupToModify);
            }

            return true;
        }
    }

    /// <summary>
    /// Toggles highlighting on the given cell index. Returns whether highlighting was added or removed.
    /// </summary>
    public bool ToggleCellHighlighting(int cellIndex)
    {
        if (cellIndex < 0 || cellIndex >= Board.CellCount)
            return false;

        if (_highlightGroups.Count == 0)
        {
            // Start new alternating highlighting pattern
            _highlightGroups.Add(new CellHighlightGroup 
            { 
                Mode = HighlightMode.Alternating, 
                Color = DefaultHighlightColor,
                HighlightColorIndex = 0,
                Cells = [cellIndex] 
            });
            return true;
        }

        var hasGroup = _highlightGroups.Any(g => g.Cells.Contains(cellIndex));
        if (!hasGroup)
        {
            // Find alternating group and properly integrate this cell
            var alternationGroup = _highlightGroups.FirstOrDefault(g => g.Mode == HighlightMode.Alternating);

            if (alternationGroup != null && alternationGroup.Cells.Count > 0)
            {
                // Properly alternate colors - cells with opposite parity get different "phases"
                int firstCell = alternationGroup.Cells.First();

                // Cell parity determines which "phase" it belongs to in the alternating pattern
                bool addToExisting = (cellIndex / 9 + cellIndex % 9) % 2 != 
                                     (firstCell / 9 + firstCell % 9) % 2;

                if (addToExisting && alternationGroup.Cells.Count < Board.CellCount)
                {
                    // Opposite parity - add to alternating group
                    alternationGroup.Cells.Add(cellIndex);
                    return true;
                }
                else
                {
                    // Same parity as existing cells or no room - create new same-color group
                    _highlightGroups.Add(new CellHighlightGroup 
                    { 
                        Mode = HighlightMode.Same, 
                        Color = DefaultHighlightColor,
                        HighlightColorIndex = -1,
                        Cells = [cellIndex] 
                    });
                    return true;
                }
            }
            else
            {
                // Create a new same-color group
                _highlightGroups.Add(new CellHighlightGroup 
                { 
                    Mode = HighlightMode.Same, 
                    Color = DefaultHighlightColor,
                    HighlightColorIndex = -1,
                    Cells = [cellIndex] 
                });
                return true;
            }
        }
        else
        {
            // Remove the cell from its group
            var groupToModify = _highlightGroups.Find(g => g.Cells.Contains(cellIndex))!;
            groupToModify.Cells.Remove(cellIndex);

            if (groupToModify.Cells.Count == 0)
            {
                _highlightGroups.Remove(groupToModify);
            }

            return true;
        }
    }

    /// <summary>
    /// Applies a custom highlighting pattern for advanced techniques (e.g., trap coloring).
    /// Specify mode and list of cell indices to highlight.
    /// </summary>
    public void ApplyCustomHighlighting(HighlightMode mode, params int[] cells)
    {
        if (cells.Length == 0)
        {
            ResetColoring();
            return;
        }

        _highlightGroups.Add(new CellHighlightGroup 
        { 
            Mode = mode, 
            Color = DefaultHighlightColor,
            HighlightColorIndex = -1,
            Cells = [.. cells] 
        });
    }

    /// <summary>Turns on coloring for the current step's cells.</summary>
    public void StartStepHighlighting(IReadOnlyList<int> cells)
    {
        if (cells.Count == 0)
        {
            return;
        }

        ResetColoring();

        // Sort cells and create highlighting groups
        var sortedCells = cells.OrderBy(c => c).ToList();

        if (sortedCells.Count == 0)
        {
            return;
        }

        // For step highlighting, we want to color entire regions/connected components
        // Use same-color mode for simplicity
        var regionGroup = new CellHighlightGroup 
        { 
            Mode = HighlightMode.Same, 
            Color = DefaultHighlightColor,
            HighlightColorIndex = -1,
            Cells = [.. sortedCells] 
        };
        _highlightGroups.Add(regionGroup);
    }

    /// <summary>Turns on coloring for the conflict cells from the last check.</summary>
    public void StartConflictHighlighting()
    {
        if (_conflictCells.Count == 0)
        {
            return;
        }

        ResetColoring();

        // Apply same-color highlighting to all conflict cells (they're all the same color)
        var conflictGroup = new CellHighlightGroup 
        { 
            Mode = HighlightMode.Same, 
            Color = DefaultHighlightColor,
            HighlightColorIndex = -1,
            Cells = [.. _conflictCells] 
        };
        _highlightGroups.Add(conflictGroup);
    }

    /// <summary>Access to highlighting color pairs for alternating mode rendering. Used by UI and internal systems.</summary>
    public static IReadOnlyList<(uint Background, uint Foreground)> HighlightColorPairs => _staticCollection;

    /// <summary>Turns off all coloring.</summary>
    public void StopHighlighting() => ResetColoring();

    /// <summary>Resets the highlighting state, clearing all temporary data for undo/redo.</summary>
    private void ResetColoring()
    {
        // Clear highlight groups
        _highlightGroups.Clear();
        Coloring = null;
    }
}

/// <summary>Enum representing different highlighting modes for groups.</summary>
public enum HighlightMode
{
    Same,       // All cells in group have same color
    Alternating, // Cells alternate between two colors (ABAB pattern)
}

/// <summary>A snapshot of the board state for undo/redo history.</summary>
public sealed record Snapshot(int[] Values, bool[] Givens, ushort[] Marks, ushort[] Eliminations);

/// <summary>Internal class to hold coloring state including current highlighting configuration and snapshot stack.</summary>
public sealed class ColoringState
{
    /// <summary>Snapshot of board state before applying highlighting change.</summary>
    public Snapshot? PreSnapshot { get; set; }

    /// <summary>Snapshot of board state after applying highlighting change (for redo).</summary>
    public Snapshot? PostSnapshot { get; set; }

    /// <summary>True if highlighting was enabled during this state.</summary>
    public bool IsHighlighted { get; set; }

    /// <summary>Current highlighting mode for new groups (Same or Alternating).</summary>
    public HighlightMode HighlightMode { get; set; } = HighlightMode.Same;
}
