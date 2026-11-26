using DartCounter.Core;

namespace DartCounter.Core.Tests;

public class MatchStructureTests
{
  [Fact]
  public void FirstToLegs_CompletesMatch_WhenTargetReached()
  {
    var format = new MatchFormat
    {
      Structure = MatchStructure.FirstToLegs,
      LegsToWinMatch = 2,
      StartingScore = 501
    };
    var engine = new RulesEngine(format);

    WinLegForPlayer(engine, 0);
    Assert.False(engine.Current.MatchComplete);
    engine.StartNextLegAfterWin();

    WinLegForPlayer(engine, 0);
    Assert.True(engine.Current.MatchComplete);
    Assert.Equal(2, engine.Current.Player1.LegsWonInSet);
  }

  [Fact]
  public void FirstToSets_StillUsesSets()
  {
    var format = new MatchFormat
    {
      Structure = MatchStructure.FirstToSets,
      LegsToWinSet = 1,
      SetsToWinMatch = 2,
      StartingScore = 501
    };
    var engine = new RulesEngine(format);

    WinLegForPlayer(engine, 0);
    engine.StartNextLegAfterWin();
    WinLegForPlayer(engine, 0);

    Assert.True(engine.Current.MatchComplete);
    Assert.Equal(2, engine.Current.Player1.SetsWon);
  }

  private static void WinLegForPlayer(RulesEngine engine, int playerIndex)
  {
    engine.Current.ActivePlayerIndex = playerIndex;
    var player = engine.Current.ActivePlayer;
    player.Remaining = 40;
    engine.ApplyVisit(40);
  }
}