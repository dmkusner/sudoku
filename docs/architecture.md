# Architecture

## Projects

| Project | Target | Purpose |
|---|---|---|
| `src/Sudoku.Core` | `net10.0` | Puzzle model, parsing, validation, solvers, techniques, generation. **No UI dependencies.** |
| `src/Sudoku.App` | `net10.0-windows`, WPF | Desktop UI: custom-drawn board, view model, keyboard/mouse input. Talks to `Sudoku.Core` through `GameSession`. |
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
| `Sudoku.Core.Generation` | `PuzzleGenerator` (seeded, uniqueness-preserving), `DailySeed`, `DailyArchive`, `Difficulty` / `DifficultyRater`, `GeneratedPuzzle`, `SeededRandom` |
| `Sudoku.Core.Play` | `GameSession` — one game in progress: grid, clues vs player entries, pencil marks, selection, entry mode, undo/redo, on-demand validation, hints (`HintResult`), reveal (`RevealResult`), scratch coloring; `ColoringPalette` — fixed solid/alternating color pairs; `GameMetadata`, `GameState`, `SavedGame` — persistent game identity/state snapshots |
| `Sudoku.Core.Persistence` | `PlayerStore` — local JSON persistence; `PlayerData`; `PlayerStatistics` and daily completions/streaks; `PlayerProfile` — in-memory player data with immediate persistence |

## Board model

- A cell is an index `0..80`, row-major: `row * 9 + col`. Display name: `r1c1` … `r9c9`.
- `Board` is mutable and holds, per cell: the placed value (`0` = empty), a 9-bit
  candidate mask, and a "given" flag. `Clone()` gives an independent copy.
- **Candidates are state, not always derived.** `RefreshCandidates()` recomputes
  them from placed digits, but techniques may also eliminate candidates
  (`EliminateCandidate`) without placing a digit. This is required for
  intersections, subsets, fish, chains, coloring, and forcing techniques.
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

The same shape drives hint display, on-board evidence/conclusion highlighting, and
coloring work.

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
  the puzzle keeps a unique solution (checked with `ExactSolver`). For every
  difficulty band, a removal is also accepted only while the puzzle stays solvable
  with that band's techniques or simpler (`DifficultyRater.CatalogFor`). If the
  finished puzzle does not rate at the requested band and meet the band-specific
  complexity floor, the generator retries (up to 500 attempts, same RNG stream) and
  throws if it still cannot match. Extreme requires at least two chain deductions,
  one spanning six or more cells. Nightmare requires at least three chain/forcing
  deductions across at least two techniques, including both families. The result is
  a `GeneratedPuzzle` holding the puzzle (clues marked as givens), the full solution,
  the seed, and the rating.
- **Difficulty ladder** — nine calibrated levels in `Difficulty`, aligned with the
  nine `TechniqueTier` values: `SinglesOnly`, `LockedCandidates`, `Subsets`,
  `Uniqueness`, `Fish`, `Wings`, `Coloring`, `Chains`, `Forcing`.
  `DifficultyRater.BandOf` maps each tier to its level, and `Rate` runs the
  simplest-first solver with the full catalogue and reports the hardest technique
  used, its level, and whether the puzzle was solved logically. Generation adds
  complexity floors for the two top bands; the public rating remains the hardest
  technique tier. Puzzles that the full catalogue cannot finish rate at `Forcing`
  with `SolvedLogically = false`.
- **Daily puzzles** — `DailySeed.ForDate(date, level)` hashes `"yyyy-MM-dd:level"`
  (FNV-1a 64 + SplitMix64 avalanche); `PuzzleGenerator.GenerateDaily(date,
  difficulty)` passes the date and `(int)difficulty` as the level. Offline,
  reproducible, identical for everyone; the hash values are pinned by tests so
  every player's daily puzzle stays stable across releases.

## Desktop app (M3)

- **GameSession** (`Sudoku.Core.Play`) holds all gameplay state and rules with no
  UI dependencies, so it is unit-tested in the platform-neutral test project. It
  keeps per-cell values, a "given" flag, pencil marks, selection, and entry mode
  (`Value` or `PencilMark`). It has two phases: `Playing` (given clues are locked)
  and `EnteringPuzzle` (manual entry: typed digits become clues; `TryStartSolving`
  refuses a grid with duplicate clues, reporting the conflicts and staying in entry
  mode). Every board-changing action pushes a snapshot onto the undo stack and
  clears the redo stack; selection and mode are not part of the history.
  `Check()` runs `ConsistencyChecker` and records the last report and the
  conflicting cells; any edit, undo, or redo clears that result so stale highlights
  never linger. Validation is strictly on demand — conflicts are shown only after
  `Check` or a refused `TryStartSolving`, never while typing.
