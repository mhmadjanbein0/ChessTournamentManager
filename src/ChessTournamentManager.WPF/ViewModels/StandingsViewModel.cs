using System.Collections.ObjectModel;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.Core.Standings;
using ChessTournamentManager.WPF.Services;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Live standings: rank, name, rating, points and Buchholz, recalculated from the results.
/// Tied players (same points and same Buchholz) share a rank shown as "2=".
/// </summary>
public class StandingsViewModel : PageViewModel
{
    public StandingsViewModel(TournamentSession session, IDialogService dialogs, Action<PageKind> navigate)
        : base(session, dialogs, navigate)
    {
    }

    public override string Title => "Standings";

    public override PageKind Kind => PageKind.Standings;

    public override bool IsAvailable => Tournament?.Rounds.Count > 0;

    public ObservableCollection<StandingEntry> Standings { get; } = new();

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
                : $"Round {round.Number} in progress, including results entered so far";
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
    }
}
