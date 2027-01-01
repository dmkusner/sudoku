using System.Windows;
using System.Windows.Input;
using Sudoku.App.ViewModels;

namespace Sudoku.App;

/// <summary>Interaction logic for MainWindow.xaml</summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => BoardView.Focus();

    private void OnRevealClick(object sender, RoutedEventArgs e)
    {
        // Only ask for confirmation when revealing would actually do something.
        bool needsConfirmation = !_viewModel.IsEnteringPuzzle && !_viewModel.Session.IsComplete;
        if (needsConfirmation)
        {
            MessageBoxResult answer = MessageBox.Show(
                this,
                "Fill in the full solution? You can undo this.",
                "Reveal solution",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes)
            {
                return;
            }
        }

        _viewModel.Execute(_viewModel.RevealCommand);
    }

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        bool control = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
        bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;

        if (control)
        {
            if (e.Key == Key.Z)
            {
                _viewModel.Execute(shift ? _viewModel.RedoCommand : _viewModel.UndoCommand);
                e.Handled = true;
            }
            else if (e.Key == Key.Y)
            {
                _viewModel.Execute(_viewModel.RedoCommand);
                e.Handled = true;
            }

            return;
        }

        if (TryGetDigit(e.Key, out int digit))
        {
            _viewModel.EnterDigit(digit);
            e.Handled = true;
            return;
        }

        switch (e.Key)
        {
            case Key.Back:
            case Key.Delete:
            case Key.D0:
            case Key.NumPad0:
                _viewModel.Execute(_viewModel.EraseCommand);
                e.Handled = true;
                break;
            case Key.P:
                _viewModel.Execute(_viewModel.TogglePencilCommand);
                e.Handled = true;
                break;
            case Key.C:
                _viewModel.Execute(shift
                    ? _viewModel.ToggleCandidateColoringCommand
                    : _viewModel.ToggleCellColoringCommand);
                e.Handled = true;
                break;
            case Key.H:
                _viewModel.Execute(_viewModel.HintCommand);
                e.Handled = true;
                break;
            case Key.Escape:
                if (!_viewModel.CancelColoringTool())
                {
                    _viewModel.DismissHint();
                }

                e.Handled = true;
                break;
            case Key.Left:
                _viewModel.MoveSelection(0, -1);
                e.Handled = true;
                break;
            case Key.Right:
                _viewModel.MoveSelection(0, 1);
                e.Handled = true;
                break;
            case Key.Up:
                _viewModel.MoveSelection(-1, 0);
                e.Handled = true;
                break;
            case Key.Down:
                _viewModel.MoveSelection(1, 0);
                e.Handled = true;
                break;
        }
    }

    private static bool TryGetDigit(Key key, out int digit)
    {
        if (key is >= Key.D1 and <= Key.D9)
        {
            digit = (int)key - (int)Key.D0;
            return true;
        }

        if (key is >= Key.NumPad1 and <= Key.NumPad9)
        {
            digit = (int)key - (int)Key.NumPad0;
            return true;
        }

        digit = 0;
        return false;
    }
}
