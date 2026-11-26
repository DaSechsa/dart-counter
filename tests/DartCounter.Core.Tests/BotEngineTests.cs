using DartCounter.Core;

namespace DartCounter.Core.Tests;

public class BotEngineTests
{
  [Fact]
  public void SimulatedVisits_AreAlwaysAchievable()
  {
    var format = new MatchFormat
    {
      Mode = MatchMode.VsCpu,
      CpuProfile = BotProfileId.Flighter,
      Player1Name = "Human"
    };
    var engine = new RulesEngine(format);
    var bot = new BotEngine(BotProfileCatalog.Get(BotProfileId.Flighter), seed: 42);

    for (var i = 0; i < 80; i++)
    {
      engine.Current.ActivePlayerIndex = 1;
      var visit = bot.SuggestVisit(engine.Current);
      Assert.True(AchievableVisitScores.IsAchievable(visit));
      engine.ApplyVisit(visit);
    }
  }

  [Fact]
  public void StrongerBots_ConfiguredForHotStreaksMoreOften()
  {
    var rookie = BotProfileCatalog.Get(BotProfileId.Rookie);
    var pro = BotProfileCatalog.Get(BotProfileId.Pro);
    Assert.True(pro.StreakChance > rookie.StreakChance);
    Assert.True(pro.StreakQuality > rookie.StreakQuality);
  }
}