using System.Windows;
using System.Windows.Input;
using DartCounter.App.ViewModels;
using Wpf.Ui.Controls;
using WindowState = System.Windows.WindowState;

namespace DartCounter.App;

public partial class MainWindow : FluentWindow
{
  private readonly MainViewModel _vm = new();

  public MainWindow()
  {
    DataContext = _vm;
    InitializeComponent();
    Loaded += (_, _) => Focus();
  }

  private void OnPreviewKeyDown(object sender, KeyEventArgs e)
  {
    if (e.Key == Key.F11)
    {
      WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
      e.Handled = true;
      return;
    }

    if (_vm.CurrentPage != AppPage.Match || _vm.Match is null)
      return;

    var focused = Keyboard.FocusedElement;
    if (focused is System.Windows.Controls.TextBox or System.Windows.Controls.PasswordBox or System.Windows.Controls.Primitives.TextBoxBase)
      return;

    var ctrl = (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control;
    var key = KeyToName(e.Key);
    if (key is null)
      return;

    _vm.Match.HandleKey(key, ctrl);
    e.Handled = true;
  }

  private static string? KeyToName(Key key) => key switch
  {
    Key.D0 or Key.NumPad0 => "0",
    Key.D1 or Key.NumPad1 => "1",
    Key.D2 or Key.NumPad2 => "2",
    Key.D3 or Key.NumPad3 => "3",
    Key.D4 or Key.NumPad4 => "4",
    Key.D5 or Key.NumPad5 => "5",
    Key.D6 or Key.NumPad6 => "6",
    Key.D7 or Key.NumPad7 => "7",
    Key.D8 or Key.NumPad8 => "8",
    Key.D9 or Key.NumPad9 => "9",
    Key.Enter or Key.Return => "Enter",
    Key.Escape => "Escape",
    Key.Back => "Back",
    Key.Tab => "Tab",
    Key.Space => " ",
    Key.P => "P",
    Key.OemQuestion or Key.Oem2 => "?",
    Key.Z when (Keyboard.Modifiers & ModifierKeys.Control) != 0 => "Z",
    _ => null
  };
}