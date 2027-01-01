# Sudoku

A Windows 11 desktop Sudoku app in the spirit of *Enjoy Sudoku* by Jason T. Linhart:
technique-aware hints at every step, a deep difficulty ladder, daily puzzles,
tutorials, and coloring tools for inference chains.

See [docs/product.md](docs/product.md) for the vision and roadmap,
[docs/architecture.md](docs/architecture.md) for the design, and
[docs/techniques.md](docs/techniques.md) for the technique catalogue.

## Status

Milestones **M1–M8 — logic core, generation, playable WPF shell, hint UI, coloring
tools, the full technique catalogue, daily puzzles, local persistence, and learning
mode**: puzzle parsing, consistency checking, exact solver, simplest-first logical solver,
techniques through Naked/Hidden Singles, Locked Candidates, subsets, Unique
Rectangles 1–4, BUG+1, basic and finned/sashimi fish, XY/XYZ-Wings, Simple Colors,
Fishy Cycle, X-Chain, XY-Chain, Alternating Inference Chain, Forcing Chain, and
Forcing Net, a calibrated technique-based nine-level difficulty rater through
`Forcing`, a deterministic seeded puzzle generator with daily-puzzle seeds, and a
desktop app with a custom-drawn board, generated puzzles at all nine difficulty
levels, manual puzzle entry, pencil marks, on-demand mistake checking, undo/redo,
and hints: the simplest next step with a plain-English explanation,
evidence/conclusion highlights on the board, an undoable **Apply step**, and an
undoable **Reveal solution**. Coloring tools provide a palette of solid colors and
alternating two-color pairs for both cells and individual candidates, supporting
coloring chains and traps as scratch work alongside hints. Daily puzzles at every
level use date-derived seeds and include a 14-day archive, with saved games,
per-level statistics, and current/longest daily streaks persisted locally as JSON.
The learning panel contains a lesson for each technique, with step display, apply,
restart, and locally saved completion progress. M9 is complete: keyboard and
screen-reader support for the board, visible keyboard focus, and Windows installer
packaging are included.

## Layout

```
src/Sudoku.Core     engine: model, parsing, validation, solving, techniques, generation, play session (no UI)
src/Sudoku.App      WPF desktop app: custom-drawn board, view model, main window
tests/Sudoku.Core.Tests   xUnit tests (Core incl. GameSession)
docs/               product vision, architecture, technique catalogue
```

## Build and test

Requires the .NET 10 SDK. This machine has it per-user at `C:\Users\Owner\.dotnet`
(the `dotnet` on PATH is an older host without an SDK), so use the full path:

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" build Sudoku.sln
& "$env:USERPROFILE\.dotnet\dotnet.exe" test tests/Sudoku.Core.Tests
```

Run the app (Windows only, since it is WPF):

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" run --project src/Sudoku.App
```

## Version bumps

The version is centralized in `Directory.Build.props` and follows Semantic Versioning.
Use `tools/bump-version.sh` from WSL/Linux to update the package, assembly, and file
versions:

```bash
./tools/bump-version.sh minor
./tools/bump-version.sh patch
./tools/bump-version.sh major
```

Add `--commit` to commit only `Directory.Build.props`, `--tag` to create an annotated
`v<version>` tag (requires `--commit`), and `--push` to push both the current branch
and tag (requires both):

```bash
./tools/bump-version.sh minor --commit --tag
./tools/bump-version.sh minor --commit --tag --push
```

Controls: arrow keys move the selection; `1`–`9` enter a digit (value or pencil mark
depending on the mode); `P` toggles pencil marks; `Delete` / `Backspace` / `0` erase;
`H` asks for a hint, `Esc` cancels coloring or dismisses the hint; `C` toggles cell
coloring, `Shift+C` toggles candidate coloring; `Ctrl+Z` undo, `Ctrl+Y` redo. The side
panel has the same actions as buttons, plus the color palette, `Check for mistakes`
(duplicate-digit check on demand), `New game`, daily puzzle/archive buttons, saved
game controls, statistics, `Enter a puzzle by hand`, `Clear entries`, and `Reveal
solution`. Player data (saved games and statistics) is stored in
`%LOCALAPPDATA%\Sudoku\player-data.json` and survives restarts.
Filled player values are blue, clues are dark, pencil marks are small grey digits,
and conflicts found by a check are highlighted red. A hint is explained in the card
at the top of the panel and drawn on the board: amber marks the evidence, green marks
the conclusion, and eliminated candidates appear as struck-out green chips; **Apply
step** plays the hint as one undoable move.

Demo the human-style solving trace (step-by-step explanations):

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" test tests/Sudoku.Core.Tests --filter DemoTrace --logger "console;verbosity=detailed"
```

`Sudoku.App` targets `net10.0-windows` and needs Windows to build/run; Core and its
tests are platform-neutral.

## Windows installer

On Windows, install the .NET 10 SDK and Inno Setup 6, then run the following from
PowerShell at the repository root:

```powershell
.\tools\build-installer.ps1
```

The script publishes a self-contained x64 app and compiles
`artifacts\installer\Sudoku-Setup-<version>-x64.exe`; users do not need to install
.NET separately. Set `DOTNET_EXE` or `INNO_SETUP_COMPILER` if either tool is installed
outside its usual location. The installer is unsigned, so Windows may show a
SmartScreen warning. Uninstalling the app leaves player data in
`%LOCALAPPDATA%\Sudoku\player-data.json` intact.
