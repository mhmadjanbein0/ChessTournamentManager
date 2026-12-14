using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Exceptions;

namespace ChessTournamentManager.Core.Models;

/// <summary>
/// One board of a round: either a game between two players or a bye.
///
/// A bye is represented explicitly: <see cref="BlackPlayerId"/> is null,
/// <see cref="IsBye"/> is true and the result is always <see cref="MatchResult.Bye"/>.
/// Use the factory methods <see cref="CreateGame"/> and <see cref="CreateBye"/>
/// so that a match is always created in a valid state.
/// </summary>
public class Match
{
    /// <summary>Points for a win (also used for a bye in version 1).</summary>
    public const decimal WinPoints = 1m;
    public const decimal DrawPoints = 0.5m;
    public const decimal LossPoints = 0m;
    public const decimal ByePoints = 1m;

    private Match(int roundNumber, int boardNumber, int whitePlayerId, int? blackPlayerId, MatchResult result)
    {
        if (roundNumber <= 0)
        {
            throw new TournamentRuleException("The round number must be positive.");
        }

        if (boardNumber <= 0)
        {
            throw new TournamentRuleException("The board number must be positive.");
        }

        if (blackPlayerId == whitePlayerId)
        {
            throw new TournamentRuleException("A player cannot play against himself or herself.");
        }

        RoundNumber = roundNumber;
        BoardNumber = boardNumber;
        WhitePlayerId = whitePlayerId;
        BlackPlayerId = blackPlayerId;
        Result = result;
    }

    /// <summary>Creates a normal game. Its result starts as <see cref="MatchResult.None"/>.</summary>
    public static Match CreateGame(int roundNumber, int boardNumber, int whitePlayerId, int blackPlayerId)
    {
        return new Match(roundNumber, boardNumber, whitePlayerId, blackPlayerId, MatchResult.None);
    }

    /// <summary>Creates a bye. A bye is complete automatically (result = Bye, 1 point).</summary>
    public static Match CreateBye(int roundNumber, int boardNumber, int playerId)
    {
        return new Match(roundNumber, boardNumber, playerId, null, MatchResult.Bye);
    }

    /// <summary>
    /// A readable identifier such as "R2-B3" (round 2, board 3). It is calculated,
    /// so it is always unique inside a tournament and never needs to be stored.
    /// </summary>
    public string Id => $"R{RoundNumber}-B{BoardNumber}";

    public int RoundNumber { get; }

    public int BoardNumber { get; }

    /// <summary>The player with the white pieces, or the player receiving the bye.</summary>
    public int WhitePlayerId { get; }

    /// <summary>The player with the black pieces; null for a bye.</summary>
    public int? BlackPlayerId { get; }

    public MatchResult Result { get; private set; }

    public bool IsBye => BlackPlayerId == null;

    /// <summary>True when the board has a valid final result.</summary>
    public bool HasResult => Result != MatchResult.None;

    /// <summary>
    /// Records or corrects the result of a game.
    /// Only WhiteWin, Draw and BlackWin are accepted, and never for a bye.
    /// </summary>
    public void SetResult(MatchResult result)
    {
        if (IsBye)
        {
            throw new TournamentRuleException("A bye has no game result to enter: it is always worth 1 point automatically.");
        }

        if (result != MatchResult.WhiteWin && result != MatchResult.Draw && result != MatchResult.BlackWin)
        {
            throw new TournamentRuleException("Invalid result. Choose White wins (1-0), Draw (½-½) or Black wins (0-1).");
        }

        Result = result;
    }

    public bool Involves(int playerId) => WhitePlayerId == playerId || BlackPlayerId == playerId;

    /// <summary>Returns the opponent of the given player, or null for a bye.</summary>
    public int? GetOpponentId(int playerId)
    {
        if (playerId == WhitePlayerId)
        {
            return BlackPlayerId;
        }

        if (playerId == BlackPlayerId)
        {
            return WhitePlayerId;
        }

        throw new ArgumentException($"Player {playerId} does not play in match {Id}.", nameof(playerId));
    }

    /// <summary>
    /// Points earned by the given player in this match. A game without a result gives 0
    /// (it is not finished yet), a bye gives <see cref="ByePoints"/>.
    /// </summary>
    public decimal GetPointsFor(int playerId)
    {
        bool isWhite = playerId == WhitePlayerId;
        if (!isWhite && playerId != BlackPlayerId)
        {
            throw new ArgumentException($"Player {playerId} does not play in match {Id}.", nameof(playerId));
        }

        return Result switch
        {
            MatchResult.Bye => ByePoints,
            MatchResult.Draw => DrawPoints,
            MatchResult.WhiteWin => isWhite ? WinPoints : LossPoints,
            MatchResult.BlackWin => isWhite ? LossPoints : WinPoints,
            _ => 0m
        };
    }

    /// <summary>Short text for the result, e.g. "1 - 0", "½ - ½", "BYE".</summary>
    public string ResultText => ResultToText(Result);

    public static string ResultToText(MatchResult result) => result switch
    {
        MatchResult.WhiteWin => "1 - 0",
        MatchResult.Draw => "½ - ½",
        MatchResult.BlackWin => "0 - 1",
        MatchResult.Bye => "BYE (+1)",
        _ => "—"
    };
}
