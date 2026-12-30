# Sudoku

A Windows 11 desktop Sudoku app in the spirit of *Enjoy Sudoku* by Jason T. Linhart:
technique-aware hints at every step, a deep difficulty ladder, daily puzzles,
tutorials, and coloring tools for inference chains.

See [docs/product.md](docs/product.md) for the vision and roadmap,
[docs/architecture.md](docs/architecture.md) for the design, and
[docs/techniques.md](docs/techniques.md) for the technique catalogue.

## Status

Milestones **M1–M2 — logic core and generation**: puzzle parsing, consistency
checking, exact solver, simplest-first logical solver, techniques from Naked/Hidden
Singles through Locked Candidates and naked/hidden pairs, triples, and quads, a
technique-based difficulty rater, and a deterministic seeded puzzle generator with
daily-puzzle seeds. The WPF app project exists as an empty shell; the UI arrives in M3.

## Layout

```
src/Sudoku.Core     engine: model, parsing, validation, solving, techniques (no UI)
src/Sudoku.App      WPF desktop app (shell)
tests/Sudoku.Core.Tests   xUnit tests
docs/               product vision, architecture, technique catalogue
```

## Build and test

Requires the .NET 10 SDK. This machine has it per-user at `C:\Users\Owner\.dotnet`
(the `dotnet` on PATH is an older host without an SDK), so use the full path:

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" build Sudoku.sln
& "$env:USERPROFILE\.dotnet\dotnet.exe" test tests/Sudoku.Core.Tests
```

Demo the human-style solving trace (step-by-step explanations):

```powershell
& "$env:USERPROFILE\.dotnet\dotnet.exe" test tests/Sudoku.Core.Tests --filter DemoTrace --logger "console;verbosity=detailed"
```

`Sudoku.App` targets `net10.0-windows` and needs Windows to build/run; Core and its
tests are platform-neutral.
