using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.Core.Standings;

/// <summary>
/// One line of the standings table. Created by <see cref="StandingsCalculator"/>.
/// </summary>
public class StandingEntry
{
    public StandingEntry(int rank, bool isTied, Player player, decimal points, decimal buchholz, int gamesPlayed, bool hadBye)
    {
        Rank = rank;
        IsTied = isTied;
        Player = player;
        Points = points;
        Buchholz = buchholz;
        GamesPlayed = gamesPlayed;
        HadBye = hadBye;
    }

    /// <summary>
    /// Shared ("1-2-2-4") ranking: players equal on points AND Buchholz get the same rank.
    /// </summary>
    public int Rank { get; }

    /// <summary>True when at least one other player has exactly the same points and Buchholz.</summary>
    public bool IsTied { get; }

    /// <summary>Rank for display, e.g. "2=" when tied.</summary>
    public string RankText => IsTied ? $"{Rank}=" : Rank.ToString();

    public Player Player { get; }

    public decimal Points { get; }

    public decimal Buchholz { get; }

    public int GamesPlayed { get; }

    public bool HadBye { get; }
}
