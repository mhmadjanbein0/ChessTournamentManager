using System.Collections.ObjectModel;
using System.Windows.Input;
using ChessTournamentManager.Core.Enums;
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
        PrintCommand = new RelayCommand(Print, () => SelectedRound != null);
    }

    public ICommand PrintCommand { get; }

    public override string Icon => "\uE8FD";

    public override string Title => "Pairings";

    public override PageKind Kind => PageKind.Pairings;

    public override bool IsAvailable => Tournament?.Rounds.Count > 0;

    public ICommand EnterResultsCommand { get; }

    /// <summary>"Enter results" is shown only while the tournament is being played.</summary>
    public bool CanEnterResults => Tournament?.Status == TournamentStatus.InProgress;

    public ObservableCollection<RoundTab> Rounds { get; } = new();

    public ObservableCollection<MatchRowViewModel> Matches { get; } = new();

    public RoundTab? SelectedTab
    {
        get => Rounds.FirstOrDefault(r => r.Number == _selectedRoundNumber);
        set
        {
            if (value != null && value.Number != _selectedRoundNumber)
            {
                _selectedRoundNumber = value.Number;
                OnPropertyChanged(nameof(SelectedTab));
                LoadMatches();
            }
        }
    }

    public IReadOnlyList<MetaItem> RoundInfo
    {
        get
        {
            Round? round = SelectedRound;
            if (round == null)
            {
                return Array.Empty<MetaItem>();
            }

            int games = round.Matches.Count(m => !m.IsBye);
            var items = new List<MetaItem>
            {
                new MetaItem(MetaItem.Rounds, $"Round {round.Number} of {Tournament!.NumberOfRounds}"),
                new MetaItem(MetaItem.Games, RoundHelpers.Count(games, "game")),
                round.IsComplete
                    ? new MetaItem(MetaItem.Done, "All results in")
                    : new MetaItem(MetaItem.Waiting, $"{round.MissingResultCount} of {games} results missing")
            };

            int rematches = round.Matches.Count(Tournament.IsRematch);
            if (rematches > 0)
            {
                items.Add(new MetaItem(MetaItem.Warning,
                    rematches == 1 ? "1 rematch: no other pairing was possible" : $"{rematches} rematches: no other pairing was possible"));
            }

            return items;
        }
    }

    private Round? SelectedRound => Tournament?.Rounds.FirstOrDefault(r => r.Number == _selectedRoundNumber);

    public override void Refresh()
    {
        Rounds.Clear();
        if (Tournament != null)
        {
            foreach (Round round in Tournament.Rounds)
            {
                Rounds.Add(new RoundTab(round.Number, $"Round {round.Number}", round.IsComplete));
            }
        }

        // Always show the latest round after a refresh (e.g. a new round was just generated).
        _selectedRoundNumber = Tournament?.CurrentRound?.Number;
        OnPropertyChanged(nameof(SelectedTab));
        OnPropertyChanged(nameof(CanEnterResults));
        LoadMatches();
    }

    private void LoadMatches()
    {
        Matches.Clear();
        Round? round = SelectedRound;
        if (round != null && Tournament != null)
        {
            Dictionary<int, decimal> pointsBefore = RoundHelpers.PointsBefore(Tournament, round.Number);
            foreach (Match match in round.Matches)
            {
                Matches.Add(new MatchRowViewModel(match, Tournament, pointsBefore));
            }
        }

        OnPropertyChanged(nameof(RoundInfo));
    }

    private void Print()
    {
        if (Tournament != null && SelectedRound != null)
        {
            PrintService.PrintPairings(Tournament, SelectedRound);
        }
    }
}
