using DartCounter.Core;

namespace DartCounter.App.ViewModels;

public sealed class BotOptionItem
{
  public BotOptionItem(BotProfile profile)
  {
    Profile = profile;
    Id = profile.Id;
    Label = profile.ListLabel;
    Tagline = profile.Tagline;
    ExpectedAverage = profile.ExpectedAverage;
  }

  public BotProfileId Id { get; }
  public string Label { get; }
  public string Tagline { get; }
  public int ExpectedAverage { get; }
  public BotProfile Profile { get; }

  public override string ToString() => Label;
}