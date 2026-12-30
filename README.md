# Sudoku

A Windows 11 desktop Sudoku app in the spirit of *Enjoy Sudoku* by Jason T. Linhart:
technique-aware hints at every step, a deep difficulty ladder, daily puzzles,
tutorials, and coloring tools for inference chains.

See [docs/product.md](docs/product.md) for the vision and roadmap,
[docs/architecture.md](docs/architecture.md) for the design, and
[docs/techniques.md](docs/techniques.md) for the technique catalogue.

## Status

Milestones **M1–M3 — logic core, generation, and playable WPF shell**:
puzzle parsing, consistency checking, exact solver, simplest-first logical solver,
techniques from Naked/Hidden Singles through Locked Candidates and naked/hidden
pairs, triples, and quads, a technique-based difficulty rater, a deterministic
seeded puzzle generator with daily-puzzle seeds, and a desktop app with a
custom-drawn board, generated puzzles in four provisional difficulty bands, manual
puzzle entry, pencil marks, on-demand mistake checking, and undo/redo.

Hints, coloring, the full nine-level ladder, daily puzzles/archive, and tutorials
arrive in later milestones.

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

Controls: arrow keys move the selection; `1`–`9` enter a digit (value or pencil mark
depending on the mode); `P` toggles pencil marks; `Delete` / `Backspace` / `0` erase;
`Ctrl+Z` undo, `Ctrl+Y` redo. The side panel has the same actions as buttons, plus
`Check for mistakes` (duplicate-digit check on demand), `New game`, `Enter a puzzle by
hand`, and `Clear entries`. Filled player values are blue, clues are dark, pencil
marks are small grey digits, and conflicts found by a check are highlighted red.

Demo the human-style solving trace (step-by-step explanations):

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" test tests/Sudoku.Core.Tests --filter DemoTrace --logger "console;verbosity=detailed"
```

`Sudoku.App` targets `net10.0-windows` and needs Windows to build/run; Core and its
tests are platform-neutral.
