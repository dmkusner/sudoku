using System.Globalization;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Sudoku.App.ViewModels;
using Sudoku.Core.Model;
using Sudoku.Core.Play;
using Sudoku.Core.Techniques;

namespace Sudoku.App.Controls;

/// <summary>
/// Custom-drawn 9x9 grid: clues, player entries, pencil marks, selection, peer shading,
/// conflict highlighting, and the active hint's evidence/conclusion highlights.
/// Mouse clicks select a cell; keyboard input is handled by the window.
/// </summary>
public sealed class SudokuBoardView : FrameworkElement
{
    private const double OuterMargin = 8;

    private static readonly Brush BoardBackground = FrozenBrush(0xFF, 0xFF, 0xFF);
    private static readonly Brush PeerBackground = FrozenBrush(0xF2, 0xF6, 0xFC);
    private static readonly Brush SameDigitBackground = FrozenBrush(0xDC, 0xEA, 0xFE);
    private static readonly Brush SelectedBackground = FrozenBrush(0xBB, 0xD7, 0xFB);
    private static readonly Brush ConflictBackground = FrozenBrush(0xFE, 0xE2, 0xE2);
    private static readonly Brush GivenForeground = FrozenBrush(0x1E, 0x29, 0x3B);
    private static readonly Brush EntryForeground = FrozenBrush(0x1D, 0x4E, 0xD8);
    private static readonly Brush ConflictForeground = FrozenBrush(0xB9, 0x1C, 0x1C);
    private static readonly Brush PencilForeground = FrozenBrush(0x64, 0x74, 0x8B);
    private static readonly Brush ThinGridBrush = FrozenBrush(0xCB, 0xD5, 0xE1);
    private static readonly Brush ThickGridBrush = FrozenBrush(0x33, 0x41, 0x55);
    private static readonly Brush SelectionBrush = FrozenBrush(0x25, 0x63, 0xEB);
    private static readonly Brush ConflictOutlineBrush = FrozenBrush(0xDC, 0x26, 0x26);

    // Hint highlights: warm amber for the evidence, green for the conclusion.
    private static readonly Brush HintEvidenceBackground = FrozenBrush(0xFE, 0xF3, 0xC7);
    private static readonly Brush HintPlacementBackground = FrozenBrush(0xD1, 0xFA, 0xE5);
    private static readonly Brush HintEliminationBackground = FrozenBrush(0xEC, 0xFD, 0xF5);
    private static readonly Brush HintEvidenceChip = FrozenBrush(0xFD, 0xE6, 0x8A);
    private static readonly Brush HintEvidenceText = FrozenBrush(0x92, 0x40, 0x0E);
    private static readonly Brush HintFocusChip = FrozenBrush(0xA7, 0xF3, 0xD0);
    private static readonly Brush HintFocusText = FrozenBrush(0x06, 0x5F, 0x46);
    private static readonly Brush HintStrikeBrush = FrozenBrush(0x04, 0x78, 0x57);
    private static readonly Brush HintFocusOutlineBrush = FrozenBrush(0x05, 0x96, 0x69);

    private static readonly Pen ThinGridPen = FrozenPen(ThinGridBrush, 1);
    private static readonly Pen ThickGridPen = FrozenPen(ThickGridBrush, 3);
    private static readonly Pen SelectionPen = FrozenPen(SelectionBrush, 2.5);
    private static readonly Pen FocusedSelectionPen = CreateFocusedSelectionPen();
    private static readonly Pen ConflictOutlinePen = FrozenPen(ConflictOutlineBrush, 2);
    private static readonly Pen HintFocusOutlinePen = FrozenPen(HintFocusOutlineBrush, 2);
    private static readonly Pen HintStrikePen = FrozenPen(HintStrikeBrush, 1.8);

    // Translucent hint tints let the player's scratch color remain visible underneath.
    private static readonly Brush HintEvidenceOverlay = BrushFromUint(0x80FEF3C7);
    private static readonly Brush HintFocusOverlay = BrushFromUint(0x80D1FAE5);
    private static readonly Pen HintEvidenceOutlinePen = FrozenPen(FrozenBrush(0xD9, 0x77, 0x06), 1.5);

