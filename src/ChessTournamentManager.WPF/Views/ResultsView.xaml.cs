using System.Windows.Controls;
using System.Windows.Input;
using ChessTournamentManager.WPF.ViewModels;

namespace ChessTournamentManager.WPF.Views;

/// <summary>
/// Layout (see ResultsView.xaml) plus one keyboard helper. All logic is in the view model.
/// </summary>
public partial class ResultsView : UserControl
{
    public ResultsView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Quick entry: when a result box has the focus, a result key (1, 5, =, 0, +, -, *)
    /// sets the result and moves the focus to the next board, so a whole round can be
    /// typed without the mouse. The key → result mapping is in the row view model.
    /// </summary>
    private void OnResultTextInput(object sender, TextCompositionEventArgs e)
    {
        if (sender is not ComboBox { DataContext: ResultEntryRowViewModel row } box)
        {
            return;
        }

        if (row.TryApplyShortcut(e.Text))
        {
            e.Handled = true;
            box.IsDropDownOpen = false;
            box.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));
        }
    }
}
