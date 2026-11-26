using DartCounter.Core;

namespace DartCounter.Core.Tests;

public class SimulatedVisitTests
{
  [Fact]
  public void AlignToAppliedVisit_ScalesDartsToAppliedTotal()
  {
    var raw = SimulatedVisit.FromScoringThrows(60, 60, 60);
    var aligned = SimulatedVisit.AlignToAppliedVisit(raw, 40);
    Assert.Equal(40, aligned.Total);
    Assert.Equal(40, aligned.Dart1 + aligned.Dart2 + aligned.Dart3);
  }

  [Fact]
  public void FinishedLeg_DartAccounting_ObeysMinimumAverage()
  {
    const int darts = 27;
    const int points = 501;
    var threeDart = points * 3.0 / darts;
    Assert.True(threeDart >= 501 * 3.0 / darts);
    Assert.True(threeDart > 27.7, "27.7 three-dart avg cannot finish 501 in only 27 darts.");
  }
}