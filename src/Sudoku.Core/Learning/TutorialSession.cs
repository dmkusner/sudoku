using Sudoku.Core.Model;
using Sudoku.Core.Parsing;
using Sudoku.Core.Play;
using Sudoku.Core.Techniques;

namespace Sudoku.Core.Learning;

/// <summary>
/// Interactive one-technique walkthrough. The lesson board is resettable and exposes
/// the target technique's next result for highlighting and application.
/// </summary>
public sealed class TutorialSession
{
    private readonly GameSession _game = new();
    private readonly bool[] _givens = new bool[Board.CellCount];
    private bool _completed;

    public TutorialSession(TutorialLesson lesson)
    {
        Lesson = lesson ?? throw new ArgumentNullException(nameof(lesson));
        Restart();
    }

    public TutorialLesson Lesson { get; }

    public GameSession Game => _game;

    public TechniqueResult? CurrentStep { get; private set; }

    public bool IsCompleted => _completed;

    public string Status { get; private set; } = "Press Show step to see this technique in action.";

    public bool ShowStep()
    {
        CurrentStep = Lesson.Technique.Find(BuildBoard());
        if (CurrentStep is null)
        {
            Status = $"No {Lesson.Technique.Name} step is available on the current board.";
            return false;
        }

        Status = CurrentStep.Explanation;
        return true;
    }

    public bool ApplyStep()
    {
        if (CurrentStep is null)
        {
            return false;
        }

        Board board = BuildBoard();
        CurrentStep.ApplyTo(board);
        _game.LoadState(GameStateFromBoard(board), GameMetadata.Manual);
        CurrentStep = null;
        Status = $"Applied {Lesson.Technique.Name}.";
        return true;
    }

    public bool Complete()
    {
        if (!IsCompleted)
        {
            _completed = true;
            Status = $"{Lesson.Title} completed.";
        }

        return _completed;
    }

    public void Restart()
    {
        if (!PuzzleText.TryParse(Lesson.PuzzleText, out Board? puzzle, out string? error) || puzzle is null)
        {
            throw new InvalidOperationException($"The tutorial lesson contains an invalid puzzle: {error}");
        }

        _game.StartGame(puzzle, GameMetadata.Manual);
        _game.FillValidPencilMarks();
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            _givens[cell] = puzzle.IsGiven(cell);
        }
        CurrentStep = null;
        _completed = false;
        Status = "Press Show step to see this technique in action.";
    }

    private Board BuildBoard()
    {
        var values = new int[Board.CellCount];
        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            values[cell] = _game.ValueAt(cell);
        }

        Board board = Board.FromValues(values);
        board.RefreshCandidates();
        return board;
    }

    private GameState GameStateFromBoard(Board board)
    {
        var values = new int[Board.CellCount];
        var givens = new bool[Board.CellCount];
        var marks = new ushort[Board.CellCount];
        var eliminations = new ushort[Board.CellCount];
        var cellColors = Enumerable.Repeat(-1, Board.CellCount).ToArray();
        var candidateColors = Enumerable.Repeat(-1, Board.CellCount * Board.Size).ToArray();

        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            values[cell] = board.ValueAt(cell);
            givens[cell] = _givens[cell];
            marks[cell] = board.CandidatesAt(cell).Mask;
        }

        return new GameState(
            values, givens, marks, eliminations, cellColors, candidateColors,
            0, EntryMode.Value, GamePhase.Playing, false);
    }
}
