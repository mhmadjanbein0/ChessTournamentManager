using ChessTournamentManager.Core.Exceptions;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Pairing;

namespace ChessTournamentManager.Core.Services;

/// <summary>
/// Coordinates the tournament workflow steps that need more than one object:
/// asking the pairing strategy for pairings and turning them into a new round.
///
/// It depends on the abstract <see cref="PairingStrategy"/>, not on the Swiss class:
/// the concrete strategy is chosen once, when the service is created
/// (in version 1 always <see cref="SwissPairingStrategy"/>).
/// </summary>
public class TournamentService
{
    public TournamentService(PairingStrategy pairingStrategy)
    {
        PairingStrategy = pairingStrategy ?? throw new ArgumentNullException(nameof(pairingStrategy));
    }

    public PairingStrategy PairingStrategy { get; }

    /// <summary>
    /// Generates the next round: pairs the players, numbers the boards (1, 2, 3, ...,
    /// bye last) and adds the round to the tournament.
    /// </summary>
    /// <exception cref="TournamentRuleException">The round cannot be generated now.</exception>
    /// <exception cref="PairingFailedException">No valid pairing exists.</exception>
    public Round GenerateNextRound(Tournament tournament)
    {
        string? problem = tournament.GetNextRoundProblem();
        if (problem != null)
        {
            throw new TournamentRuleException(problem);
        }

        PairingResult result = PairingStrategy.GeneratePairings(tournament); // polymorphic call
        if (!result.IsSuccess)
        {
            throw new PairingFailedException(result.ErrorMessage!);
        }

        int roundNumber = tournament.NextRoundNumber;
        var matches = new List<Match>();
        int boardNumber = 1;

        foreach (BoardPairing pairing in result.Pairings)
        {
            matches.Add(pairing.IsBye
                ? Match.CreateBye(roundNumber, boardNumber, pairing.WhitePlayerId)
                : Match.CreateGame(roundNumber, boardNumber, pairing.WhitePlayerId, pairing.BlackPlayerId!.Value));
            boardNumber++;
        }

        var round = new Round(roundNumber, matches, DateTime.Now);
        tournament.AddRound(round); // the tournament checks every rule again
        return round;
    }
}
