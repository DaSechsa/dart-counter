# dart-counter

Keyboard-first **match** play on Windows (.NET 11, WPF + Fluent/Mica). **Home** and **Statistics** are mouse-friendly menus. Stats persist per **username** on this PC.

## Requirements

- [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0)
- Windows 10/11 (Mica on Windows 11)

## Run

```bash
dotnet run --project src/DartCounter.App/DartCounter.App.csproj
```

## Navigation (mouse)

**Home** — tile menu: **New match**, **Statistics**, **Quit**. Window **minimize / maximize / close** are on the title bar (top right).

**New match** — players, **match format** (first-to legs with a free leg count 1–99, or sets with legs-per-set), CPU with **~avg** labels (10 bots), in/out rules.

**Statistics** — wins/losses, 3-dart average, legs, checkouts/busts, last played. Data file: `%LocalAppData%\DartCounter\player-stats.json`.

## Match play (keyboard)

| Key | Action |
|-----|--------|
| `0`–`9` | Visit score |
| Enter / **Submit** | Apply visit (empty = 0 / no score) |
| Backspace / **Clear** | Edit / clear input |
| Ctrl+Z / **Undo** | Undo last visit |
| Tab / P | Switch player (local 2P) |
| Space / **CPU throw** | CPU turn |
| ? / **Help** | Shortcut help |
| F11 | Maximize display |

After each leg or match, use on-screen **Next leg**, **Back to menu**, or **View statistics**.

## Test

```bash
dotnet test
```