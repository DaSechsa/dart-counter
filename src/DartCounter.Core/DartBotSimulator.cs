namespace DartCounter.Core;

/// <summary>
/// Throws darts one at a time; checkout accuracy applies only on a real finishing double.
/// </summary>
public sealed class DartBotSimulator
{
  private readonly BotProfile _profile;
  private readonly Random _random;

  public DartBotSimulator(BotProfile profile, Random random)
  {
    _profile = profile;
    _random = random;
  }

  public SimulatedVisit SimulateTurn(int remaining, bool onRoll, OutRule outRule) =>
      outRule == OutRule.DoubleOut
          ? SimulateDoubleOutTurn(remaining, onRoll)
          : SimulateLegacyTurn(remaining, onRoll);

  public SimulatedVisit SimulateDoubleInTurn(bool onRoll)
  {
    var skill = EffectiveSkill(onRoll) * 0.85;
    var darts = new List<int>(3);
    for (var i = 0; i < 3; i++)
    {
      if (i == 0 && _random.NextDouble() < skill * 0.22)
      {
        var open = _random.NextDouble() < 0.55 ? 40 : 32;
        darts.Add(ResolveDoubleAttempt(open, skill));
        break;
      }

      if (_random.NextDouble() < 0.35)
        darts.Add(ThrowScoringDart(skill, i));
      else
        darts.Add(0);
    }

    return SimulatedVisit.FromDartList(darts);
  }

  private SimulatedVisit SimulateDoubleOutTurn(int remaining, bool onRoll)
  {
    var skill = EffectiveSkill(onRoll);
    var checkoutAcc = EffectiveCheckoutAccuracy(onRoll);
    var left = remaining;
    var thrown = new List<int>(3);

    for (var dartIndex = 0; dartIndex < 3; dartIndex++)
    {
      if (left <= 0)
        break;

      if (left == 1)
        break;

      var dartsLeft = 3 - dartIndex;
      if (CheckoutTable.TryGetCheckoutSequence(left, dartsLeft, OutRule.DoubleOut, out var plan) && plan.Length > 0)
      {
        var target = plan[0];
        var finishingDart = plan.Length == 1 && CheckoutTable.IsValidFinishingDart(target, OutRule.DoubleOut);
        var score = finishingDart
            ? ResolveDoubleAttempt(target, checkoutAcc)
            : ResolvePlannedDart(target, skill);
        thrown.Add(score);
        left -= score;
        if (left < 0 || left == 1 || left == 0)
          break;
        continue;
      }

      var scoring = ThrowScoringDart(skill, dartIndex);
      thrown.Add(scoring);
      left -= scoring;
      if (left < 0 || left == 1)
        break;
    }

    return SimulatedVisit.FromDartList(thrown);
  }

  private SimulatedVisit SimulateLegacyTurn(int remaining, bool onRoll)
  {
    var skill = EffectiveSkill(onRoll);
    var d1 = ThrowScoringDart(skill, 0);
    var d2 = ThrowScoringDart(skill, 1);
    var d3 = ThrowScoringDart(skill, 2);
    return SimulatedVisit.FromScoringThrows(d1, d2, d3);
  }

  private int ResolveDoubleAttempt(int targetScore, double accuracy)
  {
    if (_random.NextDouble() < accuracy)
      return targetScore;

    if (_random.NextDouble() < 0.55)
      return 0;

    return targetScore switch
    {
      50 => 25,
      40 => 20,
      32 => 16,
      _ when targetScore % 2 == 0 && targetScore <= 40 => targetScore / 2,
      _ => 0
    };
  }

  private int ResolvePlannedDart(int targetScore, double skill)
  {
    return targetScore switch
    {
      60 => ResolveTreble20(skill, 0),
      57 => ResolveTreble19(skill, 0),
      50 => _random.NextDouble() < 0.08 + skill * 0.15 ? 50 : ResolveDoubleAttempt(50, skill * 0.4),
      40 or 32 => _random.NextDouble() < 0.15 + skill * 0.35 ? targetScore : targetScore / 2,
      36 or 30 or 24 => ResolveTreble20(skill * 0.85, 0),
      _ => ThrowScoringDart(skill, 0)
    };
  }

