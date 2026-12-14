namespace ChessTournamentManager.Core.Exceptions;

/// <summary>
/// Thrown when an operation would break a tournament rule, for example adding a
/// player after the tournament started or generating a round too early.
/// The message is written so it can be shown directly to the user.
/// </summary>
public class TournamentRuleException : Exception
{
    public TournamentRuleException(string message) : base(message)
    {
    }
}
