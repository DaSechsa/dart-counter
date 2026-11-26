namespace DartCounter.Core;

public enum InRule
{
    StraightIn,
    DoubleIn
}

public enum OutRule
{
    DoubleOut,
    SingleOut,
    MasterOut
}

public enum MatchMode
{
    LocalTwoPlayer,
    VsCpu
}

public enum VisitApplyResult
{
    Applied,
    Bust,
    LegWon,
    Invalid
}