  private double EffectiveSkill(bool onRoll)
  {
    var baseSkill = Math.Clamp(SkillFromMeanVisit(_profile.MeanVisit), 0.04, 1.0);
    if (onRoll)
    {
      var boost = 1.04 + _profile.StreakQuality * 0.06;
      boost = _profile.MeanVisit switch
      {
        < 50 => Math.Min(boost, 1.07),
        < 62 => Math.Min(boost, 1.10),
        < 72 => Math.Min(boost, 1.14),
        _ => Math.Min(boost, 1.18)
      };
      baseSkill = Math.Min(1.0, baseSkill * boost);
    }
    return baseSkill;
  }

  private double EffectiveCheckoutAccuracy(bool onRoll)
  {
    var acc = _profile.CheckoutAccuracy;
    if (onRoll)
    {
      var bonus = 0.03 + _profile.StreakQuality * 0.05;
      if (_profile.MeanVisit < 55)
        bonus *= 0.35;
      else if (_profile.MeanVisit < 70)
        bonus *= 0.65;
      acc += bonus;
    }
    return Math.Min(0.96, acc);
  }

  private int ThrowScoringDart(double skill, int dartIndex)
  {
    var aimScale = 0.22 + 0.78 * skill;
    var aimTreble20 = _random.NextDouble() < _profile.Triple20Weight * aimScale;
    var aimTreble19 = !aimTreble20 && _random.NextDouble() < 0.30 * aimScale;

    if (aimTreble20)
      return ResolveTreble20(skill, dartIndex);
    if (aimTreble19)
      return ResolveTreble19(skill, dartIndex);
    if (_random.NextDouble() < 0.55)
      return ResolveSingle20(skill);
    return ResolveSingle19(skill);
  }

  private static double SkillFromMeanVisit(double meanVisit)
  {
    var raw = (meanVisit - 30) / 88.0;
    var spread = meanVisit switch
    {
      < 46 => 0.76,
      < 54 => 0.86,
      < 62 => 0.93,
      < 70 => 1.0,
      < 78 => 1.08,
      _ => 1.14
    };
    return raw * spread;
  }

  private static double DartHitPower(double skill) => 0.84 + skill * 0.32;

  private int ResolveTreble20(double skill, int dartIndex)
  {
    var roll = _random.NextDouble();
    var power = DartHitPower(skill);
    var t20 = (0.08 + skill * 0.42) * power;
    var s20 = (0.08 + skill * 0.18) * power;
    var wire = 0.10 + skill * 0.10;
    if (roll < t20) return 60;
    if (roll < t20 + s20) return 20;
    if (roll < t20 + s20 + wire) return _random.NextDouble() < 0.5 ? 5 : 1;
    if (roll < 0.92) return PickLooseSingle();
    return 0;
  }

  private int ResolveTreble19(double skill, int dartIndex)
  {
    var roll = _random.NextDouble();
    var power = DartHitPower(skill);
    var t19 = (0.07 + skill * 0.34) * power;
    var s19 = (0.10 + skill * 0.17) * power;
    if (roll < t19) return 57;
    if (roll < t19 + s19) return 19;
    if (roll < t19 + s19 + 0.15) return _random.NextDouble() < 0.5 ? 3 : 11;
    if (roll < 0.9) return PickLooseSingle();
    return 0;
  }

  private int ResolveSingle20(double skill)
  {
    var roll = _random.NextDouble();
    var power = DartHitPower(skill);
    if (roll < (0.05 + skill * 0.09) * power) return 60;
    if (roll < 0.38 + skill * 0.30 * power) return 20;
    if (roll < 0.75) return _random.NextDouble() < 0.6 ? 5 : 1;
    return PickLooseSingle();
  }

  private int ResolveSingle19(double skill)
  {
    var roll = _random.NextDouble();
    var power = DartHitPower(skill);
    if (roll < (0.04 + skill * 0.08) * power) return 57;
    if (roll < 0.34 + skill * 0.28 * power) return 19;
    if (roll < 0.70) return _random.NextDouble() < 0.5 ? 3 : 11;
    return PickLooseSingle();
  }

  private int PickLooseSingle() => _random.Next(1, 21);
}