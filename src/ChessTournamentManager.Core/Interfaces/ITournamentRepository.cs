using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.Core.Interfaces;

/// <summary>
/// Storage abstraction for the (single) current tournament.
///
/// The business logic and the user interface only use this interface. Version 1 uses
/// <c>JsonTournamentRepository</c> (a JSON text file); a future version could add an
/// SQL implementation without changing the tournament rules.
///
/// Implementations report problems with a
/// <see cref="Exceptions.TournamentStorageException"/> that has a user-friendly message.
/// </summary>
public interface ITournamentRepository
{
    /// <summary>Where the data is stored (for example the full path of the JSON file).</summary>
    string StorageLocation { get; }

    /// <summary>True if a saved tournament exists at <see cref="StorageLocation"/>.</summary>
    bool HasSavedTournament();

    /// <summary>Saves the complete tournament, replacing the previously saved one.</summary>
    void Save(Tournament tournament);

    /// <summary>Loads and validates the saved tournament.</summary>
    Tournament Load();
}
