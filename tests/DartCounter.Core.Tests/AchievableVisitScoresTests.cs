using DartCounter.Core;

namespace DartCounter.Core.Tests;

public class AchievableVisitScoresTests
{
  [Theory]
  [InlineData(180)]
  [InlineData(60)]
  [InlineData(45)]
  [InlineData(41)]
  [InlineData(26)]
  [InlineData(57)]
  public void Achievable_CommonVisits(int visit)
  {
    Assert.True(AchievableVisitScores.IsAchievable(visit));
  }

  [Theory]
  [InlineData(179)]
  [InlineData(178)]
  [InlineData(176)]
  [InlineData(175)]
  [InlineData(173)]
  [InlineData(172)]
  [InlineData(169)]
  [InlineData(163)]
  public void Achievable_RejectsClassicImpossibleTotals(int visit)
  {
    Assert.False(AchievableVisitScores.IsAchievable(visit));
  }

  [Theory]
  [InlineData(179)]
  [InlineData(169)]
  [InlineData(163)]
  public void VisitValidator_RejectsImpossibleVisit(int visit)
  {
    var outcome = VisitValidator.Evaluate(501, true, visit, InRule.StraightIn, OutRule.DoubleOut);
    Assert.Equal(VisitApplyResult.Invalid, outcome.Result);
    Assert.Contains("Impossible", outcome.Message);
  }
}