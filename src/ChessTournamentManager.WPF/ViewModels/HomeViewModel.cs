using System.Diagnostics;
using System.IO;
using System.Windows.Input;
using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Exceptions;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Statistics;
using ChessTournamentManager.WPF.Services;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Home / Tournament Setup screen: create a new tournament, load the saved one,
/// import/export a JSON file and see the current tournament's status.
/// </summary>
public class HomeViewModel : PageViewModel
{
    public HomeViewModel(TournamentSession session, IDialogService dialogs, Action<PageKind> navigate)
        : base(session, dialogs, navigate)
    {
        NewTournamentCommand = new RelayCommand(CreateNewTournament);
        LoadSavedCommand = new RelayCommand(LoadSavedTournament, () => Session.Repository.HasSavedTournament());
        ContinueCommand = new RelayCommand(() => Navigate(PageKind.Dashboard), () => HasTournament);
        ImportCommand = new RelayCommand(ImportTournament);
        ExportCommand = new RelayCommand(ExportTournament, () => HasTournament);
        OpenDataFolderCommand = new RelayCommand(OpenDataFolder);
    }

    public override string Title => "Home";

    public override string Icon => "\uE80F";

    public override PageKind Kind => PageKind.Home;

    public override bool IsAvailable => true;

    public ICommand NewTournamentCommand { get; }

    public ICommand LoadSavedCommand { get; }

    public ICommand ContinueCommand { get; }

    public ICommand ImportCommand { get; }

    public ICommand ExportCommand { get; }

    public ICommand OpenDataFolderCommand { get; }

    public bool HasTournament => Tournament != null;

    public bool HasNoTournament => Tournament == null;

    public string DataFilePath => Session.Repository.StorageLocation;

    /// <summary>The full path is shown only here, as the tooltip of "Open folder".</summary>
    public string OpenFolderToolTip => $"Open the folder of the data file:\n{DataFilePath}";

    public bool HasSavedFile => Session.Repository.HasSavedTournament();

    /// <summary>Text of the empty state, when no tournament is open.</summary>
    public string EmptyStateText => HasSavedFile ? "A saved tournament is ready to load." : "No saved tournament yet.";

    /// <summary>Statistics of the open tournament, recalculated on every refresh.</summary>
    public TournamentStatistics? Stats { get; private set; }

    public string StatusText => Tournament?.Status switch
    {
        TournamentStatus.Setup => "Setup",
        TournamentStatus.InProgress => "In progress",
        TournamentStatus.Completed => "Finished",
        _ => string.Empty
    };

    /// <summary>Big line of the card (the name is already in the window header).</summary>
    public string ProgressTitle => Tournament?.Status switch
    {
        TournamentStatus.Setup => "Not started yet",
        TournamentStatus.InProgress => $"Round {Tournament.Rounds.Count} of {Tournament.NumberOfRounds}",
        TournamentStatus.Completed => $"All {RoundHelpers.Count(Tournament.NumberOfRounds, "round")} played",
        _ => string.Empty
    };

    /// <summary>Share of the rounds that are complete, in percent.</summary>
    public double ProgressPercent => Tournament == null || Stats == null || Tournament.NumberOfRounds == 0
        ? 0
        : Tournament.Status == TournamentStatus.Completed ? 100
        : 100.0 * Stats.RoundsCompleted / Tournament.NumberOfRounds;

    /// <summary>Players, place and date of the open tournament (icon + text).</summary>
    public IReadOnlyList<MetaItem> Details
    {
        get
        {
            if (Tournament == null || Stats == null)
            {
                return Array.Empty<MetaItem>();
            }

            var items = new List<MetaItem>
            {
                new(MetaItem.People, RoundHelpers.Count(Stats.ActivePlayerCount, "player")
                    + (Stats.WithdrawnCount > 0 ? $" ({Stats.WithdrawnCount} withdrawn)" : string.Empty)),
            };

            if (!string.IsNullOrWhiteSpace(Tournament.Location))
            {
                items.Add(new(MetaItem.Place, Tournament.Location));
            }

            items.Add(new(MetaItem.Calendar, Tournament.StartDate.ToString("d MMM yyyy")));
            return items;
        }
    }

    public override void Refresh()
    {
        // Every displayed property is calculated from the tournament: refresh them all.
        Stats = Tournament == null ? null : TournamentStatistics.Calculate(Tournament);
        OnPropertyChanged(string.Empty);
    }

    private void CreateNewTournament()
    {
        if ((Tournament != null || HasSavedFile) && !Dialogs.Confirm(
                "The application manages only one tournament at a time.\n\n" +
                "Creating a new tournament replaces the current one, and the saved file will be overwritten.\n" +
                "(Use \"Export\" first if you want to keep a copy.)\n\nCreate a new tournament?",
                "New tournament"))
        {
            return;
        }

        var tournament = new Tournament("New Tournament", null, DateTime.Today, 5);
        Session.Open(tournament);
        SaveAndReport("New tournament created.");
        Session.NotifyTournamentChanged();
        Navigate(PageKind.Details);
    }

    private void LoadSavedTournament()
    {
        if (Tournament != null && !Dialogs.Confirm(
                "Reload the tournament from the saved file? Any change that was not saved will be lost.",
                "Load saved tournament"))
        {
            return;
        }

        try
        {
            Session.Open(Session.LoadSaved());
            Session.StatusMessage = $"Tournament loaded from {Path.GetFileName(DataFilePath)}.";
            Navigate(PageKind.Dashboard);
        }
        catch (TournamentStorageException ex)
        {
            Dialogs.ShowError(ex.Message, "Load failed");
        }
    }

    private void ImportTournament()
    {
        string? path = Dialogs.AskOpenJsonPath();
        if (path == null)
        {
            return;
        }

        try
        {
            Tournament imported = Session.ImportFrom(path); // validated before anything is replaced

            if ((Tournament != null || HasSavedFile) && !Dialogs.Confirm(
                    $"Import \"{imported.Name}\"?\n\nIt replaces the current tournament and the saved file.",
                    "Import tournament"))
            {
                return;
            }

            Session.Open(imported);
            SaveAndReport($"Tournament imported from {Path.GetFileName(path)}.");
            Session.NotifyTournamentChanged();
            Navigate(PageKind.Dashboard);
        }
        catch (TournamentStorageException ex)
        {
            Dialogs.ShowError(ex.Message, "Import failed");
        }
    }

    private void ExportTournament()
    {
        if (Tournament == null)
        {
            return;
        }

        string suggested = MakeSafeFileName(Tournament.Name) + ".json";
        string? path = Dialogs.AskSaveJsonPath(suggested);
        if (path == null)
        {
            return;
        }

        try
        {
            Session.ExportTo(path);
            Session.StatusMessage = $"Tournament exported to {Path.GetFileName(path)}.";
            Dialogs.ShowInfo($"The tournament was exported to:\n{path}", "Export complete");
        }
        catch (TournamentStorageException ex)
        {
            Dialogs.ShowError(ex.Message, "Export failed");
        }
    }

    private void OpenDataFolder()
    {
        string? folder = Path.GetDirectoryName(DataFilePath);
        if (folder == null)
        {
            return;
        }

        try
        {
            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{folder}\"") { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Dialogs.ShowError($"The folder could not be opened: {ex.Message}\n\n{folder}");
        }
    }

    private static string MakeSafeFileName(string name)
    {
        foreach (char invalid in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(invalid, '_');
        }

        return name;
    }
}
