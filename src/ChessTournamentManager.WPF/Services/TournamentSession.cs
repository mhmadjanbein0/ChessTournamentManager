using ChessTournamentManager.Core.Exceptions;
using ChessTournamentManager.Core.Interfaces;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Services;
using ChessTournamentManager.Core.Standings;
using ChessTournamentManager.WPF.ViewModels;

namespace ChessTournamentManager.WPF.Services;

/// <summary>
/// Holds the single tournament that is currently open in the application, together with
/// the services that work on it (storage, workflow, standings). Every page view model
/// receives the same session object, so all screens always show the same tournament.
///
/// It raises <see cref="TournamentChanged"/> after every change so the screens refresh.
/// </summary>
public class TournamentSession : ViewModelBase
{
    private readonly Func<string, ITournamentRepository> _repositoryFactory;
    private Tournament? _current;
    private string _statusMessage = "Welcome.";
    private bool _hasUnsavedChanges;

    public TournamentSession(
        ITournamentRepository repository,
        Func<string, ITournamentRepository> repositoryFactory,
        TournamentService service,
        StandingsCalculator standings)
    {
        Repository = repository;
        _repositoryFactory = repositoryFactory;
        Service = service;
        Standings = standings;
    }

    /// <summary>The main storage (default JSON file in the user's AppData folder).</summary>
    public ITournamentRepository Repository { get; }

    public TournamentService Service { get; }

    public StandingsCalculator Standings { get; }

    /// <summary>The open tournament, or null when none is open.</summary>
    public Tournament? Current
    {
        get => _current;
        private set => SetProperty(ref _current, value);
    }

    /// <summary>Short message shown in the status bar ("Saved.", "Round 2 generated."...).</summary>
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    /// <summary>True when the last change could not be saved.</summary>
    public bool HasUnsavedChanges
    {
        get => _hasUnsavedChanges;
        private set => SetProperty(ref _hasUnsavedChanges, value);
    }

    public event EventHandler? TournamentChanged;

    /// <summary>Opens another tournament (or none) and refreshes every screen.</summary>
    public void Open(Tournament? tournament)
    {
        Current = tournament;
        HasUnsavedChanges = false;
        NotifyTournamentChanged();
    }

    public void MarkChanged()
    {
        HasUnsavedChanges = true;
    }

    public void NotifyTournamentChanged()
    {
        TournamentChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Saves the open tournament to the main JSON file.</summary>
    /// <exception cref="TournamentStorageException">Saving failed.</exception>
    public void Save()
    {
        if (Current == null)
        {
            throw new TournamentStorageException("There is no tournament to save.");
        }

        Repository.Save(Current);
        HasUnsavedChanges = false;
    }

    /// <summary>Loads the tournament saved in the main JSON file.</summary>
    public Tournament LoadSaved() => Repository.Load();

    /// <summary>Reads a tournament from any JSON file chosen by the user.</summary>
    public Tournament ImportFrom(string filePath) => _repositoryFactory(filePath).Load();

    /// <summary>Writes a copy of the open tournament to a JSON file chosen by the user.</summary>
    public void ExportTo(string filePath)
    {
        if (Current == null)
        {
            throw new TournamentStorageException("There is no tournament to export.");
        }

        _repositoryFactory(filePath).Save(Current);
    }
}
