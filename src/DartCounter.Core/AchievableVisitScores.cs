namespace DartCounter.Core;

/// <summary>
/// Visit totals achievable with up to three darts on a standard board.
/// </summary>
public static class AchievableVisitScores
{
  private static readonly HashSet<int> Achievable = Build();

  public static bool IsAchievable(int visit) => visit is >= 0 and <= 180 && Achievable.Contains(visit);

  public static IReadOnlySet<int> All => Achievable;

  public static string GetImpossibleMessage(int visit) =>
      $"Impossible visit: {visit} cannot be scored in three darts.";

  private static HashSet<int> Build()
  {
    var darts = EnumerateDartScores().ToList();
    var achievable = new HashSet<int> { 0 };

    foreach (var a in darts)
    {
      achievable.Add(a);
      foreach (var b in darts)
      {
        var ab = a + b;
        if (ab <= 180)
          achievable.Add(ab);
        foreach (var c in darts)
        {
          var abc = ab + c;
          if (abc <= 180)
            achievable.Add(abc);
        }
      }
    }

    return achievable;
  }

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
}