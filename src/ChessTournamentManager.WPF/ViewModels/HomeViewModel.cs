using System.Diagnostics;
using System.IO;
using System.Windows.Input;
using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Exceptions;
using ChessTournamentManager.Core.Models;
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

    public string DataFilePath => Session.Repository.StorageLocation;

    public bool HasSavedFile => Session.Repository.HasSavedTournament();

    public string CurrentTournamentTitle => Tournament?.Name ?? "No tournament open";

    public string CurrentTournamentSummary
    {
        get
        {
            if (Tournament == null)
            {
                return HasSavedFile
                    ? "A saved tournament was found. Click \"Load saved tournament\" to continue it."
                    : "Create a new tournament to begin.";
            }

            string status = Tournament.Status switch
            {
                TournamentStatus.Setup => "Setup",
                TournamentStatus.InProgress => $"Round {Tournament.Rounds.Count} of {Tournament.NumberOfRounds}",
                _ => "Finished"
            };

            return $"{status}, {Tournament.Players.Count} players";
        }
    }

    public override void Refresh()
    {
        OnPropertyChanged(nameof(HasTournament));
        OnPropertyChanged(nameof(HasSavedFile));
        OnPropertyChanged(nameof(CurrentTournamentTitle));
        OnPropertyChanged(nameof(CurrentTournamentSummary));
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
