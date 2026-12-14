using System.Collections.ObjectModel;
using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Standings;
using ChessTournamentManager.WPF.Services;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Final Results screen (only for a completed tournament): winner or tied winners,
/// final standings with Buchholz, and a short tournament summary.
/// </summary>
public class FinalResultsViewModel : PageViewModel
{
    private string _winnerText = string.Empty;
    private string _winnerDetails = string.Empty;
    private string _summaryText = string.Empty;

    public FinalResultsViewModel(TournamentSession session, IDialogService dialogs, Action<PageKind> navigate)
        : base(session, dialogs, navigate)
    {
    }

    public override string Title => "Final Results";

    public override PageKind Kind => PageKind.FinalResults;

    public override bool IsAvailable => Tournament?.Status == TournamentStatus.Completed;

    public ObservableCollection<StandingEntry> Standings { get; } = new();

    public string WinnerText
    {
        get => _winnerText;
        private set => SetProperty(ref _winnerText, value);
    }

    public string WinnerDetails
    {
        get => _winnerDetails;
        private set => SetProperty(ref _winnerDetails, value);
    }

    public string SummaryText
    {
        get => _summaryText;
        private set => SetProperty(ref _summaryText, value);
    }

    public override void Refresh()
    {
        Standings.Clear();
        Tournament? tournament = Tournament;
        if (tournament == null || tournament.Status != TournamentStatus.Completed)
        {
            WinnerText = WinnerDetails = SummaryText = string.Empty;
            return;
        }

        IReadOnlyList<StandingEntry> standings = Session.Standings.Calculate(tournament);
        foreach (StandingEntry entry in standings)
        {
            Standings.Add(entry);
        }

        List<StandingEntry> winners = standings.Where(s => s.Rank == 1).ToList();
        StandingEntry first = winners[0];
        WinnerLabel = winners.Count == 1 ? "WINNER" : "SHARED FIRST PLACE";
        WinnerText = string.Join(", ", winners.Select(w => w.Player.FullName));
        WinnerDetails = $"{first.Points:0.0} points, Buchholz {first.Buchholz:0.0}";

        List<Match> allMatches = tournament.Rounds.SelectMany(r => r.Matches).ToList();
        int games = allMatches.Count(m => !m.IsBye);
        int draws = allMatches.Count(m => m.Result == MatchResult.Draw);
        string location = string.IsNullOrEmpty(tournament.Location) ? string.Empty : $", {tournament.Location}";

        SummaryText = $"{tournament.StartDate:d MMMM yyyy}{location}. " +
                      $"{tournament.Players.Count} players, {tournament.Rounds.Count} rounds, {games} games ({draws} draws).";
        OnPropertyChanged(nameof(WinnerLabel));
    }

    public string WinnerLabel { get; private set; } = "WINNER";
}
