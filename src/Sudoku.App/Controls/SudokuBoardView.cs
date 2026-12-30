using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Sudoku.App.ViewModels;
using Sudoku.Core.Model;
using Sudoku.Core.Play;

namespace Sudoku.App.Controls;

/// <summary>
/// Custom-drawn 9x9 grid: clues, player entries, pencil marks, selection, peer shading,
/// and conflict highlighting. Mouse clicks select a cell; keyboard input is handled by the window.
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

    private static readonly Pen ThinGridPen = FrozenPen(ThinGridBrush, 1);
    private static readonly Pen ThickGridPen = FrozenPen(ThickGridBrush, 3);
    private static readonly Pen SelectionPen = FrozenPen(SelectionBrush, 2.5);
    private static readonly Pen ConflictOutlinePen = FrozenPen(ConflictOutlineBrush, 2);
    private static readonly Typeface GivenTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    private static readonly Typeface EntryTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
    private static readonly Typeface PencilTypeface = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(MainViewModel),
        typeof(SudokuBoardView),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, OnViewModelChanged));

    private MainViewModel? _subscribed;

    public SudokuBoardView()
    {
        Focusable = false;
        SnapsToDevicePixels = true;
        UseLayoutRounding = true;
    }

    public MainViewModel? ViewModel
    {
        get => (MainViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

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
        int selectedValue = session.ValueAt(selected);
        IReadOnlyList<int> peers = Peers.Of(selected);
        IReadOnlySet<int> conflicts = session.ConflictCells;

        for (int cell = 0; cell < Board.CellCount; cell++)
        {
            Brush fill = BoardBackground;
            if (peers.Contains(cell))
            {
                fill = PeerBackground;
            }

            if (selectedValue != 0 && cell != selected && session.ValueAt(cell) == selectedValue)
            {
                fill = SameDigitBackground;
            }

            if (cell == selected)
            {
                fill = SelectedBackground;
            }

            if (conflicts.Contains(cell))
            {
                fill = ConflictBackground;
            }

            drawingContext.DrawRectangle(fill, null, metrics.CellRect(cell));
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
            if (marks.IsEmpty)
            {
                continue;
            }

            double miniSize = area.Width / 3.0;
            foreach (int digit in marks.Digits)
            {
                int miniCol = (digit - 1) % 3;
                int miniRow = (digit - 1) / 3;
                Rect miniArea = new(area.X + (miniCol * miniSize), area.Y + (miniRow * miniSize), miniSize, miniSize);
                DrawCentered(drawingContext, digit.ToString(CultureInfo.InvariantCulture), PencilTypeface, pencilFontSize, PencilForeground, pixelsPerDip, miniArea);
            }
        }

        foreach (int cell in conflicts)
        {
            Rect area = metrics.CellRect(cell);
            Rect outline = new(area.X + 2.5, area.Y + 2.5, area.Width - 5, area.Height - 5);
            drawingContext.DrawRoundedRectangle(null, ConflictOutlinePen, outline, 3, 3);
        }

        Rect selectedArea = metrics.CellRect(selected);
        Rect selectedOutline = new(selectedArea.X + 1.5, selectedArea.Y + 1.5, selectedArea.Width - 3, selectedArea.Height - 3);
        drawingContext.DrawRoundedRectangle(null, SelectionPen, selectedOutline, 3, 3);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);

        if (ViewModel is not { } viewModel || !TryGetCell(e.GetPosition(this), out int cell))
        {
            return;
        }

        viewModel.SelectCell(cell);
        e.Handled = true;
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

    private void OnBoardChanged(object? sender, EventArgs e) => InvalidateVisual();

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
