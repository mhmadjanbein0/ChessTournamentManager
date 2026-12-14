using System.Windows.Controls;

namespace ChessTournamentManager.WPF.Views;

/// <summary>
/// Layout only (see DashboardView.xaml). All logic is in the view model bound as DataContext.
/// </summary>
public partial class DashboardView : UserControl
{
    public DashboardView()
    {
        InitializeComponent();
    }
}