namespace DartCounter.Core;

public sealed class PlayerState
{
  public string Name { get; init; } = "Player";
  public int Remaining { get; set; }
  public bool HasOpened { get; set; } = true;
  public int LegsWonInSet { get; set; }
  public int SetsWon { get; set; }
  public int? LastVisit { get; set; }
  public bool IsCpu { get; init; }

  public PlayerState Clone() => new()
  {
    Name = Name,
    Remaining = Remaining,
    HasOpened = HasOpened,
    LegsWonInSet = LegsWonInSet,
    SetsWon = SetsWon,
    LastVisit = LastVisit,
    IsCpu = IsCpu
  };
}