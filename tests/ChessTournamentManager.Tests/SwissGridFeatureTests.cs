using System.Text.RegularExpressions;
using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Exceptions;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Services;
using ChessTournamentManager.Core.Standings;
using ChessTournamentManager.Core.Statistics;
using ChessTournamentManager.Infrastructure.Persistence;

namespace ChessTournamentManager.Tests;

/// <summary>
/// Features added in SwissGrid (version 2): FIDE ID, forfeits, withdrawal, late entry,
/// the tie-break chain, the arbiter's decision, statistics and the file format 2.
/// </summary>
public class SwissGridFeatureTests : IDisposable
{
    private readonly TournamentService _service = TestData.CreateService();
    private readonly StandingsCalculator _calculator = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "SwissGridTests_" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    private Dictionary<string, StandingEntry> StandingsByName(Tournament t) =>
        _calculator.Calculate(t).ToDictionary(s => s.Player.FullName);

    private static TournamentParticipant Participant(Tournament t, string name) =>
        t.GetParticipants().Single(p => p.Player.FullName == name);

    // ---------------- FIDE ID ----------------

    [Fact]
    public void FideId_IsOptional_AndStored()
    {
        var t = new Tournament("Open", null, new DateTime(2026, 1, 1), 3);
        Player withId = t.AddPlayer("Alice", 2000, fideId: 12345678);
        Player withoutId = t.AddPlayer("Bob", 1900);

        Assert.Equal(12345678, withId.FideId);
        Assert.Null(withoutId.FideId);
    }

    [Fact]
    public void FideId_MustBeUnique()
    {
        var t = new Tournament("Open", null, new DateTime(2026, 1, 1), 3);
        t.AddPlayer("Alice", 2000, fideId: 12345678);

        var ex = Assert.Throws<TournamentRuleException>(() => t.AddPlayer("Bob", 1900, fideId: 12345678));
        Assert.Contains("Alice", ex.Message);
    }

    [Theory]
    [InlineData("", true, null)]
    [InlineData("  4100018 ", true, 4100018L)]
    [InlineData("12a45", false, null)]
    [InlineData("-5", false, null)]
    [InlineData("0", false, null)]
    [InlineData("12345678901", false, null)]
    public void FideId_TextIsParsed(string text, bool valid, long? expected)
    {
        Assert.Equal(valid, Player.TryParseFideId(text, out long? id));
        Assert.Equal(expected, id);
    }

    // ---------------- Forfeits ----------------

    [Fact]
    public void ForfeitResults_GiveTheRightPoints()
    {
        Tournament t = TestData.CreateTournament(6, 2);
        TestData.AddManualRound(t,
            ("P1", "P2", MatchResult.WhiteForfeitWin),
            ("P3", "P4", MatchResult.BlackForfeitWin),
            ("P5", "P6", MatchResult.DoubleForfeit));

        Assert.Equal(1m, Participant(t, "P1").Points);
        Assert.Equal(0m, Participant(t, "P2").Points);
        Assert.Equal(0m, Participant(t, "P3").Points);
        Assert.Equal(1m, Participant(t, "P4").Points);
        Assert.Equal(0m, Participant(t, "P5").Points);
        Assert.Equal(0m, Participant(t, "P6").Points);
        Assert.Equal("+ / -", t.Rounds[0].GetMatch(1).ResultText);
    }

