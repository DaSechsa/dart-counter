using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DartCounter.App.Services;
using DartCounter.Core;
using DartCounter.Core.Stats;

namespace DartCounter.App.ViewModels;

public partial class MatchViewModel : ObservableObject, IDisposable
{
  private readonly RulesEngine _engine;
  private readonly LiveMatchStatsTracker _stats;
  private readonly Action<CompletedMatchStats>? _onMatchCompleted;
  private BotEngine? _bot;
  private readonly DispatcherTimer _cpuTimer;
  private bool _wasMatchComplete;
  private bool _statsRecorded;

  public MatchViewModel(MatchFormat format, Action<CompletedMatchStats>? onMatchCompleted = null)
  {
    _engine = new RulesEngine(format);
    _stats = new LiveMatchStatsTracker(format);
    _onMatchCompleted = onMatchCompleted;
    if (format.Mode == MatchMode.VsCpu)
      _bot = BotEngine.FromFormat(format);
    _cpuTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
    _cpuTimer.Tick += OnCpuTick;
    Refresh();
  }

  [ObservableProperty] private string _player1Name = "";
  [ObservableProperty] private string _player2Name = "";
  [ObservableProperty] private int _player1Remaining;
  [ObservableProperty] private int _player2Remaining;
  [ObservableProperty] private int _player1Legs;
  [ObservableProperty] private int _player2Legs;
  [ObservableProperty] private int _player1Sets;
  [ObservableProperty] private int _player2Sets;
  [ObservableProperty] private int? _player1LastVisit;
  [ObservableProperty] private int? _player2LastVisit;
  [ObservableProperty] private bool _player1Active;
  [ObservableProperty] private bool _player2Active;
  [ObservableProperty] private bool _player1NeedsDoubleIn;
  [ObservableProperty] private bool _player2NeedsDoubleIn;
  [ObservableProperty] private string _inputBuffer = "";

  public string InputBufferDisplay => string.IsNullOrEmpty(InputBuffer) ? "—" : InputBuffer;

  partial void OnInputBufferChanged(string value) => OnPropertyChanged(nameof(InputBufferDisplay));
  [ObservableProperty] private string _statusMessage = "";
  [ObservableProperty] private bool _showHelp;
  [ObservableProperty] private string _helpText =
      "Keyboard: 0-9 · Enter submit (empty = no score) · Backspace · Esc clear · Ctrl+Z undo · Tab/P switch player · Space CPU · checkout 1-2-3 · ? help";
  [ObservableProperty] private string? _checkoutHint;
  [ObservableProperty] private bool _legOverlayVisible;
  [ObservableProperty] private bool _matchComplete;
  [ObservableProperty] private string _legOverlayText = "";
  [ObservableProperty] private string _matchResultText = "";
  [ObservableProperty] private bool _flashBustPlayer1;
  [ObservableProperty] private bool _flashBustPlayer2;
  [ObservableProperty] private bool _pulseCheckoutPlayer1;
  [ObservableProperty] private bool _pulseCheckoutPlayer2;
  [ObservableProperty] private bool _showSetsInScoreboard;
  [ObservableProperty] private string _player1LegDisplay = "";
  [ObservableProperty] private string _player2LegDisplay = "";
  [ObservableProperty] private string _matchFormatSummary = "";
  [ObservableProperty] private string _activeTurnLabel = "";
  [ObservableProperty] private string _player1AverageDisplay = "—";
  [ObservableProperty] private string _player2AverageDisplay = "—";
  [ObservableProperty] private bool _checkoutDartPromptVisible;
  [ObservableProperty] private int _pendingCheckoutVisit;

  private int? _pendingCheckoutPlayerIndex;

  public event Action? RequestReturnToSetup;
  public event Action? RequestReturnToStats;

  public bool IsCpuTurn => _engine.Current.ActivePlayer.IsCpu &&
                           !_engine.Current.LegComplete && !_engine.Current.MatchComplete;

