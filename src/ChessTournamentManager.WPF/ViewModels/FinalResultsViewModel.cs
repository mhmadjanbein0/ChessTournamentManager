using System.Collections.ObjectModel;
using System.Windows.Input;
using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Standings;
using ChessTournamentManager.WPF.Services;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Final Results screen (only for a completed tournament): the winner, the final standings
/// with every tie-break and a summary. When first place is still shared after every
/// tie-break, the arbiter records who won the play-off (or the drawing of lots).
/// </summary>
public class FinalResultsViewModel : PageViewModel
{
    private string _winnerText = string.Empty;
    private string _winnerDetails = string.Empty;
    private string _summaryText = string.Empty;
    private Player? _selectedPlayoffWinner;

    public FinalResultsViewModel(TournamentSession session, IDialogService dialogs, Action<PageKind> navigate)
        : base(session, dialogs, navigate)
    {
        DecideWinnerCommand = new RelayCommand(DecideWinner, () => NeedsArbiterDecision && SelectedPlayoffWinner != null);
        CancelDecisionCommand = new RelayCommand(CancelDecision, () => Tournament?.PlayoffWinnerId != null);
        PrintCommand = new RelayCommand(Print, () => Standings.Count > 0);
    }

    public override string Title => "Final Results";

    public override string Icon => "\uE734";

    public override PageKind Kind => PageKind.FinalResults;

    public override bool IsAvailable => Tournament?.Status == TournamentStatus.Completed;

    public ICommand DecideWinnerCommand { get; }

    public ICommand CancelDecisionCommand { get; }

    public ICommand PrintCommand { get; }

    public ObservableCollection<StandingEntry> Standings { get; } = new();

    /// <summary>The players still equal for first place (the arbiter chooses one).</summary>
    public ObservableCollection<Player> TiedForFirst { get; } = new();

    public bool NeedsArbiterDecision { get; private set; }

    public bool HasArbiterDecision => Tournament?.PlayoffWinnerId != null;

    public Player? SelectedPlayoffWinner
    {
        get => _selectedPlayoffWinner;
        set => SetProperty(ref _selectedPlayoffWinner, value);
    }

    public string Explanation => StandingsViewModel.TieBreakExplanation;

    public string WinnerLabel { get; private set; } = "WINNER";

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
        TiedForFirst.Clear();
        Tournament? tournament = Tournament;
        if (tournament == null || tournament.Status != TournamentStatus.Completed)
        {
            WinnerText = WinnerDetails = SummaryText = string.Empty;
            NeedsArbiterDecision = false;
            return;
        }

        IReadOnlyList<StandingEntry> standings = Session.Standings.Calculate(tournament);
        foreach (StandingEntry entry in standings)
        {
            Standings.Add(entry);
        }

        List<StandingEntry> winners = standings.Where(s => s.Rank == 1).ToList();
        StandingEntry first = winners[0];
        NeedsArbiterDecision = winners.Count > 1;

        if (NeedsArbiterDecision)
        {
            foreach (StandingEntry entry in winners)
            {
                TiedForFirst.Add(entry.Player);
            }
        }

        WinnerLabel = NeedsArbiterDecision
            ? "SHARED FIRST PLACE – EQUAL ON EVERY TIE-BREAK"
            : first.DecidedByArbiter ? "WINNER (DECIDED BY THE ARBITER)" : "WINNER";
        WinnerText = string.Join(", ", winners.Select(w => w.Player.FullName));
        WinnerDetails = $"{first.Points:0.#} points · Buchholz Cut-1 {first.BuchholzCut1:0.#} · Buchholz {first.Buchholz:0.#} · " +
                        $"Sonneborn-Berger {first.SonnebornBerger:0.##}";

        var stats = Core.Statistics.TournamentStatistics.Calculate(tournament);
        string location = string.IsNullOrEmpty(tournament.Location) ? string.Empty : $", {tournament.Location}";
        SummaryText = $"{tournament.StartDate:d MMMM yyyy}{location}. {stats.PlayerCount} players, " +
                      $"{tournament.Rounds.Count} rounds, {stats.GamesPaired} games ({stats.Draws} draws, {stats.Forfeits} forfeits)" +
                      (stats.AverageRating != null ? $", average rating {stats.AverageRating}." : ".");

        SelectedPlayoffWinner = null;
        OnPropertyChanged(nameof(WinnerLabel));
        OnPropertyChanged(nameof(NeedsArbiterDecision));
        OnPropertyChanged(nameof(HasArbiterDecision));
    }

    private void DecideWinner()
    {
        Tournament? tournament = Tournament;
        Player? winner = SelectedPlayoffWinner;
        if (tournament == null || winner == null)
        {
            return;
        }

        if (Dialogs.Confirm(
                $"Record {winner.FullName} as the winner?\n\nUse this after a play-off game or a drawing of lots " +
                "between the players tied for first place.",
                "Arbiter decision"))
        {
            ApplyChange(() => tournament.SetPlayoffWinner(winner.Id), $"{winner.FullName} recorded as the winner by the arbiter.");
        }
    }

    private void CancelDecision()
    {
        Tournament? tournament = Tournament;
        if (tournament != null && Dialogs.Confirm("Cancel the arbiter's decision? First place becomes shared again.", "Arbiter decision"))
        {
            ApplyChange(() => tournament.SetPlayoffWinner(null), "The arbiter's decision was cancelled.");
        }
    }

    private void Print()
    {
        if (Tournament != null)
        {
            PrintService.PrintStandings(Tournament, Standings.ToList(), "Final standings");
        }
    }
}
