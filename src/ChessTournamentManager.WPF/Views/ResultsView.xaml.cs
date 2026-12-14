using System.Windows.Controls;

namespace ChessTournamentManager.WPF.Views;

/// <summary>
/// Layout only (see ResultsView.xaml). All logic is in the view model bound as DataContext.
/// </summary>
public partial class ResultsView : UserControl
{
    public ResultsView()
    {
        InitializeComponent();
    }
}