  public void Refresh()
  {
    var s = _engine.Current;
    Player1Name = s.Player1.Name;
    Player2Name = s.Player2.Name;
    Player1Remaining = s.Player1.Remaining;
    Player2Remaining = s.Player2.Remaining;
    Player1Legs = s.Player1.LegsWonInSet;
    Player2Legs = s.Player2.LegsWonInSet;
    Player1Sets = s.Player1.SetsWon;
    Player2Sets = s.Player2.SetsWon;
    ShowSetsInScoreboard = s.Format.Structure == MatchStructure.FirstToSets;
    if (ShowSetsInScoreboard)
    {
      Player1LegDisplay = $"Legs {Player1Legs} · Sets {Player1Sets}";
      Player2LegDisplay = $"Legs {Player2Legs} · Sets {Player2Sets}";
      MatchFormatSummary = $"First to {s.Format.SetsToWinMatch} sets (best of {s.Format.LegsToWinSet} legs)";
    }
    else
    {
      Player1LegDisplay = $"Legs {Player1Legs} / {s.Format.LegsToWinMatch}";
      Player2LegDisplay = $"Legs {Player2Legs} / {s.Format.LegsToWinMatch}";
      MatchFormatSummary = $"First to {s.Format.LegsToWinMatch} legs";
    }
    Player1LastVisit = s.Player1.LastVisit;
    Player2LastVisit = s.Player2.LastVisit;
    Player1Active = s.ActivePlayerIndex == 0;
    Player2Active = s.ActivePlayerIndex == 1;
    Player1NeedsDoubleIn = s.Format.InRule == InRule.DoubleIn && !s.Player1.HasOpened;
    Player2NeedsDoubleIn = s.Format.InRule == InRule.DoubleIn && !s.Player2.HasOpened;
    StatusMessage = s.StatusMessage;
    MatchComplete = s.MatchComplete;
    LegOverlayVisible = s.LegComplete && !s.MatchComplete;
    LegOverlayText = s.LegComplete ? s.StatusMessage : "";
    MatchResultText = s.MatchComplete ? s.StatusMessage : "";

    var active = s.ActivePlayer;
    ActiveTurnLabel = CheckoutDartPromptVisible
        ? "Checkout — which dart finished?"
        : LegOverlayVisible || MatchComplete
            ? ""
            : IsCpuTurn
                ? $"{active.Name} — press CPU throw or Space"
                : $"{active.Name}'s turn";
    CheckoutHint = CheckoutDartPromptVisible
        ? null
        : CheckoutTable.GetHint(active.Remaining, s.Format.OutRule);

    if (MatchComplete && !_wasMatchComplete)
      TryRecordMatchStats(s);

    _wasMatchComplete = MatchComplete;

    Player1AverageDisplay = FormatAverage(_stats.Player1);
    Player2AverageDisplay = FormatAverage(_stats.Player2);

    if (IsCpuTurn && !LegOverlayVisible && !CheckoutDartPromptVisible)
      _cpuTimer.Start();
    else
      _cpuTimer.Stop();
  }

  private static string FormatAverage(MatchParticipantStats p) =>
      p.DartsThrown == 0 ? "—" : $"{p.ThreeDartAverage:F1} avg";

  private void TryRecordMatchStats(MatchSnapshot s)
  {
    if (_statsRecorded)
      return;
    var winner = GetMatchWinner(s);
    if (winner is null)
      return;
    _statsRecorded = true;
    _onMatchCompleted?.Invoke(_stats.ToCompleted(winner.Value));
  }

  private static int? GetMatchWinner(MatchSnapshot s)
  {
    if (!s.MatchComplete)
      return null;

    if (s.Format.Structure == MatchStructure.FirstToLegs)
    {
      if (s.Player1.LegsWonInSet >= s.Format.LegsToWinMatch)
        return 0;
      if (s.Player2.LegsWonInSet >= s.Format.LegsToWinMatch)
        return 1;
      return s.Player1.LegsWonInSet > s.Player2.LegsWonInSet ? 0 : 1;
    }

    if (s.Player1.SetsWon >= s.Format.SetsToWinMatch)
      return 0;
    if (s.Player2.SetsWon >= s.Format.SetsToWinMatch)
      return 1;
    return null;
  }

  [RelayCommand]
  private void SelectCheckoutDart(string dartNumber)
  {
    if (!CheckoutDartPromptVisible || _pendingCheckoutPlayerIndex is null)
      return;
    if (!int.TryParse(dartNumber, out var d) || d is < 1 or > 3)
      return;

    CheckoutDartPromptVisible = false;
    var visit = PendingCheckoutVisit;
    _pendingCheckoutPlayerIndex = null;
    ApplyVisitCore(visit, d);
  }

  [RelayCommand]
  private void CancelCheckoutDartPrompt()
  {
    if (!CheckoutDartPromptVisible)
      return;
    CheckoutDartPromptVisible = false;
    _pendingCheckoutPlayerIndex = null;
    Refresh();
  }

  private void OnCpuTick(object? sender, EventArgs e)
  {
    _cpuTimer.Stop();
    if (!IsCpuTurn || _bot is null || CheckoutDartPromptVisible)
      return;
    var suggestion = _bot.SuggestVisitDetailed(_engine.Current);
    var player = _engine.Current.ActivePlayer;
    var outcome = VisitValidator.Evaluate(
        player.Remaining,
        player.HasOpened,
        suggestion.Visit,
        _engine.Current.Format.InRule,
        _engine.Current.Format.OutRule);
    int? checkoutDarts = outcome.Result == VisitApplyResult.LegWon
        ? Math.Clamp(suggestion.Physics.DartsThrown, 1, 3)
        : null;
    ApplyVisitCore(suggestion.Visit, checkoutDarts);
  }

