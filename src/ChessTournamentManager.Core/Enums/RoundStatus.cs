namespace ChessTournamentManager.Core.Enums;

/// <summary>
/// Status of a round. It is never stored: <see cref="Models.Round.Status"/>
/// calculates it from the results of the round's matches.
/// </summary>
public enum RoundStatus
{
    /// <summary>Pairings exist but no game result has been entered yet.</summary>
    Pending,

    /// <summary>Some, but not all, game results have been entered.</summary>
    InProgress,

    /// <summary>Every board has a valid result (a bye is always complete).</summary>
    Completed
}
