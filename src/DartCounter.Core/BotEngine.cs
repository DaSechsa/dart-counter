namespace DartCounter.Core;

public sealed class BotEngine
{
  private readonly BotProfile _profile;
  private readonly Random _random;
  private readonly DartBotSimulator _simulator;
  private int _onRollVisitsRemaining;

  public BotEngine(BotProfile profile, int? seed = null)
  {
    _profile = profile;
    _random = seed.HasValue ? new Random(seed.Value + profile.SeedOffset) : new Random();
    _simulator = new DartBotSimulator(profile, _random);
  }

  public static BotEngine FromFormat(MatchFormat format)
  {
    var profile = BotProfileCatalog.Get(format.CpuProfile ?? BotProfileId.Steady);
    return new BotEngine(profile);
  }

  public bool IsOnRoll => _onRollVisitsRemaining > 0;

  public int SuggestVisit(MatchSnapshot state) => SuggestVisitDetailed(state).Visit;

  public BotVisitSuggestion SuggestVisitDetailed(MatchSnapshot state)
  {
    var player = state.ActivePlayer.IsCpu ? state.ActivePlayer : state.InactivePlayer;
    if (!player.IsCpu)
      player = state.ActivePlayer;

    UpdateHotStreak();

    if (state.Format.InRule == InRule.DoubleIn && !player.HasOpened)
    {
      var physics = _simulator.SimulateDoubleInTurn(IsOnRoll);
      var openVisit = EnsureValid(state, player, physics.Total);
      ConsumeStreakVisit();
      return new BotVisitSuggestion(openVisit, SimulatedVisit.AlignToAppliedVisit(physics, openVisit));
    }

    var remaining = player.Remaining;

    for (var attempt = 0; attempt < 12; attempt++)
    {
      var physics = _simulator.SimulateTurn(remaining, IsOnRoll, state.Format.OutRule);
      var visit = physics.Total;
      visit = Math.Min(visit, remaining);
      if (state.Format.OutRule == OutRule.DoubleOut && remaining - visit == 1)
        visit--;

      if (Validate(state, player, visit))
      {
        ConsumeStreakVisit();
        visit = Math.Max(0, visit);
        return new BotVisitSuggestion(visit, SimulatedVisit.AlignToAppliedVisit(physics, visit));
      }
    }

    var safe = Math.Min(PickSafeVisit(remaining, state.Format.OutRule), remaining);
    ConsumeStreakVisit();
    return new BotVisitSuggestion(safe, SimulatedVisit.AlignToAppliedVisit(SimulatedVisit.FromCheckout(safe), safe));
  }

  private void UpdateHotStreak()
  {
    if (_onRollVisitsRemaining > 0)
      return;

    if (_random.NextDouble() >= _profile.StreakChance)
      return;

    var maxLen = _profile.MeanVisit switch
    {
      < 50 => 3,
      < 62 => 4,
      < 72 => 6,
      _ => 8
    };
    var length = (int)Math.Round(2 + _profile.StreakQuality * 2.5 + _random.NextDouble() * 1.5);
    _onRollVisitsRemaining = Math.Clamp(length, 2, maxLen);
  }

  private void ConsumeStreakVisit()
  {
    if (_onRollVisitsRemaining > 0)
      _onRollVisitsRemaining--;
  }

  private static int PickSafeVisit(int remaining, OutRule outRule)
  {
    var cap = Math.Min(60, remaining);
    if (outRule == OutRule.DoubleOut && remaining - cap == 1)
      cap--;
    for (var v = cap; v >= 0; v--)
    {
      if (!AchievableVisitScores.IsAchievable(v))
        continue;
      if (remaining - v < 0)
        continue;
      if (outRule == OutRule.DoubleOut && remaining - v == 1)
        continue;
      return v;
    }
    return 0;
  }

  private static int EnsureValid(MatchSnapshot state, PlayerState player, int visit)
  {
    if (Validate(state, player, visit))
      return visit;
    if (Validate(state, player, 32))
      return 32;
    if (Validate(state, player, 0))
      return 0;
    return PickSafeVisit(player.Remaining, state.Format.OutRule);
  }

  private static bool Validate(MatchSnapshot state, PlayerState player, int visit)
  {
    if (!AchievableVisitScores.IsAchievable(visit))
      return false;

    var outcome = VisitValidator.Evaluate(
        player.Remaining,
        player.HasOpened,
        visit,
        state.Format.InRule,
        state.Format.OutRule);
    return outcome.Result is VisitApplyResult.Applied or VisitApplyResult.LegWon;
  }
}