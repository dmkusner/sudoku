using System.Text.Json;
using System.Text.Json.Serialization;
using Sudoku.Core.Model;
using Sudoku.Core.Play;
using Sudoku.Core.Learning;

namespace Sudoku.Core.Persistence;

/// <summary>
/// Local JSON persistence for saved games and statistics. The default location is
/// <c>%LOCALAPPDATA%\Sudoku\player-data.json</c>; tests pass a temporary directory.
/// Writes go through a temporary file and an overwrite move so a crash cannot leave a
/// half-written data file.
/// </summary>
public sealed class PlayerStore
{
    private const string FileName = "player-data.json";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public PlayerStore(string dataDirectory)
    {
        if (string.IsNullOrWhiteSpace(dataDirectory))
        {
            throw new ArgumentException("A data directory is required.", nameof(dataDirectory));
        }

        DataDirectory = dataDirectory;
    }

    public string DataDirectory { get; }

    public string DataFilePath => Path.Combine(DataDirectory, FileName);

    /// <summary>The per-user application data store under local application data.</summary>
    public static PlayerStore CreateDefault()
    {
        string baseDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(baseDirectory))
        {
            baseDirectory = Path.GetTempPath();
        }

        return new PlayerStore(Path.Combine(baseDirectory, "Sudoku"));
    }

    /// <summary>Loads player data; a missing or unreadable file yields empty data.</summary>
    public PlayerData Load()
    {
        if (!File.Exists(DataFilePath))
        {
            return new PlayerData();
        }

        try
        {
            string json = File.ReadAllText(DataFilePath);
            PlayerData? data = JsonSerializer.Deserialize<PlayerData>(json, SerializerOptions);
            if (data is null)
            {
                return new PlayerData();
            }

            List<SavedGame> savedGames = data.SavedGames ?? [];
            data.SavedGames = [.. savedGames.Where(IsUsableSavedGame)];
            data.Statistics ??= new PlayerStatistics();
            data.TutorialProgress ??= new TutorialProgress();
            data.TutorialProgress.Normalize();
            data.Statistics.Normalize();
            return data;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new PlayerData();
        }
    }

    /// <summary>Writes player data atomically, creating the data directory when needed.</summary>
    public void Save(PlayerData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        data.SavedGames ??= [];
        data.Statistics ??= new PlayerStatistics();
        data.TutorialProgress ??= new TutorialProgress();
        data.TutorialProgress.Normalize();
        data.Statistics.Normalize();

        Directory.CreateDirectory(DataDirectory);
        string json = JsonSerializer.Serialize(data, SerializerOptions);
        string temporaryPath = DataFilePath + ".tmp";
        File.WriteAllText(temporaryPath, json);
        File.Move(temporaryPath, DataFilePath, overwrite: true);
    }

    private static bool IsUsableSavedGame(SavedGame? game)
    {
        if (game is null
            || string.IsNullOrEmpty(game.Id)
            || string.IsNullOrWhiteSpace(game.Puzzle)
            || game.State is not { } state)
        {
            return false;
        }

        return state.Values is { Length: Board.CellCount }
            && state.Givens is { Length: Board.CellCount }
            && state.Marks is { Length: Board.CellCount }
            && state.Eliminations is { Length: Board.CellCount }
            && state.CellColors is { Length: Board.CellCount }
            && state.CandidateColors is { Length: Board.CellCount * Board.Size };
    }
}
