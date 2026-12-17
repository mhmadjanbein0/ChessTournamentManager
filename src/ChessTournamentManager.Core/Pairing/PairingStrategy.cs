using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.Core.Pairing;

/// <summary>
/// Abstract base class of every pairing system (inheritance + polymorphism).
///
/// The tournament workflow (<see cref="Services.TournamentService"/>) only knows this
/// abstract type. It calls <see cref="GeneratePairings"/>, and the concrete subclass
/// decides HOW players are paired by overriding <see cref="CreatePairings"/>.
/// Version 1 has exactly one subclass: <see cref="SwissPairingStrategy"/>.
///
/// <see cref="GeneratePairings"/> is a "template method": it always performs the same
/// steps (check the tournament, ask the subclass, verify the answer) so that a bug in
/// a subclass can never produce an invalid round silently.
/// </summary>
public abstract class PairingStrategy
{
    /// <summary>Display name of the pairing system, e.g. "Swiss System".</summary>
    public abstract string Name { get; }

    /// <summary>
    /// Produces the pairings of the next round of the tournament.
    /// Never throws for rule problems: a failure is returned as a <see cref="PairingResult"/>.
    /// </summary>
    public PairingResult GeneratePairings(Tournament tournament)
    {
        string? problem = tournament.GetNextRoundProblem();
        if (problem != null)
        {
            return PairingResult.Failure(problem);
        }

        // Only the players who must play the next round: late entries who have joined and
        // players who have not withdrawn. Their history still includes every past game.
        int nextRound = tournament.NextRoundNumber;
        IReadOnlyList<TournamentParticipant> participants = tournament.GetParticipants()
            .Where(p => p.Player.IsActiveIn(nextRound))
            .ToList();

        // Polymorphic call: the concrete strategy does the real work.
        PairingResult result = CreatePairings(participants, tournament.NextRoundNumber, tournament.AllowRematches);
        if (!result.IsSuccess)
        {
            return result;
        }

        string? error = FindRuleViolation(result.Pairings, participants, tournament.AllowRematches);
        return error == null
            ? result
            : PairingResult.Failure("The pairing engine produced an invalid pairing and it was rejected: " + error);
    }

    /// <summary>
    /// Implemented by each concrete pairing system.
    /// Must return the boards in order (board 1 first) with the bye, if any, last.
    /// When <paramref name="allowRematches"/> is true, a rematch or a second bye may be used,
    /// but only when no pairing without one exists.
    /// </summary>
    protected abstract PairingResult CreatePairings(IReadOnlyList<TournamentParticipant> participants, int roundNumber,
                                                    bool allowRematches = false);

    /// <summary>
    /// Rules that every pairing system must respect, whatever its algorithm.
    /// Returns null when the pairings are valid. With <paramref name="allowRematches"/>, a
    /// rematch and a second bye are accepted (the tournament allowed them).
    /// </summary>
    private static string? FindRuleViolation(IReadOnlyList<BoardPairing> pairings, IReadOnlyList<TournamentParticipant> participants,
                                             bool allowRematches)
    {
        var byId = participants.ToDictionary(p => p.PlayerId);
        var alreadyPaired = new HashSet<int>();

        foreach (BoardPairing pairing in pairings)
        {
            if (!byId.ContainsKey(pairing.WhitePlayerId) ||
                (pairing.BlackPlayerId != null && !byId.ContainsKey(pairing.BlackPlayerId.Value)))
            {
                return "a pairing contains an unknown player.";
            }

            if (!alreadyPaired.Add(pairing.WhitePlayerId) ||
                (pairing.BlackPlayerId != null && !alreadyPaired.Add(pairing.BlackPlayerId.Value)))
            {
                return "a player was paired twice in the same round.";
            }

            if (pairing.IsBye)
            {
                if (byId[pairing.WhitePlayerId].HasReceivedBye && !allowRematches)
                {
                    return "a player would receive a second bye.";
                }
            }
            else if (byId[pairing.WhitePlayerId].HasPlayed(pairing.BlackPlayerId!.Value) && !allowRematches)
            {
                return "two players would meet for a second time.";
            }
        }

        if (alreadyPaired.Count != participants.Count)
        {
            return "not every player was paired.";
        }

        if (pairings.Count(p => p.IsBye) != participants.Count % 2)
        {
            return "the number of byes is wrong.";
        }

        return null;
    }
}
