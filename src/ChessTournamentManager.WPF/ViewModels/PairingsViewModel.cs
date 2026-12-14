using System.Collections.ObjectModel;
using System.Windows.Input;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.WPF.Services;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Pairings screen: shows the boards of any generated round (round selector),
/// with board number, White, Black, result and a clearly marked bye.
/// </summary>
public class PairingsViewModel : PageViewModel
{
    private int? _selectedRoundNumber;

    public PairingsViewModel(TournamentSession session, IDialogService dialogs, Action<PageKind> navigate)
        : base(session, dialogs, navigate)
    {
        EnterResultsCommand = new RelayCommand(() => Navigate(PageKind.Results));
    }

    public override string Title => "Pairings";

    public override PageKind Kind => PageKind.Pairings;

    public override bool IsAvailable => Tournament?.Rounds.Count > 0;

    public ICommand EnterResultsCommand { get; }

    public ObservableCollection<int> RoundNumbers { get; } = new();

    public ObservableCollection<MatchRowViewModel> Matches { get; } = new();

    public int? SelectedRoundNumber
    {
        get => _selectedRoundNumber;
        set
        {
            if (SetProperty(ref _selectedRoundNumber, value))
            {
                LoadMatches();
            }
        }
    }

    public string RoundInfo
    {
        get
        {
            Round? round = SelectedRound;
            if (round == null)
            {
                return string.Empty;
            }

            int games = round.Matches.Count(m => !m.IsBye);
            string status = round.IsComplete ? "complete" : $"{round.MissingResultCount} result(s) missing";
            return $"{games} games, {status}";
        }
    }

    private Round? SelectedRound => Tournament?.Rounds.FirstOrDefault(r => r.Number == SelectedRoundNumber);

    public override void Refresh()
    {
        RoundNumbers.Clear();
        if (Tournament != null)
        {
            foreach (Round round in Tournament.Rounds)
            {
                RoundNumbers.Add(round.Number);
            }
        }

        // Always show the latest round after a refresh (e.g. a new round was just generated).
        _selectedRoundNumber = Tournament?.CurrentRound?.Number;
        OnPropertyChanged(nameof(SelectedRoundNumber));
        LoadMatches();
    }

    private void LoadMatches()
    {
        Matches.Clear();
        Round? round = SelectedRound;
        if (round != null && Tournament != null)
        {
            foreach (Match match in round.Matches)
            {
                Matches.Add(new MatchRowViewModel(match, Tournament));
            }
        }

        OnPropertyChanged(nameof(RoundInfo));
    }
}
