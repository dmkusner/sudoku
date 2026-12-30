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

## Planned

Order and ranks are provisional until calibrated against real puzzles (M6).
Names in parentheses are the equivalents in the Enjoy Sudoku manual.

| Technique | Tier | Target |
|---|---|---|
| Locked Candidate — pointing and claiming (Locked Candidate) | Intersections | M2 |
| Naked Pair, Hidden Pair | Subsets | M2 |
| Naked Triple, Hidden Triple, Naked Quad, Hidden Quad | Subsets | M2 |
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
