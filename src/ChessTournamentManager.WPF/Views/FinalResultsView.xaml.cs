using System.Windows.Controls;

namespace ChessTournamentManager.WPF.Views;

/// <summary>
/// Layout only (see FinalResultsView.xaml). All logic is in the view model bound as DataContext.
/// </summary>
public partial class FinalResultsView : UserControl
{
    public FinalResultsView()
    {
        InitializeComponent();
    }
}