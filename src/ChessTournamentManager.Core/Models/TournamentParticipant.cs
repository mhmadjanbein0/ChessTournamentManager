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

    public TournamentParticipant(Player player)
    {
        Player = player;
    }

    public Player Player { get; }

    public int PlayerId => Player.Id;

    /// <summary>Points from all recorded results (win 1, draw 0.5, loss 0, bye 1).</summary>
    public decimal Points { get; private set; }

    /// <summary>Opponents actually met over the board (a bye is not an opponent).</summary>
    public IReadOnlyList<int> OpponentIds => _opponentIds;

    /// <summary>Colours played, in round order. Byes are not included.</summary>
    public IReadOnlyList<PieceColor> ColorHistory => _colorHistory;

    public bool HasReceivedBye { get; private set; }

    public int WhiteCount => _colorHistory.Count(c => c == PieceColor.White);

    public int BlackCount => _colorHistory.Count(c => c == PieceColor.Black);

    /// <summary>Whites minus blacks. Positive = played White more often.</summary>
    public int ColorBalance => WhiteCount - BlackCount;

    public bool HasPlayed(int opponentId) => _opponentIds.Contains(opponentId);

    /// <summary>Adds one match of this player to the history.</summary>
    internal void AddMatch(Match match)
    {
        Points += match.GetPointsFor(PlayerId);

        if (match.IsBye)
        {
            HasReceivedBye = true;
            return;
        }

        _opponentIds.Add(match.GetOpponentId(PlayerId)!.Value);
        _colorHistory.Add(match.WhitePlayerId == PlayerId ? PieceColor.White : PieceColor.Black);
    }
}
