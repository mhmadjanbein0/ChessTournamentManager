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

    /// <summary>"1 round", "5 rounds".</summary>
    public static string Count(decimal count, string word) => $"{count:0.#} {word}{(count == 1 ? string.Empty : "s")}";
}

/// <summary>A detail shown as icon + text under a page title (see the MetaRow style).</summary>
public sealed record MetaItem(string Icon, string Text)
{
    public const string Calendar = "\uE787";
    public const string Place = "\uE81D";
    public const string People = "\uE716";
    public const string Rounds = "\uE8FD";
    public const string Games = "\uE8AB";
    public const string Rating = "\uE9D9";
    public const string Done = "\uE930";
    public const string Waiting = "\uE823";
    public const string Warning = "\uE7BA";
    public const string Live = "\uE895";
}

/// <summary>A labelled value shown as a small pill (see the TagRow style), e.g. "BH 8.5".</summary>
public sealed record StatTag(string Label, string Value);

/// <summary>One tab of the round selector.</summary>
public record RoundTab(int Number, string Text, bool IsComplete);
