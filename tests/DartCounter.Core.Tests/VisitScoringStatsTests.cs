using DartCounter.Core;
using DartCounter.Core.Stats;

namespace DartCounter.Core.Tests;

public class VisitScoringStatsTests
{
  [Fact]
  public void ThreeDartAverage_ExcludesPointsOnBustVisits()
  {
    var stats = new VisitScoringStats();
    stats.Record(60, VisitApplyResult.Applied);
    stats.Record(100, VisitApplyResult.Bust);
    stats.Record(40, VisitApplyResult.LegWon);

    Assert.Equal(3, stats.Visits);
    Assert.Equal(1, stats.Busts);
    Assert.Equal(100, stats.PointsScored);
    Assert.Equal(100 / 3.0, stats.ThreeDartAverage, 3);
  }
}