using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Models;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>A choice in the result drop-down list.</summary>
public record ResultOption(MatchResult Value, string Text);

/// <summary>
/// One editable row of the Enter Results screen. The user's choice is kept in
/// <see cref="SelectedResult"/> until "Save results" applies it to the tournament.
/// </summary>
public class ResultEntryRowViewModel : ViewModelBase
{
    /// <summary>The choices offered for a game (a bye has no choices).</summary>
    public static IReadOnlyList<ResultOption> GameOptions { get; } = new[]
    {
        new ResultOption(MatchResult.None, "Not played yet"),
        new ResultOption(MatchResult.WhiteWin, "1 - 0"),
        new ResultOption(MatchResult.Draw, "½ - ½"),
        new ResultOption(MatchResult.BlackWin, "0 - 1")
    };

    private MatchResult _selectedResult;

    public ResultEntryRowViewModel(Match match, Tournament tournament)
    {
        Match = match;
        _selectedResult = match.Result;
        WhiteText = tournament.GetPlayer(match.WhitePlayerId).FullName;
        BlackText = match.BlackPlayerId == null
            ? "Bye"
            : tournament.GetPlayer(match.BlackPlayerId.Value).FullName;
    }

    public Match Match { get; }

    public int BoardNumber => Match.BoardNumber;

    public bool IsBye => Match.IsBye;

    public bool IsGame => !Match.IsBye;

    public string WhiteText { get; }

    public string BlackText { get; }

    public IReadOnlyList<ResultOption> Options => GameOptions;

    public MatchResult SelectedResult
    {
        get => _selectedResult;
        set
        {
            if (SetProperty(ref _selectedResult, value))
            {
                OnPropertyChanged(nameof(IsModified));
            }
        }
    }

    /// <summary>The user changed this row but did not save yet.</summary>
    public bool IsModified => !IsBye && SelectedResult != Match.Result;

    /// <summary>The row already had a saved result that is being changed (a correction).</summary>
    public bool IsCorrection => IsModified && Match.HasResult;

    /// <summary>The user tried to remove a saved result (not allowed).</summary>
    public bool IsClearingSavedResult => IsModified && Match.HasResult && SelectedResult == MatchResult.None;
}
