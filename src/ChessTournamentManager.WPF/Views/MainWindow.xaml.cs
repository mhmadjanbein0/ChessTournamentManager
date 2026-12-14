using System.ComponentModel;
using System.Windows;
using ChessTournamentManager.WPF.ViewModels;

namespace ChessTournamentManager.WPF.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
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
