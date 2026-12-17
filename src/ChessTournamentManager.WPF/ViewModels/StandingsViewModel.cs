using System.Collections.ObjectModel;
using System.Windows.Input;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Standings;
using ChessTournamentManager.WPF.Services;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Live standings with every tie-break, recalculated from the results.
/// Players equal on points and on every tie-break share a rank shown as "2=".
/// </summary>
public class StandingsViewModel : PageViewModel
{
    /// <summary>The tie-break order, shown under the table and on the printout.</summary>
    public const string TieBreakExplanation =
        "Order: Points, then TB1 Buchholz Cut-1, TB2 Buchholz, TB3 Sonneborn-Berger, TB4 Direct encounter, " +
        "TB5 Games won. An unplayed round (bye, forfeit, absence) counts as a game against an opponent with the " +
        "player's own score (FIDE 2023). If first place is still shared at the end, the arbiter decides.";

    public StandingsViewModel(TournamentSession session, IDialogService dialogs, Action<PageKind> navigate)
        : base(session, dialogs, navigate)
    {
        PrintCommand = new RelayCommand(Print, () => Standings.Count > 0);
    }

    public override string Title => "Standings";

    public override string Icon => "\uE8CB";

    public override PageKind Kind => PageKind.Standings;

    public override bool IsAvailable => Tournament?.Rounds.Count > 0;

    public ICommand PrintCommand { get; }

    public ObservableCollection<StandingEntry> Standings { get; } = new();

    public string Explanation => TieBreakExplanation;

    public string SubTitle
    {
        get
        {
            Round? round = Tournament?.CurrentRound;
            if (round == null)
            {
                return string.Empty;
            }

            return round.IsComplete
                ? $"After round {round.Number} of {Tournament!.NumberOfRounds}"
                : $"Live: round {round.Number} in progress";
        }
    }

    /// <summary>The subtitle as icon + text.</summary>
    public IReadOnlyList<MetaItem> SubTitleItems
    {
        get
        {
            Round? round = Tournament?.CurrentRound;
            if (round == null)
            {
                return Array.Empty<MetaItem>();
            }

            return round.IsComplete
                ? new[] { new MetaItem(MetaItem.Done, $"After round {round.Number} of {Tournament!.NumberOfRounds}") }
                : new[] { new MetaItem(MetaItem.Live, $"Live: round {round.Number} in progress") };
        }
    }

    public override void Refresh()
    {
        Standings.Clear();
        if (Tournament != null)
        {
            foreach (StandingEntry entry in Session.Standings.Calculate(Tournament))
            {
                Standings.Add(entry);
            }
        }

        OnPropertyChanged(nameof(SubTitle));
        OnPropertyChanged(nameof(SubTitleItems));
    }

    private void Print()
    {
        if (Tournament != null)
        {
            PrintService.PrintStandings(Tournament, Standings.ToList(), SubTitle);
        }
    }
}
