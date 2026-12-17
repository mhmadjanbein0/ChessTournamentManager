using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Standings;

namespace ChessTournamentManager.Tests;

/// <summary>
/// Buchholz and standings, checked against small examples calculated by hand.
/// </summary>
public class BuchholzAndStandingsTests
{
    private readonly StandingsCalculator _calculator = new();

    /// <summary>
    /// 4 players, 2 rounds.
    /// R1: P1-P3 1-0, P2-P4 ½-½.   R2: P1-P2 ½-½, P3-P4 0-1.
    /// Points:   P1 = 1.5, P2 = 1, P3 = 0, P4 = 1.5
    /// Buchholz: P1 = P3 + P2 = 0 + 1     = 1
    ///           P2 = P4 + P1 = 1.5 + 1.5 = 3
    ///           P3 = P1 + P4 = 1.5 + 1.5 = 3
    ///           P4 = P2 + P3 = 1 + 0     = 1
    /// </summary>
    private static Tournament CreateHandCalculatedTournament()
    {
        Tournament t = TestData.CreateTournament(4, 2);
        TestData.AddManualRound(t, ("P1", "P3", MatchResult.WhiteWin), ("P2", "P4", MatchResult.Draw));
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.Draw), ("P3", "P4", MatchResult.BlackWin));
        return t;
    }

    private Dictionary<string, StandingEntry> StandingsByName(Tournament t) =>
        _calculator.Calculate(t).ToDictionary(s => s.Player.FullName);

    [Fact]
    public void Buchholz_IsTheSumOfTheOpponentsPoints()
    {
        var s = StandingsByName(CreateHandCalculatedTournament());

        Assert.Equal(1m, s["P1"].Buchholz);
        Assert.Equal(3m, s["P2"].Buchholz);
        Assert.Equal(3m, s["P3"].Buchholz);
        Assert.Equal(1m, s["P4"].Buchholz);
    }

    [Fact]
    public void Buchholz_UsesTheOpponentsCurrentPoints_NotThePointsAtTheTimeOfTheGame()
    {
        Tournament t = TestData.CreateTournament(4, 2);
        TestData.AddManualRound(t, ("P1", "P3", MatchResult.WhiteWin), ("P2", "P4", MatchResult.Draw));

        // After round 1, P2's only opponent (P4) has 0.5 point.
        Assert.Equal(0.5m, StandingsByName(t)["P2"].Buchholz);

        // P4 wins in round 2 and now has 1.5 points: P2's Buchholz counts all of them.
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.Draw), ("P3", "P4", MatchResult.BlackWin));
        Assert.Equal(3m, StandingsByName(t)["P2"].Buchholz);
    }

    [Fact]
    public void Buchholz_CountsAByeAsADummyOpponentWithTheOwnScore()
    {
        // 3 players. R1: P1-P2 1-0, P3 bye. R2: P3-P1 ½-½, P2 bye.
        Tournament t = TestData.CreateTournament(3, 2);
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteWin), ("P3", null, MatchResult.Bye));
        TestData.AddManualRound(t, ("P3", "P1", MatchResult.Draw), ("P2", null, MatchResult.Bye));

        var s = StandingsByName(t);

        // FIDE C.07 (2023) art. 16.4: an unplayed round counts as a game against a dummy
        // opponent who has the same final score as the player.
        Assert.Equal(2.5m, s["P1"].Buchholz); // P2 (1) + P3 (1.5)
        Assert.Equal(2.5m, s["P2"].Buchholz); // P1 (1.5) + dummy (own 1)
        Assert.Equal(3.0m, s["P3"].Buchholz); // P1 (1.5) + dummy (own 1.5)
        Assert.Equal(1, s["P2"].GamesPlayed);
        Assert.True(s["P2"].HadBye);
    }

    [Fact]
    public void Standings_AreSortedByPointsThenBuchholz()
    {
        Tournament t = TestData.CreateTournament(4, 2);
        // R1: P1-P2 1-0, P3-P4 1-0.  R2: P1-P3 ½-½, P2-P4 1-0.
        // Points: P1 1.5, P3 1.5, P2 1, P4 0.
        // Buchholz: P1 = P2(1)+P3(1.5) = 2.5 ; P3 = P4(0)+P1(1.5) = 1.5
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteWin), ("P3", "P4", MatchResult.WhiteWin));
        TestData.AddManualRound(t, ("P1", "P3", MatchResult.Draw), ("P2", "P4", MatchResult.WhiteWin));

        List<StandingEntry> standings = _calculator.Calculate(t).ToList();

        Assert.Equal(new[] { "P1", "P3", "P2", "P4" }, standings.Select(s => s.Player.FullName));
        Assert.Equal(new[] { 1, 2, 3, 4 }, standings.Select(s => s.Rank));
        Assert.All(standings, s => Assert.False(s.IsTied));
    }

    [Fact]
    public void PlayersEqualOnPointsAndBuchholz_ShareTheSameRank()
    {
        List<StandingEntry> standings = _calculator.Calculate(CreateHandCalculatedTournament()).ToList();

        // P1 and P4: 1.5 points and Buchholz 1 -> both rank 1 ("1="), next rank is 3.
        StandingEntry p1 = standings.Single(s => s.Player.FullName == "P1");
        StandingEntry p4 = standings.Single(s => s.Player.FullName == "P4");
        StandingEntry p2 = standings.Single(s => s.Player.FullName == "P2");
        StandingEntry p3 = standings.Single(s => s.Player.FullName == "P3");

        Assert.Equal(1, p1.Rank);
        Assert.Equal(1, p4.Rank);
        Assert.True(p1.IsTied);
        Assert.True(p4.IsTied);
        Assert.Equal("1=", p1.RankText);
        Assert.Equal(3, p2.Rank);
        Assert.Equal(4, p3.Rank);
        Assert.False(p2.IsTied);
    }

    [Fact]
    public void TiedPlayers_AreNotSeparatedByRating()
    {
        // P1 has a higher rating than P4, but rating is not a tie-break:
        // both are winners.
        IReadOnlyList<StandingEntry> winners = _calculator.GetWinners(CreateHandCalculatedTournament());

        Assert.Equal(2, winners.Count);
        Assert.Equal(new[] { "P1", "P4" }, winners.Select(w => w.Player.FullName).OrderBy(n => n));
    }

    [Fact]
    public void EditingAResult_UpdatesPointsAndBuchholz()
    {
        Tournament t = CreateHandCalculatedTournament();

        // Correct round 2, board 2 (P3-P4) from 0-1 to 1-0. Round 2 is the current round.
        t.RecordResult(2, 2, MatchResult.WhiteWin);
        var s = StandingsByName(t);

        Assert.Equal(1m, s["P3"].Points);
        Assert.Equal(0.5m, s["P4"].Points);
        Assert.Equal(1m + 1m, s["P1"].Buchholz);      // P3 (1) + P2 (1)
        Assert.Equal(0.5m + 1.5m, s["P2"].Buchholz);  // P4 (0.5) + P1 (1.5)
    }
}
