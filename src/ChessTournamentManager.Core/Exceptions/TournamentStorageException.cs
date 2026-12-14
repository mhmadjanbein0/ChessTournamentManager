namespace ChessTournamentManager.Core.Exceptions;

/// <summary>
/// Thrown by a storage implementation (for example the JSON repository) when a
/// tournament cannot be saved or loaded: missing file, malformed JSON,
/// unsupported schema version, invalid data, disk errors...
/// The message is written so it can be shown directly to the user.
/// </summary>
public class TournamentStorageException : Exception
{
    public TournamentStorageException(string message) : base(message)
    {
    }

    public TournamentStorageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
