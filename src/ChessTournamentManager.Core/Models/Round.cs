using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Exceptions;

namespace ChessTournamentManager.Core.Models;

/// <summary>
/// One round of the tournament. Composition: a round owns its matches.
/// The list of matches is fixed when the round is created; only results change later.
/// </summary>
public class Round
{
    private readonly List<Match> _matches;

    public Round(int number, IEnumerable<Match> matches, DateTime createdAt)
    {
        if (number <= 0)
        {
            throw new TournamentRuleException("The round number must be positive.");
        }

        _matches = matches.OrderBy(m => m.BoardNumber).ToList();

        if (_matches.Count == 0)
        {
            throw new TournamentRuleException($"Round {number} has no boards.");
        }

        if (_matches.Any(m => m.RoundNumber != number))
        {
            throw new TournamentRuleException($"Every match of round {number} must belong to round {number}.");
        }

        // Board numbers must be 1, 2, 3, ... without gaps or duplicates.
        for (int i = 0; i < _matches.Count; i++)
        {
            if (_matches[i].BoardNumber != i + 1)
            {
                throw new TournamentRuleException($"Round {number}: board numbers must be consecutive starting from 1.");
            }
        }

        if (_matches.Count(m => m.IsBye) > 1)
        {
            throw new TournamentRuleException($"Round {number} cannot contain more than one bye.");
        }

        // A player may appear only once in a round.
        var seen = new HashSet<int>();
        foreach (int playerId in _matches.SelectMany(GetPlayerIds))
        {
            if (!seen.Add(playerId))
            {
                throw new TournamentRuleException($"Round {number}: player {playerId} is paired more than once.");
            }
        }

        Number = number;
        CreatedAt = createdAt;
    }

    public int Number { get; }

    public DateTime CreatedAt { get; }

    public IReadOnlyList<Match> Matches => _matches;

    /// <summary>Calculated from the matches, so it can never be out of date.</summary>
    public RoundStatus Status
    {
        get
        {
            if (_matches.All(m => m.HasResult))
            {
                return RoundStatus.Completed;
            }

            return _matches.Any(m => m.HasResult && !m.IsBye) ? RoundStatus.InProgress : RoundStatus.Pending;
        }
    }

    public bool IsComplete => Status == RoundStatus.Completed;

    /// <summary>Number of real games (byes excluded) still waiting for a result.</summary>
    public int MissingResultCount => _matches.Count(m => !m.HasResult);

    public Match? ByeMatch => _matches.FirstOrDefault(m => m.IsBye);

    public Match GetMatch(int boardNumber)
    {
        return _matches.FirstOrDefault(m => m.BoardNumber == boardNumber)
            ?? throw new TournamentRuleException($"Round {Number} has no board {boardNumber}.");
    }

    public IEnumerable<int> GetPlayerIds() => _matches.SelectMany(GetPlayerIds);

    private static IEnumerable<int> GetPlayerIds(Match match)
    {
        yield return match.WhitePlayerId;
        if (match.BlackPlayerId != null)
        {
            yield return match.BlackPlayerId.Value;
        }
    }
}
