using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.Core.Standings;

/// <summary>
/// The tie-break calculations, one method each (see docs/pairing-and-tie-break-rules.md).
///
/// Unplayed rounds (a bye, a forfeit for or against, or a round the player was not paired
/// in because of a late entry or a withdrawal) follow FIDE C.07 (2023) Article 16.4: for the
/// player's OWN tie-break, each unplayed round counts as a game against a "dummy" opponent
/// who finished with the same score as the player. The opponents' scores are their real
/// final scores (simplification of Article 16.3, documented).
/// </summary>
public static class TieBreaks
{
    /// <summary>
    /// The value each round gives to Buchholz: the opponent's score for every game played
    /// over the board, and the player's own score for every unplayed round.
    /// Games still waiting for a result are not counted yet.
    /// </summary>
    public static IReadOnlyList<decimal> BuchholzContributions(
        TournamentParticipant participant,
        IReadOnlyDictionary<int, decimal> pointsById,
        int roundsPlayed)
    {
        var values = participant.PlayedGames.Select(g => pointsById[g.OpponentId]).ToList();

        int unplayedRounds = UnplayedRounds(participant, roundsPlayed);
        for (int i = 0; i < unplayedRounds; i++)
        {
            values.Add(participant.Points); // dummy opponent with the player's own score
        }

        return values;
    }

    /// <summary>Buchholz: sum of all contributions.</summary>
    public static decimal Buchholz(TournamentParticipant participant, IReadOnlyDictionary<int, decimal> pointsById, int roundsPlayed) =>
        BuchholzContributions(participant, pointsById, roundsPlayed).Sum();

    /// <summary>Buchholz Cut-1: Buchholz without the lowest contribution.</summary>
    public static decimal BuchholzCut1(TournamentParticipant participant, IReadOnlyDictionary<int, decimal> pointsById, int roundsPlayed)
    {
        IReadOnlyList<decimal> values = BuchholzContributions(participant, pointsById, roundsPlayed);
        return values.Count == 0 ? 0m : values.Sum() - values.Min();
    }

    /// <summary>
    /// Sonneborn-Berger: for each game, the points scored against the opponent times the
    /// opponent's score (a win counts the full score, a draw half, a loss nothing).
    /// Unplayed rounds: the points obtained in that round times the player's own score.
    /// </summary>
    public static decimal SonnebornBerger(TournamentParticipant participant, IReadOnlyDictionary<int, decimal> pointsById)
    {
        decimal played = participant.PlayedGames.Sum(g => g.Points * pointsById[g.OpponentId]);
        return played + participant.UnplayedPoints * participant.Points;
    }

    /// <summary>
    /// Direct encounter inside a group of players still tied on every earlier criterion:
    /// the points each scored in the games played between them. Applied only when every
    /// player of the group played every other one; otherwise it returns null (not decisive).
    /// </summary>
    public static IReadOnlyDictionary<int, decimal>? DirectEncounter(IReadOnlyList<TournamentParticipant> group)
    {
        if (group.Count < 2)
        {
            return null;
        }

        var ids = group.Select(p => p.PlayerId).ToHashSet();
        var scores = new Dictionary<int, decimal>();

        foreach (TournamentParticipant player in group)
        {
            List<PlayedGame> games = player.PlayedGames.Where(g => ids.Contains(g.OpponentId)).ToList();
            if (games.Select(g => g.OpponentId).Distinct().Count() != group.Count - 1)
            {
                return null; // not everybody met everybody over the board
            }

            scores[player.PlayerId] = games.Sum(g => g.Points);
        }

        return scores;
    }

    /// <summary>Rounds without a game played over the board (and without a pending game).</summary>
    public static int UnplayedRounds(TournamentParticipant participant, int roundsPlayed) =>
        Math.Max(0, roundsPlayed - participant.PlayedGames.Count - participant.PendingGames);
}