- **View model** (`Sudoku.App.ViewModels.MainViewModel`) wraps a `GameSession` and
  exposes commands and display state (difficulty selection, status message and
  tone, mode hints, `CanExecute` wiring for undo/redo/pencil/clear/start). New
  games come from `PuzzleGenerator.Generate` with a random seed at the selected
  difficulty level. `BoardChanged` is raised after every change so the
  board control repaints. In manual entry, entering a clue advances the selection
  to the next cell.
- **Board control** (`Sudoku.App.Controls.SudokuBoardView`) is a custom-drawn
  `FrameworkElement`: cells, thick box separators, clues (dark semibold), player
  values (blue), 3×3 pencil marks, peer shading, same-digit highlighting, the
  selection outline, and red conflict fill/outline. It measures itself to a square
  centred in the available space and maps mouse clicks to cell indices.
- **Input** — arrow keys move the selection, `1`–`9` (top row or numpad) enter a
  digit according to the mode, `P` toggles pencil marks, `Del` / `Backspace` / `0`
  erase (value first, then marks; clues are never erased during play), `Ctrl+Z` /
  `Ctrl+Y` (or `Ctrl+Shift+Z`) undo/redo. The right-hand panel mirrors these with
  buttons so everything is reachable by mouse.
- **Pencil mark behaviour** — placing a value clears that cell's marks and removes
  the digit from the marks of its 20 peers; erasing a value does not restore those
  marks (undo does). In pencil mode a cell that already holds a value ignores
  digit input.

## Hints and reveal (M4)

- **GameSession hint API** — `RequestHint()` asks `LogicalSolver.FindNextStep` for the
  simplest applicable step and puts it on display as `CurrentHint`. It returns a
  `HintResult` whose `Availability` says what happened: `Available` (with the
  `TechniqueResult` and its summary as the message), `NotInPlay` (manual entry),
  `InvalidGrid` (duplicate digits), `AlreadySolved`, `NoSolution` (consistent grid
  with no completion, so an entry must be wrong), `NoTechnique` (the catalogue
  has run out on a puzzle beyond its techniques), or `PencilMarksFilled`. Duplicate
  digits and grids with no completion are reported before candidate hints are processed.
  Placement hints are shown regardless of pencil marks. For an elimination hint, if any
  empty cell has no pencil marks, all currently available candidates are filled across
  the board as one undoable reset and `PencilMarksFilled` is returned. Otherwise,
  eliminations targeting unmarked candidates are silently recorded and hint search
  continues; an elimination is displayed only when its targets are currently marked.
  The hint stays on display while the selection or entry mode changes and is cleared by
  any edit, undo/redo, `Check`, `Restart`, `StartGame`, `StartManualEntry`, `ApplyHint`,
  or `ClearHint`.
- **Candidates for hint searches** — derived from the placed digits, ignoring the
  player's own pencil marks, minus the permanent elimination ledger. Applied hint
  removals and silently skipped removals are both kept in this per-cell ledger (saved
  with game state and included in undo snapshots), so subsequent searches do not repeat
  them. The **Fill valid pencil marks** action fills candidates derived from placed
  digits minus that ledger, so it does not restore permanent hint eliminations.
- **ApplyHint()** — applies the displayed step as one undoable move: placements are
  written as player entries (clearing that cell's marks and removing the digit from
  peers' marks, exactly like manual entry) and eliminations remove the matching
  pencil marks and are recorded in the ledger. The selection moves to the first
  placement, if any. Applying a hint consumes it.
- **RevealSolution()** — fills every empty cell from a valid completion found by
  `ExactSolver` (player entries are kept as entries, clues stay clues), clears all
  pencil marks and the ledger, and is undoable as one move. It refuses grids with
  duplicates, no completion, or an already-complete grid; an underconstrained grid
  is filled and the message notes that it has more than one solution.
- **UI** — the top card of the side panel shows the active hint (technique name,
  summary, explanation, and an **Apply step** button) or, when no hint is displayed,
  the status message. The board draws the hint's evidence in amber (`HighlightCells`
  / `HighlightCandidates`), the conclusion in green (`FocusCells` / `FocusCandidates`),
  and elimination candidates as green struck-out chips; evidence and focus
  candidates are drawn even in cells where the player has no pencil marks.
  `H` asks for a hint, `Esc` dismisses it. **Reveal solution** asks for confirmation
  when it would change the board.

