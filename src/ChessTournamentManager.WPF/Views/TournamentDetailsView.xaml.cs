using System.Windows.Controls;

namespace ChessTournamentManager.WPF.Views;

/// <summary>
/// Layout only (see TournamentDetailsView.xaml). All logic is in the view model bound as DataContext.
/// </summary>
public partial class TournamentDetailsView : UserControl
{
    public TournamentDetailsView()
    {
        InitializeComponent();
    }
}