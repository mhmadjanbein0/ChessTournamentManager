using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>Small helpers shared by the round pages (pairings, results, printing).</summary>
public static class RoundHelpers
{
    /// <summary>
    /// Points of every player BEFORE the given round (as shown on a Swiss-Manager pairing list).
    /// </summary>
    public static Dictionary<int, decimal> PointsBefore(Tournament tournament, int roundNumber)
    {
        var points = tournament.Players.ToDictionary(p => p.Id, _ => 0m);
        foreach (Match match in tournament.Rounds.Where(r => r.Number < roundNumber).SelectMany(r => r.Matches))
        {
            points[match.WhitePlayerId] += match.GetPointsFor(match.WhitePlayerId);
            if (match.BlackPlayerId != null)
            {
                points[match.BlackPlayerId.Value] += match.GetPointsFor(match.BlackPlayerId.Value);
            }
        }

        return points;
    }

    /// <summary>Points written like "1½" or "2".</summary>
    public static string FormatPoints(decimal points)
    {
        decimal whole = Math.Floor(points);
        bool half = points - whole == 0.5m;
        return half ? (whole == 0 ? "½" : $"{whole:0}½") : $"{points:0}";
    }

    /// <summary>A rating for display: "–" for an unrated player.</summary>
    public static string FormatRating(int rating) => rating > 0 ? rating.ToString() : "–";
}

/// <summary>One tab of the round selector.</summary>
public record RoundTab(int Number, string Text, bool IsComplete);
