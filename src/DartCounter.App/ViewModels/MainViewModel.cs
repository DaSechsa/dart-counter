using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DartCounter.App.Services;
using DartCounter.Core.Stats;

namespace DartCounter.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
  private readonly PlayerStatsStore _store = new();

  [ObservableProperty]
  private AppPage _currentPage = AppPage.Home;

  [ObservableProperty]
  private SetupViewModel _setup = new();

  [ObservableProperty]
  private MatchViewModel? _match;

  [ObservableProperty]
  private StatsViewModel _stats;

  [ObservableProperty]
  private bool _isMatchInProgress;

  public MainViewModel()
  {
    Stats = new StatsViewModel(_store);
    Setup.RefreshKnownNames(_store.GetKnownUserNames());
  }

  partial void OnCurrentPageChanged(AppPage value) =>
      OnPropertyChanged(nameof(CurrentPage));

  [RelayCommand]
  private void GoHome()
  {
    if (IsMatchInProgress)
      return;
    CurrentPage = AppPage.Home;
    Setup.RefreshKnownNames(_store.GetKnownUserNames());
  }

  [RelayCommand]
  private void GoSetup()
  {
    if (IsMatchInProgress)
      return;
    CurrentPage = AppPage.Setup;
    Setup.RefreshKnownNames(_store.GetKnownUserNames());
  }

  [RelayCommand]
  private void GoStats()
  {
    if (IsMatchInProgress)
      return;
    Stats.Refresh();
    CurrentPage = AppPage.Stats;
  }

  [RelayCommand]
  private void ExitApp()
  {
    if (IsMatchInProgress)
      return;
    Application.Current.Shutdown();
  }

  [RelayCommand]
  private void StartMatch()
  {
    var format = Setup.ToMatchFormat();
    Match = new MatchViewModel(format, OnMatchCompleted);
    Match.RequestReturnToSetup += () => EndMatch();
    Match.RequestReturnToStats += () =>
    {
      Match?.Dispose();
      Match = null;
      IsMatchInProgress = false;
      Stats.Refresh();
      CurrentPage = AppPage.Stats;
    };
    IsMatchInProgress = true;
    CurrentPage = AppPage.Match;
  }

  private void OnMatchCompleted(CompletedMatchStats stats)
  {
    _store.RecordMatch(stats);
    Setup.RefreshKnownNames(_store.GetKnownUserNames());
  }

  [RelayCommand]
  private void EndMatch()
  {
    Match?.Dispose();
    Match = null;
    IsMatchInProgress = false;
    CurrentPage = AppPage.Home;
    Setup.RefreshKnownNames(_store.GetKnownUserNames());
  }
}