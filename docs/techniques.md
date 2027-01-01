# Technique catalogue

The catalogue is also the difficulty ladder: `LogicalSolver` always applies the
lowest-ranked technique that applies, and a puzzle's rating is determined by the
hardest technique it requires. Generated Extreme and Nightmare puzzles also have
additional minimum-complexity requirements. `Rank` is authoritative for ordering;
ranks are unique and spaced for future insertion. `Tier` groups techniques by family
and maps directly to one of the nine difficulty levels.

## Nine-level difficulty ladder

| Level | `Difficulty` | UI name | Techniques that define the band |
|---:|---|---|---|
| 0 | `SinglesOnly` | Beginner | Naked Single, Hidden Single |
| 1 | `LockedCandidates` | Easy | Locked Candidate |
| 2 | `Subsets` | Medium | Naked/Hidden Pair, Triple, Quad |
| 3 | `Uniqueness` | Tricky | Unique Rectangle Types 1–4, BUG+1 |
| 4 | `Fish` | Hard | X-Wing, Swordfish, Jellyfish, Finned Fish, Sashimi Fish |
| 5 | `Wings` | Expert | XY-Wing, XYZ-Wing |
| 6 | `Coloring` | Master | Simple Colors, Fishy Cycle |
| 7 | `Chains` | Extreme | At least two chain deductions, one spanning six or more cells |
| 8 | `Forcing` | Nightmare | At least three chain/forcing deductions across at least two techniques, including both families |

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
| 700 | Unique Rectangle Type 1 | Uniqueness | `unique-rectangle-type-1` | M6 |
| 710 | Unique Rectangle Type 2 | Uniqueness | `unique-rectangle-type-2` | M6 |
| 720 | Unique Rectangle Type 3 | Uniqueness | `unique-rectangle-type-3` | M6 |
| 730 | Unique Rectangle Type 4 | Uniqueness | `unique-rectangle-type-4` | M6 |
| 740 | BUG+1 | Uniqueness | `bug-plus-one` | M6 |
| 800 | X-Wing | Fish | `x-wing` | M6 |
| 820 | Swordfish | Fish | `swordfish` | M6 |
| 840 | Jellyfish | Fish | `jellyfish` | M6 |
| 860 | Finned Fish | Fish | `finned-fish` | M6 |
| 880 | Sashimi Fish | Fish | `sashimi-fish` | M6 |
| 900 | XY-Wing | Wings | `xy-wing` | M6 |
| 920 | XYZ-Wing | Wings | `xyz-wing` | M6 |
| 1000 | Simple Colors | Coloring | `simple-colors` | M6 |
| 1050 | Fishy Cycle | Coloring | `fishy-cycle` | M6 |
| 1100 | X-Chain | Chains | `x-chain` | M6 |
| 1150 | XY-Chain | Chains | `xy-chain` | M6 |
| 1200 | Alternating Inference Chain | Chains | `alternating-inference-chain` | M6 |
| 1300 | Forcing Chain | Forcing | `forcing-chain` | M6 |
| 1400 | Forcing Net | Forcing | `forcing-net` | M6 |

Uniqueness-based techniques assume the puzzle has exactly one solution, which our
generator guarantees (and the exact solver checks before accepting a puzzle).

## Planned

The M6 advanced catalogue is complete. Remaining future additions can use the free
rank slots between and after the existing families:

| Technique | Tier | Target |
|---|---|---|
| ALS (Almost Locked Sets) and ALS-based chains/nets | Chains / Forcing | M6+ |
| Additional fish/wing/uniqueness variants as needed | Fish / Wings / Uniqueness | M6+ |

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
- **Unique Rectangles (Types 1–4)** — shared geometry in
  `UniqueRectangleSupport`: two rows and two columns spanning exactly two boxes.
  Type 1 removes the floor pair from a guardian corner with extras. Type 2 removes
  the shared roof extra from common peers of two roofs. Type 3 treats the roof
  extras as a virtual cell and combines it with helper cells in a common house to
  form a naked pair/triple/quad. Type 4 removes the non-confined pair digit from
  the roofs when the other pair digit is confined to them in a common house.
- **BUG+1** — expects every unsolved cell to be bivalue except one trivalue cell,
  and every unsolved digit to appear twice per house (three times for the forced
  digit in the trivalue cell's houses). The forced digit is placed in the trivalue
  cell.
- **Basic fish (X-Wing, Swordfish, Jellyfish)** — shared in `BasicFishTechnique`.
  For one digit, choose N rows (or N columns) whose candidates each sit in 2..N
  lines; when their combined cover lines number N, eliminate the digit from the
  cover lines outside the base lines. N is 2, 3, or 4 respectively.
- **Finned and Sashimi fish** — shared in `FinnedFishTechnique`, sizes 2–4. A base
  set of N rows/columns has N core cover lines plus one or more fin candidates,
  all fins lying in one box. Full-core patterns are Finned Fish; patterns with at
  least one missing corner are Sashimi Fish. Eliminations are cover-line cells in
  the fin box outside the base lines.
- **XY-Wing** — a bivalue pivot `{X,Y}` and two bivalue wings `{X,Z}`, `{Y,Z}` that
  both see the pivot; at least one wing is `Z`, so `Z` is eliminated from cells
  seeing both wings.
- **XYZ-Wing** — a trivalue pivot `{X,Y,Z}` and two bivalue wings `{X,Z}`, `{Y,Z}`
  that both see the pivot; at least one of the three cells is `Z`, so `Z` is
  eliminated from cells seeing all three.
- **Simple Colors** — for one digit, conjugate pairs (two candidates in a house)
  form alternating-color components. A color appearing twice in a house is false
  (color wrap, removing all candidates of that color); an outside candidate that
  sees both colors is eliminated (color trap).
- **Fishy Cycle** — searches closed alternating strong/weak single-digit loops
  (X-Cycles). A same-parity clash removes that parity; an outside candidate seeing
  both parities is eliminated. Search is bounded and deterministic.
- **X-Chain** — a single-digit alternating chain starting and ending with strong
  links; at least one endpoint is true, so the digit is eliminated from cells
  seeing both endpoints.
- **XY-Chain** — a chain of bivalue cells where consecutive cells see each other
  and share a candidate, starting and ending on the same digit `X`; at least one
  endpoint is `X`, so `X` is eliminated from cells seeing both endpoints.
- **Alternating Inference Chain (AIC)** — candidate nodes linked by strong links
  (bivalue cells and conjugate pairs) and weak links (same cell or same digit in
  peer cells). Chains start and end with strong links; any candidate weakly linked
  to both endpoints is eliminated.
- **Forcing Chain** — assumes a candidate, propagates naked/hidden singles, and
  eliminates the candidate if propagation reaches a contradiction.
- **Forcing Net** — assumes a candidate, propagates singles, then branches on the
  most constrained cell up to a bounded depth; eliminates the candidate when every
  branch contradicts.
