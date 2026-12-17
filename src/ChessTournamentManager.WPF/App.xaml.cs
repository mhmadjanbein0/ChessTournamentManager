using System.Windows;
using System.Windows.Threading;
using ChessTournamentManager.Core.Interfaces;
using ChessTournamentManager.Core.Pairing;
using ChessTournamentManager.Core.Services;
using ChessTournamentManager.Core.Standings;
using ChessTournamentManager.Infrastructure.Persistence;
using ChessTournamentManager.WPF.Services;
using ChessTournamentManager.WPF.ViewModels;
using ChessTournamentManager.WPF.Views;

namespace ChessTournamentManager.WPF;

/// <summary>
/// Application entry point and "composition root": the only place where the concrete
/// classes are chosen and connected together.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnUnhandledException;

        // Storage: JSON text file in %LOCALAPPDATA%\SwissGrid\tournament.json.
        // On the first start, a tournament saved by version 1 is copied over.
        // "SwissGrid.exe --data <file>" uses another file (e.g. for a second tournament or for tests).
        string dataFile = GetDataFileArgument(e.Args) ?? JsonTournamentRepository.DefaultFilePath;
        if (dataFile == JsonTournamentRepository.DefaultFilePath)
        {
            JsonTournamentRepository.TryImportLegacyFile(dataFile, JsonTournamentRepository.LegacyFilePath);
        }

        ITournamentRepository repository = new JsonTournamentRepository(dataFile);

        // SwissGrid uses exactly one pairing system: Swiss. The service only knows the
        // abstract PairingStrategy type.
        PairingStrategy pairingStrategy = new SwissPairingStrategy();
        var tournamentService = new TournamentService(pairingStrategy);

        var session = new TournamentSession(
            repository,
            filePath => new JsonTournamentRepository(filePath), // used by Import / Export
            tournamentService,
            new StandingsCalculator());

        var mainViewModel = new MainViewModel(session, new DialogService());
        var window = new MainWindow { DataContext = mainViewModel };
        MainWindow = window;
        window.Show();
    }

    private static string? GetDataFileArgument(string[] args)
    {
        int index = Array.FindIndex(args, a => a.Equals("--data", StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    /// <summary>
    /// Last line of defence: an unexpected error is shown instead of crashing silently.
    /// </summary>
    private void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            "An unexpected error occurred:\n\n" + e.Exception.Message +
            "\n\nThe last successfully saved state of the tournament is still in the data file.",
            "Unexpected error", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }
}