    [Fact]
    public void AForfeit_HasNoColour_IsNotAPlayedGame_ButBlocksARematch()
    {
        Tournament t = TestData.CreateTournament(4, 2);
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteForfeitWin), ("P3", "P4", MatchResult.Draw));

        TournamentParticipant p1 = Participant(t, "P1");
        Assert.Empty(p1.ColorHistory);
        Assert.Empty(p1.PlayedGames);
        Assert.True(p1.HasPlayed(TestData.Id(t, "P2")));
        Assert.True(p1.HasForfeitWin);
    }

    [Fact]
    public void AForfeitWinner_DoesNotGetTheBye_WhenSomeoneElseCan()
    {
        // 3 players. R1: P1 wins by forfeit against P2, P3 has the bye.
        // R2: P3 already had the bye and P1 won by forfeit, so P2 must get it.
        Tournament t = TestData.CreateTournament(3, 2);
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteForfeitWin), ("P3", null, MatchResult.Bye));

        Round round2 = _service.GenerateNextRound(t);

        Assert.Equal(TestData.Id(t, "P2"), round2.ByeMatch!.WhitePlayerId);
    }

    // ---------------- Withdrawal ----------------

    [Fact]
    public void AWithdrawnPlayer_IsNotPairedAnymore_AndTheirGamesStillCount()
    {
        Tournament t = TestData.CreateTournament(5, 3);
        _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t);
        int p1 = TestData.Id(t, "P1");
        decimal pointsBefore = Participant(t, "P1").Points;

        t.WithdrawPlayer(p1);
        Round round2 = _service.GenerateNextRound(t);

        Assert.DoesNotContain(p1, round2.GetPlayerIds());
        Assert.Null(round2.ByeMatch); // 4 active players: no bye needed
        Assert.Equal(pointsBefore, Participant(t, "P1").Points);
        Assert.True(t.GetPlayer(p1).IsWithdrawn);
    }

    [Fact]
    public void AWithdrawal_CanBeCancelled_OnlyBeforeTheNextRound()
    {
        Tournament t = TestData.CreateTournament(5, 3);
        _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t);
        int p5 = TestData.Id(t, "P5");

        t.WithdrawPlayer(p5);
        t.ReinstatePlayer(p5);
        Assert.False(t.GetPlayer(p5).IsWithdrawn);

        t.WithdrawPlayer(p5);
        _service.GenerateNextRound(t);
        Assert.Throws<TournamentRuleException>(() => t.ReinstatePlayer(p5));
    }

    // ---------------- Late entry ----------------

    [Fact]
    public void ALateEntry_JoinsTheNextRound_WithZeroPoints()
    {
        Tournament t = TestData.CreateTournament(4, 3);
        _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t);

        Player late = t.AddPlayer("Late", 1800, fideId: 999);
        Round round2 = _service.GenerateNextRound(t);

        Assert.Equal(2, late.JoinedRound);
        Assert.Contains(late.Id, round2.GetPlayerIds());
        Assert.NotNull(round2.ByeMatch); // 5 players now
        Assert.DoesNotContain(late.Id, t.Rounds[0].GetPlayerIds());
    }

    [Fact]
    public void ALateEntry_CanBeDeletedBeforeBeingPaired()
    {
        Tournament t = TestData.CreateTournament(4, 3);
        _service.GenerateNextRound(t);
        Player late = t.AddPlayer("Late", 1800);

        t.RemovePlayer(late.Id);

        Assert.Equal(4, t.Players.Count);
    }

    [Fact]
    public void NoLateEntry_AfterTheLastRoundWasGenerated()
    {
        Tournament t = TestData.CreateTournament(4, 1);
        _service.GenerateNextRound(t);

        Assert.Throws<TournamentRuleException>(() => t.AddPlayer("Late", 1800));
    }

    // ---------------- Tie-breaks ----------------

    [Fact]
    public void SonnebornBerger_AndBuchholzCut1_HandCalculated()
    {
        // R1: P1-P2 1-0, P3-P4 ½-½.  R2: P1-P3 ½-½, P2-P4 1-0.
        // Points: P1 1.5, P2 1, P3 1, P4 0.5.
        Tournament t = TestData.CreateTournament(4, 2);
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteWin), ("P3", "P4", MatchResult.Draw));
        TestData.AddManualRound(t, ("P1", "P3", MatchResult.Draw), ("P2", "P4", MatchResult.WhiteWin));

        var s = StandingsByName(t);

        Assert.Equal(1.5m, s["P1"].SonnebornBerger); // 1×P2(1) + ½×P3(1)
        Assert.Equal(0.5m, s["P2"].SonnebornBerger); // 0×P1 + 1×P4(0.5)
        Assert.Equal(1.0m, s["P3"].SonnebornBerger); // ½×P4(0.5) + ½×P1(1.5)
        Assert.Equal(2.0m, s["P2"].Buchholz);        // P1 1.5 + P4 0.5
        Assert.Equal(1.5m, s["P2"].BuchholzCut1);    // without the lowest (P4 0.5)

        // P2 and P3: same points, Buchholz Cut-1 and Buchholz; Sonneborn-Berger decides.
        Assert.Equal(2, s["P3"].Rank);
        Assert.Equal(3, s["P2"].Rank);
        Assert.False(s["P2"].IsTied);
    }

    [Fact]
    public void DirectEncounter_IsUsedWhenTheTiedPlayersMet()
    {
        Tournament t = TestData.CreateTournament(4, 2);
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteWin), ("P3", "P4", MatchResult.Draw));

        IReadOnlyDictionary<int, decimal>? scores = TieBreaks.DirectEncounter(
            new[] { Participant(t, "P1"), Participant(t, "P2") });

        Assert.NotNull(scores);
        Assert.Equal(1m, scores![TestData.Id(t, "P1")]);
        Assert.Equal(0m, scores[TestData.Id(t, "P2")]);
        Assert.Null(TieBreaks.DirectEncounter(new[] { Participant(t, "P1"), Participant(t, "P3") }));
    }

    [Fact]
    public void FullyEqualPlayers_ShareFirstPlace_UntilTheArbiterDecides()
    {
        // P1 and P3 both win against equal opponents: equal on every tie-break.
        Tournament t = TestData.CreateTournament(4, 1);
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteWin), ("P3", "P4", MatchResult.WhiteWin));

        Assert.Equal(2, _calculator.GetWinners(t).Count);
        Assert.Throws<TournamentRuleException>(() => t.SetPlayoffWinner(TestData.Id(t, "P3"))); // not finished yet

        t.Complete();
        Assert.Throws<TournamentRuleException>(() => t.SetPlayoffWinner(TestData.Id(t, "P2"))); // not tied for first
        t.SetPlayoffWinner(TestData.Id(t, "P3"));

        IReadOnlyList<StandingEntry> winners = _calculator.GetWinners(t);
        Assert.Single(winners);
        Assert.Equal("P3", winners[0].Player.FullName);
        Assert.True(winners[0].DecidedByArbiter);
        Assert.Equal(2, StandingsByName(t)["P1"].Rank);
    }

    [Fact]
    public void TheArbiterDecision_IsRefusedWhenFirstPlaceIsNotShared()
    {
        Tournament t = TestData.CreateTournament(4, 2);
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteWin), ("P3", "P4", MatchResult.Draw));
        TestData.AddManualRound(t, ("P1", "P3", MatchResult.WhiteWin), ("P2", "P4", MatchResult.WhiteWin));
        t.Complete();

        Assert.Throws<TournamentRuleException>(() => t.SetPlayoffWinner(TestData.Id(t, "P1")));
    }

    // ---------------- Statistics ----------------

    [Fact]
    public void Statistics_CountPlayersRatingsAndGames()
    {
        Tournament t = TestData.CreateTournament(4, 3); // ratings 2000, 1990, 1980, 1970
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteWin), ("P3", "P4", MatchResult.Draw));
        t.AddPlayer("Unrated", 0);

        TournamentStatistics stats = TournamentStatistics.Calculate(t);

        Assert.Equal(5, stats.PlayerCount);
        Assert.Equal(4, stats.RatedPlayerCount);
        Assert.Equal(1985, stats.AverageRating);
        Assert.Equal(2000, stats.HighestRating);
        Assert.Equal(1, stats.LateEntryCount);
        Assert.Equal(2, stats.GamesFinished);
        Assert.Equal(0, stats.GamesWaiting);
        Assert.Equal(2, stats.RoundsRemaining);
        Assert.Equal(4, stats.GamesNotPairedYet); // 2 rounds × (5 players / 2)
        Assert.Equal(1, stats.WhiteWins);
        Assert.Equal(1, stats.Draws);
        Assert.Equal(50.0, stats.DrawPercent);
    }

    // ---------------- Storage format 2 ----------------

    [Fact]
    public void NewInformation_SurvivesSaveAndLoad()
    {
        string path = Path.Combine(_folder, "tournament.json");
        Tournament t = TestData.CreateTournament(4, 2);
        t.UpdatePlayer(TestData.Id(t, "P1"), "P1", 2000, null, null, fideId: 4100018);
        TestData.AddManualRound(t, ("P1", "P2", MatchResult.WhiteWin), ("P3", "P4", MatchResult.WhiteWin));
        t.WithdrawPlayer(TestData.Id(t, "P4"));
        Player late = t.AddPlayer("Late", 1500);
        TestData.AddManualRound(t, ("P1", "P3", MatchResult.BlackForfeitWin), ("P2", "Late", MatchResult.Draw));
        t.Complete();

        new JsonTournamentRepository(path).Save(t);
        Tournament loaded = new JsonTournamentRepository(path).Load();

        Assert.Equal(4100018, loaded.GetPlayer(TestData.Id(t, "P1")).FideId);
        Assert.Equal(1, loaded.GetPlayer(TestData.Id(t, "P4")).WithdrawnAfterRound);
        Assert.Equal(2, loaded.GetPlayer(late.Id).JoinedRound);
        Assert.Equal(MatchResult.BlackForfeitWin, loaded.Rounds[1].GetMatch(1).Result);
        Assert.Equal(TournamentStatus.Completed, loaded.Status);
    }

    [Fact]
    public void AFileFromVersion1_StillLoads()
    {
        string path = Path.Combine(_folder, "tournament.json");
        Tournament t = TestData.CreateTournament(4, 2);
        _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t);
        new JsonTournamentRepository(path).Save(t);

        // Turn the file into a format-1 file: version 1 and none of the new fields.
        string json = File.ReadAllText(path).Replace("\"SchemaVersion\": 2", "\"SchemaVersion\": 1");
        json = Regex.Replace(json, ",\\s*\"(FideId|JoinedRound|WithdrawnAfterRound|PlayoffWinnerId)\": [^,\\r\\n}]*", string.Empty);
        Assert.DoesNotContain("JoinedRound", json);
        File.WriteAllText(path, json);

        Tournament loaded = new JsonTournamentRepository(path).Load();

        Assert.Equal(4, loaded.Players.Count);
        Assert.All(loaded.Players, p => Assert.Equal(1, p.JoinedRound));
        Assert.True(loaded.Rounds[0].IsComplete);
    }

    [Fact]
    public void TheVersion1File_IsCopiedOnFirstStart()
    {
        string legacy = Path.Combine(_folder, "old", "tournament.json");
        string current = Path.Combine(_folder, "new", "tournament.json");
        Directory.CreateDirectory(Path.GetDirectoryName(legacy)!);
        File.WriteAllText(legacy, "{}");

        Assert.True(JsonTournamentRepository.TryImportLegacyFile(current, legacy));
        Assert.True(File.Exists(current));
        Assert.True(File.Exists(legacy));
        Assert.False(JsonTournamentRepository.TryImportLegacyFile(current, legacy)); // only once
    }
}
