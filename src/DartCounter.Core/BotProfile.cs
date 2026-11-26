namespace DartCounter.Core;

public sealed record BotProfile(
    BotProfileId Id,
    string DisplayName,
    double MeanVisit,
    double StdDev,
    double Triple20Weight,
    double CheckoutAccuracy,
    double PreferredDoubleBias,
    int SeedOffset,
    double StreakChance,
    double StreakQuality,
    string Tagline = "")
{
  public int ExpectedAverage => (int)Math.Round(MeanVisit);

  public string ListLabel => $"{DisplayName}  (~{ExpectedAverage} avg)";

  public string MatchDisplayName => ListLabel;
}

public enum BotProfileId
{
  Rookie,
  PubRegular,
  Grinder,
  Steady,
  DoublesSpecialist,
  League,
  Wildcard,
  Flighter,
  Choker,
  Pro
}

public static class BotProfileCatalog
{
  private static readonly Dictionary<BotProfileId, BotProfile> Profiles = new()
  {
    [BotProfileId.Rookie] = new(BotProfileId.Rookie, "Rookie", 32, 16, 0.05, 0.22, 0.24, 10, 0.005, 0.08,
        "Learns the board — inconsistent visits"),
    [BotProfileId.PubRegular] = new(BotProfileId.PubRegular, "Pub regular", 42, 15, 0.12, 0.36, 0.34, 11, 0.010, 0.16,
        "Friday league energy"),
    [BotProfileId.Grinder] = new(BotProfileId.Grinder, "Grinder", 44, 12, 0.07, 0.50, 0.30, 3, 0.016, 0.24,
        "Sets up singles, steady finishes"),
    [BotProfileId.DoublesSpecialist] = new(BotProfileId.DoublesSpecialist, "Doubles specialist", 49, 14, 0.12, 0.76, 0.88, 2, 0.020, 0.30,
        "Average scoring, killer on a double"),
    [BotProfileId.Steady] = new(BotProfileId.Steady, "Steady", 57, 16, 0.24, 0.58, 0.44, 0, 0.026, 0.36,
        "Chart player — reliable"),
    [BotProfileId.Choker] = new(BotProfileId.Choker, "Choker", 61, 18, 0.28, 0.28, 0.44, 6, 0.024, 0.28,
        "Strong until the double matters"),
    [BotProfileId.League] = new(BotProfileId.League, "League player", 66, 18, 0.36, 0.56, 0.50, 4, 0.040, 0.44,
        "County league standard"),
    [BotProfileId.Wildcard] = new(BotProfileId.Wildcard, "Wildcard", 72, 34, 0.64, 0.40, 0.54, 5, 0.055, 0.62,
        "Brilliant or bust — high variance"),
    [BotProfileId.Flighter] = new(BotProfileId.Flighter, "Flighter", 80, 28, 0.84, 0.52, 0.68, 1, 0.058, 0.65,
        "Lives on the treble"),
    [BotProfileId.Pro] = new(BotProfileId.Pro, "Pro", 88, 14, 0.66, 0.80, 0.78, 7, 0.10, 0.78,
        "TV-style scoring and checkouts"),
  };

  public static BotProfile Get(BotProfileId id) => Profiles[id];

  public static IReadOnlyList<BotProfile> All => Profiles.Values.OrderBy(p => p.ExpectedAverage).ToList();
}