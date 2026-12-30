# Architecture

## Projects

| Project | Target | Purpose |
|---|---|---|
| `src/Sudoku.Core` | `net10.0` | Puzzle model, parsing, validation, solvers, techniques, generation. **No UI dependencies.** |
| `src/Sudoku.App` | `net10.0-windows`, WPF | Desktop UI. Talks to `Sudoku.Core` through view models. (Shell only until M3.) |
| `tests/Sudoku.Core.Tests` | `net10.0`, xUnit | Unit tests for the core. |

Dependency rule: `Sudoku.App` → `Sudoku.Core`; `Sudoku.Core` references nothing.
Everything in Core must be buildable and testable without Windows.

## Sudoku.Core namespaces

| Namespace | Contents |
|---|---|
| `Sudoku.Core.Model` | `Board`, `CandidateSet`, `House`/`HouseKind`/`Units`, `Peers` |
| `Sudoku.Core.Parsing` | `PuzzleText` — 81-character puzzle strings, display formatting |
| `Sudoku.Core.Validation` | `ConsistencyChecker` — duplicate detection, completion check |
| `Sudoku.Core.Solving` | `ExactSolver` (backtracking, counts solutions up to 2), `LogicalSolver` (simplest-first human solving) |
| `Sudoku.Core.Techniques` | `ITechnique`, `TechniqueResult`, `TechniqueCatalog`, `TechniqueTier`, individual techniques under `Steps/` |
| `Sudoku.Core.Generation` | `PuzzleGenerator` (seeded, uniqueness-preserving), `DailySeed`, `Difficulty` / `DifficultyRater`, `GeneratedPuzzle`, `SeededRandom` |

## Board model

- A cell is an index `0..80`, row-major: `row * 9 + col`. Display name: `r1c1` … `r9c9`.
- `Board` is mutable and holds, per cell: the placed value (`0` = empty), a 9-bit
  candidate mask, and a "given" flag. `Clone()` gives an independent copy.
- **Candidates are state, not always derived.** `RefreshCandidates()` recomputes
  them from placed digits, but techniques may also eliminate candidates
  (`EliminateCandidate`) without placing a digit. This is required for
  intersections, subsets, fish, and chains later.
- Placing a digit clears that cell's candidates and removes the digit from all
  peers' candidates. Placing into an occupied cell throws.
- Houses are rows 0–8, columns 0–8, boxes 0–8 (box order left-to-right, top-to-bottom).
  `Units.Of(cell)` returns the three houses containing a cell. `Peers.Of(cell)`
  returns the 20 peers (sharing a row, column, or box).
- Invalid boards (e.g. duplicate givens) can be represented; `ConsistencyChecker`
  reports them. `PuzzleText.TryParse` only rejects malformed text, not conflicts.

## Technique contract

`ITechnique.Find(board)` is a **pure finder**: it returns a `TechniqueResult`
describing the next application of the technique, or `null`, and never mutates the
board. `TechniqueResult.ApplyTo(board)` applies it.

Ordering is given by `ITechnique.Rank` (lower = simpler, unique across the
catalogue). `TechniqueTier` groups techniques by family for tutorials/docs and is
not used for ordering.

`TechniqueResult` carries everything the UI needs without re-deriving it:

- `Summary` — one line, e.g. `Hidden single: 7 in row 4 can only go in r4c7`.
- `Explanation` — plain-English reasoning for the hint panel.
- `Placements`, `Eliminations` — what the step concludes (candidate-level detail).
- `HighlightCells`, `HighlightCandidates` — the evidence (the reasoning's inputs).
- `FocusCells`, `FocusCandidates` — the conclusion, for drawing attention.

The same shape will later drive hint display, chain highlighting, and coloring.

## Solving

- **ExactSolver** — backtracking with minimum-remaining-values cell selection.
  Returns `None` / `Unique` / `Multiple` (stops after finding two solutions) and
  the first solution found. Ground truth for generation and uniqueness checks.
- **LogicalSolver** — clones the board and repeatedly applies the first technique
  in catalogue (rank) order that returns a result. Records every step. Stops when
  the board is complete (`Solved = true`) or no technique applies (`Solved = false`
  with a `StopReason`). Guards against techniques that fail to change the board.

## Generation, rating, and daily puzzles

- **Deterministic RNG** — `SeededRandom` is SplitMix64 (plus Fisher–Yates shuffle),
  so results depend only on the seed, not on `System.Random`'s implementation.
- **PuzzleGenerator.Generate(seed, difficulty)** — builds a random complete grid by
  backtracking with shuffled digits, then removes clues in shuffled cell order while
  the puzzle keeps a unique solution (checked with `ExactSolver`). For bands up to
  `Subsets`, a removal is also accepted only while the puzzle stays solvable with
  that band's techniques or simpler. If the finished puzzle does not rate at the
  requested band, the generator retries (up to 500 attempts, same RNG stream) and
  throws if it still cannot match. The result is a `GeneratedPuzzle` holding the
  puzzle (clues marked as givens), the full solution, the seed, and the rating.
- **Difficulty bands** — `Difficulty.SinglesOnly` (singles), `LockedCandidates`,
  `Subsets`, and `Advanced` (needs techniques beyond the current catalogue, or
  cannot be solved logically). `DifficultyRater.Rate` runs the simplest-first
  solver with the full catalogue and reports the hardest technique used, the band
  it maps to, and whether the puzzle was solved logically. M6 replaces these
  provisional bands with the calibrated nine-level ladder.
- **Daily puzzles** — `DailySeed.ForDate(date, level)` hashes `"yyyy-MM-dd:level"`
  (FNV-1a 64 + SplitMix64 avalanche); `PuzzleGenerator.GenerateDaily(date,
  difficulty)` passes the date and `(int)difficulty` as the level. Offline,
  reproducible, identical for everyone; the hash values are pinned by tests so
  every player's daily puzzle stays stable across releases.

## Environment notes

- The repo lives on the WSL filesystem (`\\wsl.localhost\Ubuntu\home\david\repos\sudoku`).
  It builds fine from Windows. `Sudoku.App` must be built on Windows; Core and its
  tests can also be built inside WSL once a .NET SDK is installed there.
- The .NET 10 SDK is installed per-user at `C:\Users\Owner\.dotnet` (the machine-wide
  `dotnet` on PATH is an old 6.0 host without an SDK). Use
  `C:\Users\Owner\.dotnet\dotnet.exe` until a system-wide SDK is installed.
