namespace DartCounter.Core.Stats;

/// <summary>
/// Match 3-dart average: scoring points divided by visit count (bust visits count as visits but add 0 points).
/// </summary>
public sealed class VisitScoringStats
{
  public int Visits { get; private set; }
  public int PointsScored { get; private set; }
  public int Busts { get; private set; }

  public double ThreeDartAverage => Visits == 0 ? 0 : PointsScored / (double)Visits;

  public void Record(int visit, VisitApplyResult result)
  {
    if (result == VisitApplyResult.Invalid)
      return;

    Visits++;
    if (result == VisitApplyResult.Bust)
      Busts++;
    else
      PointsScored += visit;
  }
}