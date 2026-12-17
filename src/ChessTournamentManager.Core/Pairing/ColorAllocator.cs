using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.Core.Pairing;

/// <summary>
/// How much a player wants a given colour in the next round.
/// </summary>
public enum PreferenceStrength
{
    /// <summary>No games played yet: no preference.</summary>
    None = 0,

    /// <summary>Colours are balanced: the player would like to alternate from the last game.</summary>
    Mild = 1,

    /// <summary>The player has one colour more than the other.</summary>
    Strong = 2,

    /// <summary>Two colours more than the other, or the same colour in the last two games.</summary>
    Absolute = 3
}

/// <summary>The colour a player would like next, and how strongly.</summary>
public record ColorPreference(PieceColor? Color, PreferenceStrength Strength)
{
    public static readonly ColorPreference NoPreference = new(null, PreferenceStrength.None);
}

/// <summary>
/// Chooses which player of a pair gets White. Rules (simplified from common Swiss practice):
/// <list type="number">
///   <item>If the two players want different colours, both get what they want.</item>
///   <item>If they want the same colour, the stronger preference wins;
///         if equally strong, the higher-ranked player wins.</item>
///   <item>If only one player has a preference, that player gets it.</item>
///   <item>If nobody has a preference (e.g. round 1), colours alternate by board:
///         the higher-ranked player gets White on boards 1, 3, 5... and Black on 2, 4, 6...</item>
/// </list>
/// Byes do not count as a colour.
/// </summary>
public static class ColorAllocator
{
    public static ColorPreference GetPreference(TournamentParticipant participant)
    {
        IReadOnlyList<PieceColor> history = participant.ColorHistory;
        if (history.Count == 0)
        {
            return ColorPreference.NoPreference;
        }

        int balance = participant.ColorBalance;
        PieceColor last = history[^1];

        if (balance >= 2)
        {
            return new ColorPreference(PieceColor.Black, PreferenceStrength.Absolute);
        }

        if (balance <= -2)
        {
            return new ColorPreference(PieceColor.White, PreferenceStrength.Absolute);
        }

        if (history.Count >= 2 && history[^2] == last)
        {
            return new ColorPreference(Opposite(last), PreferenceStrength.Absolute);
        }

        if (balance == 1)
        {
            return new ColorPreference(PieceColor.Black, PreferenceStrength.Strong);
        }

        if (balance == -1)
        {
            return new ColorPreference(PieceColor.White, PreferenceStrength.Strong);
        }

        return new ColorPreference(Opposite(last), PreferenceStrength.Mild);
    }

    /// <summary>
    /// How badly two players' colour wishes clash if they are paired together:
    /// 0 = no clash (different wishes, or someone has no wish);
    /// otherwise the strength of the wish that will NOT be satisfied
    /// (1 = mild, 2 = strong, 3 = absolute, i.e. both absolutely need the same colour).
    /// The Swiss strategy tries opponents with a lower clash level first.
    /// </summary>
    public static int GetConflictLevel(TournamentParticipant a, TournamentParticipant b)
    {
        ColorPreference prefA = GetPreference(a);
        ColorPreference prefB = GetPreference(b);

        if (prefA.Color == null || prefB.Color == null || prefA.Color != prefB.Color)
        {
            return 0;
        }

        // Both want the same colour: the weaker wish is the one that will be refused.
        return (int)(prefA.Strength < prefB.Strength ? prefA.Strength : prefB.Strength);
    }

    /// <summary>
    /// Returns the pairing with colours assigned.
    /// </summary>
    /// <param name="higher">The higher-ranked player of the pair.</param>
    /// <param name="lower">The lower-ranked player of the pair.</param>
    /// <param name="boardIndex">0 for board 1, 1 for board 2, ... (used when nobody has a preference).</param>
    public static BoardPairing AssignColors(TournamentParticipant higher, TournamentParticipant lower, int boardIndex)
    {
        ColorPreference higherPreference = GetPreference(higher);
        ColorPreference lowerPreference = GetPreference(lower);
        PieceColor higherColor = ChooseColorForHigher(higherPreference, lowerPreference, boardIndex);

        // Rematch (only possible when the tournament allows it): reverse the colours of
        // their last game, unless that breaks an absolute colour need of either player.
        PieceColor? lastTime = higher.LastColorAgainst(lower.PlayerId);
        if (lastTime != null && Opposite(lastTime.Value) != higherColor)
        {
            PieceColor reversed = Opposite(lastTime.Value);
            bool higherRefuses = higherPreference.Strength == PreferenceStrength.Absolute && higherPreference.Color != reversed;
            bool lowerRefuses = lowerPreference.Strength == PreferenceStrength.Absolute && lowerPreference.Color != Opposite(reversed);
            if (!higherRefuses && !lowerRefuses)
            {
                higherColor = reversed;
            }
        }

        return higherColor == PieceColor.White
            ? new BoardPairing(higher.PlayerId, lower.PlayerId)
            : new BoardPairing(lower.PlayerId, higher.PlayerId);
    }

    private static PieceColor ChooseColorForHigher(ColorPreference higher, ColorPreference lower, int boardIndex)
    {
        bool higherHasPreference = higher.Color != null;
        bool lowerHasPreference = lower.Color != null;

        if (!higherHasPreference && !lowerHasPreference)
        {
            return boardIndex % 2 == 0 ? PieceColor.White : PieceColor.Black;
        }

        if (!lowerHasPreference)
        {
            return higher.Color!.Value;
        }

        if (!higherHasPreference)
        {
            return Opposite(lower.Color!.Value);
        }

        if (higher.Color != lower.Color)
        {
            return higher.Color!.Value; // both players are satisfied
        }

        // Same wish: the stronger preference wins, the higher-ranked player wins a tie.
        return lower.Strength > higher.Strength
            ? Opposite(lower.Color!.Value)
            : higher.Color!.Value;
    }

    private static PieceColor Opposite(PieceColor color) =>
        color == PieceColor.White ? PieceColor.Black : PieceColor.White;
}
