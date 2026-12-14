using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Pairing;
using ChessTournamentManager.Core.Services;

namespace ChessTournamentManager.Tests;

/// <summary>
/// Helpers that build small, deterministic tournaments for the tests.
/// </summary>
internal static class TestData
{
    /// <summary>
    /// Creates a tournament with players "P1".."Pn". P1 has the highest rating
    /// (2000, 1990, 1980, ...), so the seeding order is P1, P2, P3...
    /// </summary>
    public static Tournament CreateTournament(int playerCount, int rounds, bool start = true)
    {
        var tournament = new Tournament("Test Open", "Beirut", new DateTime(2025, 1, 10), rounds);
        for (int i = 1; i <= playerCount; i++)
        {
            tournament.AddPlayer($"P{i}", 2010 - i * 10);
        }

        if (start)
        {
            tournament.Start();
        }

        return tournament;
    }

    public static TournamentService CreateService() => new(new SwissPairingStrategy());

    /// <summary>Gets the player ID from the name "Pn".</summary>
    public static int Id(Tournament tournament, string name) =>
        tournament.Players.Single(p => p.FullName == name).Id;

    /// <summary>
    /// Enters results for every game of the current round: the higher-rated player wins.
    /// </summary>
    public static void HigherRatedWins(Tournament tournament)
    {
        Round round = tournament.CurrentRound!;
        foreach (Match match in round.Matches.Where(m => !m.IsBye))
        {
            int whiteRating = tournament.GetPlayer(match.WhitePlayerId).Rating;
            int blackRating = tournament.GetPlayer(match.BlackPlayerId!.Value).Rating;
            tournament.RecordResult(round.Number, match.BoardNumber,
                whiteRating >= blackRating ? MatchResult.WhiteWin : MatchResult.BlackWin);
        }
    }

    /// <summary>Enters a draw on every game of the current round.</summary>
    public static void AllDraws(Tournament tournament)
    {
        Round round = tournament.CurrentRound!;
        foreach (Match match in round.Matches.Where(m => !m.IsBye))
        {
            tournament.RecordResult(round.Number, match.BoardNumber, MatchResult.Draw);
        }
    }

    /// <summary>Adds a hand-made round (used to build exact scenarios).</summary>
    public static Round AddManualRound(Tournament tournament, params (string White, string? Black, MatchResult Result)[] boards)
    {
        int roundNumber = tournament.NextRoundNumber;
        var matches = new List<Match>();
        int board = 1;
        foreach (var (white, black, result) in boards)
        {
            if (black == null)
            {
                matches.Add(Match.CreateBye(roundNumber, board++, Id(tournament, white)));
                continue;
            }

            Match match = Match.CreateGame(roundNumber, board++, Id(tournament, white), Id(tournament, black));
            if (result != MatchResult.None)
            {
                match.SetResult(result);
            }

            matches.Add(match);
        }

        var round = new Round(roundNumber, matches, new DateTime(2025, 1, 10, 10, 0, 0));
        tournament.AddRound(round);
        return round;
    }
}
