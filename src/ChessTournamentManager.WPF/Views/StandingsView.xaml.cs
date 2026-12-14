using System.Windows.Controls;

namespace ChessTournamentManager.WPF.Views;

/// <summary>
/// Layout only (see StandingsView.xaml). All logic is in the view model bound as DataContext.
/// </summary>
public partial class StandingsView : UserControl
{
    public StandingsView()
    {
        InitializeComponent();
    }
}