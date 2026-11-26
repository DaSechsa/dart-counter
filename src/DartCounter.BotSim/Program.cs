using System.Globalization;
using DartCounter.Core;

Console.WriteLine("Bot leg simulation — 501 straight in / double out");
Console.WriteLine("Each bot gets its own RNG seed: base seed + bot id offset.");
Console.WriteLine();

var legsPerBot = ReadInt("Legs per bot (sample size)", defaultValue: 1000, min: 1);
var baseSeed = ReadInt("Random seed (base)", defaultValue: 2026);

Console.WriteLine();
Console.WriteLine($"Running {legsPerBot:N0} legs per bot, base seed {baseSeed}…");
Console.WriteLine("3-dart ≈ 501 × 3 ÷ mean darts/leg. Darts/leg = actual simulated dart count (early checkouts &lt; 3 darts/visit).");
Console.WriteLine(new string('=', 88));
Console.WriteLine();

var format = new MatchFormat
{
  Mode = MatchMode.VsCpu,
  InRule = InRule.StraightIn,
  OutRule = OutRule.DoubleOut,
  Structure = MatchStructure.FirstToLegs,
  Player1Name = "—",
};

var results = new List<BotSimRow>(BotProfileCatalog.All.Count);

foreach (var profile in BotProfileCatalog.All)
{
  Console.Write($"  Simulating {profile.DisplayName}…");
  Console.Out.Flush();
  var summary = BotLegBatchSimulator.Run(profile, format, legsPerBot, baseSeed + (int)profile.Id);
  Console.WriteLine(" done.");
  results.Add(new BotSimRow(profile, summary));
}

Console.WriteLine();
PrintComparisonTable(results);

var incomplete = results.Where(r => r.Summary.LegsCompleted < r.Summary.LegsRequested).ToList();
if (incomplete.Count > 0)
{
  Console.WriteLine();
  Console.WriteLine("Warning: sample incomplete for:");
  foreach (var row in incomplete)
    Console.WriteLine($"  {row.Profile.DisplayName}: {row.Summary.LegsCompleted}/{row.Summary.LegsRequested} legs");
}

static void PrintComparisonTable(IReadOnlyList<BotSimRow> rows)
{
  if (rows.Count == 0)
    return;

  var columns = new[]
  {
    new Col("Bot", Align.Left, r => r.Profile.DisplayName),
    new Col("~Cfg", Align.Right, r => r.Profile.ExpectedAverage.ToString(CultureInfo.InvariantCulture)),
    new Col("Legs", Align.Right, r => FormatLegs(r.Summary)),
    new Col("3-dart", Align.Right, r => Fmt(r.Summary.ThreeDartAverage)),
    new Col("D/leg", Align.Right, r => Fmt(r.Summary.MeanDartsPerLeg, 1)),
    new Col("Drng", Align.Right, r => $"{r.Summary.MinDartsPerLeg}–{r.Summary.MaxDartsPerLeg}"),
    new Col("Max", Align.Right, r => r.Summary.MaxVisit.ToString(CultureInfo.InvariantCulture)),
    new Col("180", Align.Right, r => r.Summary.Count180.ToString(CultureInfo.InvariantCulture)),
    new Col("140+", Align.Right, r => r.Summary.Count140Plus.ToString(CultureInfo.InvariantCulture)),
    new Col("100+", Align.Right, r => r.Summary.Count100Plus.ToString(CultureInfo.InvariantCulture)),
  };

  foreach (var col in columns)
  {
    var maxData = rows.Max(r => col.Format(r).Length);
    col.Width = Math.Max(col.Header.Length, maxData);
  }

  var rule = string.Join("+", columns.Select(c => new string('-', c.Width + 2)));
  var header = "|" + string.Join("|", columns.Select(c => " " + Pad(c.Header, c.Width, c.Alignment) + " ")) + "|";

  Console.WriteLine(rule);
  Console.WriteLine(header);
  Console.WriteLine(rule);

  foreach (var row in rows)
  {
    var line = "|" + string.Join("|", columns.Select(c => " " + Pad(c.Format(row), c.Width, c.Alignment) + " ")) + "|";
    Console.WriteLine(line);
  }

  Console.WriteLine(rule);
}

static string Pad(string text, int width, Align align) =>
    align == Align.Left ? text.PadRight(width) : text.PadLeft(width);

static string FormatLegs(BotLegBatchSummary s) =>
    s.LegsCompleted >= s.LegsRequested
        ? s.LegsCompleted.ToString(CultureInfo.InvariantCulture)
        : $"{s.LegsCompleted}/{s.LegsRequested}";

static string Fmt(double value, int decimals = 2) =>
    value.ToString($"F{decimals}", CultureInfo.InvariantCulture);

