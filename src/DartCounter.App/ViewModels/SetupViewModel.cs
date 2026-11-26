using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DartCounter.Core;

namespace DartCounter.App.ViewModels;

public partial class SetupViewModel : ObservableObject
{
  public ObservableCollection<string> ModeOptions { get; } =
      ["Local two players", "Vs computer"];

  public ObservableCollection<BotOptionItem> BotOptions { get; } =
      new(BotProfileCatalog.All.Select(p => new BotOptionItem(p)));

  public ObservableCollection<string> StructureOptions { get; } =
      ["First to legs (match)", "Sets (legs per set)"];

  public ObservableCollection<string> LegPerSetOptions { get; } = ["1", "3", "5", "7", "9"];
  public ObservableCollection<string> SetOptions { get; } = ["1", "3", "5", "7"];

  public ObservableCollection<string> InRuleOptions { get; } = ["Straight in", "Double in"];
  public ObservableCollection<string> OutRuleOptions { get; } = ["Double out", "Single out", "Master out"];

  [ObservableProperty]
  private int _selectedModeIndex;

  [ObservableProperty]
  private string _player1Name = "Player 1";

  [ObservableProperty]
  private string _player2Name = "Player 2";

  [ObservableProperty]
  private BotOptionItem? _selectedBot;

  [ObservableProperty]
  private int _selectedStructureIndex = 1;

  /// <summary>Legs to win when structure is first-to-legs (1–99).</summary>
  [ObservableProperty]
  [NotifyCanExecuteChangedFor(nameof(IncreaseLegsToWinCommand))]
  [NotifyCanExecuteChangedFor(nameof(DecreaseLegsToWinCommand))]
  private int _legsToWinMatch = 3;

  [ObservableProperty]
  private string _selectedLegsPerSet = "3";

  [ObservableProperty]
  private string _selectedSets = "3";

  [ObservableProperty]
  private string _selectedInRule = "Straight in";

  [ObservableProperty]
  private string _selectedOutRule = "Double out";

  public bool IsVsCpu => SelectedModeIndex == 1;
  public bool ShowPlayerTwo => !IsVsCpu;
  public bool IsFirstToLegs => SelectedStructureIndex == 0;
  public bool IsFirstToSets => SelectedStructureIndex == 1;

  public SetupViewModel()
  {
    SelectedBot = BotOptions.FirstOrDefault(b => b.Id == BotProfileId.Steady)
                    ?? BotOptions.FirstOrDefault();
  }

  partial void OnSelectedModeIndexChanged(int value)
  {
    OnPropertyChanged(nameof(IsVsCpu));
    OnPropertyChanged(nameof(ShowPlayerTwo));
  }

  partial void OnSelectedStructureIndexChanged(int value)
  {
    OnPropertyChanged(nameof(IsFirstToLegs));
    OnPropertyChanged(nameof(IsFirstToSets));
  }

  public void RefreshKnownNames(IEnumerable<string> names)
  {
    KnownNames.Clear();
    foreach (var name in names)
      KnownNames.Add(name);
  }

  public ObservableCollection<string> KnownNames { get; } = [];

  [RelayCommand]
  private void PickPlayer1Name(string name) => Player1Name = name;

  [RelayCommand]
  private void PickPlayer2Name(string name) => Player2Name = name;

  [RelayCommand]
  private void SelectLocalMode() => SelectedModeIndex = 0;

  [RelayCommand]
  private void SelectCpuMode() => SelectedModeIndex = 1;

  [RelayCommand]
  private void SelectFirstToLegs() => SelectedStructureIndex = 0;

  [RelayCommand]
  private void SelectSetsFormat() => SelectedStructureIndex = 1;

  [RelayCommand(CanExecute = nameof(CanIncreaseLegsToWin))]
  private void IncreaseLegsToWin() => LegsToWinMatch = Math.Min(99, LegsToWinMatch + 1);

  [RelayCommand(CanExecute = nameof(CanDecreaseLegsToWin))]
  private void DecreaseLegsToWin() => LegsToWinMatch = Math.Max(1, LegsToWinMatch - 1);

  private bool CanIncreaseLegsToWin => LegsToWinMatch < 99;
  private bool CanDecreaseLegsToWin => LegsToWinMatch > 1;

  public MatchFormat ToMatchFormat()
  {
    var mode = IsVsCpu ? MatchMode.VsCpu : MatchMode.LocalTwoPlayer;
    var bot = SelectedBot?.Profile ?? BotProfileCatalog.Get(BotProfileId.Steady);

    var p1 = string.IsNullOrWhiteSpace(Player1Name) ? "Player 1" : Player1Name.Trim();
    var p2 = string.IsNullOrWhiteSpace(Player2Name) ? "Player 2" : Player2Name.Trim();

    var legsMatch = Math.Clamp(LegsToWinMatch, 1, 99);
    var legsPerSet = ParsePositive(SelectedLegsPerSet, 3, 1, 21);
    var sets = ParsePositive(SelectedSets, 3, 1, 21);

    return new MatchFormat
    {
      Mode = mode,
      CpuProfile = mode == MatchMode.VsCpu ? bot.Id : null,
      Structure = IsFirstToLegs ? MatchStructure.FirstToLegs : MatchStructure.FirstToSets,
      LegsToWinMatch = legsMatch,
      LegsToWinSet = legsPerSet,
      SetsToWinMatch = sets,
      Player1Name = p1,
      Player2Name = mode == MatchMode.VsCpu ? bot.MatchDisplayName : p2,
      InRule = SelectedInRule == "Double in" ? InRule.DoubleIn : InRule.StraightIn,
      OutRule = SelectedOutRule switch
      {
        "Single out" => OutRule.SingleOut,
        "Master out" => OutRule.MasterOut,
        _ => OutRule.DoubleOut
      }
    };
  }

  private static int ParsePositive(string text, int fallback, int min, int max)
  {
    if (!int.TryParse(text?.Trim(), out var value))
      return fallback;
    return Math.Clamp(value, min, max);
  }
}