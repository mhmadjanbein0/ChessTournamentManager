using ChessTournamentManager.Core.Enums;

namespace ChessTournamentManager.Core.Models;

/// <summary>
/// The tournament-specific history of one player: points, opponents, colours and bye.
///
/// Keeping this separate from <see cref="Player"/> separates a person's identity
/// (name, rating...) from what happened in the tournament.
///
/// This object is NEVER saved. It is rebuilt from the recorded match results by
/// <see cref="Tournament.GetParticipants"/> whenever it is needed, so it can never
/// disagree with the results (no redundant cached data).
/// </summary>
public class TournamentParticipant
{
    private readonly List<int> _opponentIds = new();
    private readonly List<PieceColor> _colorHistory = new();
    private readonly List<PlayedGame> _playedGames = new();

    public TournamentParticipant(Player player)
    {
        Player = player;
    }

    public Player Player { get; }

    public int PlayerId => Player.Id;

    /// <summary>Points from all recorded results (win 1, draw 0.5, loss 0, bye 1).</summary>
    public decimal Points { get; private set; }

    /// <summary>
    /// Opponents this player was paired against (a bye is not an opponent). Forfeited games
    /// are included, so the two players are never paired again.
    /// </summary>
    public IReadOnlyList<int> OpponentIds => _opponentIds;

    /// <summary>Colours played, in round order. Byes and forfeited games are not included.</summary>
    public IReadOnlyList<PieceColor> ColorHistory => _colorHistory;

    public bool HasReceivedBye { get; private set; }

    /// <summary>True when the player won a game because the opponent did not come (+/-).</summary>
    public bool HasForfeitWin { get; private set; }

    /// <summary>
    /// FIDE C.04: a player who already had a bye or a forfeit win should not get the bye.
    /// (The pairing engine uses this; only "no second bye" is a hard rule.)
    /// </summary>
    public bool CanReceiveBye => !HasReceivedBye && !HasForfeitWin;

    /// <summary>Games really played over the board, with the points scored in each.</summary>
    public IReadOnlyList<PlayedGame> PlayedGames => _playedGames;

    /// <summary>Number of rounds with a board for this player (played, forfeited or bye).</summary>
    public int RoundsWithBoard { get; private set; }

    /// <summary>Games paired but still without a result (the current round).</summary>
    public int PendingGames { get; private set; }

    /// <summary>Points from rounds that were not played over the board (bye, forfeit win).</summary>
    public decimal UnplayedPoints { get; private set; }

    /// <summary>Games won over the board (forfeit wins and byes are not counted).</summary>
    public int Wins => _playedGames.Count(g => g.Points == Match.WinPoints);

    public int WhiteCount => _colorHistory.Count(c => c == PieceColor.White);

    public int BlackCount => _colorHistory.Count(c => c == PieceColor.Black);

    /// <summary>Whites minus blacks. Positive = played White more often.</summary>
    public int ColorBalance => WhiteCount - BlackCount;

    public bool HasPlayed(int opponentId) => _opponentIds.Contains(opponentId);

    /// <summary>Adds one match of this player to the history.</summary>
    internal void AddMatch(Match match)
    {
        decimal points = match.GetPointsFor(PlayerId);
        Points += points;
        RoundsWithBoard++;

        if (match.IsBye)
        {
            HasReceivedBye = true;
            UnplayedPoints += points;
            return;
        }

        int opponentId = match.GetOpponentId(PlayerId)!.Value;
        _opponentIds.Add(opponentId);

        if (match.IsForfeit)
        {
            HasForfeitWin |= match.IsForfeitWinFor(PlayerId);
            UnplayedPoints += points;
            return; // a forfeited game has no colour and does not count as played
        }

        _colorHistory.Add(match.WhitePlayerId == PlayerId ? PieceColor.White : PieceColor.Black);
        if (!match.HasResult)
        {
            PendingGames++;
        }
        else if (match.IsPlayed)
        {
            _playedGames.Add(new PlayedGame(match.RoundNumber, opponentId, points));
        }
    }
}

/// <summary>One game played over the board: the round, the opponent and the points scored.</summary>
public record PlayedGame(int RoundNumber, int OpponentId, decimal Points);