## Coloring (M5)

- **State** — coloring is scratch work stored independently of the puzzle: each cell
  has an optional palette color index and each candidate (cell, digit) has its own.
  Uncolored cells/candidates store `null`/`-1` internally. Colors are part of undo
  snapshots and survive digit/pencil edits, checks, and hints; `StartGame`,
  `StartManualEntry`, `Restart`, and `RevealSolution` clear them (undo restores them).
  Pure color changes do not dismiss the active hint or validation result.
- **Palette** — `ColoringPalette` defines four pairs of light, high-contrast
  background colors (e.g. Amber/Blue, Green/Pink). Each pair supports a solid color
  (either side alone) or an alternating two-color pattern.
- **Operations** — `ToggleCellColor(cell, colorIndex)` and
  `ToggleCandidateColor(cell, digit, colorIndex)` paint, replace, or unpaint one
  target. `ColorCells(cells, pairIndex, Solid|Alternating)` paints a group in one
  undoable step, using the pair's first color for Solid or alternating A/B in list
  order for Alternating. `ClearColors()` clears all cell and candidate colors as one
  undoable step.
- **UI** — the side panel exposes `Cells (C)` / `Candidates (Shift+C)` coloring
  tools, solid swatches, alternating pair swatches (a brush advances A/B after each
  newly painted cell or candidate), and `Clear colors`. While a tool is active,
  board clicks paint the cell or the clicked candidate (including candidates without
  a pencil mark, which are drawn as colored chips). `Esc` leaves the coloring tool.
  Player cell colors render as background fills; hint evidence/focus is layered on
  top as a translucent inset tint/outline, conflict outlines remain visible, and
  colored candidates combine with hint chips/outlines and elimination strikes.

## Full technique catalogue and calibration (M6)

- **Catalogue** — `TechniqueCatalog.Default` holds 28 techniques with unique ranks,
  simplest first, grouped into the nine `TechniqueTier` families: Singles,
  Intersections, Subsets, Uniqueness, Fish, Wings, Coloring, Chains, and Forcing.
  See [docs/techniques.md](techniques.md) for the full table and implementation notes.
- **Shared families** — `BasicFishTechnique` implements X-Wing/Swordfish/Jellyfish;
  `FinnedFishTechnique` implements Finned and Sashimi Fish; wings are separate
  bivalue/trivalue finders. `UniqueRectangleSupport` provides rectangle geometry
  and candidate helpers for UR Types 1–4. `ForcingSupport` provides singles
  propagation and branching for Forcing Chain and Forcing Net.
- **Determinism and purity** — every finder is a pure, deterministic scan returning
  a `TechniqueResult`; loop/chain/net searches have fixed budgets and deterministic
  iteration order. Summaries name the technique and conclusion; explanations use
  cell names (`r1c1`) and house names (`row 1`, `column 1`, `box 1`); highlights
  carry evidence, focus carries the conclusion, and `ApplyTo` applies either.
- **Uniqueness techniques** — Unique Rectangles 1–4 and BUG+1 rely on the puzzle
  having a unique solution. The generator and exact solver enforce uniqueness.
- **Calibration** — `Difficulty` is the nine-level ladder matching `TechniqueTier`,
  and `DifficultyRater` rates with the full catalogue. `PuzzleGenerator` accepts a
  removal only while the puzzle stays solvable within the target band and then
  requires the full rating to match that band exactly. The WPF new-game picker
  exposes all nine levels. Curated/generated samples are pinned by tests for every
  band through Forcing.

## Daily puzzles, saved games, statistics, and streaks (M7)

- **Side-panel tabs** — the right-hand panel keeps the title and hint/status card
  fixed at the top and splits the rest into two tabs: **Play** (input keypad,
  actions, and coloring for the current game) and **Puzzles** (difficulty/new
  game, daily puzzle and archive, saved games, statistics, and manual entry).
  Starting or loading a game switches to Play automatically. Both tab contents
  scroll independently with a right-side gutter reserved for the scrollbar.
