using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DartCounter.App.Services;
using DartCounter.Core.Stats;

namespace DartCounter.App.ViewModels;

public partial class StatsViewModel : ObservableObject
{
  private readonly PlayerStatsStore _store;

  public StatsViewModel(PlayerStatsStore store)
  {
    _store = store;
    Refresh();
  }

  public ObservableCollection<PlayerStatRow> Rows { get; } = [];

  [ObservableProperty]
  private string _storagePath = "";

  [ObservableProperty]
  private bool _hasPlayers;

  [ObservableProperty]
  private int _playerCount;

  [RelayCommand]
  public void Refresh()
  {
    StoragePath = _store.GetStoragePath();
    Rows.Clear();
    foreach (var p in _store.Book.Players.Values.OrderByDescending(x => x.LastPlayedUtc))
      Rows.Add(PlayerStatRow.From(p));

    PlayerCount = Rows.Count;
    HasPlayers = PlayerCount > 0;
  }
}

public sealed class PlayerStatRow
{
  public string UserName { get; init; } = "";
  public string Initial { get; init; } = "?";
  public string Record { get; init; } = "";
  public string WinRate { get; init; } = "";
  public string Average { get; init; } = "";
  public string Legs { get; init; } = "";
  public string Checkouts { get; init; } = "";
  public string Busts { get; init; } = "";
  public string Visits { get; init; } = "";
  public string LastPlayed { get; init; } = "";

  public static PlayerStatRow From(PlayerStatistics p)
  {
    var winRate = p.MatchesPlayed > 0
        ? $"{(100.0 * p.MatchesWon / p.MatchesPlayed):F0}%"
        : "—";

    return new PlayerStatRow
    {
      UserName = p.UserName,
      Initial = string.IsNullOrWhiteSpace(p.UserName)
          ? "?"
          : char.ToUpperInvariant(p.UserName.Trim()[0]).ToString(),
      Record = $"{p.MatchesWon}W · {p.MatchesLost}L",
      WinRate = winRate,
      Average = p.Visits > 0 ? p.ThreeDartAverage.ToString("F1") : "—",
      Legs = $"{p.LegsWon}W · {p.LegsLost}L",
      Checkouts = p.Checkouts.ToString(),
      Busts = p.Busts.ToString(),
      Visits = p.Visits.ToString(),
      LastPlayed = p.LastPlayedUtc == default
          ? "Never"
          : p.LastPlayedUtc.ToLocalTime().ToString("g")
    };
  }
}