using DartCounter.Core;

namespace DartCounter.Core.Tests;

public class MatchFormatTests
{
  [Fact]
  public void LegWin_IncrementsLegs_AndStartsNewLeg()
  {
    var format = new MatchFormat
    {
      Structure = MatchStructure.FirstToSets,
      LegsToWinSet = 2,
      SetsToWinMatch = 1,
      StartingScore = 501
    };
    var engine = new RulesEngine(format);

    engine.ApplyVisit(501); // player 1 - invalid? 501 max visit 180

    // Checkout player 1 from 40
    while (engine.Current.Player1.Remaining > 40)
      engine.ApplyVisit(60); // alternate players messy

    // Direct approach: force low remaining
    engine.Current.Player1.Remaining = 40;
    engine.Current.Player2.Remaining = 100;
    engine.Current.ActivePlayerIndex = 0;
    engine.ApplyVisit(40);

    Assert.True(engine.Current.LegComplete);
    Assert.Equal(1, engine.Current.Player1.LegsWonInSet);

    engine.StartNextLegAfterWin();
    Assert.False(engine.Current.LegComplete);
    Assert.Equal(501, engine.Current.Player1.Remaining);
  }
}