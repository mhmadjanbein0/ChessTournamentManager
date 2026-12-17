using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.Core.Statistics;

/// <summary>
/// Summary numbers of a tournament for the dashboard: players, ratings, games and results.
/// Everything is calculated from the tournament when <see cref="Calculate"/> is called.
/// </summary>
public class TournamentStatistics
{
    private TournamentStatistics()
    {
    }

    public int PlayerCount { get; private init; }

    public int ActivePlayerCount { get; private init; }

    public int WithdrawnCount { get; private init; }

    public int LateEntryCount { get; private init; }

    public int RatedPlayerCount { get; private init; }

    /// <summary>Average rating of the rated players (rating > 0); null when nobody is rated.</summary>
    public int? AverageRating { get; private init; }

    public int? HighestRating { get; private init; }

    public int? LowestRating { get; private init; }

    public int PlayersWithFideId { get; private init; }

    public int RoundsGenerated { get; private init; }

    public int RoundsCompleted { get; private init; }

    public int RoundsRemaining { get; private init; }

    /// <summary>Games already paired (byes not included).</summary>
    public int GamesPaired { get; private init; }

    /// <summary>Games with a result (played or forfeited).</summary>
    public int GamesFinished { get; private init; }

    /// <summary>Paired games still waiting for a result.</summary>
    public int GamesWaiting { get; private init; }

    /// <summary>Estimated games still to be paired in the rounds not generated yet.</summary>
    public int GamesNotPairedYet { get; private init; }

    public int WhiteWins { get; private init; }

    public int Draws { get; private init; }

    public int BlackWins { get; private init; }

    public int Forfeits { get; private init; }

    public int Byes { get; private init; }

    /// <summary>Percentage of finished over-the-board games won by White / drawn / won by Black.</summary>
    public double WhiteWinPercent => Percent(WhiteWins);

    public double DrawPercent => Percent(Draws);

    public double BlackWinPercent => Percent(BlackWins);

    public static TournamentStatistics Calculate(Tournament tournament)
    {
        IReadOnlyList<Player> players = tournament.Players;
        List<int> ratings = players.Where(p => p.Rating > 0).Select(p => p.Rating).ToList();
        List<Match> games = tournament.Rounds.SelectMany(r => r.Matches).Where(m => !m.IsBye).ToList();

        int roundsRemaining = tournament.NumberOfRounds - tournament.Rounds.Count;
        int activeNext = tournament.Status == TournamentStatus.Completed
            ? 0
            : players.Count(p => !p.IsWithdrawn);

        return new TournamentStatistics
        {
            PlayerCount = players.Count,
            ActivePlayerCount = players.Count(p => !p.IsWithdrawn),
            WithdrawnCount = players.Count(p => p.IsWithdrawn),
            LateEntryCount = players.Count(p => p.JoinedRound > 1),
            RatedPlayerCount = ratings.Count,
            AverageRating = ratings.Count == 0 ? null : (int)Math.Round(ratings.Average()),
            HighestRating = ratings.Count == 0 ? null : ratings.Max(),
            LowestRating = ratings.Count == 0 ? null : ratings.Min(),
            PlayersWithFideId = players.Count(p => p.FideId != null),
            RoundsGenerated = tournament.Rounds.Count,
            RoundsCompleted = tournament.Rounds.Count(r => r.IsComplete),
            RoundsRemaining = Math.Max(0, roundsRemaining),
            GamesPaired = games.Count,
            GamesFinished = games.Count(m => m.HasResult),
            GamesWaiting = games.Count(m => !m.HasResult),
            GamesNotPairedYet = Math.Max(0, roundsRemaining) * (activeNext / 2),
            WhiteWins = games.Count(m => m.Result == MatchResult.WhiteWin),
            Draws = games.Count(m => m.Result == MatchResult.Draw),
            BlackWins = games.Count(m => m.Result == MatchResult.BlackWin),
            Forfeits = games.Count(m => m.IsForfeit),
            Byes = tournament.Rounds.Count(r => r.ByeMatch != null)
        };
    }

    private double Percent(int count)
    {
        int played = WhiteWins + Draws + BlackWins;
        return played == 0 ? 0 : Math.Round(100.0 * count / played, 1);
    }
}