- **Daily archive** — `DailyArchive.RecentDates(today)` lists 14 recent dates
  newest first (today through 13 days back), and `Label` formats Today, Yesterday,
  or a date. The WPF side panel offers **Play today's daily** plus a two-column
  archive at the currently selected difficulty; completed date + level pairs show
  **Solved**. The daily puzzle itself comes from
  `PuzzleGenerator.GenerateDaily(date, difficulty)`, so it is deterministic,
  offline, and identical for every player at a given date and level.
- **Game metadata and state** — `GameMetadata` records the source (`Generated`,
  `Daily`, `Manual`), difficulty, and daily date (when applicable).
  `GameSession.StartGame(puzzle, metadata)` stores it; `GameSession.PuzzleText`
  exposes the original clues; `ExportState` / `LoadState` round-trip the full grid,
  clues, pencil marks, applied-hint eliminations, scratch cell/candidate colors,
  selection, entry mode, phase, and `SolutionRevealed` flag. `CreateSavedGame` and
  `LoadSavedGame` wrap that state with validation (array lengths, values, masks,
  colors, enum values, and clue/state consistency). Undo history, hints, and
  validation results are not persisted.
- **Saved games** — `PlayerProfile.SaveGame(session)` snapshots the current
  session with a GUID id and UTC timestamp; `DeleteSavedGame` removes by id.
  `PlayerProfile.SavedGames` returns newest first. The side panel lists saved games
  with title (source/date/level), clue/empty counts and save time, with **Load** and
  **Delete** buttons; saving is disabled during manual entry.
- **Statistics and streaks** — `PlayerStatistics` tracks games started, games
  solved, solves per difficulty level, unique `DailyCompletion(date, difficulty)`
  entries, and current/longest daily streaks. Manual solves count toward total
  games solved only. Daily streak dates are distinct puzzle dates with at least one
  completion; `RefreshStreaks(today)` counts back consecutively from today, or from
  yesterday when today is still open, and decays to 0 after a missed day while
  longest history remains. The app records a solve only when the grid is solved
  naturally; revealing the solution sets `SolutionRevealed` (undoable) and does not
  count. The WPF statistics panel shows total solved/started, daily solves, current
  and longest daily streak, and per-level solves.
- **Local store** — `PlayerStore` reads and writes
  `%LOCALAPPDATA%\Sudoku\player-data.json` (`Sudoku.Core.Persistence`) with
  `System.Text.Json` (camelCase, enum strings, indented), writing through a `.tmp`
  file and an overwrite move. Missing or corrupt files load as empty player data.
  `PlayerProfile` persists after every mutation and surfaces write failures via
  `LastSaveError` without discarding in-memory progress. The app constructs the
  profile with the system clock; profile APIs accept a `TimeProvider` for
  deterministic tests.

## Tutorials and accessibility (M8-M9)

- **Tutorials (M8)** — `TutorialCatalog` provides a lesson per technique, and
  `TutorialSession` owns the example board, step display/application, restart, and
  completion state. `TutorialProgress` is stored with the local player data.
- **Board accessibility (M9)** — the custom-drawn board is keyboard-focusable and
  exposes a read-only UI Automation value for the selected cell. Screen readers can
  hear its row, column, clue/player value, pencil marks, and conflicts as selection
  or board state changes. Board navigation uses the existing arrow and digit keys.
  Interactive controls have visible keyboard-focus cues and color swatches have
  accessible names.
- **Windows distribution (M9)** — `tools/build-installer.ps1` publishes a
  self-contained `win-x64` WPF app and invokes the Inno Setup 6 script in
  `installer/Sudoku.iss`. The installer is per-user, creates Start Menu and optional
  desktop shortcuts, and leaves local player data untouched on uninstall.

## Environment notes

- The repo lives on the WSL filesystem (`\\wsl.localhost\Ubuntu\home\david\repos\sudoku`).
  It builds fine from Windows. `Sudoku.App` must be built on Windows; Core and its
  tests can also be built inside WSL once a .NET SDK is installed there.
- The .NET 10 SDK is installed per-user at `C:\Users\Owner\.dotnet` (the machine-wide
  `dotnet` on PATH is an old 6.0 host without an SDK). Use
  `C:\Users\Owner\.dotnet\dotnet.exe` until a system-wide SDK is installed.
