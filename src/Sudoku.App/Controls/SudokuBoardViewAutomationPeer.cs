using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;

namespace Sudoku.App.Controls;

/// <summary>Exposes the selected cell as a live, read-only value to screen readers.</summary>
internal sealed class SudokuBoardViewAutomationPeer : FrameworkElementAutomationPeer, IValueProvider
{
    private readonly SudokuBoardView _owner;
    private string _lastValue = string.Empty;

    public SudokuBoardViewAutomationPeer(SudokuBoardView owner)
        : base(owner)
    {
        _owner = owner;
    }

    public bool IsReadOnly => true;

    public string Value => _owner.AccessibleSelectionValue;

    public override object? GetPattern(PatternInterface patternInterface) =>
        patternInterface == PatternInterface.Value
            ? this
            : base.GetPattern(patternInterface);

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    protected override string GetClassNameCore() => nameof(SudokuBoardView);

    protected override string GetNameCore() => "Sudoku board";

    protected override string GetHelpTextCore() =>
        "Use arrow keys to move between cells. Press 1 through 9 to enter a digit, P to toggle pencil marks, Delete to erase, and H for a hint.";

    public void SetValue(string value) =>
        throw new InvalidOperationException("The Sudoku board value is read-only to automation clients.");

    public void NotifyBoardChanged()
    {
        string currentValue = Value;
        if (currentValue == _lastValue)
        {
            return;
        }

        string previousValue = _lastValue;
        _lastValue = currentValue;
        RaisePropertyChangedEvent(
            ValuePatternIdentifiers.ValueProperty,
            previousValue,
            currentValue);
        RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }
}
