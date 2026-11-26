namespace DartCounter.Core;

public readonly record struct VisitOutcome(
    VisitApplyResult Result,
    int NewRemaining,
    bool HasOpened,
    bool LegWon,
    string? Message);

public static class VisitValidator
{
  public static VisitOutcome Evaluate(
      int remaining,
      bool hasOpened,
      int visit,
      InRule inRule,
      OutRule outRule)
  {
    if (visit < 0 || visit > 180)
      return new(VisitApplyResult.Invalid, remaining, hasOpened, false, "Score must be 0–180.");

    if (visit > 0 && !AchievableVisitScores.IsAchievable(visit))
      return new(VisitApplyResult.Invalid, remaining, hasOpened, false, AchievableVisitScores.GetImpossibleMessage(visit));

    if (visit == 0)
    {
      return new(VisitApplyResult.Applied, remaining, hasOpened, false, null);
    }

    var opened = hasOpened;
    if (inRule == InRule.DoubleIn && !opened)
    {
      if (visit < 2)
        return new(VisitApplyResult.Applied, remaining, false, false, null);
      opened = true;
    }

    var newRemaining = remaining - visit;
    if (newRemaining < 0)
      return new(VisitApplyResult.Bust, remaining, opened, false, "Bust");

    if (outRule == OutRule.DoubleOut && newRemaining == 1)
      return new(VisitApplyResult.Bust, remaining, opened, false, "Bust");

    if (newRemaining == 0)
    {
      if (!CheckoutTable.VisitScoresToCheckout(remaining, visit, outRule))
        return new(VisitApplyResult.Bust, remaining, opened, false, "Bust");
      return new(VisitApplyResult.LegWon, 0, opened, true, null);
    }

    return new(VisitApplyResult.Applied, newRemaining, opened, false, null);
  }
}