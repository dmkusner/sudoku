using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Windows.Media;
using Sudoku.Core.Generation;
using Sudoku.Core.Model;
using Sudoku.Core.Persistence;
using Sudoku.Core.Play;
using Sudoku.Core.Validation;
using Sudoku.Core.Learning;
using Sudoku.Core.Techniques;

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

/// <summary>One day in the daily-puzzle archive for the selected difficulty.</summary>
public sealed record DailyArchiveOption(DateOnly Date, string Label, string Status, bool Completed);

/// <summary>A saved game row in the side panel.</summary>
public sealed record SavedGameOption(SavedGame Game, string Title, string Detail)
{
    public string Id => Game.Id;
}

/// <summary>One per-difficulty solved count in the statistics panel.</summary>
public sealed record DifficultyStatOption(string Name, int Count);

/// <summary>One selectable tutorial lesson in the learning panel.</summary>
public sealed record TutorialLessonOption(TutorialLesson Lesson, bool Completed);

/// <summary>What clicking the board does while a coloring tool is active.</summary>
public enum ColoringTool
{
    None,
    Cell,
    Candidate,
}

/// <summary>One selectable solid color in the palette.</summary>
public sealed class ColorSwatchOption : INotifyPropertyChanged
{
    private bool _isSelected;

    public ColorSwatchOption(int colorIndex, Brush brush, string name)
    {
        ColorIndex = colorIndex;
        Brush = brush;
        Name = name;
    }

    public int ColorIndex { get; }

    public Brush Brush { get; }

