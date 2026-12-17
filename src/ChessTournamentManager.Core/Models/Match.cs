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

    /// <summary>True when the game was really played over the board (1-0, ½-½ or 0-1).</summary>
    public bool IsPlayed => Result is MatchResult.WhiteWin or MatchResult.Draw or MatchResult.BlackWin;

    /// <summary>True for +/-, -/+ and -/- (the game was not played).</summary>
    public bool IsForfeit => Result is MatchResult.WhiteForfeitWin or MatchResult.BlackForfeitWin or MatchResult.DoubleForfeit;

    /// <summary>All results an arbiter can enter for a real game (not a bye).</summary>
    public static IReadOnlyList<MatchResult> GameResults { get; } = new[]
    {
        MatchResult.WhiteWin, MatchResult.Draw, MatchResult.BlackWin,
        MatchResult.WhiteForfeitWin, MatchResult.BlackForfeitWin, MatchResult.DoubleForfeit
    };

    /// <summary>
    /// Records or corrects the result of a game.
    /// Only the <see cref="GameResults"/> are accepted, and never for a bye.
    /// </summary>
    public void SetResult(MatchResult result)
    {
        if (IsBye)
        {
            throw new TournamentRuleException("A bye has no game result to enter: it is always worth 1 point automatically.");
        }

        if (!GameResults.Contains(result))
        {
            throw new TournamentRuleException(
                "Invalid result. Choose 1-0, ½-½, 0-1, or a forfeit (+/-, -/+, -/-).");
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

    /// <summary>True when the given player won this game by forfeit (opponent did not come).</summary>
    public bool IsForfeitWinFor(int playerId) =>
        (Result == MatchResult.WhiteForfeitWin && playerId == WhitePlayerId) ||
        (Result == MatchResult.BlackForfeitWin && playerId == BlackPlayerId);

    /// <summary>True when the given player won this game over the board.</summary>
    public bool IsPlayedWinFor(int playerId) =>
        (Result == MatchResult.WhiteWin && playerId == WhitePlayerId) ||
        (Result == MatchResult.BlackWin && playerId == BlackPlayerId);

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
            MatchResult.WhiteForfeitWin => isWhite ? WinPoints : LossPoints,
            MatchResult.BlackForfeitWin => isWhite ? LossPoints : WinPoints,
            _ => 0m // None and DoubleForfeit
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
        MatchResult.WhiteForfeitWin => "+ / -",
        MatchResult.BlackForfeitWin => "- / +",
        MatchResult.DoubleForfeit => "- / -",
        _ => "—"
    };
}