static int ReadInt(string prompt, int defaultValue, int? min = null, int? max = null)
{
  while (true)
  {
    Console.Write($"{prompt} [{defaultValue}]: ");
    var line = Console.ReadLine()?.Trim();
    if (string.IsNullOrEmpty(line))
      return defaultValue;

    if (!int.TryParse(line, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
        && !int.TryParse(line, out value))
    {
      Console.WriteLine("  Enter a whole number.");
      continue;
    }

    if (min.HasValue && value < min.Value)
    {
      Console.WriteLine($"  Must be at least {min.Value}.");
      continue;
    }

    if (max.HasValue && value > max.Value)
    {
      Console.WriteLine($"  Must be at most {max.Value}.");
      continue;
    }

    return value;
  }
}

/// <summary>Runs repeated 501 legs for one CPU profile (bot always on player 2).</summary>
internal static class BotLegBatchSimulator
{
  public static BotLegBatchSummary Run(BotProfile profile, MatchFormat baseFormat, int legCount, int seed)
  {
    var format = new MatchFormat
    {
      StartingScore = baseFormat.StartingScore,
      InRule = baseFormat.InRule,
      OutRule = baseFormat.OutRule,
      Structure = baseFormat.Structure,
      Mode = MatchMode.VsCpu,
      CpuProfile = profile.Id,
      Player1Name = baseFormat.Player1Name,
    };
    var bot = new BotEngine(profile, seed);

    var dartsPerLeg = new List<int>(legCount);
    var count180 = 0;
    var count140 = 0;
    var count100 = 0;
    var maxVisit = 0;
    var legsDone = 0;
    var legVisits = 0;
    var legDartsThrown = 0;
    var stalledLegRetries = 0;
    var startingScore = baseFormat.StartingScore;

    var engine = new RulesEngine(format) { RecordUndoHistory = false };

    const int maxVisitsPerLeg = 800;

    while (legsDone < legCount)
    {
      engine.Reset(format);
      engine.RecordUndoHistory = false;

      legVisits = 0;
      legDartsThrown = 0;
      while (!engine.Current.LegComplete && legVisits < maxVisitsPerLeg)
      {
        engine.ForceActivePlayer(1);

        var suggestion = bot.SuggestVisitDetailed(engine.Current);
        var result = engine.ApplyVisit(suggestion.Visit);

        if (result is VisitApplyResult.Invalid)
          continue;

        legVisits++;
        legDartsThrown += suggestion.Physics.DartsThrown;

        var visit = suggestion.Visit;
        if (visit > maxVisit) maxVisit = visit;
        if (visit == 180) count180++;
        if (visit >= 140) count140++;
        if (visit >= 100) count100++;
      }

      if (!engine.Current.LegComplete)
      {
        stalledLegRetries++;
        if (stalledLegRetries > 5)
          break;
        continue;
      }

      stalledLegRetries = 0;
      legsDone++;
      dartsPerLeg.Add(legDartsThrown);
    }

    return BotLegBatchSummary.From(
        dartsPerLeg,
        startingScore,
        count180,
        count140,
        count100,
        maxVisit,
        legsRequested: legCount);
  }
}

internal sealed record BotLegBatchSummary(
    int LegsCompleted,
    int LegsRequested,
    double ThreeDartAverage,
    double MeanDartsPerLeg,
    int MinDartsPerLeg,
    int MaxDartsPerLeg,
    int MaxVisit,
    int Count180,
    int Count140Plus,
    int Count100Plus)
{
  public static BotLegBatchSummary From(
      List<int> dartsPerLeg,
      int legScore,
      int count180,
      int count140,
      int count100,
      int maxVisit,
      int legsRequested)
  {
    var legs = dartsPerLeg.Count;
    var meanDarts = dartsPerLeg.Count > 0 ? dartsPerLeg.Average() : 0;
    var threeDart = meanDarts > 0 ? legScore * 3.0 / meanDarts : 0;

    return new BotLegBatchSummary(
        legs,
        legsRequested,
        threeDart,
        meanDarts,
        dartsPerLeg.Count > 0 ? dartsPerLeg.Min() : 0,
        dartsPerLeg.Count > 0 ? dartsPerLeg.Max() : 0,
        maxVisit,
        count180,
        count140,
        count100);
  }
}

internal readonly record struct BotSimRow(BotProfile Profile, BotLegBatchSummary Summary);

internal sealed class Col
{
  public Col(string header, Align alignment, Func<BotSimRow, string> format)
  {
    Header = header;
    Alignment = alignment;
    Format = format;
  }

  public string Header { get; }
  public Align Alignment { get; }
  public Func<BotSimRow, string> Format { get; }
  public int Width { get; set; }
}

internal enum Align { Left, Right }