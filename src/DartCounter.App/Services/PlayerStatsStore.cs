using System.IO;
using System.Text.Json;
using DartCounter.Core.Stats;

namespace DartCounter.App.Services;

public sealed class PlayerStatsStore
{
  private static readonly JsonSerializerOptions JsonOptions = new()
  {
    WriteIndented = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
  };

  private readonly string _filePath;
  private PlayerStatisticsBook _book = new();

  public PlayerStatsStore()
  {
    var folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "DartCounter");
    Directory.CreateDirectory(folder);
    _filePath = Path.Combine(folder, "player-stats.json");
    Load();
  }

  public PlayerStatisticsBook Book => _book;

  public string GetStoragePath() => _filePath;

  public IReadOnlyList<string> GetKnownUserNames() =>
      _book.Players.Values
          .OrderByDescending(p => p.LastPlayedUtc)
          .Select(p => p.UserName)
          .ToList();

  public void Load()
  {
    if (!File.Exists(_filePath))
    {
      _book = new PlayerStatisticsBook();
      return;
    }

    try
    {
      var json = File.ReadAllText(_filePath);
      _book = JsonSerializer.Deserialize<PlayerStatisticsBook>(json, JsonOptions) ?? new PlayerStatisticsBook();
    }
    catch
    {
      _book = new PlayerStatisticsBook();
    }
  }

  public void Save()
  {
    var json = JsonSerializer.Serialize(_book, JsonOptions);
    File.WriteAllText(_filePath, json);
  }

  public void RecordMatch(CompletedMatchStats match)
  {
    _book.ApplyMatch(match);
    Save();
  }
}