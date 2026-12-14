using System.Collections.ObjectModel;
using System.Windows.Input;
using ChessTournamentManager.Core.Models;
using ChessTournamentManager.WPF.Services;

namespace ChessTournamentManager.WPF.ViewModels;

/// <summary>
/// Player Registration screen: a DataGrid of registered players and a form to
/// add, edit or remove a player. Registration is locked once the tournament starts.
/// </summary>
public class PlayersViewModel : PageViewModel
{
    private Player? _selectedPlayer;
    private string _fullName = string.Empty;
    private string _ratingText = "0";
    private string _nationality = string.Empty;
    private DateTime? _dateOfBirth;

    public PlayersViewModel(TournamentSession session, IDialogService dialogs, Action<PageKind> navigate)
        : base(session, dialogs, navigate)
    {
        AddCommand = new RelayCommand(AddPlayer, () => IsEditable);
        UpdateCommand = new RelayCommand(UpdatePlayer, () => IsEditable && SelectedPlayer != null);
        RemoveCommand = new RelayCommand(RemovePlayer, () => IsEditable && SelectedPlayer != null);
        ClearFormCommand = new RelayCommand(ClearForm, () => IsEditable);
    }

    public override string Title => "Players";

    public override PageKind Kind => PageKind.Players;

    public override bool IsAvailable => Tournament != null;

    public ObservableCollection<Player> Players { get; } = new();

    public ICommand AddCommand { get; }

    public ICommand UpdateCommand { get; }

    public ICommand RemoveCommand { get; }

    public ICommand ClearFormCommand { get; }

    public bool IsEditable => Tournament?.IsSetup == true;

    public bool IsLocked => Tournament != null && !Tournament.IsSetup;

    public string PlayerCountText
    {
        get
        {
            if (Tournament == null)
            {
                return string.Empty;
            }

            int count = Tournament.Players.Count;
            string text = $"{count} registered, at least {Tournament.MinimumPlayers} needed for {Tournament.NumberOfRounds} rounds.";
            if (count % 2 == 1)
            {
                text += " Odd number of players: one player receives a bye (1 point) each round.";
            }

            return text;
        }
    }

    /// <summary>The row selected in the DataGrid; selecting a row fills the form for editing.</summary>
    public Player? SelectedPlayer
    {
        get => _selectedPlayer;
        set
        {
            if (SetProperty(ref _selectedPlayer, value) && value != null)
            {
                FullName = value.FullName;
                RatingText = value.Rating.ToString();
                Nationality = value.Nationality ?? string.Empty;
                DateOfBirth = value.DateOfBirth;
            }
        }
    }

    public string FullName
    {
        get => _fullName;
        set => SetProperty(ref _fullName, value);
    }

    public string RatingText
    {
        get => _ratingText;
        set => SetProperty(ref _ratingText, value);
    }

    public string Nationality
    {
        get => _nationality;
        set => SetProperty(ref _nationality, value);
    }

    public DateTime? DateOfBirth
    {
        get => _dateOfBirth;
        set => SetProperty(ref _dateOfBirth, value);
    }

    public override void Refresh()
    {
        int? selectedId = SelectedPlayer?.Id;

        Players.Clear();
        if (Tournament != null)
        {
            foreach (Player player in Tournament.Players.OrderBy(p => p.Id))
            {
                Players.Add(player);
            }
        }

        _selectedPlayer = Players.FirstOrDefault(p => p.Id == selectedId);
        OnPropertyChanged(nameof(SelectedPlayer));
        OnPropertyChanged(nameof(PlayerCountText));
        OnPropertyChanged(nameof(IsEditable));
        OnPropertyChanged(nameof(IsLocked));
    }

    private void AddPlayer()
    {
        Tournament? tournament = Tournament;
        if (tournament == null || !TryReadRating(out int rating))
        {
            return;
        }

        if (ApplyChange(() => tournament.AddPlayer(FullName, rating, Nationality, DateOfBirth),
                $"Player \"{FullName.Trim()}\" added."))
        {
            ClearForm();
        }
    }

    private void UpdatePlayer()
    {
        Tournament? tournament = Tournament;
        Player? player = SelectedPlayer;
        if (tournament == null || player == null || !TryReadRating(out int rating))
        {
            return;
        }

        ApplyChange(() => tournament.UpdatePlayer(player.Id, FullName, rating, Nationality, DateOfBirth),
            $"Player \"{FullName.Trim()}\" updated.");
    }

    private void RemovePlayer()
    {
        Tournament? tournament = Tournament;
        Player? player = SelectedPlayer;
        if (tournament == null || player == null)
        {
            return;
        }

        if (!Dialogs.Confirm($"Remove \"{player.FullName}\" from the tournament?", "Remove player"))
        {
            return;
        }

        if (ApplyChange(() => tournament.RemovePlayer(player.Id), $"Player \"{player.FullName}\" removed."))
        {
            ClearForm();
        }
    }

    private void ClearForm()
    {
        _selectedPlayer = null;
        OnPropertyChanged(nameof(SelectedPlayer));
        FullName = string.Empty;
        RatingText = "0";
        Nationality = string.Empty;
        DateOfBirth = null;
    }

    private bool TryReadRating(out int rating)
    {
        if (TryParseNumber(RatingText, "The rating", out rating, out string? error))
        {
            return true;
        }

        Dialogs.ShowError(error + " Use 0 for an unrated player.", "Invalid player");
        return false;
    }
}
