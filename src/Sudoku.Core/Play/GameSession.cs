using Sudoku.Core.Model;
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
    private readonly int[] _values = new int[Board.CellCount];
    private readonly bool[] _givens = new bool[Board.CellCount];
    private readonly ushort[] _marks = new ushort[Board.CellCount];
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
        ClearValidation();
        SelectedCell = FindFirstEmptyCell() ?? 0;
    }

    /// <summary>Switches to an empty grid for typing in a puzzle. Digits entered become locked clues.</summary>
    public void StartManualEntry()
    {
        Array.Clear(_values);
        Array.Clear(_givens);
        Array.Clear(_marks);
        Phase = GamePhase.EnteringPuzzle;
        Mode = EntryMode.Value;
        ResetHistory();
        ClearValidation();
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
        ResetHistory();
        ClearValidation();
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
            ClearValidation();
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
            ClearValidation();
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

        ClearValidation();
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
            ClearValidation();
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
            ClearValidation();
            return true;
        }

        if (_marks[cell] != 0)
        {
            PushUndo();
            _marks[cell] = 0;
            ClearValidation();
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
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (!_givens[cell])
            {
                _values[cell] = 0;
            }

            _marks[cell] = 0;
        }

        ClearValidation();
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
        ClearValidation();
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
        ClearValidation();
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

    private bool MarkedOrFilledByPlayer(int cell) =>
        _marks[cell] != 0 || (!_givens[cell] && _values[cell] != 0);

    private Board BuildBoard() => Board.FromValues(_values);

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

    private Snapshot Capture() =>
        new((int[])_values.Clone(), (bool[])_givens.Clone(), (ushort[])_marks.Clone());

    private void Restore(Snapshot snapshot)
    {
        Array.Copy(snapshot.Values, _values, Board.CellCount);
        Array.Copy(snapshot.Givens, _givens, Board.CellCount);
        Array.Copy(snapshot.Marks, _marks, Board.CellCount);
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

    private static void ValidateCellIndex(int cellIndex)
    {
        if (cellIndex is < 0 or >= Board.CellCount)
        {
            throw new ArgumentOutOfRangeException(nameof(cellIndex), cellIndex, "A cell index must be between 0 and 80.");
        }
    }

    private sealed record Snapshot(int[] Values, bool[] Givens, ushort[] Marks);
}
