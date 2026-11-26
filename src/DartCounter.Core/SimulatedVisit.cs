namespace DartCounter.Core;

/// <summary>Per-dart outcome from <see cref="DartBotSimulator"/> (visit total is sum of thrown darts).</summary>
public readonly record struct SimulatedVisit(int Total, int DartsThrown, int Dart1, int Dart2, int Dart3)
{
  public static SimulatedVisit FromScoringThrows(int d1, int d2, int d3) =>
      new(d1 + d2 + d3, 3, d1, d2, d3);

  public static SimulatedVisit FromDartList(IReadOnlyList<int> darts)
  {
    var d1 = darts.Count > 0 ? darts[0] : 0;
    var d2 = darts.Count > 1 ? darts[1] : 0;
    var d3 = darts.Count > 2 ? darts[2] : 0;
    return new(darts.Sum(), darts.Count, d1, d2, d3);
  }

  public static SimulatedVisit FromCheckout(int total, int dartsUsed = 3)
  {
    if (dartsUsed <= 1)
      return new(total, 1, total, 0, 0);
    if (dartsUsed == 2)
      return new(total, 2, total / 2, total - total / 2, 0);
    return new(total, 3, total / 3, total / 3, total - (2 * (total / 3)));
  }

  public void AppendDartsTo(ICollection<int> target)
  {
    target.Add(Dart1);
    if (DartsThrown >= 2) target.Add(Dart2);
    if (DartsThrown >= 3) target.Add(Dart3);
  }

  /// <summary>Adjust thrown darts so they sum to the visit actually applied by <see cref="RulesEngine"/>.</summary>
  public static SimulatedVisit AlignToAppliedVisit(SimulatedVisit physics, int appliedVisit)
  {
    if (appliedVisit <= 0)
    {
      var zeroDarts = physics.DartsThrown is > 0 and <= 3 ? physics.DartsThrown : 3;
      return new(0, zeroDarts, 0, 0, 0);
    }

    if (physics.Total == appliedVisit)
      return physics;

    var n = Math.Clamp(physics.DartsThrown, 1, 3);
    Span<int> raw = stackalloc[] { physics.Dart1, physics.Dart2, physics.Dart3 };
    var sum = 0;
    for (var i = 0; i < n; i++)
      sum += raw[i];

    if (sum <= 0)
      return FromCheckout(appliedVisit, n);

    var d1 = 0;
    var d2 = 0;
    var d3 = 0;
    var allocated = 0;
    for (var i = 0; i < n; i++)
    {
      var slice = i == n - 1
          ? appliedVisit - allocated
          : (int)Math.Round(raw[i] * (double)appliedVisit / sum);
      if (i == 0) d1 = slice;
      else if (i == 1) d2 = slice;
      else d3 = slice;
      allocated += slice;
    }

    if (allocated != appliedVisit && n >= 1)
    {
      d1 += appliedVisit - allocated;
      if (n == 1) { d2 = 0; d3 = 0; }
    }

    return new(appliedVisit, n, d1, d2, d3);
  }
}

public readonly record struct BotVisitSuggestion(int Visit, SimulatedVisit Physics);

public static class DartScoringStats
{
  /// <summary>Mean points per three darts from individual dart scores.</summary>
  public static double ThreeDartAverage(IReadOnlyList<int> dartScores) =>
      dartScores.Count == 0 ? 0 : dartScores.Sum() * 3.0 / dartScores.Count;
}