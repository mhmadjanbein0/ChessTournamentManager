namespace ChessTournamentManager.Core.Pairing;

/// <summary>
/// One proposed board produced by a pairing strategy, before it becomes a
/// <see cref="Models.Match"/>. A null <see cref="BlackPlayerId"/> means a bye.
/// </summary>
public record BoardPairing(int WhitePlayerId, int? BlackPlayerId)
{
    public bool IsBye => BlackPlayerId == null;
}
