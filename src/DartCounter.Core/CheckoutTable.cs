namespace DartCounter.Core;

/// <summary>
/// Checkout paths and validation for visit-total entry (up to 3 darts per visit).
/// </summary>
public static class CheckoutTable
{
  private static readonly HashSet<int> DoubleOutFinishable = BuildDoubleOutFinishable();
  private static readonly Dictionary<int, string> CheckoutHints = BuildCheckoutHints();

  private static HashSet<int> BuildDoubleOutFinishable()
  {
    var finishable = new HashSet<int>();
    for (var remaining = 2; remaining <= 170; remaining++)
    {
      if (CanCheckoutWithVisitTotal(remaining, remaining, OutRule.DoubleOut))
        finishable.Add(remaining);
    }
    return finishable;
  }

  private static Dictionary<int, string> BuildCheckoutHints()
  {
    var hints = new Dictionary<int, string>();
    foreach (var remaining in DoubleOutFinishable.OrderByDescending(x => x))
    {
      if (TryGetHint(remaining, OutRule.DoubleOut, out var hint))
        hints[remaining] = hint;
    }
    return hints;
  }

  public static bool IsImpossibleCheckoutRemaining(int remaining, OutRule outRule)
  {
    if (remaining <= 0)
      return true;
    if (outRule != OutRule.DoubleOut)
      return remaining > 180;
    return remaining > 170 || (remaining >= 169 && remaining <= 179 && !DoubleOutFinishable.Contains(remaining));
  }

  public static string? GetHint(int remaining, OutRule outRule)
  {
    if (outRule == OutRule.DoubleOut && CheckoutHints.TryGetValue(remaining, out var hint))
      return hint;
    return TryGetHint(remaining, outRule, out var custom) ? custom : null;
  }

  public static bool CanCheckoutWithVisitTotal(int remaining, int visitTotal, OutRule outRule)
  {
    if (visitTotal < 0 || visitTotal > 180)
      return false;
    if (visitTotal != remaining)
      return false;
    return VisitScoresToCheckout(remaining, visitTotal, outRule);
  }

  public static bool VisitScoresToCheckout(int scoreBeforeVisit, int visitTotal, OutRule outRule)
  {
    if (visitTotal <= 0 || visitTotal > scoreBeforeVisit)
      return false;
    return SearchCheckout(scoreBeforeVisit, visitTotal, 3, outRule);
  }

  private static bool SearchCheckout(int left, int visitTarget, int dartsLeft, OutRule outRule)
  {
    return SearchCheckoutCore(left, visitTarget, dartsLeft, outRule, 0);
  }

  private static bool SearchCheckoutCore(int left, int visitTarget, int dartsLeft, OutRule outRule, int scoredSoFar)
  {
    if (dartsLeft == 0)
      return left == 0 && scoredSoFar == visitTarget;

    if (scoredSoFar >= visitTarget)
      return false;

    foreach (var dart in EnumerateDartScores())
    {
      if (scoredSoFar + dart > visitTarget)
        continue;

      var newLeft = left - dart;
      if (newLeft < 0)
        continue;

      var isLastDart = dartsLeft == 1;
      if (isLastDart)
      {
        if (newLeft != 0)
          continue;
        if (!IsValidFinishingDartCore(dart, outRule))
          continue;
      }
      else
      {
        if (outRule == OutRule.DoubleOut && newLeft == 1)
          continue;
      }

      if (SearchCheckoutCore(newLeft, visitTarget, dartsLeft - 1, outRule, scoredSoFar + dart))
        return true;
    }

    return false;
  }

  public static bool IsValidFinishingDart(int dart, OutRule outRule) => IsValidFinishingDartCore(dart, outRule);

  /// <summary>Planned dart scores to finish in at most <paramref name="dartsAvailable"/> darts (double-out).</summary>
  public static bool TryGetCheckoutSequence(int remaining, int dartsAvailable, OutRule outRule, out int[] sequence)
  {
    var picks = new List<int>();
    if (!FindPath(remaining, remaining, dartsAvailable, outRule, picks, out _))
    {
      sequence = [];
      return false;
    }

    sequence = picks.ToArray();
    return sequence.Length > 0;
  }

  private static bool IsValidFinishingDartCore(int dart, OutRule outRule) => outRule switch
  {
    OutRule.DoubleOut => dart == 50 || (dart % 2 == 0 && dart >= 2 && dart <= 40),
    OutRule.SingleOut => dart is >= 1 and <= 60 or 25 or 50,
    OutRule.MasterOut => dart is >= 1 and <= 60 or 25 or 50,
    _ => false
  };

  private static IEnumerable<int> EnumerateDartScores()
  {
    yield return 50;
    yield return 25;
    for (var i = 20; i >= 1; i--)
    {
      yield return i * 3;
      yield return i * 2;
      yield return i;
    }
  }

  private static bool TryGetHint(int remaining, OutRule outRule, out string hint)
  {
    hint = "";
    if (!VisitScoresToCheckout(remaining, remaining, outRule))
      return false;

    if (FindPath(remaining, remaining, 3, outRule, [], out var path))
    {
      hint = path;
      return true;
    }

    return false;
  }

  private static bool FindPath(int left, int visitTarget, int dartsLeft, OutRule outRule, List<int> picks, out string path)
  {
    path = "";
    if (dartsLeft == 0)
    {
      if (left == 0 && picks.Sum() == visitTarget)
      {
        path = FormatPath(picks);
        return true;
      }
      return false;
    }

    foreach (var dart in EnumerateDartScores())
    {
      if (picks.Sum() + dart > visitTarget)
        continue;

      var newLeft = left - dart;
      if (newLeft < 0)
        continue;

      var isLastDart = dartsLeft == 1;
      if (isLastDart)
      {
        if (newLeft != 0 || !IsValidFinishingDart(dart, outRule))
          continue;
      }
      else if (outRule == OutRule.DoubleOut && newLeft == 1)
      {
        continue;
      }

      picks.Add(dart);
      if (FindPath(newLeft, visitTarget, dartsLeft - 1, outRule, picks, out path))
        return true;
      picks.RemoveAt(picks.Count - 1);
    }

    return false;
  }

  private static string FormatPath(List<int> picks)
  {
    return string.Join(" ", picks.Select(LabelDart));
  }

  private static string LabelDart(int score) => score switch
  {
    50 => "Bull",
    25 => "25",
    _ when score % 3 == 0 && score <= 60 => $"T{score / 3}",
    _ when score % 2 == 0 && score <= 40 => $"D{score / 2}",
    _ => $"{score}"
  };
}