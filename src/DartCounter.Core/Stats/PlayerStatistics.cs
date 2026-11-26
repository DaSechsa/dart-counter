namespace DartCounter.Core.Stats;

public sealed class PlayerStatistics
{
  public string UserName { get; set; } = "";

  public int MatchesPlayed { get; set; }
  public int MatchesWon { get; set; }
  public int MatchesLost { get; set; }

  public int LegsWon { get; set; }
  public int LegsLost { get; set; }

  public int Visits { get; set; }
  public int DartsThrown { get; set; }
  public int PointsScored { get; set; }
  public int Checkouts { get; set; }
  public int Busts { get; set; }

  public DateTimeOffset LastPlayedUtc { get; set; }

  public double ThreeDartAverage => DartsThrown > 0
      ? PointsScored * 3.0 / DartsThrown
      : Visits == 0 ? 0 : PointsScored / (double)Visits;

  public void RecordMatch(bool won, int legsWon, int legsLost, int visits, int dartsThrown, int points, int checkouts, int busts)
  {
    MatchesPlayed++;
    if (won)
      MatchesWon++;
    else
      MatchesLost++;

    LegsWon += legsWon;
    LegsLost += legsLost;
    Visits += visits;
    DartsThrown += dartsThrown;
    PointsScored += points;
    Checkouts += checkouts;
    Busts += busts;
    LastPlayedUtc = DateTimeOffset.UtcNow;
  }
}

public sealed class MatchParticipantStats
{
  public string UserName { get; init; } = "";
  public bool IsCpu { get; init; }
  public int LegsWon { get; set; }
  public int Visits { get; set; }
  public int DartsThrown { get; set; }
  public int PointsScored { get; set; }
  public int Checkouts { get; set; }
  public int Busts { get; set; }

  public double ThreeDartAverage => DartsThrown == 0 ? 0 : PointsScored * 3.0 / DartsThrown;
}

public sealed class CompletedMatchStats
{
  public int WinnerIndex { get; init; }
  public MatchParticipantStats Player1 { get; init; } = new();
  public MatchParticipantStats Player2 { get; init; } = new();
  public DateTimeOffset CompletedUtc { get; init; } = DateTimeOffset.UtcNow;
}