namespace DartCounter.Core;

/// <summary>
/// Full match state used for undo and UI binding.
/// </summary>
public sealed class MatchSnapshot
{
  public MatchFormat Format { get; init; } = new();
  public PlayerState Player1 { get; init; } = new();
  public PlayerState Player2 { get; init; } = new();
  public int ActivePlayerIndex { get; set; }
  public int LegNumberInSet { get; set; } = 1;
  public bool LegComplete { get; set; }
  public bool MatchComplete { get; set; }
  public int? LastLegWinnerIndex { get; set; }
  public string StatusMessage { get; set; } = "";

  public PlayerState ActivePlayer => ActivePlayerIndex == 0 ? Player1 : Player2;
  public PlayerState InactivePlayer => ActivePlayerIndex == 0 ? Player2 : Player1;

  public MatchSnapshot DeepClone() => new()
  {
    Format = Format,
    Player1 = Player1.Clone(),
    Player2 = Player2.Clone(),
    ActivePlayerIndex = ActivePlayerIndex,
    LegNumberInSet = LegNumberInSet,
    LegComplete = LegComplete,
    MatchComplete = MatchComplete,
    LastLegWinnerIndex = LastLegWinnerIndex,
    StatusMessage = StatusMessage
  };
}