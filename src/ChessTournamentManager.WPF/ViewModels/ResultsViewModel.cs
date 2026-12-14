using System.Collections.ObjectModel;
using System.Windows.Input;
using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.WPF.Services;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Enter Results screen. Only the current (latest) round can be edited:
/// once the next round is generated, earlier results are locked (see Tournament.RecordResult).
/// </summary>
public class ResultsViewModel : PageViewModel
{
    public ResultsViewModel(TournamentSession session, IDialogService dialogs, Action<PageKind> navigate)
        : base(session, dialogs, navigate)
    {
        SaveResultsCommand = new RelayCommand(SaveResults, () => IsEditable && Rows.Any(r => r.IsModified));
        DiscardChangesCommand = new RelayCommand(Refresh, () => Rows.Any(r => r.IsModified));
        GoToDashboardCommand = new RelayCommand(() => Navigate(PageKind.Dashboard));
    }

    public override string Title => "Results";

    public override PageKind Kind => PageKind.Results;

    public override bool IsAvailable => Tournament?.CurrentRound != null;

    public ICommand SaveResultsCommand { get; }

    public ICommand DiscardChangesCommand { get; }

    public ICommand GoToDashboardCommand { get; }

    public ObservableCollection<ResultEntryRowViewModel> Rows { get; } = new();

    public bool IsEditable => Tournament?.Status == TournamentStatus.InProgress && Tournament.CurrentRound != null;

    public bool IsReadOnly => !IsEditable;

    public string RoundTitle => Tournament?.CurrentRound == null
        ? "No round yet"
        : $"Round {Tournament.CurrentRound.Number} of {Tournament.NumberOfRounds}";

    public string ProgressText
    {
        get
        {
            Round? round = Tournament?.CurrentRound;
            if (round == null)
            {
                return string.Empty;
            }

            int games = round.Matches.Count(m => !m.IsBye);
            int done = round.Matches.Count(m => !m.IsBye && m.HasResult);
            string text = $"{done} of {games} game result(s) saved.";
            return round.IsComplete ? text + " The round is complete." : text;
        }
    }

    public string LockedText => Tournament?.Status == TournamentStatus.Completed
        ? "The tournament is completed: results are read-only."
        : "Only the current round can be edited. Results of earlier rounds are locked because later pairings were based on them.";

    public override void Refresh()
    {
        Rows.Clear();
        Round? round = Tournament?.CurrentRound;
        if (round != null && Tournament != null)
        {
            foreach (Match match in round.Matches)
            {
                Rows.Add(new ResultEntryRowViewModel(match, Tournament));
            }
        }

        OnPropertyChanged(nameof(IsEditable));
        OnPropertyChanged(nameof(IsReadOnly));
        OnPropertyChanged(nameof(RoundTitle));
        OnPropertyChanged(nameof(ProgressText));
        OnPropertyChanged(nameof(LockedText));
    }

    private void SaveResults()
    {
        Tournament? tournament = Tournament;
        Round? round = tournament?.CurrentRound;
        if (tournament == null || round == null)
        {
            return;
        }

        List<ResultEntryRowViewModel> changed = Rows.Where(r => r.IsModified).ToList();

        // Validate everything first, so the round is never left half-updated.
        if (changed.Any(r => r.IsClearingSavedResult))
        {
            Dialogs.ShowError(
                "A saved result cannot be removed. Choose 1-0, ½-½ or 0-1 instead, or click \"Discard changes\".",
                "Invalid result");
            return;
        }

        List<ResultEntryRowViewModel> toSave = changed.Where(r => r.SelectedResult != MatchResult.None).ToList();
        if (toSave.Count == 0)
        {
            return;
        }

        int corrections = toSave.Count(r => r.IsCorrection);
        if (corrections > 0 && !Dialogs.Confirm(
                $"You are changing {corrections} result(s) that were already saved.\n\n" +
                "Points, Buchholz and standings will be recalculated. Continue?",
                "Confirm result correction"))
        {
            return;
        }

        bool saved = ApplyChange(
            () =>
            {
                foreach (ResultEntryRowViewModel row in toSave)
                {
                    tournament.RecordResult(round.Number, row.BoardNumber, row.SelectedResult);
                }
            },
            $"{toSave.Count} result(s) saved for round {round.Number}.");

        if (saved && round.IsComplete)
        {
            string next = tournament.CanComplete
                ? "This was the last round. You can now complete the tournament from the Dashboard."
                : $"You can now generate round {tournament.NextRoundNumber} from the Dashboard.";
            Session.StatusMessage += $" Round {round.Number} is complete. {next}";
        }
    }
}
