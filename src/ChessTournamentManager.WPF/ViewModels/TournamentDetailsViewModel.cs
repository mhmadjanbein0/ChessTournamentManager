using System.Windows.Input;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.WPF.Services;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Tournament Details screen: name, location, start date, number of rounds and the rematch option.
/// Editable only while the tournament is in the Setup state.
/// </summary>
public class TournamentDetailsViewModel : PageViewModel
{
    private string _name = string.Empty;
    private string _location = string.Empty;
    private DateTime? _startDate;
    private string _numberOfRoundsText = string.Empty;
    private bool _allowRematches;

    public TournamentDetailsViewModel(TournamentSession session, IDialogService dialogs, Action<PageKind> navigate)
        : base(session, dialogs, navigate)
    {
        SaveCommand = new RelayCommand(SaveDetails, () => IsEditable);
        UndoCommand = new RelayCommand(Refresh, () => IsEditable);
    }

    public override string Title => "Tournament Details";

    public override string Icon => "\uE946";

    public override PageKind Kind => PageKind.Details;

    public override bool IsAvailable => Tournament != null;

    public ICommand SaveCommand { get; }

    public ICommand UndoCommand { get; }

    public bool IsEditable => Tournament?.IsSetup == true;

    public bool IsLocked => Tournament != null && !Tournament.IsSetup;

    public string Name
    {
        get => _name;
        set => SetProperty(ref _name, value);
    }

    public string Location
    {
        get => _location;
        set => SetProperty(ref _location, value);
    }

    public DateTime? StartDate
    {
        get => _startDate;
        set => SetProperty(ref _startDate, value);
    }

    public string NumberOfRoundsText
    {
        get => _numberOfRoundsText;
        set
        {
            if (SetProperty(ref _numberOfRoundsText, value))
            {
                OnPropertyChanged(nameof(MinimumPlayersHint));
            }
        }
    }

    /// <summary>Small-tournament option: rematches only when no other pairing exists.</summary>
    public bool AllowRematches
    {
        get => _allowRematches;
        set
        {
            if (SetProperty(ref _allowRematches, value))
            {
                OnPropertyChanged(nameof(MinimumPlayersHint));
            }
        }
    }

    public string RoundsRangeHint => $"Between {Tournament.MinRounds} and {Tournament.MaxRounds} rounds.";

    public string RoundsLabel => $"Rounds ({Tournament.MinRounds}–{Tournament.MaxRounds})";

    public string MinimumPlayersHint => int.TryParse(NumberOfRoundsText, out int rounds) && rounds > 0
        ? $"At least {(AllowRematches ? 2 : Math.Max(2, rounds + 1))} players"
        : string.Empty;

    public override void Refresh()
    {
        if (Tournament != null)
        {
            Name = Tournament.Name;
            Location = Tournament.Location ?? string.Empty;
            StartDate = Tournament.StartDate;
            NumberOfRoundsText = Tournament.NumberOfRounds.ToString();
            AllowRematches = Tournament.AllowRematches;
        }

        OnPropertyChanged(nameof(IsEditable));
        OnPropertyChanged(nameof(IsLocked));
    }

    private void SaveDetails()
    {
        Tournament? tournament = Tournament;
        if (tournament == null)
        {
            return;
        }

        if (!TryParseNumber(NumberOfRoundsText, "The number of rounds", out int rounds, out string? error))
        {
            Dialogs.ShowError(error!, "Invalid details");
            return;
        }

        if (StartDate == null)
        {
            Dialogs.ShowError("Please choose a start date.", "Invalid details");
            return;
        }

        ApplyChange(
            () => tournament.UpdateDetails(Name, Location, StartDate.Value, rounds, AllowRematches),
            "Tournament details updated.");
    }
}
