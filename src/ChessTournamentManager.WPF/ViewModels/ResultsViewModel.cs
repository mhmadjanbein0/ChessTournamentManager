using System.Collections.ObjectModel;
using System.Windows.Input;
using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.WPF.Services;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Results screen. One tab per round: results of ANY round can be entered or corrected
/// while the tournament is in progress (e.g. the arbiter typed a wrong result). Correcting
/// an older round recalculates the standings; pairings already made do not change.
/// </summary>
public class ResultsViewModel : PageViewModel
{
    private int? _selectedRoundNumber;

    public ResultsViewModel(TournamentSession session, IDialogService dialogs, Action<PageKind> navigate)
        : base(session, dialogs, navigate)
    {
        SaveResultsCommand = new RelayCommand(SaveResults, () => IsEditable && Rows.Any(r => r.IsModified));
        DiscardChangesCommand = new RelayCommand(LoadRows, () => Rows.Any(r => r.IsModified));
        GoToDashboardCommand = new RelayCommand(() => Navigate(PageKind.Dashboard));
    }

    public override string Title => "Results";

    public override string Icon => "\uE70F";

    public override PageKind Kind => PageKind.Results;

    public override bool IsAvailable => Tournament?.CurrentRound != null;

    public ICommand SaveResultsCommand { get; }

    public ICommand DiscardChangesCommand { get; }

    public ICommand GoToDashboardCommand { get; }

    public ObservableCollection<RoundTab> Rounds { get; } = new();

    public ObservableCollection<ResultEntryRowViewModel> Rows { get; } = new();

    public RoundTab? SelectedRound
    {
        get => Rounds.FirstOrDefault(r => r.Number == _selectedRoundNumber);
        set
        {
            if (value == null || value.Number == _selectedRoundNumber)
            {
                return;
            }

            if (Rows.Any(r => r.IsModified) &&
                !Dialogs.Confirm("You have results that are not saved. Leave this round and lose them?", "Unsaved results"))
            {
                OnPropertyChanged(nameof(SelectedRound)); // put the tab back
                return;
            }

            _selectedRoundNumber = value.Number;
            OnPropertyChanged(nameof(SelectedRound));
            LoadRows();
        }
    }

    public bool IsEditable => Tournament?.Status == TournamentStatus.InProgress && Round != null;

    public bool IsReadOnly => !IsEditable;

    /// <summary>True when an older round (not the latest) is shown: saving is a correction.</summary>
    public bool IsOlderRound => Round != null && Round != Tournament?.CurrentRound;

    public string RoundTitle => Round == null
        ? "No round yet"
        : $"Round {Round.Number} of {Tournament!.NumberOfRounds}";

    public IReadOnlyList<MetaItem> ProgressText
    {
        get
        {
            if (Round == null)
            {
                return Array.Empty<MetaItem>();
            }

            int games = Round.Matches.Count(m => !m.IsBye);
            int done = Round.Matches.Count(m => !m.IsBye && m.HasResult);
            return new[]
            {
                new MetaItem(MetaItem.Rounds, RoundTitle),
                Round.IsComplete
                    ? new MetaItem(MetaItem.Done, $"All {games} results in")
                    : new MetaItem(MetaItem.Waiting, $"{done} of {games} results entered")
            };
        }
    }

    public string LockedText => "Tournament finished: results are read-only.";

    public string OlderRoundText => "Earlier round: corrections update the standings, later pairings stay the same.";

    private Round? Round => Tournament?.Rounds.FirstOrDefault(r => r.Number == _selectedRoundNumber);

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

        // After a change, open the latest round (the one being played).
        _selectedRoundNumber = Tournament?.CurrentRound?.Number;
        OnPropertyChanged(nameof(SelectedRound));
        LoadRows();
    }

    private void LoadRows()
    {
        Rows.Clear();
        if (Round != null && Tournament != null)
        {
            Dictionary<int, decimal> pointsBefore = RoundHelpers.PointsBefore(Tournament, Round.Number);
            foreach (Match match in Round.Matches)
            {
                Rows.Add(new ResultEntryRowViewModel(match, Tournament, pointsBefore));
            }
        }

        OnPropertyChanged(nameof(IsEditable));
        OnPropertyChanged(nameof(IsReadOnly));
        OnPropertyChanged(nameof(IsOlderRound));
        OnPropertyChanged(nameof(RoundTitle));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(LockedText));
    }

    private void SaveResults()
    {
        Tournament? tournament = Tournament;
        Round? round = Round;
        if (tournament == null || round == null)
        {
            return;
        }

        List<ResultEntryRowViewModel> changed = Rows.Where(r => r.IsModified).ToList();

        // Validate everything first, so the round is never left half-updated.
        if (changed.Any(r => r.IsClearingSavedResult))
        {
            Dialogs.ShowError(
                "A saved result cannot be removed. Choose another result instead, or click \"Discard changes\".",
                "Invalid result");
            return;
        }

        List<ResultEntryRowViewModel> toSave = changed.Where(r => r.SelectedResult != MatchResult.None).ToList();
        if (toSave.Count == 0)
        {
            return;
        }

        int corrections = toSave.Count(r => r.IsCorrection);
        if (corrections > 0)
        {
            string details = string.Join("\n", toSave.Where(r => r.IsCorrection).Select(r =>
                $"  Board {r.BoardNumber}: {Match.ResultToText(r.Match.Result)}  →  {Match.ResultToText(r.SelectedResult)}"));
            string laterRounds = IsOlderRound
                ? "\n\nRound " + (round.Number + 1) + " and later were already paired: those pairings stay unchanged."
                : string.Empty;

            if (!Dialogs.Confirm(
                    $"You are correcting {corrections} saved result(s) of round {round.Number}:\n\n{details}\n\n" +
                    "Points, tie-breaks and standings will be recalculated." + laterRounds + "\n\nContinue?",
                    "Confirm result correction"))
            {
                return;
            }
        }

        bool saved = ApplyChange(
            () =>
            {
                foreach (ResultEntryRowViewModel row in toSave)
                {
                    tournament.RecordResult(round.Number, row.BoardNumber, row.SelectedResult);
                }
            },
            corrections > 0
                ? $"{toSave.Count} result(s) saved for round {round.Number} ({corrections} correction(s))."
                : $"{toSave.Count} result(s) saved for round {round.Number}.");

        if (saved && round == tournament.CurrentRound && round.IsComplete)
        {
            string next = tournament.CanComplete
                ? "This was the last round. You can now finish the tournament from the Dashboard."
                : $"You can now generate round {tournament.NextRoundNumber} from the Dashboard.";
            Session.StatusMessage += $" Round {round.Number} is complete. {next}";
        }
    }
}
