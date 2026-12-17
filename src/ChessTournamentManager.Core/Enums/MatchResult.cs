namespace ChessTournamentManager.Core.Enums;

/// <summary>
/// The outcome of one board.
/// </summary>
public enum MatchResult
{
    /// <summary>The game has not been played or the result was not entered yet.</summary>
    None,

    /// <summary>1 - 0 : White receives 1 point, Black receives 0.</summary>
    WhiteWin,

    /// <summary>½ - ½ : each player receives 0.5 points.</summary>
    Draw,

    /// <summary>0 - 1 : White receives 0, Black receives 1 point.</summary>
    BlackWin,

    /// <summary>The player had no opponent this round and receives 1 point automatically.</summary>
    Bye,

    /// <summary>+ / - : Black did not come; White wins by forfeit (1 point, game not played).</summary>
    WhiteForfeitWin,

    /// <summary>- / + : White did not come; Black wins by forfeit (1 point, game not played).</summary>
    BlackForfeitWin,

    /// <summary>- / - : neither player came; both receive 0 points.</summary>
    DoubleForfeit
}
