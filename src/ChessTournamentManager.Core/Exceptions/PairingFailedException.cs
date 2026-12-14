namespace ChessTournamentManager.Core.Exceptions;

/// <summary>
/// Thrown when the pairing strategy cannot find a valid pairing for the next round
/// (for example every remaining combination would be a rematch).
/// It is a special kind of rule problem, hence the inheritance.
/// </summary>
public class PairingFailedException : TournamentRuleException
{
    public PairingFailedException(string message) : base(message)
    {
    }
}
