using System.ComponentModel;
using System.Windows;
using ChessTournamentManager.WPF.Services;
using ChessTournamentManager.WPF.ViewModels;

namespace ChessTournamentManager.WPF.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        // Window and taskbar icon: the SwissGrid logo when it is in the Assets folder.
        if (AppBranding.WindowIcon != null)
        {
            Icon = AppBranding.WindowIcon;
        }
    }

    /// <summary>
    /// View-specific behaviour only: ask the view model whether the window may close.
    /// </summary>
    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (DataContext is MainViewModel viewModel && !viewModel.ConfirmClose())
        {
            e.Cancel = true;
        }
    }
}
