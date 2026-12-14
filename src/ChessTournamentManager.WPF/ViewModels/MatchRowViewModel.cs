using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// One read-only row of the Pairings table (player names instead of IDs).
/// </summary>
public class MatchRowViewModel
{
    public MatchRowViewModel(Match match, Tournament tournament)
    {
        Match = match;
        WhiteText = Describe(tournament.GetPlayer(match.WhitePlayerId));
        BlackText = match.BlackPlayerId == null
            ? "Bye"
            : Describe(tournament.GetPlayer(match.BlackPlayerId.Value));
    }

    public Match Match { get; }

    public int BoardNumber => Match.BoardNumber;

    public bool IsBye => Match.IsBye;

    public string WhiteText { get; }

    public string BlackText { get; }

    public string ResultText => Match.ResultText;

    private static string Describe(Player player) => $"{player.FullName} ({player.Rating})";
}