    public string Name { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>One selectable alternating two-color pair in the palette.</summary>
public sealed class ColorPairOption : INotifyPropertyChanged
{
    private bool _isSelected;

    public ColorPairOption(int pairIndex, Brush previewBrush, string name)
    {
        PairIndex = pairIndex;
        PreviewBrush = previewBrush;
        Name = name;
    }

    public int PairIndex { get; }

    public Brush PreviewBrush { get; }

    public string Name { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value)
            {
                return;
            }

            _isSelected = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>
/// The window's view model. All game rules live in <see cref="GameSession"/>;
/// this class turns user intents into session calls and exposes display state.
/// </summary>
public sealed class MainViewModel : INotifyPropertyChanged
{
    private enum SidePanelTab
    {
        Play,
        Puzzles,
        Learn,
    }

    private readonly GameSession _session = new();
    private readonly PlayerProfile _profile;
    private DifficultyOption _selectedDifficulty;
    private string _statusMessage = string.Empty;
    private StatusKind _statusTone = StatusKind.Info;
    private ColoringTool _coloringTool = ColoringTool.None;
    private bool _hasCellSelection = true;
    private int _activeColorIndex;
    private int? _alternatingPairIndex;
    private int _alternatingSide;
    private IReadOnlyList<DailyArchiveOption> _dailyArchive = [];
    private IReadOnlyList<SavedGameOption> _savedGames = [];
    private IReadOnlyList<TutorialLessonOption> _tutorialLessons = [];
    private TutorialSession _tutorialSession;
    private bool _solveRecorded;
    private SidePanelTab _activeTab;

    public MainViewModel()
        : this(PlayerProfile.CreateDefault())
    {
    }

    public MainViewModel(PlayerProfile profile)
    {
        _profile = profile ?? throw new ArgumentNullException(nameof(profile));
        _tutorialSession = new TutorialSession(TutorialCatalog.Default.Lessons[0]);

        Difficulties =
        [
            new(Difficulty.SinglesOnly, "Beginner", "Solvable with naked and hidden singles."),
            new(Difficulty.LockedCandidates, "Easy", "Needs locked candidates (pointing or claiming)."),
            new(Difficulty.Subsets, "Medium", "Needs a naked or hidden pair, triple, or quad."),
            new(Difficulty.Uniqueness, "Tricky", "Needs a uniqueness technique: Unique Rectangle or BUG+1."),
            new(Difficulty.Fish, "Hard", "Needs a fish: X-Wing, Swordfish, Jellyfish, or finned or sashimi fish."),
            new(Difficulty.Wings, "Expert", "Needs an XY-Wing or XYZ-Wing."),
            new(Difficulty.Coloring, "Master", "Needs single-digit coloring: Simple Colors or Fishy Cycle."),
            new(Difficulty.Chains, "Extreme", "Needs at least two chain deductions, including one spanning six or more cells."),
            new(Difficulty.Forcing, "Nightmare", "Needs at least three advanced deductions, including both chain and forcing techniques."),
        ];
        _selectedDifficulty = Difficulties[0];

        var swatches = new List<ColorSwatchOption>();
        var pairs = new List<ColorPairOption>();
        for (int pairIndex = 0; pairIndex < ColoringPalette.Pairs.Count; pairIndex++)
        {
            ColorPair pair = ColoringPalette.Pairs[pairIndex];
            swatches.Add(new ColorSwatchOption(ColoringPalette.ColorIndex(pairIndex, 0), BrushFromArgb(pair.FirstArgb), pair.FirstName));
            swatches.Add(new ColorSwatchOption(ColoringPalette.ColorIndex(pairIndex, 1), BrushFromArgb(pair.SecondArgb), pair.SecondName));
            var gradient = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0),
                EndPoint = new System.Windows.Point(1, 0),
            };
            gradient.GradientStops.Add(new GradientStop(FromArgb(pair.FirstArgb), 0));
            gradient.GradientStops.Add(new GradientStop(FromArgb(pair.FirstArgb), 0.5));
            gradient.GradientStops.Add(new GradientStop(FromArgb(pair.SecondArgb), 0.5));
            gradient.GradientStops.Add(new GradientStop(FromArgb(pair.SecondArgb), 1));
            gradient.Freeze();
            pairs.Add(new ColorPairOption(pairIndex, gradient, $"{pair.FirstName} / {pair.SecondName}"));
        }

        SolidColorSwatches = swatches;
        AlternatingColorPairs = pairs;
        UpdateColorSelections();

        NewGameCommand = new RelayCommand(NewGame);
        ManualEntryCommand = new RelayCommand(StartManualEntry);
        StartSolvingCommand = new RelayCommand(StartSolving, () => IsEnteringPuzzle);
        CheckCommand = new RelayCommand(Check);
        UndoCommand = new RelayCommand(Undo, () => Session.CanUndo);
        RedoCommand = new RelayCommand(Redo, () => Session.CanRedo);
        TogglePencilCommand = new RelayCommand(TogglePencil, () => CanUsePencilMode);
        EraseCommand = new RelayCommand(Erase, () => HasCellSelection);
        FillPencilMarksCommand = new RelayCommand(FillPencilMarks, () => !IsEnteringPuzzle);
        RestartCommand = new RelayCommand(Restart, () => CanClearEntries);
        HintCommand = new RelayCommand(RequestHint, () => !IsEnteringPuzzle);
        ApplyHintCommand = new RelayCommand(ApplyHint, () => HasActiveHint);
        RevealCommand = new RelayCommand(RevealSolution);

        // Daily puzzles, saved games, and statistics:
        PlayTodayCommand = new RelayCommand(PlayToday);
        PlayDailyCommand = new RelayCommand(PlayDaily);
        SaveGameCommand = new RelayCommand(SaveGame, () => Session.Phase == GamePhase.Playing);
        LoadSavedGameCommand = new RelayCommand(LoadSavedGame);
        DeleteSavedGameCommand = new RelayCommand(DeleteSavedGame);

        // Side-panel tabs:
        ShowPlayTabCommand = new RelayCommand(ShowPlayTab);
        ShowPuzzlesTabCommand = new RelayCommand(ShowPuzzlesTab);
        ShowLearnTabCommand = new RelayCommand(ShowLearnTab);
        ShowStepCommand = new RelayCommand(ShowTutorialStep);
        ApplyTutorialStepCommand = new RelayCommand(ApplyTutorialStep, () => CurrentTutorialStep is not null);
        CompleteTutorialCommand = new RelayCommand(CompleteTutorial);
        RestartTutorialCommand = new RelayCommand(RestartTutorial);
        SelectTutorialCommand = new RelayCommand(SelectTutorial);

        // Coloring commands:
        ToggleCellColoringCommand = new RelayCommand(ToggleCellColoring, () => !IsEnteringPuzzle);
        ToggleCandidateColoringCommand = new RelayCommand(ToggleCandidateColoring, () => !IsEnteringPuzzle);
        SelectColorCommand = new RelayCommand(parameter =>
        {
            if (parameter is int colorIndex)
            {
                SelectColor(colorIndex);
            }
        });
        SelectAlternatingCommand = new RelayCommand(parameter =>
        {
            if (parameter is int pairIndex)
            {
                SelectAlternating(pairIndex);
            }
        });
        ClearColorsCommand = new RelayCommand(ClearColors, () => Session.HasColoring);
        DigitCommand = new RelayCommand(parameter =>
        {
            if (parameter is string text && int.TryParse(text, out int digit))
            {
                EnterDigit(digit);
            }
        });

        RebuildDailyArchive();
        RebuildSavedGames();
        RebuildTutorialLessons();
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
                RebuildDailyArchive();
                OnPropertyChanged();
            }
        }
    }

    /// <summary>True when the side panel shows the current-game controls (input, actions, coloring).</summary>
    public bool IsPlayTabActive
    {
        get => _activeTab == SidePanelTab.Play;
        set
        {
            if (value)
            {
                SetActiveTab(SidePanelTab.Play);
            }
            else
            {
                // The active tab cannot be toggled off by clicking it again.
                OnPropertyChanged();
            }
        }
    }

    /// <summary>True when the side panel shows new/daily/saved puzzles, statistics, and manual entry.</summary>
    public bool IsPuzzlesTabActive
    {
        get => _activeTab == SidePanelTab.Puzzles;
        set
        {
            if (value)
            {
                SetActiveTab(SidePanelTab.Puzzles);
            }
            else
            {
                OnPropertyChanged();
            }
        }
    }

    /// <summary>True when the side panel shows tutorial lessons.</summary>
    public bool IsLearnTabActive
    {
        get => _activeTab == SidePanelTab.Learn;
        set
        {
            if (value)
            {
                SetActiveTab(SidePanelTab.Learn);
            }
            else
            {
                OnPropertyChanged();
            }
        }
    }

    public string StatusMessage => _statusMessage;

    public StatusKind StatusTone => _statusTone;

    public bool IsEnteringPuzzle => Session.Phase == GamePhase.EnteringPuzzle;

    public bool HasCellSelection => _hasCellSelection;

    public bool CanUsePencilMode => !IsEnteringPuzzle;

    public bool CanClearEntries => !IsEnteringPuzzle && (Session.HasPlayerWork || Session.HasColoring);

    /// <summary>True while clicks on the board paint cells.</summary>
    public bool IsCellColoringActive => _coloringTool == ColoringTool.Cell;

    /// <summary>True while clicks on the board paint individual candidates.</summary>
    public bool IsCandidateColoringActive => _coloringTool == ColoringTool.Candidate;

    public bool IsColoringActive => _coloringTool != ColoringTool.None;

    public int ActiveColorIndex =>
        _alternatingPairIndex is int pairIndex
            ? ColoringPalette.ColorIndex(pairIndex, _alternatingSide)
            : _activeColorIndex;

    public string ColoringBrushDescription
    {
        get
        {
            if (_alternatingPairIndex is int pairIndex)
            {
                ColorPair pair = ColoringPalette.Pairs[pairIndex];
                string next = _alternatingSide == 0 ? pair.FirstName : pair.SecondName;
                return $"Alternating {pair.FirstName} / {pair.SecondName} (next: {next})";
            }

            return $"Solid {ColoringPalette.NameAt(_activeColorIndex)}";
        }
    }

    public IReadOnlyList<ColorSwatchOption> SolidColorSwatches { get; }

    public IReadOnlyList<ColorPairOption> AlternatingColorPairs { get; }

    public IReadOnlyList<DailyArchiveOption> DailyArchiveDays => _dailyArchive;

    public IReadOnlyList<SavedGameOption> SavedGames => _savedGames;

    public bool HasNoSavedGames => _savedGames.Count == 0;

    public IReadOnlyList<TutorialLessonOption> TutorialLessons => _tutorialLessons;

    public TutorialLesson ActiveTutorialLesson => _tutorialSession.Lesson;

    public string TutorialStatus => _tutorialSession.Status;

    public bool IsTutorialCompleted => _tutorialSession.IsCompleted;

    public TechniqueResult? CurrentTutorialStep => _tutorialSession.CurrentStep;

    public string GamesStatText =>
        $"Games solved: {_profile.Statistics.GamesSolved} (started {_profile.Statistics.GamesStarted})";

    public string DailyStatText => $"Daily puzzles solved: {_profile.Statistics.DailySolvedCount}";

    public string StreakStatText =>
        $"Daily streak: {_profile.Statistics.CurrentDailyStreak} day(s) · best {_profile.Statistics.LongestDailyStreak}";

    public IReadOnlyList<DifficultyStatOption> DifficultyStats
    {
        get
        {
            var stats = new List<DifficultyStatOption>(Difficulties.Count);
            foreach (DifficultyOption option in Difficulties)
            {
                stats.Add(new DifficultyStatOption(option.Name, _profile.Statistics.SolvedCount(option.Value)));
            }

            return stats;
        }
    }

    public bool IsPencilMode => Session.Mode == EntryMode.PencilMark;

    public string ModeHint => IsEnteringPuzzle
        ? "Digits are clues while entering a puzzle."
        : IsPencilMode
            ? "Digits toggle pencil marks in the selected cell."
            : "Digits place values in the selected cell.";

    /// <summary>True while a hint step is on display (drives the hint card and board highlights).</summary>
    public bool HasActiveHint => Session.CurrentHint is { Step: not null };

    public string HintHeading => Session.CurrentHint?.Step is { } step ? $"HINT · {step.Technique.Name}" : string.Empty;

    public string HintSummary => Session.CurrentHint?.Step?.Summary ?? string.Empty;

    public string HintExplanation => Session.CurrentHint?.Step?.Explanation ?? string.Empty;

    public string HintColorLegend
    {
        get
        {
            IReadOnlyList<CandidateHighlightGroup>? groups = Session.CurrentHint?.Step?.CandidateHighlightGroups;
            return groups is { Count: > 0 }
                ? string.Join(
                    "  |  ",
                    groups.Select((group, index) =>
                        $"{ColoringPalette.NameAt(index % ColoringPalette.ColorCount)}: {group.Name}"))
                : string.Empty;
        }
    }

    public bool HasHintColorLegend =>
        Session.CurrentHint?.Step?.CandidateHighlightGroups.Count > 0;

    /// <summary>True when the message card should show the plain status message (no hint on display).</summary>
    public bool IsStatusVisible => !HasActiveHint && _statusMessage.Length > 0;

    public bool IsMessageCardVisible => HasActiveHint || IsStatusVisible;

    public RelayCommand NewGameCommand { get; }

    public RelayCommand ManualEntryCommand { get; }

    public RelayCommand StartSolvingCommand { get; }

    public RelayCommand CheckCommand { get; }

    public RelayCommand UndoCommand { get; }

    public RelayCommand RedoCommand { get; }

    public RelayCommand TogglePencilCommand { get; }

    public RelayCommand EraseCommand { get; }

    public RelayCommand FillPencilMarksCommand { get; }

    public RelayCommand RestartCommand { get; }

    public RelayCommand DigitCommand { get; }

    public RelayCommand HintCommand { get; }

    public RelayCommand ApplyHintCommand { get; }

    public RelayCommand RevealCommand { get; }

    // Daily puzzles, saved games, and statistics commands:
    public RelayCommand PlayTodayCommand { get; }

    public RelayCommand PlayDailyCommand { get; }

    public RelayCommand SaveGameCommand { get; }

    public RelayCommand LoadSavedGameCommand { get; }

    public RelayCommand DeleteSavedGameCommand { get; }

    // Side-panel tab commands:
    public RelayCommand ShowPlayTabCommand { get; }

    public RelayCommand ShowPuzzlesTabCommand { get; }

    public RelayCommand ShowLearnTabCommand { get; }

    // Coloring-related commands:
    public RelayCommand ToggleCellColoringCommand { get; }

    public RelayCommand ToggleCandidateColoringCommand { get; }

    public RelayCommand SelectColorCommand { get; }

    public RelayCommand SelectAlternatingCommand { get; }

    public RelayCommand ClearColorsCommand { get; }

    public RelayCommand ShowStepCommand { get; }

    public RelayCommand ApplyTutorialStepCommand { get; }

    public RelayCommand CompleteTutorialCommand { get; }

    public RelayCommand RestartTutorialCommand { get; }

    public RelayCommand SelectTutorialCommand { get; }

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
        if (cellIndex == Session.SelectedCell && HasCellSelection)
        {
            return;
        }

        Session.SelectCell(cellIndex);
        _hasCellSelection = true;
        Refresh();
    }

    public void DeselectCell(int cellIndex)
    {
        if (IsColoringActive || !HasCellSelection || cellIndex != Session.SelectedCell)
        {
            return;
        }

        _hasCellSelection = false;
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
        if (!HasCellSelection)
        {
            return;
        }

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
        if (!HasCellSelection)
        {
            return;
        }

        if (Session.Erase())
        {
            AfterBoardEdit();
        }
    }

    private void NewGame()
    {
        _coloringTool = ColoringTool.None;
        GeneratedPuzzle generated;
        try
        {
            ulong seed = unchecked((ulong)Random.Shared.NextInt64());
            generated = PuzzleGenerator.Generate(seed, SelectedDifficulty.Value);
        }
        catch (Exception ex)
        {
            SetStatus($"Could not generate a puzzle: {ex.Message}", StatusKind.Error);
            Refresh();
            return;
        }

        Session.StartGame(generated.Puzzle, GameMetadata.Generated(SelectedDifficulty.Value));
        _hasCellSelection = true;
        _solveRecorded = false;
        _profile.RecordGameStarted();
        ShowPlayTab();
        SetStatus($"New {SelectedDifficulty.Name} puzzle - {generated.Rating.ClueCount} clues. Good luck!", StatusKind.Info);
        Refresh();
    }

    private void ShowPlayTab() => SetActiveTab(SidePanelTab.Play);

    private void ShowPuzzlesTab() => SetActiveTab(SidePanelTab.Puzzles);

    private void ShowLearnTab() => SetActiveTab(SidePanelTab.Learn);

    private void SetActiveTab(SidePanelTab tab)
    {
        if (_activeTab == tab)
        {
            return;
        }

        _activeTab = tab;
        OnPropertyChanged(nameof(IsPlayTabActive));
        OnPropertyChanged(nameof(IsPuzzlesTabActive));
        OnPropertyChanged(nameof(IsLearnTabActive));
    }

    private void PlayToday() => PlayDaily(_profile.Today);

    private void PlayDaily(object? parameter)
    {
        if (parameter is DailyArchiveOption option)
        {
            PlayDaily(option.Date);
        }
    }

    private void PlayDaily(DateOnly date)
    {
        _coloringTool = ColoringTool.None;
        GeneratedPuzzle generated;
        try
        {
            generated = PuzzleGenerator.GenerateDaily(date, SelectedDifficulty.Value);
        }
        catch (Exception ex)
        {
            SetStatus($"Could not generate the daily puzzle: {ex.Message}", StatusKind.Error);
            Refresh();
            return;
        }

        Session.StartGame(generated.Puzzle, GameMetadata.Daily(date, SelectedDifficulty.Value));
        _hasCellSelection = true;
        _solveRecorded = false;
        _profile.RecordGameStarted();
        ShowPlayTab();
        SetStatus(
            $"Daily {SelectedDifficulty.Name} puzzle for {DailyArchive.DisplayDate(date)} - {generated.Rating.ClueCount} clues. Good luck!",
            StatusKind.Info);
        Refresh();
    }

    private void StartManualEntry()
    {
        _coloringTool = ColoringTool.None;
        Session.StartManualEntry();
        _hasCellSelection = true;
        _solveRecorded = false;
        ShowPlayTab();
        SetStatus("Type the puzzle's clues, then choose Start solving. Erase removes the selected clue.", StatusKind.Info);
        Refresh();
    }

    private void StartSolving()
    {
        if (Session.TryStartSolving(out string? error))
        {
            _hasCellSelection = true;
            _solveRecorded = false;
            _profile.RecordGameStarted();
            ShowPlayTab();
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
        // Check clears the hint itself, since the status card and the hint card share one slot.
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

        if (!HasActiveHint)
        {
            SetStatus(ModeHint, StatusKind.Info);
        }

        Refresh();
    }

    /// <summary>Removes the hint on display (Esc), leaving the board as it is.</summary>
    public void DismissHint()
    {
        if (Session.CurrentHint is null)
        {
            return;
        }

        Session.ClearHint();
        Refresh();
    }

    private void RequestHint()
    {
        HintResult result = Session.RequestHint();
        if (result.Availability == HintAvailability.Available)
        {
            SetStatus(string.Empty, StatusKind.Info); // the hint card replaces the status card
        }
        else
        {
            StatusKind tone = result.Availability switch
            {
                HintAvailability.InvalidGrid or HintAvailability.NoSolution => StatusKind.Error,
                HintAvailability.AlreadySolved => StatusKind.Success,
                _ => StatusKind.Info,
            };
            SetStatus(result.Message, tone);
        }

        Refresh();
    }

    private void FillPencilMarks()
    {
        if (Session.FillValidPencilMarks())
        {
            SetStatus("Filled in the candidates still available in the current grid. Permanent hint eliminations stay removed; undo restores your previous marks.", StatusKind.Info);
        }
        else
        {
            SetStatus("Pencil marks already match the candidates allowed by the current grid.", StatusKind.Info);
        }

        Refresh();
    }

    private void ApplyHint()
    {
        if (Session.CurrentHint?.Step is not { } step || !Session.ApplyHint())
        {
            return;
        }

        if (Session.IsSolved)
        {
            bool newDaily = RecordSolveIfNeeded();
            SetStatus(SolvedStatusMessage(newDaily), StatusKind.Success);
        }
        else
        {
            SetStatus($"Applied: {step.Summary}", StatusKind.Info);
        }

        Refresh();
    }

    private void SaveGame()
    {
        if (Session.Phase != GamePhase.Playing)
        {
            return;
        }

        _profile.SaveGame(Session);
        RebuildSavedGames();
        SetStatus(
            _profile.LastSaveError is null
                ? "Game saved. You can reload it from Saved games at any time."
                : $"Game saved, but player data could not be written: {_profile.LastSaveError}",
            _profile.LastSaveError is null ? StatusKind.Info : StatusKind.Error);
        Refresh();
    }

    private void LoadSavedGame(object? parameter)
    {
        if (parameter is not SavedGameOption option)
        {
            return;
        }

        try
        {
            Session.LoadSavedGame(option.Game);
        }
        catch (Exception ex)
        {
            SetStatus($"Could not load the saved game: {ex.Message}", StatusKind.Error);
            Refresh();
            return;
        }

        _coloringTool = ColoringTool.None;
        _hasCellSelection = true;
        _solveRecorded = Session.IsSolved || Session.SolutionRevealed;
        if (option.Game.Metadata is { } metadata && (int)metadata.Difficulty >= 0 && (int)metadata.Difficulty < Difficulties.Count)
        {
            SelectedDifficulty = Difficulties[(int)metadata.Difficulty];
        }

        ShowPlayTab();
        SetStatus($"Loaded saved game: {option.Title}.", StatusKind.Info);
        Refresh();
    }

    private void DeleteSavedGame(object? parameter)
    {
        if (parameter is not SavedGameOption option || !_profile.DeleteSavedGame(option.Id))
        {
            return;
        }

        RebuildSavedGames();
        SetStatus(
            _profile.LastSaveError is null
                ? "Saved game deleted."
                : $"Saved game deleted, but player data could not be written: {_profile.LastSaveError}",
            _profile.LastSaveError is null ? StatusKind.Info : StatusKind.Error);
        Refresh();
    }

    private void RevealSolution()
    {
        RevealResult result = Session.RevealSolution();
        if (result.Revealed)
        {
            SetStatus(result.Message, StatusKind.Success);
        }
        else
        {
            StatusKind tone = result.Status switch
            {
                RevealStatus.InvalidGrid or RevealStatus.NoSolution => StatusKind.Error,
                RevealStatus.AlreadySolved => StatusKind.Success,
                _ => StatusKind.Info,
            };
            SetStatus(result.Message, tone);
        }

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

    // Coloring commands:
    private void ToggleCellColoring()
    {
        SetColoringTool(_coloringTool == ColoringTool.Cell ? ColoringTool.None : ColoringTool.Cell);
    }

    private void ToggleCandidateColoring()
    {
        SetColoringTool(_coloringTool == ColoringTool.Candidate ? ColoringTool.None : ColoringTool.Candidate);
    }

    private void SetColoringTool(ColoringTool tool)
    {
        if (IsEnteringPuzzle)
        {
            tool = ColoringTool.None;
        }

        if (_coloringTool == tool)
        {
            return;
        }

        _coloringTool = tool;
        SetStatus(
            tool switch
            {
                ColoringTool.Cell => $"Cell coloring on ({ColoringBrushDescription}). Click cells to paint; click again to clear.",
                ColoringTool.Candidate => $"Candidate coloring on ({ColoringBrushDescription}). Click a candidate to paint; click again to clear.",
                _ => "Coloring off.",
            },
            StatusKind.Info);
        Refresh();
    }

    private void SelectColor(int colorIndex)
    {
        if (!ColoringPalette.IsValidColorIndex(colorIndex))
        {
            return;
        }

        _activeColorIndex = colorIndex;
        _alternatingPairIndex = null;
        UpdateColorSelections();
        SetStatus($"Coloring brush: solid {ColoringPalette.NameAt(colorIndex)}.", StatusKind.Info);
        Refresh();
    }

    private void SelectAlternating(int pairIndex)
    {
        if (pairIndex < 0 || pairIndex >= ColoringPalette.Pairs.Count)
        {
            return;
        }

        _alternatingPairIndex = pairIndex;
        _alternatingSide = 0;
        _activeColorIndex = ColoringPalette.ColorIndex(pairIndex, 0);
        UpdateColorSelections();
        SetStatus($"Coloring brush: {ColoringBrushDescription}.", StatusKind.Info);
        Refresh();
    }

    private void UpdateColorSelections()
    {
        foreach (ColorSwatchOption swatch in SolidColorSwatches)
        {
            swatch.IsSelected = _alternatingPairIndex is null && swatch.ColorIndex == _activeColorIndex;
        }

        foreach (ColorPairOption pair in AlternatingColorPairs)
        {
            pair.IsSelected = _alternatingPairIndex == pair.PairIndex;
        }
    }

    /// <summary>Paints a cell with the active brush (called by the board view while cell coloring is active).</summary>
    public void PaintCell(int cellIndex)
    {
        if (!IsCellColoringActive || IsEnteringPuzzle)
        {
            return;
        }

        int colorIndex = ActiveColorIndex;
        int? previous = Session.CellColorAt(cellIndex);
        if (!Session.ToggleCellColor(cellIndex, colorIndex))
        {
            return;
        }

        if (_alternatingPairIndex is not null && previous != colorIndex)
        {
            _alternatingSide = 1 - _alternatingSide;
        }

        Refresh();
    }

    /// <summary>Removes a cell's scratch color while cell coloring is active.</summary>
    public void ClearCellColor(int cellIndex)
    {
        if (IsCellColoringActive && !IsEnteringPuzzle && Session.ClearCellColor(cellIndex))
        {
            Refresh();
        }
    }

    /// <summary>Paints a candidate with the active brush (called by the board view while candidate coloring is active).</summary>
    public void PaintCandidate(int cellIndex, int digit)
    {
        if (!IsCandidateColoringActive || IsEnteringPuzzle)
        {
            return;
        }

        int colorIndex = ActiveColorIndex;
        int? previous = Session.CandidateColorAt(cellIndex, digit);
        if (!Session.ToggleCandidateColor(cellIndex, digit, colorIndex))
        {
            return;
        }

        if (_alternatingPairIndex is not null && previous != colorIndex)
        {
            _alternatingSide = 1 - _alternatingSide;
        }

        Refresh();
    }

    /// <summary>Removes a candidate's scratch color while candidate coloring is active.</summary>
    public void ClearCandidateColor(int cellIndex, int digit)
    {
        if (IsCandidateColoringActive && !IsEnteringPuzzle && Session.ClearCandidateColor(cellIndex, digit))
        {
            Refresh();
        }
    }

    private void ClearColors()
    {
        if (Session.ClearColors())
        {
            SetStatus("Cleared all cell and candidate colors.", StatusKind.Info);
            Refresh();
        }
    }

    /// <summary>Leaves any active coloring tool (Esc). Returns true when a tool was active.</summary>
    public bool CancelColoringTool()
    {
        if (_coloringTool == ColoringTool.None)
        {
            return false;
        }

        SetColoringTool(ColoringTool.None);
        return true;
    }

    private static SolidColorBrush BrushFromArgb(uint argb)
    {
        var brush = new SolidColorBrush(FromArgb(argb));
        brush.Freeze();
        return brush;
    }

    private static Color FromArgb(uint argb) => Color.FromArgb(
        (byte)(argb >> 24),
        (byte)((argb >> 16) & 0xFF),
        (byte)((argb >> 8) & 0xFF),
        (byte)(argb & 0xFF));

    private void AfterBoardEdit()
    {
        if (IsEnteringPuzzle)
        {
            SetStatus("Type the puzzle's clues, then choose Start solving. Erase removes the selected clue.", StatusKind.Info);
        }
        else if (Session.IsSolved)
        {
            bool newDaily = RecordSolveIfNeeded();
            SetStatus(SolvedStatusMessage(newDaily), StatusKind.Success);
        }
        else
        {
            SetStatus(string.Empty, StatusKind.Info);
        }

        Refresh();
    }

    private bool RecordSolveIfNeeded()
    {
        if (_solveRecorded || !Session.IsSolved || Session.SolutionRevealed)
        {
            return false;
        }

        _solveRecorded = true;
        bool newDaily = _profile.RecordGameSolved(Session.Metadata);
        if (newDaily)
        {
            RebuildDailyArchive();
        }

        return newDaily;
    }

    private string SolvedStatusMessage(bool newDaily)
    {
        string message = "Solved! Every row, column, and box is complete and conflict-free.";
        if (newDaily)
        {
            int streak = _profile.Statistics.CurrentDailyStreak;
            message += $" Daily streak: {streak} day{(streak == 1 ? string.Empty : "s")}.";
        }

        return message;
    }

    private void SelectTutorial(object? parameter)
    {
        if (parameter is TutorialLessonOption option)
        {
            _tutorialSession = new TutorialSession(option.Lesson);
            _session.LoadState(_tutorialSession.Game.ExportState(), GameMetadata.Manual);
            _hasCellSelection = true;
            Refresh();
        }
    }

    private void ShowTutorialStep()
    {
        _tutorialSession.ShowStep();
        _session.LoadState(_tutorialSession.Game.ExportState(), GameMetadata.Manual);
        _hasCellSelection = true;
        Refresh();
    }

    private void ApplyTutorialStep()
    {
        if (_tutorialSession.ApplyStep())
        {
            _session.LoadState(_tutorialSession.Game.ExportState(), GameMetadata.Manual);
            _hasCellSelection = true;
            Refresh();
        }
    }

    private void CompleteTutorial()
    {
        if (_tutorialSession.Complete())
        {
            _profile.CompleteTutorialLesson(_tutorialSession.Lesson.Id);
            RebuildTutorialLessons();
            Refresh();
        }
    }

    private void RestartTutorial()
    {
        _tutorialSession.Restart();
        _session.LoadState(_tutorialSession.Game.ExportState(), GameMetadata.Manual);
        _hasCellSelection = true;
        Refresh();
    }

    private void RebuildTutorialLessons()
    {
        var items = new List<TutorialLessonOption>();
        foreach (TutorialLesson lesson in TutorialCatalog.Default.Lessons)
        {
            items.Add(new TutorialLessonOption(
                lesson,
                _profile.TutorialProgress.IsCompleted(lesson.Id)));
        }

        _tutorialLessons = items;
        OnPropertyChanged(nameof(TutorialLessons));
    }

    private void RebuildDailyArchive()
    {
        DateOnly today = _profile.Today;
        Difficulty difficulty = SelectedDifficulty.Value;
        var items = new List<DailyArchiveOption>(DailyArchive.DefaultWindowDays);
        foreach (DateOnly date in DailyArchive.RecentDates(today))
        {
            bool completed = _profile.Statistics.HasCompletedDaily(date, difficulty);
            items.Add(new DailyArchiveOption(date, DailyArchive.Label(date, today), completed ? "Solved" : "Play", completed));
        }

        _dailyArchive = items;
        OnPropertyChanged(nameof(DailyArchiveDays));
    }

    private void RebuildSavedGames()
    {
        var items = new List<SavedGameOption>();
        foreach (SavedGame saved in _profile.SavedGames)
        {
            items.Add(new SavedGameOption(saved, DescribeSavedGame(saved), DescribeSavedGameDetail(saved)));
        }

        _savedGames = items;
        OnPropertyChanged(nameof(SavedGames));
        OnPropertyChanged(nameof(HasNoSavedGames));
    }

    private string DescribeSavedGame(SavedGame saved)
    {
        GameMetadata? metadata = saved.Metadata;
        if (metadata is null || metadata.Source == PuzzleSource.Manual)
        {
            return "Manual puzzle";
        }

        string difficulty = DifficultyName(metadata.Difficulty);
        if (metadata.Source == PuzzleSource.Daily)
        {
            DateOnly date = metadata.DailyDate ?? _profile.Today;
            return $"Daily · {DailyArchive.DisplayDate(date)} · {difficulty}";
        }

        return $"{difficulty} puzzle";
    }

    private string DescribeSavedGameDetail(SavedGame saved)
    {
        int clues = 0;
        int remaining = 0;
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            if (saved.State.Givens[cell] && saved.State.Values[cell] != 0)
            {
                clues++;
            }

            if (saved.State.Values[cell] == 0)
            {
                remaining++;
            }
        }

        string cells = remaining == 0 ? "complete" : $"{remaining} empty";
        string savedAt = saved.SavedAtUtc.ToLocalTime().ToString("MMM d, HH:mm", CultureInfo.InvariantCulture);
        return $"{clues} clues · {cells} · saved {savedAt}";
    }

    private string DifficultyName(Difficulty difficulty)
    {
        foreach (DifficultyOption option in Difficulties)
        {
            if (option.Value == difficulty)
            {
                return option.Name;
            }
        }

        return difficulty.ToString();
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
        OnPropertyChanged(nameof(IsStatusVisible));
        OnPropertyChanged(nameof(IsMessageCardVisible));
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
