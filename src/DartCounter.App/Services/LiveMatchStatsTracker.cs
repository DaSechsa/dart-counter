using DartCounter.Core;
using DartCounter.Core.Stats;

namespace DartCounter.App.Services;

public sealed class LiveMatchStatsTracker
{
  private readonly MatchParticipantStats _p1;
  private readonly MatchParticipantStats _p2;

  public LiveMatchStatsTracker(MatchFormat format)
  {
    _p1 = new MatchParticipantStats { UserName = format.Player1Name, IsCpu = false };
    _p2 = new MatchParticipantStats
    {
      UserName = format.Player2Name,
      IsCpu = format.Mode == MatchMode.VsCpu
    };
  }

  public MatchParticipantStats Player1 => _p1;
  public MatchParticipantStats Player2 => _p2;

  public void RecordVisit(int playerIndex, int visit, VisitApplyResult result, int dartsThrown)
  {
    var p = playerIndex == 0 ? _p1 : _p2;
    if (result == VisitApplyResult.Invalid)
      return;

    p.Visits++;
    p.DartsThrown += dartsThrown;
    if (result == VisitApplyResult.Bust)
      p.Busts++;
    else
      p.PointsScored += visit;

    if (result == VisitApplyResult.LegWon)
    {
      p.Checkouts++;
      p.LegsWon++;
    }
  }

  public CompletedMatchStats ToCompleted(int winnerIndex) => new()
  {
    WinnerIndex = winnerIndex,
    Player1 = _p1,
    Player2 = _p2
  };
}