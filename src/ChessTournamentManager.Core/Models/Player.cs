using ChessTournamentManager.Core.Exceptions;

namespace ChessTournamentManager.Core.Models;

/// <summary>
/// A person registered in the current tournament.
/// A player belongs to one tournament only: there is no global player database.
///
/// Encapsulation: every property has a private setter. The only way to change a
/// player is the <see cref="Update"/> method, which validates the new values first,
/// so a Player object can never hold an empty name or a negative rating.
/// </summary>
public class Player
{
    public const int MaxNameLength = 100;
    public const int MaxNationalityLength = 50;
    public const int MaxRating = 4000;

    public Player(int id, string fullName, int rating, string? nationality = null, DateTime? dateOfBirth = null)
    {
        if (id <= 0)
        {
            throw new TournamentRuleException("A player ID must be a positive number.");
        }

        Id = id;
        Update(fullName, rating, nationality, dateOfBirth);
    }

    /// <summary>Unique number of the player inside the tournament (1, 2, 3, ...).</summary>
    public int Id { get; }

    public string FullName { get; private set; } = string.Empty;

    /// <summary>Rating used for the first-round seeding. 0 means "unrated".</summary>
    public int Rating { get; private set; }

    public string? Nationality { get; private set; }

    public DateTime? DateOfBirth { get; private set; }

    /// <summary>
    /// Changes the player's information after validating every value.
    /// </summary>
    public void Update(string fullName, int rating, string? nationality, DateTime? dateOfBirth)
    {
        string cleanName = (fullName ?? string.Empty).Trim();
        string? cleanNationality = string.IsNullOrWhiteSpace(nationality) ? null : nationality.Trim();

        ValidateName(cleanName);
        ValidateRating(rating);
        ValidateNationality(cleanNationality);
        ValidateDateOfBirth(dateOfBirth);

        FullName = cleanName;
        Rating = rating;
        Nationality = cleanNationality;
        DateOfBirth = dateOfBirth?.Date;
    }

    public override string ToString() => $"{FullName} ({Rating})";

    private static void ValidateName(string name)
    {
        if (name.Length == 0)
        {
            throw new TournamentRuleException("The player's full name is required.");
        }

        if (name.Length > MaxNameLength)
        {
            throw new TournamentRuleException($"The player's full name cannot be longer than {MaxNameLength} characters.");
        }
    }

    private static void ValidateRating(int rating)
    {
        if (rating < 0)
        {
            throw new TournamentRuleException("The rating cannot be negative. Use 0 for an unrated player.");
        }

        if (rating > MaxRating)
        {
            throw new TournamentRuleException($"The rating cannot be higher than {MaxRating}.");
        }
    }

    private static void ValidateNationality(string? nationality)
    {
        if (nationality != null && nationality.Length > MaxNationalityLength)
        {
            throw new TournamentRuleException($"The nationality cannot be longer than {MaxNationalityLength} characters.");
        }
    }

    private static void ValidateDateOfBirth(DateTime? dateOfBirth)
    {
        if (dateOfBirth == null)
        {
            return;
        }

        if (dateOfBirth.Value.Date > DateTime.Today)
        {
            throw new TournamentRuleException("The date of birth cannot be in the future.");
        }

        if (dateOfBirth.Value.Year < 1900)
        {
            throw new TournamentRuleException("The date of birth must be after the year 1900.");
        }
    }
}
