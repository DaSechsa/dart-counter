using DartCounter.Core;

namespace DartCounter.Core.Tests;

public class DartScoringStatsTests
{
  [Fact]
  public void ThreeDartAverage_IsPointsPerDartTimesThree()
  {
    var darts = new List<int> { 60, 20, 20, 57, 19, 19 };
    Assert.Equal((60 + 20 + 20 + 57 + 19 + 19) / 6.0 * 3, DartScoringStats.ThreeDartAverage(darts), 3);
  }
}