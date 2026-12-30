# Technique catalogue

The catalogue is also the difficulty ladder: `LogicalSolver` always applies the
lowest-ranked technique that applies, and a puzzle's difficulty is determined by
the hardest technique it requires. `Rank` is authoritative for ordering; ranks are
unique and spaced for later insertion. `Tier` groups techniques by family.

## Implemented

| Rank | Technique | Tier | Id | Since |
|---:|---|---|---|---|
| 100 | Naked Single | Singles | `naked-single` | M1 |
| 200 | Hidden Single | Singles | `hidden-single` | M1 |
| 300 | Locked Candidate | Intersections | `locked-candidates` | M2 |
| 400 | Naked Pair | Subsets | `naked-pair` | M2 |
| 450 | Hidden Pair | Subsets | `hidden-pair` | M2 |
| 500 | Naked Triple | Subsets | `naked-triple` | M2 |
| 550 | Hidden Triple | Subsets | `hidden-triple` | M2 |
| 600 | Naked Quad | Subsets | `naked-quad` | M2 |
| 650 | Hidden Quad | Subsets | `hidden-quad` | M2 |

## Planned

Order and ranks are provisional until calibrated against real puzzles (M6).
Names in parentheses are the equivalents in the Enjoy Sudoku manual.

| Technique | Tier | Target |
|---|---|---|
| X-Wing, Swordfish, Jellyfish | Fish | M6 |
| Finned Fish, Sashimi Fish | Fish | M6 |
| XY-Wing, XYZ-Wing | Wings | M6 |
| Simple Colors, X-Chain, Fishy Cycle | Coloring / Chains | M6 |
| Unique Rectangle types 1, 2, 3 (pair/triple/quad), 4 | Uniqueness | M6 |
| BUG / BUG+1 (BUG) | Uniqueness | M6 |
| Alternating Inference Chains, forcing chains/nets, ALS | Chains / Forcing | M6+ |

Uniqueness-based techniques assume the puzzle has exactly one solution, which our
generator guarantees.

## Adding a technique

Create `src/Sudoku.Core/Techniques/Steps/<Name>.cs` implementing `ITechnique`:

1. `Id` (kebab-case, stable), `Name`, `Tier`, `Rank` (choose a free slot in the
   table above — never reuse a rank).
2. `Find(board)` scans deterministically, returns `null` or a `TechniqueResult`
   **without mutating the board**.
3. Fill `Summary` and `Explanation` as user-facing text:
   - `Summary` names the technique and conclusion: `Hidden single: 7 in row 3 can only go in r3c5`.
   - `Explanation` walks through the reasoning in plain English, using cell names
     like `r3c5` and house names like `row 3`, `column 5`, `box 7`.
4. Fill `Placements`/`Eliminations` and both highlight sets:
   - `Highlight*` = evidence used in the argument.
   - `Focus*` = the conclusion (placement or eliminated candidate).
5. Register the instance in `TechniqueCatalog.Default` (in rank order is not
   required — the catalogue sorts — but keep it readable).
6. Add tests: at least one positive case (crafted or curated board where the
   technique is the simplest available step), one negative case, the result's
   placements/eliminations, highlights, and that `ApplyTo` changes the board.
7. Document a short idea/algorithm note for the technique below this line and add
   it to the table above.

## Implementation notes

- **Naked Single** — scans cells in index order; a cell with exactly one remaining
  candidate is placed. Evidence: the cell plus every filled peer (they removed the
  other eight digits).
- **Hidden Single** — scans houses (rows, columns, boxes) then digits 1–9; if a
  digit has exactly one candidate cell in a house, it is placed there. Evidence:
  the house cells holding that digit's candidates.
- **Locked Candidate** (`locked-candidates`; pointing and claiming share one rank) —
  pointing: in a box, a digit's candidates (two or more) all lie in one row or
  column, so the digit is eliminated from the rest of that line. Claiming: in a
  row or column, a digit's candidates all lie in one box, so it is eliminated from
  the rest of that box. Boxes are scanned first (pointing), then lines (claiming);
  digits are tried 1–9. A digit confined to a single cell is a hidden single and
  is ignored here.
- **Naked subsets (pair, triple, quad)** — in each house, choose k empty cells with
  2..k candidates whose combined candidates number exactly k; those k digits are
  eliminated from every other cell in the house. Implemented once in
  `NakedSubsetTechnique`; the per-size classes only set rank, name and size.
  Subsets with nothing left to eliminate are skipped.
- **Hidden subsets (pair, triple, quad)** — in each house, choose k digits that each
  appear as candidates in 2..k cells and whose candidate cells together number
  exactly k; every other candidate in those k cells is eliminated. Digits confined
  to a single cell (hidden singles) are excluded. Implemented once in
  `HiddenSubsetTechnique`.
