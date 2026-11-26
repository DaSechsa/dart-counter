using DartCounter.Core.Stats;

namespace DartCounter.Core.Tests;

public class PlayerStatisticsTests
{
  [Fact]
  public void Book_RecordsMatchPerUserName()
  {
    var book = new PlayerStatisticsBook();
    book.ApplyMatch(new CompletedMatchStats
    {
      WinnerIndex = 0,
      Player1 = new MatchParticipantStats
      {
        UserName = "Alice",
        Visits = 20,
        PointsScored = 600,
        LegsWon = 2,
        Checkouts = 2
      },
      Player2 = new MatchParticipantStats
      {
        UserName = "Bob",
        Visits = 18,
        PointsScored = 520,
        LegsWon = 1,
        Busts = 3
      }
    });

    var alice = book.GetOrCreate("Alice");
    Assert.Equal(1, alice.MatchesWon);
    Assert.Equal(30.0, alice.ThreeDartAverage);
    var bob = book.GetOrCreate("Bob");
    Assert.Equal(1, bob.MatchesLost);
    Assert.Equal(3, bob.Busts);
  }

  [Fact]
  public void Book_SkipsCpuOpponent()
  {
    var book = new PlayerStatisticsBook();
    book.ApplyMatch(new CompletedMatchStats
    {
      WinnerIndex = 0,
      Player1 = new MatchParticipantStats { UserName = "Alice", LegsWon = 2, Visits = 5, PointsScored = 100 },
      Player2 = new MatchParticipantStats { UserName = "Steady", IsCpu = true, LegsWon = 0, Visits = 5, PointsScored = 80 }
    });

    Assert.Single(book.Players);
    Assert.True(book.Players.ContainsKey("Alice"));
  }
}