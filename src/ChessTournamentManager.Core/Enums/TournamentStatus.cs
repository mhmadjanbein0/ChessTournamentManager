namespace ChessTournamentManager.Core.Enums;

/// <summary>
/// The life-cycle of a tournament. The order of the values is the only allowed
/// direction of change: Setup -> InProgress -> Completed.
/// </summary>
public enum TournamentStatus
{
    /// <summary>Details and players can still be edited. No rounds exist yet.</summary>
    Setup,

    /// <summary>The tournament has started. Registration and settings are locked.</summary>
    InProgress,

    /// <summary>All rounds are finished and the tournament was closed. Read-only.</summary>
    Completed
}
