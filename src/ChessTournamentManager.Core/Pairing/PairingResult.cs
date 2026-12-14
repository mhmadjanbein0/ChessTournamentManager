namespace ChessTournamentManager.Core.Pairing;

/// <summary>
/// The answer of a pairing strategy: either a list of pairings (in board order,
/// the bye last) or a clear explanation of why no valid pairing exists.
/// </summary>
public class PairingResult
{
    private PairingResult(bool isSuccess, IReadOnlyList<BoardPairing> pairings, string? errorMessage)
    {
        IsSuccess = isSuccess;
        Pairings = pairings;
        ErrorMessage = errorMessage;
    }

    public bool IsSuccess { get; }

    /// <summary>The boards in order (board 1 first). Empty when the pairing failed.</summary>
    public IReadOnlyList<BoardPairing> Pairings { get; }

    /// <summary>A user-friendly explanation when <see cref="IsSuccess"/> is false.</summary>
    public string? ErrorMessage { get; }

    public static PairingResult Success(IReadOnlyList<BoardPairing> pairings) => new(true, pairings, null);

    public static PairingResult Failure(string errorMessage) => new(false, Array.Empty<BoardPairing>(), errorMessage);
}
