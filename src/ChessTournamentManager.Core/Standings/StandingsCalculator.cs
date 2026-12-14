using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.Core.Standings;

/// <summary>
/// Calculates points, Buchholz and the ranking from the recorded results.
///
/// Rules (version 1):
/// <list type="bullet">
///   <item>Points: win 1, draw 0.5, loss 0, bye 1 (see <see cref="Match"/>).</item>
///   <item>Buchholz = sum of the CURRENT points of every opponent actually played.
///         A bye is not an opponent and adds nothing.</item>
///   <item>Order: points (desc), then Buchholz (desc). No other tie-break.</item>
///   <item>Players equal on both values share the same rank ("1, 2=, 2=, 4").
///         They are listed by rating then name only to give a stable display order;
///         this does NOT change their rank.</item>
/// </list>
/// Nothing is stored: the standings are recalculated every time, so editing a result
/// immediately updates points and Buchholz.
/// </summary>
public class StandingsCalculator
{
    public IReadOnlyList<StandingEntry> Calculate(Tournament tournament)
    {
        IReadOnlyList<TournamentParticipant> participants = tournament.GetParticipants();
        Dictionary<int, decimal> pointsById = participants.ToDictionary(p => p.PlayerId, p => p.Points);

        var rows = participants
            .Select(p => new
            {
                Participant = p,
                Buchholz = CalculateBuchholz(p, pointsById)
            })
            .OrderByDescending(x => x.Participant.Points)
            .ThenByDescending(x => x.Buchholz)
            .ThenByDescending(x => x.Participant.Player.Rating)             // display order only
            .ThenBy(x => x.Participant.Player.FullName, StringComparer.OrdinalIgnoreCase) // display order only
            .ToList();

        var standings = new List<StandingEntry>();
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];

            // Competition ranking: the rank is 1 + the number of players strictly ahead.
            int rank = 1 + rows.Count(other =>
                other.Participant.Points > row.Participant.Points ||
                (other.Participant.Points == row.Participant.Points && other.Buchholz > row.Buchholz));

            bool isTied = rows.Any(other =>
                other != row &&
                other.Participant.Points == row.Participant.Points &&
                other.Buchholz == row.Buchholz);

            standings.Add(new StandingEntry(
                rank,
                isTied,
                row.Participant.Player,
                row.Participant.Points,
                row.Buchholz,
                row.Participant.OpponentIds.Count,
                row.Participant.HasReceivedBye));
        }

        return standings;
    }

    /// <summary>
    /// Buchholz of one player: the sum of the current points of all opponents played.
    /// </summary>
    public static decimal CalculateBuchholz(TournamentParticipant participant, IReadOnlyDictionary<int, decimal> pointsById)
    {
        return participant.OpponentIds.Sum(opponentId => pointsById[opponentId]);
    }

    /// <summary>
    /// The winner, or several winners when the first place is shared
    /// (equal points and equal Buchholz).
    /// </summary>
    public IReadOnlyList<StandingEntry> GetWinners(Tournament tournament)
    {
        return Calculate(tournament).Where(s => s.Rank == 1).ToList();
    }
}
