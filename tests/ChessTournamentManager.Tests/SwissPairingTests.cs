using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Exceptions;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Pairing;
using ChessTournamentManager.Core.Services;

namespace ChessTournamentManager.Tests;

/// <summary>Swiss pairing: first round, score groups, rematches, colours, byes, failures.</summary>
public class SwissPairingTests
{
    private readonly TournamentService _service = TestData.CreateService();

    private static string Name(Tournament t, int id) => t.GetPlayer(id).FullName;

    private static List<(string White, string? Black)> Boards(Tournament t, Round round) =>
        round.Matches.Select(m => (Name(t, m.WhitePlayerId), m.BlackPlayerId == null ? null : Name(t, m.BlackPlayerId.Value)))
            .ToList();

    [Fact]
    public void FirstRound_PairsTopHalfAgainstBottomHalfByRating_WithAlternatingColours()
    {
        Tournament t = TestData.CreateTournament(8, 3); // P1 strongest ... P8 weakest

        Round round = _service.GenerateNextRound(t);

        // 1-5, 2-6, 3-7, 4-8; the stronger player has White on boards 1 and 3.
        Assert.Equal(new (string, string?)[]
        {
            ("P1", "P5"),
            ("P6", "P2"),
            ("P3", "P7"),
            ("P8", "P4")
        }, Boards(t, round));
    }

    [Fact]
    public void FirstRound_IsDeterministicWhenRatingsAreEqual()
    {
        var t = new Tournament("Equal", null, new DateTime(2025, 1, 1), 1);
        t.AddPlayer("Dana", 1500);
        t.AddPlayer("Adam", 1500);
        t.AddPlayer("Carl", 1500);
        t.AddPlayer("Bob", 1500);
        t.Start();

        Round round = _service.GenerateNextRound(t);

        // Equal ratings are ordered by name: Adam, Bob, Carl, Dana -> Adam-Carl, Bob-Dana.
        Assert.Equal(new (string, string?)[] { ("Adam", "Carl"), ("Dana", "Bob") }, Boards(t, round));
    }

    [Fact]
    public void BoardNumbers_StartAtOneAndAreConsecutive_WithTheByeLast()
    {
        Tournament t = TestData.CreateTournament(7, 3);

        Round round = _service.GenerateNextRound(t);

        Assert.Equal(Enumerable.Range(1, 4), round.Matches.Select(m => m.BoardNumber));
        Assert.True(round.Matches.Last().IsBye);
    }

    [Fact]
    public void LaterRound_PairsPlayersInsideTheirScoreGroup()
    {
        Tournament t = TestData.CreateTournament(8, 3);
        _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t); // P1-P4 have 1 point, P5-P8 have 0

        Dictionary<int, decimal> pointsBeforeRound2 = PointsById(t);

        Round round2 = _service.GenerateNextRound(t);

