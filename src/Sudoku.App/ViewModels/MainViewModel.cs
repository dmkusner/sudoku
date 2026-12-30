using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Sudoku.Core.Generation;
using Sudoku.Core.Model;
using Sudoku.Core.Play;
using Sudoku.Core.Validation;

namespace Sudoku.App.ViewModels;

/// <summary>How a status message should be presented.</summary>
public enum StatusKind
{
    Info,
    Success,
    Error,
}

/// <summary>A difficulty band as shown in the new-game picker.</summary>
public sealed record DifficultyOption(Difficulty Value, string Name, string Description);

/// <summary>
/// The window's view model. All game rules live in <see cref="GameSession"/>;
/// this class turns user intents into session calls and exposes display state.
/// </summary>
public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly GameSession _session = new();
    private DifficultyOption _selectedDifficulty;
    private string _statusMessage = string.Empty;
    private StatusKind _statusTone = StatusKind.Info;

    public MainViewModel()
    {
        Difficulties =
        [
            new(Difficulty.SinglesOnly, "Easy", "Solvable with naked and hidden singles."),
            new(Difficulty.LockedCandidates, "Medium", "Needs locked candidates (pointing or claiming)."),
            new(Difficulty.Subsets, "Hard", "Needs a naked or hidden pair, triple, or quad."),
            new(Difficulty.Advanced, "Expert", "Beyond the current hint catalogue."),
        ];
        _selectedDifficulty = Difficulties[0];

        NewGameCommand = new RelayCommand(NewGame);
        ManualEntryCommand = new RelayCommand(StartManualEntry);
        StartSolvingCommand = new RelayCommand(StartSolving, () => IsEnteringPuzzle);
        CheckCommand = new RelayCommand(Check);
        UndoCommand = new RelayCommand(Undo, () => Session.CanUndo);
        RedoCommand = new RelayCommand(Redo, () => Session.CanRedo);
        TogglePencilCommand = new RelayCommand(TogglePencil, () => CanUsePencilMode);
        EraseCommand = new RelayCommand(Erase);
        RestartCommand = new RelayCommand(Restart, () => CanClearEntries);
        DigitCommand = new RelayCommand(parameter =>
        {
            if (parameter is string text && int.TryParse(text, out int digit))
            {
                EnterDigit(digit);
            }
        });

        NewGame();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised whenever the board rendering needs to be refreshed.</summary>
    public event EventHandler? BoardChanged;

    public GameSession Session => _session;

    public IReadOnlyList<DifficultyOption> Difficulties { get; }

    public DifficultyOption SelectedDifficulty
    {
        get => _selectedDifficulty;
        set
        {
            if (value is not null && !Equals(_selectedDifficulty, value))
            {
                _selectedDifficulty = value;
                OnPropertyChanged();
            }
        }
    }

    public string StatusMessage => _statusMessage;

    public StatusKind StatusTone => _statusTone;

    public bool IsEnteringPuzzle => Session.Phase == GamePhase.EnteringPuzzle;

    public bool CanUsePencilMode => !IsEnteringPuzzle;

    public bool CanClearEntries => !IsEnteringPuzzle && Session.HasPlayerWork;

    public bool IsPencilMode => Session.Mode == EntryMode.PencilMark;

    public string ModeHint => IsEnteringPuzzle
        ? "Digits are clues while entering a puzzle."
        : IsPencilMode
            ? "Digits toggle pencil marks in the selected cell."
            : "Digits place values in the selected cell.";

    public RelayCommand NewGameCommand { get; }

    public RelayCommand ManualEntryCommand { get; }

    public RelayCommand StartSolvingCommand { get; }

    public RelayCommand CheckCommand { get; }

    public RelayCommand UndoCommand { get; }

    public RelayCommand RedoCommand { get; }

    public RelayCommand TogglePencilCommand { get; }

    public RelayCommand EraseCommand { get; }

    public RelayCommand RestartCommand { get; }

    public RelayCommand DigitCommand { get; }

    /// <summary>Runs a command if it can currently execute (used by keyboard shortcuts).</summary>
    public void Execute(RelayCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (command.CanExecute(null))
        {
            command.Execute(null);
        }
    }

    public void SelectCell(int cellIndex)
    {
        if (cellIndex == Session.SelectedCell)
        {
            return;
        }

        Session.SelectCell(cellIndex);
        Refresh();
    }

    public void MoveSelection(int deltaRow, int deltaCol)
    {
        int row = Board.RowOf(Session.SelectedCell);
        int col = Board.ColOf(Session.SelectedCell);
        int newRow = Math.Clamp(row + deltaRow, 0, Board.Size - 1);
        int newCol = Math.Clamp(col + deltaCol, 0, Board.Size - 1);
        SelectCell(Board.CellIndex(newRow, newCol));
    }

    public void EnterDigit(int digit)
    {
        bool wasEntering = IsEnteringPuzzle;
        if (Session.EnterDigit(digit))
        {
            // Typing a puzzle by hand is much quicker when the selection walks along the grid.
            if (wasEntering && Session.SelectedCell < Board.CellCount - 1)
            {
                Session.SelectCell(Session.SelectedCell + 1);
            }

            AfterBoardEdit();
        }
    }

    private void Erase()
    {
        if (Session.Erase())
        {
            AfterBoardEdit();
        }
    }

    private void NewGame()
    {
        try
        {
            ulong seed = unchecked((ulong)Random.Shared.NextInt64());
            GeneratedPuzzle generated = PuzzleGenerator.Generate(seed, SelectedDifficulty.Value);
            Session.StartGame(generated.Puzzle);
            SetStatus($"New {SelectedDifficulty.Name} puzzle - {generated.Rating.ClueCount} clues. Good luck!", StatusKind.Info);
        }
        catch (Exception ex)
        {
            SetStatus($"Could not generate a puzzle: {ex.Message}", StatusKind.Error);
        }

        Refresh();
    }

    private void StartManualEntry()
    {
        Session.StartManualEntry();
        SetStatus("Type the puzzle's clues, then choose Start solving. Erase removes the selected clue.", StatusKind.Info);
        Refresh();
    }

    private void StartSolving()
    {
        if (Session.TryStartSolving(out string? error))
        {
            SetStatus("Puzzle locked in. Good luck!", StatusKind.Info);
        }
        else if (error is not null)
        {
            SetStatus(error, StatusKind.Error);
        }

        Refresh();
    }

    private void Check()
    {
        ValidationReport report = Session.Check();
        if (!report.IsConsistent)
        {
            SetStatus(
                $"Invalid grid: {report.Conflicts.Count} duplicate conflict(s) highlighted in red. Fix them to continue.",
                StatusKind.Error);
        }
        else if (report.IsComplete)
        {
            SetStatus("Congratulations - the solution is valid!", StatusKind.Success);
        }
        else
        {
            SetStatus("No duplicate digits so far.", StatusKind.Success);
        }

        Refresh();
    }

    private void Undo()
    {
        if (Session.Undo())
        {
            AfterBoardEdit();
        }
    }

    private void Redo()
    {
        if (Session.Redo())
        {
            AfterBoardEdit();
        }
    }

    private void TogglePencil()
    {
        if (!Session.ToggleMode())
        {
            return;
        }

        SetStatus(ModeHint, StatusKind.Info);
        Refresh();
    }

    private void Restart()
    {
        if (!Session.Restart())
        {
            return;
        }

        SetStatus("Cleared your entries and marks; the clues are untouched. Undo brings them back.", StatusKind.Info);
        Refresh();
    }

    private void AfterBoardEdit()
    {
        if (IsEnteringPuzzle)
        {
            SetStatus("Type the puzzle's clues, then choose Start solving. Erase removes the selected clue.", StatusKind.Info);
        }
        else if (Session.IsSolved)
        {
            SetStatus("Solved! Every row, column, and box is complete and conflict-free.", StatusKind.Success);
        }
        else
        {
            SetStatus(string.Empty, StatusKind.Info);
        }

        Refresh();
    }

    private void SetStatus(string message, StatusKind tone)
    {
        if (_statusMessage == message && _statusTone == tone)
        {
            return;
        }

        _statusMessage = message;
        _statusTone = tone;
        OnPropertyChanged(nameof(StatusMessage));
        OnPropertyChanged(nameof(StatusTone));
    }

    private void Refresh()
    {
        OnPropertyChanged(string.Empty);
        BoardChanged?.Invoke(this, EventArgs.Empty);
        CommandManager.InvalidateRequerySuggested();
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
