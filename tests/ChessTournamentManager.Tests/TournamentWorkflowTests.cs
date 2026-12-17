using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Exceptions;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Services;

namespace ChessTournamentManager.Tests;

/// <summary>Validation and state-transition rules of the tournament.</summary>
public class TournamentWorkflowTests
{
    private readonly TournamentService _service = TestData.CreateService();

    // ---------------- Details ----------------

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyTournamentName_IsRejected(string name)
    {
        Assert.Throws<TournamentRuleException>(() => new Tournament(name, null, DateTime.Today, 5));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(21)]
    public void InvalidNumberOfRounds_IsRejected(int rounds)
    {
        Assert.Throws<TournamentRuleException>(() => new Tournament("Open", null, DateTime.Today, rounds));
    }

    [Fact]
    public void Details_CannotBeChangedAfterTheStart()
    {
        Tournament t = TestData.CreateTournament(4, 3);

        Assert.Throws<TournamentRuleException>(() => t.UpdateDetails("New name", null, DateTime.Today, 3));
        Assert.Equal("Test Open", t.Name);
    }

    // ---------------- Players ----------------

    [Fact]
    public void NegativeRating_IsRejected()
    {
        Tournament t = TestData.CreateTournament(0, 1, start: false);

        Assert.Throws<TournamentRuleException>(() => t.AddPlayer("Alice", -5));
        Assert.Empty(t.Players);
    }

    [Fact]
    public void ZeroRating_IsAllowedForUnratedPlayers()
    {
        Tournament t = TestData.CreateTournament(0, 1, start: false);

        Player player = t.AddPlayer("Alice", 0);

        Assert.Equal(0, player.Rating);
    }

    [Fact]
    public void EmptyPlayerName_IsRejected()
    {
        Tournament t = TestData.CreateTournament(0, 1, start: false);

        Assert.Throws<TournamentRuleException>(() => t.AddPlayer("  ", 1500));
    }

    [Fact]
    public void DuplicatePlayerName_IsRejected_IgnoringCaseAndSpaces()
    {
        Tournament t = TestData.CreateTournament(0, 1, start: false);
        t.AddPlayer("Magnus Carlsen", 2830);

        Assert.Throws<TournamentRuleException>(() => t.AddPlayer("  magnus carlsen ", 2800));
        Assert.Single(t.Players);
    }

    [Fact]
    public void RenamingAPlayerToAnExistingName_IsRejected()
    {
        Tournament t = TestData.CreateTournament(2, 1, start: false);

        Assert.Throws<TournamentRuleException>(() => t.UpdatePlayer(TestData.Id(t, "P2"), "P1", 1500, null, null));
    }

    [Fact]
    public void PlayerIds_AreUnique_NewPlayerGetsHighestIdPlusOne()
    {
        Tournament t = TestData.CreateTournament(3, 1, start: false);
        t.RemovePlayer(TestData.Id(t, "P2"));

        Player added = t.AddPlayer("P4", 1500);

        Assert.Equal(t.Players.Count, t.Players.Select(p => p.Id).Distinct().Count());
        Assert.Equal(4, added.Id);
    }

    [Fact]
    public void Registration_IsLockedAfterTheTournamentIsCompleted()
    {
        Tournament t = TestData.CreateTournament(4, 1);
        _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t);
        t.Complete();
        int id = TestData.Id(t, "P1");