        // Winners play winners, losers play losers.
        Assert.All(round2.Matches, m =>
            Assert.Equal(pointsBeforeRound2[m.WhitePlayerId], pointsBeforeRound2[m.BlackPlayerId!.Value]));
    }

    [Fact]
    public void LaterRound_WithOddScoreGroup_FloatsOnePlayerToTheNearestGroup()
    {
        // 6 players, round 1 all decisive (3 winners, 3 losers): one winner must meet a loser.
        Tournament t = TestData.CreateTournament(6, 3);
        _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t);

        Dictionary<int, decimal> pointsBeforeRound2 = PointsById(t);

        Round round2 = _service.GenerateNextRound(t);

        int mixedGames = round2.Matches.Count(m =>
            pointsBeforeRound2[m.WhitePlayerId] != pointsBeforeRound2[m.BlackPlayerId!.Value]);
        Assert.Equal(1, mixedGames);
    }

    private static Dictionary<int, decimal> PointsById(Tournament t) =>
        t.GetParticipants().ToDictionary(p => p.PlayerId, p => p.Points);

    [Fact]
    public void NoPlayersMeetTwice_DuringACompleteTournament()
    {
        Tournament t = TestData.CreateTournament(10, 7);

        for (int r = 0; r < 7; r++)
        {
            _service.GenerateNextRound(t);
            if (r % 2 == 0)
            {
                TestData.HigherRatedWins(t);
            }
            else
            {
                TestData.AllDraws(t);
            }
        }

        var meetings = new HashSet<(int, int)>();
        foreach (Match m in t.Rounds.SelectMany(r => r.Matches).Where(m => !m.IsBye))
        {
            var key = (Math.Min(m.WhitePlayerId, m.BlackPlayerId!.Value), Math.Max(m.WhitePlayerId, m.BlackPlayerId.Value));
            Assert.True(meetings.Add(key), $"Players {key.Item1} and {key.Item2} met twice.");
        }
    }

    [Fact]
    public void ColourBalance_PlayersAlternateColoursWhenPossible()
    {
        Tournament t = TestData.CreateTournament(8, 3);
        Round round1 = _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t);

        Round round2 = _service.GenerateNextRound(t);

        // In this scenario every player can receive the other colour in round 2.
        foreach (Player player in t.Players)
        {
            bool whiteInRound1 = round1.Matches.Single(m => m.Involves(player.Id)).WhitePlayerId == player.Id;
            bool whiteInRound2 = round2.Matches.Single(m => m.Involves(player.Id)).WhitePlayerId == player.Id;
            Assert.NotEqual(whiteInRound1, whiteInRound2);
        }
    }

    [Fact]
    public void ColourBalance_StaysWithinTwoDuringATournament()
    {
        Tournament t = TestData.CreateTournament(12, 6);
        for (int r = 0; r < 6; r++)
        {
            _service.GenerateNextRound(t);
            TestData.HigherRatedWins(t);
        }

        Assert.All(t.GetParticipants(), p => Assert.InRange(p.ColorBalance, -2, 2));
    }

    [Fact]
    public void ColourAllocator_GivesEachPlayerTheColourThatImprovesTheirBalance()
    {
        // P1 had White, P2 had Black in round 1 -> P1 should get Black, P2 White.
        Tournament t = TestData.CreateTournament(4, 3);
        TestData.AddManualRound(t, ("P1", "P3", MatchResult.WhiteWin), ("P4", "P2", MatchResult.BlackWin));
        var participants = t.GetParticipants().ToDictionary(p => p.Player.FullName);

        BoardPairing pairing = ColorAllocator.AssignColors(participants["P1"], participants["P2"], boardIndex: 0);

        Assert.Equal(TestData.Id(t, "P2"), pairing.WhitePlayerId);
        Assert.Equal(TestData.Id(t, "P1"), pairing.BlackPlayerId);
    }

    [Fact]
    public void OddNumberOfPlayers_TheLowestRankedPlayerReceivesTheBye()
    {
        Tournament t = TestData.CreateTournament(5, 3);

        Round round = _service.GenerateNextRound(t);

        Assert.Equal("P5", Name(t, round.ByeMatch!.WhitePlayerId));
        Assert.Single(round.Matches, m => m.IsBye);
    }

    [Fact]
    public void OddNumberOfPlayers_NoPlayerReceivesTwoByes_AndTheByeGoesToTheLowestEligible()
    {
        Tournament t = TestData.CreateTournament(5, 4);
        var byeReceivers = new List<int>();

        for (int r = 0; r < 4; r++)
        {
            // Expected: lowest-ranked (pairing order) player who has not had a bye yet.
            List<TournamentParticipant> ranked = SwissPairingStrategy.RankForPairing(t.GetParticipants());
            int expected = ranked.Last(p => !p.HasReceivedBye).PlayerId;

            Round round = _service.GenerateNextRound(t);
            byeReceivers.Add(round.ByeMatch!.WhitePlayerId);
            Assert.Equal(expected, round.ByeMatch.WhitePlayerId);

            TestData.HigherRatedWins(t);
        }

        Assert.Equal(4, byeReceivers.Distinct().Count());
    }

    [Fact]
    public void Bye_IsRefused_WhenEveryPlayerAlreadyHadOne()
    {
        // Built directly from participant histories: every player already received a bye.
        var participants = new List<TournamentParticipant>();
        for (int id = 1; id <= 3; id++)
        {
            var participant = new TournamentParticipant(new Player(id, $"P{id}", 1500));
            participant.AddMatch(Match.CreateBye(id, 1, id));
            participants.Add(participant);
        }

        PairingResult result = new TestableSwissStrategy().Pair(participants, roundNumber: 4);

        Assert.False(result.IsSuccess);
        Assert.Contains("already received", result.ErrorMessage);
    }

    [Fact]
    public void NoValidPairing_FailsSafelyWithAClearMessage_AndAddsNoRound()
    {
        // 6 players. Rounds 1-3 pair {P1,P2,P3} only against {P4,P5,P6}.
        // The only unplayed games are then P1-P2, P1-P3, P2-P3 and P4-P5, P4-P6, P5-P6:
        // two triangles, which cannot be split into pairs -> round 4 is impossible.
        Tournament t = TestData.CreateTournament(6, 5);
        TestData.AddManualRound(t, ("P1", "P4", MatchResult.Draw), ("P2", "P5", MatchResult.Draw), ("P3", "P6", MatchResult.Draw));
        TestData.AddManualRound(t, ("P5", "P1", MatchResult.Draw), ("P6", "P2", MatchResult.Draw), ("P4", "P3", MatchResult.Draw));
        TestData.AddManualRound(t, ("P1", "P6", MatchResult.Draw), ("P2", "P4", MatchResult.Draw), ("P3", "P5", MatchResult.Draw));

        var ex = Assert.Throws<PairingFailedException>(() => _service.GenerateNextRound(t));

        Assert.Contains("No valid pairing", ex.Message);
        Assert.Equal(3, t.Rounds.Count);
    }

    [Fact]
    public void NextRound_CannotBeGenerated_BeforeTheCurrentRoundIsComplete()
    {
        Tournament t = TestData.CreateTournament(4, 3);
        _service.GenerateNextRound(t);

        var ex = Assert.Throws<TournamentRuleException>(() => _service.GenerateNextRound(t));
        Assert.Contains("not complete", ex.Message);

        PairingResult direct = _service.PairingStrategy.GeneratePairings(t);
        Assert.False(direct.IsSuccess);
        Assert.Single(t.Rounds);
    }

    [Fact]
    public void Rounds_CannotBeGeneratedBeyondTheConfiguredNumber()
    {
        Tournament t = TestData.CreateTournament(4, 1);
        _service.GenerateNextRound(t);
        TestData.HigherRatedWins(t);

        Assert.Throws<TournamentRuleException>(() => _service.GenerateNextRound(t));
    }

    [Fact]
    public void RandomTournaments_AlwaysProduceValidRounds_OrFailSafely()
    {
        var random = new Random(12345); // fixed seed: the test is deterministic
        var results = new[] { MatchResult.WhiteWin, MatchResult.Draw, MatchResult.BlackWin };

        for (int players = 4; players <= 15; players++)
        {
            int rounds = Math.Min(players - 1, 7);
            Tournament t = TestData.CreateTournament(players, rounds);

            for (int r = 0; r < rounds; r++)
            {
                try
                {
                    _service.GenerateNextRound(t);
                }
                catch (PairingFailedException)
                {
                    break; // allowed: a clear failure instead of an invalid round
                }

                foreach (Match m in t.CurrentRound!.Matches.Where(m => !m.IsBye))
                {
                    t.RecordResult(r + 1, m.BoardNumber, results[random.Next(results.Length)]);
                }
            }

            AssertTournamentIsValid(t);
        }
    }

    private static void AssertTournamentIsValid(Tournament t)
    {
        var meetings = new HashSet<(int, int)>();
        var byes = new HashSet<int>();

        foreach (Round round in t.Rounds)
        {
            var inRound = new HashSet<int>();
            foreach (Match m in round.Matches)
            {
                Assert.True(inRound.Add(m.WhitePlayerId));
                if (m.IsBye)
                {
                    Assert.True(byes.Add(m.WhitePlayerId), "A player received two byes.");
                    continue;
                }

                Assert.True(inRound.Add(m.BlackPlayerId!.Value));
                var key = (Math.Min(m.WhitePlayerId, m.BlackPlayerId.Value), Math.Max(m.WhitePlayerId, m.BlackPlayerId.Value));
                Assert.True(meetings.Add(key), "Two players met twice.");
            }

            Assert.Equal(t.Players.Count, inRound.Count);
        }
    }

    /// <summary>Exposes the protected CreatePairings method for an edge-case test.</summary>
    private sealed class TestableSwissStrategy : SwissPairingStrategy
    {
        public PairingResult Pair(IReadOnlyList<TournamentParticipant> participants, int roundNumber) =>
            CreatePairings(participants, roundNumber);
    }
}
