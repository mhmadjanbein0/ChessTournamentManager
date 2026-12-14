using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Exceptions;
using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.Tests;

/// <summary>Points for win / draw / loss / bye.</summary>
public class ScoringTests
{
    [Fact]
    public void WhiteWin_GivesOnePointToWhiteAndZeroToBlack()
    {
        Match match = Match.CreateGame(1, 1, whitePlayerId: 1, blackPlayerId: 2);
        match.SetResult(MatchResult.WhiteWin);

        Assert.Equal(1m, match.GetPointsFor(1));
        Assert.Equal(0m, match.GetPointsFor(2));
    }

    [Fact]
    public void BlackWin_GivesOnePointToBlackAndZeroToWhite()
    {
        Match match = Match.CreateGame(1, 1, 1, 2);
        match.SetResult(MatchResult.BlackWin);

        Assert.Equal(0m, match.GetPointsFor(1));
        Assert.Equal(1m, match.GetPointsFor(2));
    }

    [Fact]
    public void Draw_GivesHalfAPointToEachPlayer()
    {
        Match match = Match.CreateGame(1, 1, 1, 2);
        match.SetResult(MatchResult.Draw);

        Assert.Equal(0.5m, match.GetPointsFor(1));
        Assert.Equal(0.5m, match.GetPointsFor(2));
    }

    [Fact]
    public void Bye_GivesOnePointAndIsCompleteAutomatically()
    {
        Match bye = Match.CreateBye(1, 3, playerId: 5);

        Assert.True(bye.IsBye);
        Assert.True(bye.HasResult);
        Assert.Equal(MatchResult.Bye, bye.Result);
        Assert.Equal(1m, bye.GetPointsFor(5));
    }

    [Fact]
    public void GameWithoutResult_GivesNoPointsAndIsNotComplete()
    {
        Match match = Match.CreateGame(1, 1, 1, 2);

        Assert.False(match.HasResult);
        Assert.Equal(0m, match.GetPointsFor(1));
    }

    [Fact]
    public void EnteringAResultForABye_IsRejected()
    {
        Match bye = Match.CreateBye(1, 1, 1);

        Assert.Throws<TournamentRuleException>(() => bye.SetResult(MatchResult.WhiteWin));
    }

    [Theory]
    [InlineData(MatchResult.None)]
    [InlineData(MatchResult.Bye)]
    [InlineData((MatchResult)99)]
    public void InvalidResultForAGame_IsRejected(MatchResult invalid)
    {
        Match match = Match.CreateGame(1, 1, 1, 2);

        Assert.Throws<TournamentRuleException>(() => match.SetResult(invalid));
    }

    [Fact]
    public void ParticipantPoints_AreTheSumOfAllRecordedResults()
    {
        // 3 players, 2 rounds. R1: P1-P2 1-0, P3 bye. R2: P3-P1 draw, P2 bye.
        Tournament t = TestData.CreateTournament(3, 2);
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteWin), ("P3", null, MatchResult.Bye));
        TestData.AddManualRound(t, ("P3", "P1", MatchResult.Draw), ("P2", null, MatchResult.Bye));

        var points = t.GetParticipants().ToDictionary(p => p.Player.FullName, p => p.Points);

        Assert.Equal(1.5m, points["P1"]); // win + draw
        Assert.Equal(1.0m, points["P2"]); // loss + bye
        Assert.Equal(1.5m, points["P3"]); // bye + draw
    }
}
