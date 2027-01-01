# Project Milestones

## Completed
- **M1**: Logic core walking skeleton (board model, parsing, consistency checker, exact solver, technique framework, naked/hidden singles, logical solver, tests).
- **M2**: Seeded generator (uniqueness-preserving) + difficulty rating + intersections and subsets.
- **M3**: WPF shell (custom-drawn board, manual entry, pencil marks, validation on demand, undo/redo).
- **M4**: Hint UI (simplest-first next step, explanations, highlights, apply step, reveal solution).
- **M5**: Coloring tools (palette of solid and alternating color pairs for cells and candidates, undoable scratch colors, coexistence with hint/conflict highlights).
- **M6**: Full technique catalogue and calibration (Unique Rectangles, BUG+1, X-Wing/Swordfish/Jellyfish, finned/sashimi fish, XY/XYZ-Wings, Simple Colors, Fishy Cycle, X-Chain, XY-Chain, AIC, Forcing Chain, Forcing Net; calibrated nine-level difficulty ladder through Forcing; generator and UI updated to all nine levels).
- **M7**: Daily puzzles and local persistence (offline deterministic daily puzzles at all nine levels with a 14-day archive, saved games preserving grid/marks/eliminations/coloring, per-level statistics, current/longest daily streaks, and an atomic local JSON player store; WPF panels for daily/archive, saved games, and statistics).
- **M8**: Tutorials / Learning Mode (lessons for every technique, interactive step/restart controls, and locally persisted completion progress).

## Remaining
- **M9: Polish & Distribution**
    - In progress: keyboard focus and screen-reader support for the custom board, accessible names for color controls, and an Inno Setup installer build path.
    - Remaining: verify/produce the installer on Windows with Inno Setup 6, then finish accessibility and release polish.
