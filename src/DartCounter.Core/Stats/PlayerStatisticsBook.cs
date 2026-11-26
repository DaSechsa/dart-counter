namespace DartCounter.Core.Stats;

public sealed class PlayerStatisticsBook
{
  public Dictionary<string, PlayerStatistics> Players { get; set; } = new(StringComparer.OrdinalIgnoreCase);

  public PlayerStatistics GetOrCreate(string userName)
  {
    var key = NormalizeUserName(userName);
    if (!Players.TryGetValue(key, out var stats))
    {
      stats = new PlayerStatistics { UserName = key };
      Players[key] = stats;
    }
    return stats;
  }

  public void ApplyMatch(CompletedMatchStats match)
  {
    ApplyParticipant(match.Player1, match.WinnerIndex == 0, match.Player2.LegsWon);
    if (!match.Player2.IsCpu)
      ApplyParticipant(match.Player2, match.WinnerIndex == 1, match.Player1.LegsWon);
  }

  private void ApplyParticipant(MatchParticipantStats p, bool won, int legsLost)
  {
    if (p.IsCpu || string.IsNullOrWhiteSpace(p.UserName))
      return;

    var stats = GetOrCreate(p.UserName);
    stats.RecordMatch(won, p.LegsWon, legsLost, p.Visits, p.DartsThrown, p.PointsScored, p.Checkouts, p.Busts);
  }

  public static string NormalizeUserName(string name)
  {
    var trimmed = name.Trim();
    return string.IsNullOrEmpty(trimmed) ? "Player" : trimmed;
  }
}