        Assert.Throws<TournamentRuleException>(() => t.AddPlayer("Late player", 1500));
        Assert.Throws<TournamentRuleException>(() => t.UpdatePlayer(id, "Changed", 1500, null, null));
        Assert.Throws<TournamentRuleException>(() => t.RemovePlayer(id));
        Assert.Throws<TournamentRuleException>(() => t.WithdrawPlayer(id));
        Assert.Equal(4, t.Players.Count);
    }

    [Fact]
    public void APairedPlayer_CannotBeDeletedAfterTheStart_OnlyWithdrawn()
    {
        Tournament t = TestData.CreateTournament(4, 3);
        _service.GenerateNextRound(t);
        int id = TestData.Id(t, "P1");

        var ex = Assert.Throws<TournamentRuleException>(() => t.RemovePlayer(id));
        Assert.Contains("Withdraw", ex.Message);
    }

    // ---------------- Start ----------------

    [Fact]
    public void TooFewPlayers_TheTournamentCannotStart()
    {
        Tournament t = TestData.CreateTournament(3, 5, start: false); // needs 6 players

        Assert.NotEmpty(t.GetStartProblems());
        Assert.Throws<TournamentRuleException>(() => t.Start());
        Assert.Equal(TournamentStatus.Setup, t.Status);
    }

    [Fact]
    public void EnoughPlayers_TheTournamentStarts()
    {
        Tournament t = TestData.CreateTournament(6, 5, start: false);

        t.Start();

        Assert.Equal(TournamentStatus.InProgress, t.Status);
    }

    [Fact]
    public void Rounds_CannotBeGeneratedBeforeTheStart()
    {
        Tournament t = TestData.CreateTournament(4, 3, start: false);

        Assert.Throws<TournamentRuleException>(() => _service.GenerateNextRound(t));
    }

    // ---------------- Rounds and results ----------------

    [Fact]
    public void ARoundWithAPlayerTwice_IsRejected()
    {
        var matches = new[]
        {
            Match.CreateGame(1, 1, 1, 2),
            Match.CreateGame(1, 2, 1, 3)
        };

        Assert.Throws<TournamentRuleException>(() => new Round(1, matches, DateTime.Now));
    }

    [Fact]
    public void ARoundWithARematch_IsRejectedByTheTournament()
    {
        Tournament t = TestData.CreateTournament(4, 3);
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.Draw), ("P3", "P4", MatchResult.Draw));

        Assert.Throws<TournamentRuleException>(() =>
            TestData.AddManualRound(t, ("P2", "P1", MatchResult.None), ("P4", "P3", MatchResult.None)));
        Assert.Single(t.Rounds);
    }

    [Fact]
    public void ARoundThatForgetsAPlayer_IsRejected()
    {
        Tournament t = TestData.CreateTournament(4, 3);

        Assert.Throws<TournamentRuleException>(() => TestData.AddManualRound(t, ("P1", "P2", MatchResult.None)));
    }

    [Fact]
    public void EnteringAResultForTheByeBoard_IsRejected()
    {
        Tournament t = TestData.CreateTournament(5, 3);
        Round round = _service.GenerateNextRound(t);

        Assert.Throws<TournamentRuleException>(() =>
            t.RecordResult(1, round.ByeMatch!.BoardNumber, MatchResult.WhiteWin));
    }

    [Fact]
    public void EnteringAnInvalidResult_IsRejected()
    {
        Tournament t = TestData.CreateTournament(4, 3);
        _service.GenerateNextRound(t);

        Assert.Throws<TournamentRuleException>(() => t.RecordResult(1, 1, MatchResult.None));
        Assert.Throws<TournamentRuleException>(() => t.RecordResult(1, 1, MatchResult.Bye));
        Assert.Throws<TournamentRuleException>(() => t.RecordResult(1, 99, MatchResult.Draw));
    }

    [Fact]
    public void RoundStatus_FollowsTheEnteredResults()
    {
        Tournament t = TestData.CreateTournament(4, 3);
        Round round = _service.GenerateNextRound(t);
        Assert.Equal(RoundStatus.Pending, round.Status);

        t.RecordResult(1, 1, MatchResult.Draw);
        Assert.Equal(RoundStatus.InProgress, round.Status);

        t.RecordResult(1, 2, MatchResult.WhiteWin);
        Assert.Equal(RoundStatus.Completed, round.Status);
    }

    [Fact]
    public void ResultsOfTheCurrentRound_CanBeCorrected()
    {
        Tournament t = TestData.CreateTournament(4, 3);
        _service.GenerateNextRound(t);
        t.RecordResult(1, 1, MatchResult.WhiteWin);

        t.RecordResult(1, 1, MatchResult.Draw);

        Assert.Equal(MatchResult.Draw, t.Rounds[0].GetMatch(1).Result);
    }

    [Fact]
    public void AnEarlierResult_CanBeCorrected_AndLaterPairingsStay()
    {
        Tournament t = TestData.CreateTournament(4, 3);
        _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t);
        Round round2 = _service.GenerateNextRound(t);
        var pairingsBefore = round2.Matches.Select(m => (m.WhitePlayerId, m.BlackPlayerId)).ToList();
        Match board1 = t.Rounds[0].GetMatch(1);
        decimal whiteBefore = t.GetParticipants().Single(p => p.PlayerId == board1.WhitePlayerId).Points;

        t.RecordResult(1, 1, MatchResult.Draw); // the arbiter fixes a wrong result

        Assert.Equal(MatchResult.Draw, board1.Result);
        Assert.Equal(whiteBefore - 0.5m, t.GetParticipants().Single(p => p.PlayerId == board1.WhitePlayerId).Points);
        Assert.Equal(pairingsBefore, round2.Matches.Select(m => (m.WhitePlayerId, m.BlackPlayerId)).ToList());
    }

    // ---------------- Completion ----------------

    [Fact]
    public void Tournament_CannotBeCompletedBeforeAllRoundsArePlayed()
    {
        Tournament t = TestData.CreateTournament(4, 2);
        _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t);

        Assert.False(t.CanComplete);
        Assert.Throws<TournamentRuleException>(() => t.Complete());
    }

    [Fact]
    public void CompletedTournament_IsReadOnly()
    {
        Tournament t = TestData.CreateTournament(4, 2);
        for (int r = 0; r < 2; r++)
        {
            _service.GenerateNextRound(t);
            TestData.HigherRatedWins(t);
        }

        t.Complete();

        Assert.Equal(TournamentStatus.Completed, t.Status);
        Assert.Throws<TournamentRuleException>(() => t.RecordResult(2, 1, MatchResult.Draw));
        Assert.Throws<TournamentRuleException>(() => _service.GenerateNextRound(t));
        Assert.Throws<TournamentRuleException>(() => t.AddPlayer("Late", 1500));
    }

    [Fact]
    public void FullTournament_RunsFromSetupToCompletion()
    {
        Tournament t = TestData.CreateTournament(7, 4);

        for (int r = 1; r <= 4; r++)
        {
            Round round = _service.GenerateNextRound(t);
            Assert.Equal(r, round.Number);
            TestData.HigherRatedWins(t);
        }

        t.Complete();

        Assert.Equal(TournamentStatus.Completed, t.Status);
        Assert.Equal(4, t.Rounds.Count);
        Assert.Equal(4m, t.GetParticipants().Single(p => p.Player.FullName == "P1").Points);
    }
}