    /// <summary>Converts a uint ARGB value to a frozen SolidColorBrush.</summary>
    private static Brush BrushFromUint(uint argb)
    {
        byte a = (byte)(argb >> 24);
        byte r = (byte)((argb >> 16) & 0xFF);
        byte g = (byte)((argb >> 8) & 0xFF);
        byte b = (byte)(argb & 0xFF);
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }

    private static readonly Brush[] ColoringBrushes = BuildColoringBrushes();

    private static Brush[] BuildColoringBrushes()
    {
        var brushes = new Brush[ColoringPalette.ColorCount];
        for (int i = 0; i < brushes.Length; i++)
        {
            brushes[i] = BrushFromUint(ColoringPalette.ArgbAt(i));
        }

        return brushes;
    }

    private static readonly Pen[] HintCandidateGroupPens =
        [.. ColoringBrushes.Select(brush => FrozenPen(brush, 1.5))];

    private static readonly Typeface GivenTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Typeface EntryTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface PencilTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface PencilHighlightTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(MainViewModel),
        typeof(SudokuBoardView),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnViewModelChanged));

    private MainViewModel? _subscribed;

    public SudokuBoardView()
    {
        Focusable = true;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
        AutomationProperties.SetName(this, "Sudoku board");
        AutomationProperties.SetHelpText(this, "Use arrow keys to move between cells. Press 1 through 9 to enter a digit, P to toggle pencil marks, Delete to erase, and H for a hint. When coloring is active, right-click a cell or candidate to remove its color; with coloring off, right-click the selected cell to deselect it.");
        AutomationProperties.SetLiveSetting(this, AutomationLiveSetting.Polite);
    }

    public MainViewModel? ViewModel
    {
        get => (MainViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new SudokuBoardViewAutomationPeer(this);

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);

        if (ViewModel is not { } viewModel)
        {
            return;
        }

        GameSession session = viewModel.Session;
        BoardMetrics metrics = GetMetrics();
        if (!metrics.IsUsable)
        {
            return;
        }

        int selected = session.SelectedCell;
        bool hasSelection = viewModel.HasCellSelection;
        int selectedValue = hasSelection ? session.ValueAt(selected) : 0;
        IReadOnlyList<int> peers = hasSelection ? Peers.Of(selected) : Array.Empty<int>();
        IReadOnlySet<int> conflicts = session.ConflictCells;
        TechniqueResult? hint = session.CurrentHint?.Step;
        var hintLayer = new HintLayer(hint);

        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Brush fill = BoardBackground;
            if (peers.Contains(cell))
            {
                fill = PeerBackground;
            }

            if (hasSelection && selectedValue != 0 &&
                cell != selected &&
                (session.ValueAt(cell) == selectedValue ||
                 (session.ValueAt(cell) == 0 && session.MarksAt(cell).Contains(selectedValue))))
            {
                fill = SameDigitBackground;
            }

            if (hasSelection && cell == selected)
            {
                fill = SelectedBackground;
            }

            int? userColor = session.CellColorAt(cell);
            if (userColor is int colorIndex)
            {
                // Player scratch coloring wins over selection/peer/hint backgrounds; hint
                // evidence and conflict outlines are still layered on top below.
                fill = ColoringBrushes[colorIndex];
            }
            else
            {
                if (hintLayer.IsActive)
                {
                    if (hintLayer.EvidenceCells[cell])
                    {
                        fill = HintEvidenceBackground;
                    }

                    if (hintLayer.FocusCells[cell])
                    {
                        fill = hintLayer.HasPlacements ? HintPlacementBackground : HintEliminationBackground;
                    }
                }

                if (conflicts.Contains(cell))
                {
                    fill = ConflictBackground;
                }
            }

            drawingContext.DrawRectangle(fill, null, metrics.CellRect(cell));

            if (userColor.HasValue && hintLayer.IsActive)
            {
                Rect cellRect = metrics.CellRect(cell);
                if (hintLayer.FocusCells[cell])
                {
                    drawingContext.DrawRoundedRectangle(
                        HintFocusOverlay,
                        HintFocusOutlinePen,
                        Inset(cellRect, 2),
                        3,
                        3);
                }
                else if (hintLayer.EvidenceCells[cell])
                {
                    drawingContext.DrawRoundedRectangle(
                        HintEvidenceOverlay,
                        HintEvidenceOutlinePen,
                        Inset(cellRect, 2),
                        3,
                        3);
                }
            }
        }

        for (int line = 0; line <= Board.Size; line++)
        {
            Pen pen = line % 3 == 0 ? ThickGridPen : ThinGridPen;
            double offset = Math.Floor((line * metrics.CellSize) + 0.5) + 0.5;
            double x = metrics.OriginX + offset;
            double y = metrics.OriginY + offset;
            drawingContext.DrawLine(pen, new Point(x, metrics.OriginY), new Point(x, metrics.Top + metrics.BoardSize));
            drawingContext.DrawLine(pen, new Point(metrics.OriginX, y), new Point(metrics.Left + metrics.BoardSize, y));
        }

        double pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        double valueFontSize = Math.Max(10, metrics.CellSize * 0.54);
        double pencilFontSize = Math.Max(7, metrics.CellSize * 0.23);
        double chipInset = Math.Max(1, metrics.CellSize * 0.025);
        double chipRadius = Math.Max(2, metrics.CellSize * 0.06);

        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Rect area = metrics.CellRect(cell);
            int value = session.ValueAt(cell);
            if (value != 0)
            {
                bool isConflict = conflicts.Contains(cell);
                bool isGiven = session.IsGiven(cell);
                Brush brush = isConflict ? ConflictForeground : isGiven ? GivenForeground : EntryForeground;
                Typeface typeface = isGiven ? GivenTypeface : EntryTypeface;
                DrawCentered(drawingContext, value.ToString(CultureInfo.InvariantCulture), typeface, valueFontSize, brush, pixelsPerDip, area);
                continue;
            }

            CandidateSet marks = session.MarksAt(cell);
            ushort evidenceMask = hintLayer.EvidenceCandidates[cell];
            ushort focusMask = hintLayer.FocusCandidates[cell];
            ushort coloredMask = 0;
            for (int digit = 1; digit <= 9; digit++)
            {
                if (session.CandidateColorAt(cell, digit).HasValue)
                {
                    coloredMask |= (ushort)(1 << (digit - 1));
                }
            }

            ushort visible = (ushort)(marks.Mask | evidenceMask | focusMask | coloredMask);
            if (visible == 0)
            {
                continue;
            }

            double miniSize = area.Width / 3.0;
            for (int digit = 1; digit <= 9; digit++)
            {
                ushort bit = (ushort)(1 << (digit - 1));
                if ((visible & bit) == 0)
                {
                    continue;
                }

                int miniCol = (digit - 1) % 3;
                int miniRow = (digit - 1) / 3;
                Rect miniArea = new(area.X + (miniCol * miniSize), area.Y + (miniRow * miniSize), miniSize, miniSize);
                Rect chipRect = Inset(miniArea, chipInset);
                string text = digit.ToString(CultureInfo.InvariantCulture);
                int? candidateColor = session.CandidateColorAt(cell, digit);
                Brush? coloredChip = candidateColor is int ci ? ColoringBrushes[ci] : null;
                int highlightGroup = hintLayer.CandidateGroupIndices[(cell * 9) + digit - 1];
                Brush? groupChip = highlightGroup >= 0
                    ? ColoringBrushes[highlightGroup % ColoringBrushes.Length]
                    : null;
                bool isFocus = (focusMask & bit) != 0;
                bool isEvidence = (evidenceMask & bit) != 0;

                if (isFocus)
                {
                    drawingContext.DrawRoundedRectangle(coloredChip ?? groupChip ?? HintFocusChip, null, chipRect, chipRadius, chipRadius);
                    if (coloredChip is not null)
                    {
                        drawingContext.DrawRoundedRectangle(null, HintFocusOutlinePen, chipRect, chipRadius, chipRadius);
                    }

                    DrawCandidateGroupOutline();
                    DrawCentered(drawingContext, text, PencilHighlightTypeface, pencilFontSize, HintFocusText, pixelsPerDip, miniArea);
                    if ((hintLayer.StruckCandidates[cell] & bit) != 0)
                    {
                        double y = Math.Round(miniArea.Y + (miniArea.Height / 2)) + 0.5;
                        drawingContext.DrawLine(
                            HintStrikePen,
                            new Point(miniArea.X + (miniSize * 0.18), y),
                            new Point(miniArea.Right - (miniSize * 0.18), y));
                    }
                }
                else if (isEvidence)
                {
                    drawingContext.DrawRoundedRectangle(coloredChip ?? groupChip ?? HintEvidenceChip, null, chipRect, chipRadius, chipRadius);
                    if (coloredChip is not null)
                    {
                        drawingContext.DrawRoundedRectangle(null, HintEvidenceOutlinePen, chipRect, chipRadius, chipRadius);
                    }

                    DrawCandidateGroupOutline();
                    DrawCentered(drawingContext, text, PencilHighlightTypeface, pencilFontSize, HintEvidenceText, pixelsPerDip, miniArea);
                }
                else if (coloredChip is not null || groupChip is not null)
                {
                    drawingContext.DrawRoundedRectangle(coloredChip ?? groupChip, null, chipRect, chipRadius, chipRadius);
                    DrawCandidateGroupOutline();
                    DrawCentered(drawingContext, text, PencilHighlightTypeface, pencilFontSize, GivenForeground, pixelsPerDip, miniArea);
                }
                else
                {
                    DrawCentered(drawingContext, text, PencilTypeface, pencilFontSize, PencilForeground, pixelsPerDip, miniArea);
                }

                void DrawCandidateGroupOutline()
                {
                    if (coloredChip is not null && groupChip is not null)
                    {
                        drawingContext.DrawRoundedRectangle(
                            null,
                            HintCandidateGroupPens[highlightGroup % HintCandidateGroupPens.Length],
                            chipRect,
                            chipRadius,
                            chipRadius);
                    }
                }
            }
        }

        foreach (int cell in conflicts)
        {
            Rect area = metrics.CellRect(cell);
            Rect outline = new(area.X + 2.5, area.Y + 2.5, area.Width - 5, area.Height - 5);
            drawingContext.DrawRoundedRectangle(null, ConflictOutlinePen, outline, 3, 3);
        }

        if (hintLayer.HasPlacements && hint is not null)
        {
            foreach (int cell in hint.FocusCells)
            {
                Rect area = metrics.CellRect(cell);
                Rect outline = new(area.X + 2, area.Y + 2, area.Width - 4, area.Height - 4);
                drawingContext.DrawRoundedRectangle(null, HintFocusOutlinePen, outline, 3, 3);
            }
        }

        if (hasSelection)
        {
            Rect selectedArea = metrics.CellRect(selected);
            Rect selectedOutline = new(selectedArea.X + 1.5, selectedArea.Y + 1.5, selectedArea.Width - 3, selectedArea.Height - 3);
            drawingContext.DrawRoundedRectangle(
                null,
                IsKeyboardFocused ? FocusedSelectionPen : SelectionPen,
                selectedOutline,
                3,
                3);
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        Point point = e.GetPosition(this);
        if (ViewModel is not { } viewModel || !TryGetCell(point, out int cell))
        {
            return;
        }

        Focus();
        Keyboard.Focus(this);
        viewModel.SelectCell(cell);
        if (viewModel.IsCellColoringActive)
        {
            viewModel.PaintCell(cell);
        }
        else if (viewModel.IsCandidateColoringActive
            && viewModel.Session.IsEmpty(cell)
            && TryGetCandidate(point, cell, out int digit))
        {
            viewModel.PaintCandidate(cell, digit);
        }

        e.Handled = true;
    }

    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonDown(e);

        Point point = e.GetPosition(this);
        if (ViewModel is not { } viewModel || !TryGetCell(point, out int cell))
        {
            return;
        }

        if (viewModel.IsCellColoringActive)
        {
            viewModel.ClearCellColor(cell);
            e.Handled = true;
        }
        else if (viewModel.IsCandidateColoringActive
            && viewModel.Session.IsEmpty(cell)
            && TryGetCandidate(point, cell, out int digit))
        {
            viewModel.ClearCandidateColor(cell, digit);
            e.Handled = true;
        }
        else if (!viewModel.IsColoringActive
            && viewModel.HasCellSelection
            && viewModel.Session.SelectedCell == cell)
        {
            viewModel.DeselectCell(cell);
            e.Handled = true;
        }
    }

    private static void DrawCentered(
        DrawingContext drawingContext,
        string text,
        Typeface typeface,
        double fontSize,
        Brush brush,
        double pixelsPerDip,
        Rect area)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.InvariantCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize,
            brush,
            pixelsPerDip);
        double x = area.X + ((area.Width - formatted.Width) / 2);
        // Digits have no descenders, so centre the cap height rather than the full line box.
        double y = area.Y + (area.Height / 2) + (fontSize * 0.35) - formatted.Baseline;
        drawingContext.DrawText(formatted, new Point(x, y));
    }

    private static Rect Inset(Rect rect, double amount) => new(
        rect.X + amount,
        rect.Y + amount,
        Math.Max(0, rect.Width - (2 * amount)),
        Math.Max(0, rect.Height - (2 * amount)));

    private static void OnViewModelChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var view = (SudokuBoardView)d;
        if (view._subscribed is not null)
        {
            view._subscribed.BoardChanged -= view.OnBoardChanged;
        }

        view._subscribed = e.NewValue as MainViewModel;
        if (view._subscribed is not null)
        {
            view._subscribed.BoardChanged += view.OnBoardChanged;
        }

        view.InvalidateVisual();
    }

    internal string AccessibleSelectionValue
    {
        get
        {
            if (ViewModel is not { } viewModel)
            {
                return "No puzzle is loaded.";
            }

            GameSession session = viewModel.Session;
            if (!viewModel.HasCellSelection)
            {
                return "No cell selected.";
            }

            int cell = session.SelectedCell;
            int row = Board.RowOf(cell) + 1;
            int column = Board.ColOf(cell) + 1;
            int value = session.ValueAt(cell);
            string cellValue = value == 0
                ? "empty"
                : $"{(session.IsGiven(cell) ? "clue" : "entry")} {value}";
            string marks = string.Join(", ",
                Enumerable.Range(1, Board.Size).Where(digit => session.MarksAt(cell).Contains(digit)));
            string pencilMarks = marks.Length == 0 ? string.Empty : $" Pencil marks: {marks}.";
            string conflict = session.ConflictCells.Contains(cell) ? " Conflict detected." : string.Empty;
            return $"Row {row}, column {column}, {cellValue}.{pencilMarks}{conflict}";
        }
    }

    private void OnBoardChanged(object? sender, EventArgs e)
    {
        InvalidateVisual();
        if (UIElementAutomationPeer.FromElement(this) is SudokuBoardViewAutomationPeer peer)
        {
            peer.NotifyBoardChanged();
        }
    }

    private bool TryGetCandidate(Point point, int cell, out int digit)
    {
        digit = 0;
        BoardMetrics metrics = GetMetrics();
        if (!metrics.IsUsable)
        {
            return false;
        }

        Rect area = metrics.CellRect(cell);
        double miniSize = area.Width / 3.0;
        int miniCol = (int)((point.X - area.X) / miniSize);
        int miniRow = (int)((point.Y - area.Y) / miniSize);
        if (miniCol is < 0 or > 2 || miniRow is < 0 or > 2)
        {
            return false;
        }

        digit = (miniRow * 3) + miniCol + 1;
        return true;
    }

    private bool TryGetCell(Point point, out int cell)
    {
        cell = -1;
        BoardMetrics metrics = GetMetrics();
        if (!metrics.IsUsable)
        {
            return false;
        }

        double x = point.X - metrics.OriginX;
        double y = point.Y - metrics.OriginY;
        if (x < 0 || y < 0 || x >= metrics.BoardSize || y >= metrics.BoardSize)
        {
            return false;
        }

        int col = Math.Min(Board.Size - 1, (int)(x / metrics.CellSize));
        int row = Math.Min(Board.Size - 1, (int)(y / metrics.CellSize));
        cell = (row * Board.Size) + col;
        return true;
    }

    private BoardMetrics GetMetrics()
    {
        double side = Math.Min(ActualWidth, ActualHeight) - (2 * OuterMargin);
        if (side <= 0)
        {
            return default;
        }

        double cellSize = Math.Floor(side / Board.Size);
        if (cellSize < 8)
        {
            return default;
        }

        double boardSize = cellSize * Board.Size;
        double originX = Math.Round((ActualWidth - boardSize) / 2);
        double originY = Math.Round((ActualHeight - boardSize) / 2);
        return new BoardMetrics(originX, originY, cellSize);
    }

    private static SolidColorBrush FrozenBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private static Pen FrozenPen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }

    private static Pen CreateFocusedSelectionPen()
    {
        var pen = new Pen(SelectionBrush, 3)
        {
            DashStyle = DashStyles.Dash,
        };
        pen.Freeze();
        return pen;
    }

    /// <summary>The hint's highlight sets, expanded into per-cell flags and candidate masks for fast drawing.</summary>
    private sealed class HintLayer
    {
        public HintLayer(TechniqueResult? hint)
        {
            if (hint is null)
            {
                return;
            }

            IsActive = true;
            HasPlacements = hint.Placements.Count > 0;
            foreach (int cell in hint.HighlightCells)
            {
                EvidenceCells[cell] = true;
            }

            foreach (int cell in hint.FocusCells)
            {
                FocusCells[cell] = true;
            }

            foreach (CandidateRef candidate in hint.HighlightCandidates)
            {
                EvidenceCandidates[candidate.CellIndex] |= CandidateSet.OfDigit(candidate.Digit).Mask;
            }

            foreach (CandidateRef candidate in hint.FocusCandidates)
            {
                FocusCandidates[candidate.CellIndex] |= CandidateSet.OfDigit(candidate.Digit).Mask;
            }

            for (int groupIndex = 0; groupIndex < hint.CandidateHighlightGroups.Count; groupIndex++)
            {
                foreach (CandidateRef candidate in hint.CandidateHighlightGroups[groupIndex].Candidates)
                {
                    EvidenceCandidates[candidate.CellIndex] |= CandidateSet.OfDigit(candidate.Digit).Mask;
                    CandidateGroupIndices[(candidate.CellIndex * 9) + candidate.Digit - 1] = groupIndex;
                }
            }

            foreach (Elimination elimination in hint.Eliminations)
            {
                StruckCandidates[elimination.CellIndex] |= CandidateSet.OfDigit(elimination.Digit).Mask;
            }
        }

        public bool IsActive { get; }

        public bool HasPlacements { get; }

        public bool[] EvidenceCells { get; } = new bool[Board.CellCount];

        public bool[] FocusCells { get; } = new bool[Board.CellCount];

        public ushort[] EvidenceCandidates { get; } = new ushort[Board.CellCount];

        public ushort[] FocusCandidates { get; } = new ushort[Board.CellCount];

        public ushort[] StruckCandidates { get; } = new ushort[Board.CellCount];

        public int[] CandidateGroupIndices { get; } = CreateCandidateGroupIndices();

        private static int[] CreateCandidateGroupIndices()
        {
            var indices = new int[Board.CellCount * 9];
            Array.Fill(indices, -1);
            return indices;
        }
    }

    private readonly record struct BoardMetrics(double OriginX, double OriginY, double CellSize)
    {
        public bool IsUsable => CellSize > 0;

        public double Left => OriginX;

        public double Top => OriginY;

        public double BoardSize => CellSize * Board.Size;

        public Rect CellRect(int cell) => new(
            OriginX + ((cell % Board.Size) * CellSize),
            OriginY + ((cell / Board.Size) * CellSize),
            CellSize,
            CellSize);
    }
}