  [RelayCommand]
  private void SubmitVisit() => SubmitBuffer();

  [RelayCommand]
  private void ClearInput() => InputBuffer = "";

  [RelayCommand]
  private void ToggleHelp() => ShowHelp = !ShowHelp;

  [RelayCommand]
  private void NextLeg()
  {
    if (!LegOverlayVisible)
      return;
    _engine.StartNextLegAfterWin();
    Refresh();
  }

  [RelayCommand]
  private void TriggerCpuTurn()
  {
    if (!IsCpuTurn)
      return;
    _cpuTimer.Stop();
    OnCpuTick(null, EventArgs.Empty);
  }

  [RelayCommand]
  private void BackToMenu() => RequestReturnToSetup?.Invoke();

  [RelayCommand]
  private void ViewStatsAfterMatch()
  {
    RequestReturnToStats?.Invoke();
  }

  [RelayCommand]
  private void UndoVisit()
  {
    if (CheckoutDartPromptVisible)
    {
      CancelCheckoutDartPrompt();
      return;
    }

    if (_engine.Undo())
    {
      InputBuffer = "";
      Refresh();
    }
  }

  public void HandleKey(string key, bool control)
  {
    if (control && key == "Z")
    {
      UndoVisit();
      return;
    }

    switch (key)
    {
      case "?":
        ShowHelp = !ShowHelp;
        return;
    }

    if (CheckoutDartPromptVisible)
    {
      if (key is "1" or "2" or "3")
        SelectCheckoutDart(key);
      else if (key is "Escape")
        CancelCheckoutDartPrompt();
      return;
    }

    if (LegOverlayVisible)
    {
      if (key is "Enter" or " ")
        NextLeg();
      return;
    }

    if (MatchComplete)
      return;

    if (IsCpuTurn)
    {
      if (key is " " or "Enter")
        TriggerCpuTurn();
      return;
    }

    switch (key)
    {
      case "Enter":
        SubmitBuffer();
        break;
      case "Escape":
        InputBuffer = "";
        break;
      case "Back":
        if (InputBuffer.Length > 0)
          InputBuffer = InputBuffer[..^1];
        break;
      case "Tab":
      case "P":
        _engine.ForceActivePlayer(_engine.Current.ActivePlayerIndex == 0 ? 1 : 0);
        Refresh();
        break;
      default:
        if (key.Length == 1 && char.IsDigit(key[0]) && InputBuffer.Length < 3)
          InputBuffer += key;
        break;
    }
  }

  private void SubmitBuffer()
  {
    var visit = 0;
    if (InputBuffer.Length > 0)
    {
      if (!int.TryParse(InputBuffer, out visit))
        return;
    }

    InputBuffer = "";

    var s = _engine.Current;
    var player = s.ActivePlayer;
    var preview = VisitValidator.Evaluate(
        player.Remaining,
        player.HasOpened,
        visit,
        s.Format.InRule,
        s.Format.OutRule);

    if (preview.Result == VisitApplyResult.Invalid)
    {
      _engine.ApplyVisit(visit);
      Refresh();
      return;
    }

    if (preview.Result == VisitApplyResult.LegWon && !IsCpuTurn)
    {
      PendingCheckoutVisit = visit;
      _pendingCheckoutPlayerIndex = s.ActivePlayerIndex;
      CheckoutDartPromptVisible = true;
      Refresh();
      return;
    }

    ApplyVisitCore(visit, null);
  }

  private void ApplyVisitCore(int visit, int? checkoutDarts = null)
  {
    var activeIndex = _engine.Current.ActivePlayerIndex;
    var result = _engine.ApplyVisit(visit);
    if (result == VisitApplyResult.Invalid)
    {
      Refresh();
      return;
    }

    var darts = checkoutDarts ?? 3;
    _stats.RecordVisit(activeIndex, visit, result, darts);
    if (result == VisitApplyResult.Bust)
    {
      if (activeIndex == 0)
        FlashBustPlayer1 = true;
      else
        FlashBustPlayer2 = true;
    }
    else if (result == VisitApplyResult.LegWon)
    {
      if (activeIndex == 0)
        PulseCheckoutPlayer1 = true;
      else
        PulseCheckoutPlayer2 = true;
    }
    Refresh();
    ResetFlashFlags();
  }

  private async void ResetFlashFlags()
  {
    await Task.Delay(350);
    FlashBustPlayer1 = false;
    FlashBustPlayer2 = false;
    PulseCheckoutPlayer1 = false;
    PulseCheckoutPlayer2 = false;
  }

  public void Dispose()
  {
    _cpuTimer.Stop();
  }
}