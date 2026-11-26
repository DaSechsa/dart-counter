namespace DartCounter.Core;

public enum MatchStructure
{
  /// <summary>First to N legs wins the match (no sets).</summary>
  FirstToLegs,
  /// <summary>Sets of legs: first to N legs wins a set, first to M sets wins the match.</summary>
  FirstToSets
}

public sealed class MatchFormat
{
  public int StartingScore { get; init; } = 501;
  public InRule InRule { get; init; } = InRule.StraightIn;
  public OutRule OutRule { get; init; } = OutRule.DoubleOut;
  public MatchStructure Structure { get; init; } = MatchStructure.FirstToSets;

  /// <summary>Used when <see cref="Structure"/> is <see cref="MatchStructure.FirstToLegs"/>.</summary>
  public int LegsToWinMatch { get; init; } = 3;

  public int LegsToWinSet { get; init; } = 3;
  public int SetsToWinMatch { get; init; } = 3;
  public MatchMode Mode { get; init; } = MatchMode.LocalTwoPlayer;
  public string Player1Name { get; init; } = "Player 1";
  public string Player2Name { get; init; } = "Player 2";
  public BotProfileId? CpuProfile { get; init; }
}