namespace DartCounter.Core;

public sealed class RulesEngine
{
  private readonly Stack<MatchSnapshot> _history = new();

  /// <summary>When false, visits do not push undo snapshots (batch simulators, tests).</summary>
  public bool RecordUndoHistory { get; set; } = true;

  public MatchSnapshot Current { get; private set; }

  public RulesEngine(MatchFormat format)
  {
    Current = CreateInitial(format);
  }

  public static MatchSnapshot CreateInitial(MatchFormat format)
  {
    var straightIn = format.InRule == InRule.StraightIn;
    var p1 = new PlayerState
    {
      Name = format.Player1Name,
      Remaining = format.StartingScore,
      HasOpened = straightIn
    };
    string p2Name;
    if (format.Mode == MatchMode.VsCpu)
    {
      var bot = BotProfileCatalog.Get(format.CpuProfile ?? BotProfileId.Steady);
      p2Name = bot.MatchDisplayName;
    }
    else
    {
      p2Name = format.Player2Name;
    }

    var p2 = new PlayerState
    {
      Name = p2Name,
      Remaining = format.StartingScore,
      HasOpened = straightIn,
      IsCpu = format.Mode == MatchMode.VsCpu
    };

    return new MatchSnapshot
    {
      Format = format,
      Player1 = p1,
      Player2 = p2,
      ActivePlayerIndex = 0,
      StatusMessage = "Enter visit score, then press Enter."
    };
  }

  public void Reset(MatchFormat format)
  {
    _history.Clear();
    Current = CreateInitial(format);
  }

  public VisitApplyResult ApplyVisit(int visit)
  {
    if (Current.LegComplete || Current.MatchComplete)
      return VisitApplyResult.Invalid;

    if (RecordUndoHistory)
      _history.Push(Current.DeepClone());

    var player = Current.ActivePlayer;
    var outcome = VisitValidator.Evaluate(
        player.Remaining,
        player.HasOpened,
        visit,
        Current.Format.InRule,
        Current.Format.OutRule);

    switch (outcome.Result)
    {
      case VisitApplyResult.Invalid:
        if (RecordUndoHistory)
          _history.Pop();
        Current.StatusMessage = outcome.Message ?? "Invalid visit.";
        return VisitApplyResult.Invalid;

      case VisitApplyResult.Bust:
        player.LastVisit = visit;
        player.HasOpened = outcome.HasOpened;
        Current.StatusMessage = $"{player.Name} bust!";
        AdvanceTurn();
        return VisitApplyResult.Bust;

      case VisitApplyResult.Applied:
        player.Remaining = outcome.NewRemaining;
        player.HasOpened = outcome.HasOpened;
        player.LastVisit = visit;
        Current.StatusMessage = null!;
        AdvanceTurn();
        return VisitApplyResult.Applied;

      case VisitApplyResult.LegWon:
        player.Remaining = 0;
        player.HasOpened = outcome.HasOpened;
        player.LastVisit = visit;
        WinLeg(Current.ActivePlayerIndex);
        return VisitApplyResult.LegWon;

      default:
        if (RecordUndoHistory)
          _history.Pop();
        return VisitApplyResult.Invalid;
    }
  }

  private void WinLeg(int winnerIndex)
  {
    Current.LegComplete = true;
    Current.LastLegWinnerIndex = winnerIndex;
    var winner = winnerIndex == 0 ? Current.Player1 : Current.Player2;
    winner.LegsWonInSet++;
    Current.StatusMessage = $"{winner.Name} wins the leg!";

    var format = Current.Format;
    if (format.Structure == MatchStructure.FirstToLegs)
    {
      if (winner.LegsWonInSet >= format.LegsToWinMatch)
      {
        Current.MatchComplete = true;
        Current.StatusMessage = $"{winner.Name} wins the match!";
      }
      return;
    }

    if (winner.LegsWonInSet >= format.LegsToWinSet)
    {
      winner.SetsWon++;
      winner.LegsWonInSet = 0;
      var loser = winnerIndex == 0 ? Current.Player2 : Current.Player1;
      loser.LegsWonInSet = 0;

      if (winner.SetsWon >= format.SetsToWinMatch)
      {
        Current.MatchComplete = true;
        Current.StatusMessage = $"{winner.Name} wins the match!";
        return;
      }

      Current.StatusMessage = $"{winner.Name} wins the set!";
    }
  }

  public void StartNextLegAfterWin()
  {
    if (!Current.LegComplete || Current.MatchComplete)
      return;

    _history.Clear();
    var starter = Current.LastLegWinnerIndex is 0 or 1
        ? 1 - Current.LastLegWinnerIndex.Value
        : 0;
    Current.LegComplete = false;
    Current.LastLegWinnerIndex = null;
    Current.LegNumberInSet++;
    ResetLegScores();
    Current.ActivePlayerIndex = starter;
    Current.StatusMessage = "New leg.";
  }

  private void ResetLegScores()
  {
    var straightIn = Current.Format.InRule == InRule.StraightIn;
    Current.Player1.Remaining = Current.Format.StartingScore;
    Current.Player1.HasOpened = straightIn;
    Current.Player1.LastVisit = null;
    Current.Player2.Remaining = Current.Format.StartingScore;
    Current.Player2.HasOpened = straightIn;
    Current.Player2.LastVisit = null;
  }

  private void AdvanceTurn()
  {
    if (!Current.LegComplete)
      Current.ActivePlayerIndex = Current.ActivePlayerIndex == 0 ? 1 : 0;
  }

  public bool Undo()
  {
    if (_history.Count == 0)
      return false;
    Current = _history.Pop();
    return true;
  }

  public void ForceActivePlayer(int index)
  {
    if (index is 0 or 1)
      Current.ActivePlayerIndex = index;
  }
}