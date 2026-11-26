using DartCounter.Core;

namespace DartCounter.Core.Tests;

public class VisitValidatorTests
{
  [Theory]
  [InlineData(501, 180, 321)]
  [InlineData(100, 60, 40)]
  public void ScoringVisit_ReducesRemaining(int remaining, int visit, int expected)
  {
    var outcome = VisitValidator.Evaluate(remaining, true, visit, InRule.StraightIn, OutRule.DoubleOut);
    Assert.Equal(VisitApplyResult.Applied, outcome.Result);
    Assert.Equal(expected, outcome.NewRemaining);
  }

  [Theory]
  [InlineData(22, 21)]
  public void DoubleOut_InvalidCheckout_Busts(int remaining, int visit)
  {
    var outcome = VisitValidator.Evaluate(remaining, true, visit, InRule.StraightIn, OutRule.DoubleOut);
    Assert.Equal(VisitApplyResult.Bust, outcome.Result);
    Assert.Equal(remaining, outcome.NewRemaining);
  }

  [Fact]
  public void DoubleOut_LeavesOne_Busts()
  {
    var outcome = VisitValidator.Evaluate(21, true, 20, InRule.StraightIn, OutRule.DoubleOut);
    Assert.Equal(VisitApplyResult.Bust, outcome.Result);
  }

  [Theory]
  [InlineData(50, 50)]
  [InlineData(40, 40)]
  [InlineData(170, 170)]
  public void DoubleOut_ValidCheckout_WinsLeg(int remaining, int visit)
  {
    var outcome = VisitValidator.Evaluate(remaining, true, visit, InRule.StraightIn, OutRule.DoubleOut);
    Assert.Equal(VisitApplyResult.LegWon, outcome.Result);
    Assert.True(outcome.LegWon);
  }

  [Fact]
  public void DoubleIn_OpensOnTwoPlus()
  {
    var outcome = VisitValidator.Evaluate(501, false, 45, InRule.DoubleIn, OutRule.DoubleOut);
    Assert.Equal(VisitApplyResult.Applied, outcome.Result);
    Assert.True(outcome.HasOpened);
    Assert.Equal(456, outcome.NewRemaining);
  }

  [Fact]
  public void DoubleIn_ZeroBeforeOpen_StaysClosed()
  {
    var outcome = VisitValidator.Evaluate(501, false, 0, InRule.DoubleIn, OutRule.DoubleOut);
    Assert.False(outcome.HasOpened);
    Assert.Equal(501, outcome.NewRemaining);
  }

  [Fact]
  public void RulesEngine_Undo_RestoresPrior()
  {
    var engine = new RulesEngine(new MatchFormat());
    engine.ApplyVisit(60);
    Assert.Equal(441, engine.Current.Player1.Remaining);
    Assert.Equal(1, engine.Current.ActivePlayerIndex);
    Assert.True(engine.Undo());
    Assert.Equal(501, engine.Current.Player1.Remaining);
    Assert.Equal(0, engine.Current.ActivePlayerIndex);
  }
}