# Product vision

A Windows 11 desktop Sudoku app in the class of the much-missed iPhone app
**Enjoy Sudoku** by Jason T. Linhart (sold as *:) Sudoku +*, *:) Sudoku*, and
*Sudoku Joy*), which is no longer available on the App Store.

Reference material:

- Web version: <http://www.enjoysudoku.com/webplay/>
- Manual (technique catalogue): <http://www.enjoysudoku.com/manual.html>

## What makes the reference app special

- Daily puzzles at every difficulty level, with a genuinely deep ladder of levels.
- A hint system that suggests the **next step at any point**, always using the
  simplest available technique, with an explanation and highlights.
- Coloring tools for working out inference chains by hand.
- Tutorials / lessons that teach each technique on real positions.
- The fundamentals done well: pencil marks, undo, error checking, timing, saved games.

## Core capabilities (ours)

1. **Generate puzzles at any difficulty level** — rated by the techniques required,
   not by clue count.
2. **Suggest the next step at any point up to completion**, simplest technique first,
   with a plain-English explanation and the involved cells/candidates identified.
3. **Manual puzzle entry** to start from any puzzle.
4. **Detect invalid solutions at any point on demand** — report duplicate digits
   in a row, column, or box, naming the conflicting cells.
5. **Per-cell background colors** and **candidate-level coloring** (a palette for the
   user's own scratch work, e.g. inference chains).
6. **Daily puzzles and an archive** — deterministic per date and level, generated
   locally, so everyone gets the same puzzle without a server.
7. **Tutorials / learning mode** — interactive walkthroughs of each technique.

## Decisions and assumptions

- **Target:** Windows 11 desktop app, built with C# / .NET 10 / WPF.
- **Coloring:** square backgrounds are the explicit requirement; candidate-level
  coloring will be supported as well because chain reasoning works on candidates.
- **Daily puzzles:** local-only. Same puzzle for everyone by date (date-derived
  seed), offline generation, no accounts or leaderboards unless requested later.
- **Uniqueness:** every generated puzzle has exactly one solution. Techniques that
  rely on uniqueness (Unique Rectangle, BUG) are valid in that setting.
- **Logic engine first:** the technique catalogue and difficulty rating are the
  heart of the app and are built and tested before the UI is polished.

## Non-goals (for now)

- Online accounts, leaderboards, cloud sync, mobile or web ports.
- Ads, monetization, or social features.

## Roadmap

| Milestone | Content |
|---|---|
| **M1** *(done)* | Logic core walking skeleton: board model, parsing, consistency checker, exact solver, technique framework, naked/hidden singles, logical solver, tests |
| **M2** *(done)* | Seeded generator (uniqueness-preserving) + difficulty rating + intersections and subsets |
| **M3** *(done)* | WPF shell: custom-drawn board, manual entry, pencil marks, validation on demand, undo/redo |
| **M4** *(done)* | Hint UI: simplest-first next step, explanations, highlights, apply step, reveal solution |
| **M5** *(done)* | Coloring tools (cell + candidate palette, solid and alternating pairs) integrated with hint highlights |
| **M6** *(done)* | Full technique catalogue through fish, wings, chains, forcing nets; 9-level calibration |
| **M7** *(done)* | Daily puzzles, archive, saved games, statistics/streaks |
| **M8** *(done)* | Tutorials / learning mode for every implemented technique |
| **M9** *(in progress)* | Accessibility and polish; self-contained Windows publish and Inno Setup installer |

## Original brief (verbatim requirements)

1. Be able to generate Sudoku puzzles of any difficulty level.
2. Suggest solutions and solving techniques at any point up to completion, with the
   simplest available suggested first.
3. Allow the user to manually enter puzzles to start with.
4. Be able to detect an invalid solution at any point when prompted to do so.
5. The ability to apply different background colors to individual squares to enable
   solutions like inference chains.
