using ChessTournamentManager.Core.Enums;
using ChessTournamentManager.Core.Exceptions;

namespace ChessTournamentManager.Core.Models;

/// <summary>
/// The tournament: the root object of the domain model.
///
/// Composition: the tournament owns its players and its rounds (and each round owns
/// its matches). Outside code can read them through read-only lists but can only
/// change them through the methods of this class.
///
/// Encapsulation: every method checks the current <see cref="Status"/> first, so the
/// tournament can only move Setup -> InProgress -> Completed, registration is locked
/// after the start, and a new round can only be added when the previous one is complete.
/// </summary>
public class Tournament
{
    public const int MinRounds = 1;
    public const int MaxRounds = 20;
    public const int MaxNameLength = 100;
    public const int MaxLocationLength = 100;

    private readonly List<Player> _players = new();
    private readonly List<Round> _rounds = new();

    /// <summary>Creates a brand-new tournament in the Setup state.</summary>
    public Tournament(string name, string? location, DateTime startDate, int numberOfRounds)
        : this(Guid.NewGuid())
    {
        UpdateDetails(name, location, startDate, numberOfRounds);
    }

    private Tournament(Guid id)
    {
        Id = id;
        Status = TournamentStatus.Setup;
        Name = string.Empty;
    }

    public Guid Id { get; }

    public string Name { get; private set; }

    public string? Location { get; private set; }

    public DateTime StartDate { get; private set; }

    public int NumberOfRounds { get; private set; }

    public TournamentStatus Status { get; private set; }

    public IReadOnlyList<Player> Players => _players;

    public IReadOnlyList<Round> Rounds => _rounds;

    /// <summary>The most recently generated round, or null before round 1.</summary>
    public Round? CurrentRound => _rounds.LastOrDefault();

    /// <summary>
    /// Minimum number of players needed to start. Every player must be able to meet a
    /// different opponent (or receive their only bye) in every round, so we need at
    /// least one more player than the number of rounds, and never fewer than 2.
    /// </summary>
    public int MinimumPlayers => Math.Max(2, NumberOfRounds + 1);

    public bool IsSetup => Status == TournamentStatus.Setup;

    // ------------------------------------------------------------------
    // Setup: details and player registration
    // ------------------------------------------------------------------

    /// <summary>Changes the tournament details. Allowed only in the Setup state.</summary>
    public void UpdateDetails(string name, string? location, DateTime startDate, int numberOfRounds)
    {
        EnsureSetup("The tournament details");

        string cleanName = (name ?? string.Empty).Trim();
        string? cleanLocation = string.IsNullOrWhiteSpace(location) ? null : location.Trim();

        if (cleanName.Length == 0)
        {
            throw new TournamentRuleException("The tournament name is required.");
        }

        if (cleanName.Length > MaxNameLength)
        {
            throw new TournamentRuleException($"The tournament name cannot be longer than {MaxNameLength} characters.");
        }

        if (cleanLocation != null && cleanLocation.Length > MaxLocationLength)
        {
            throw new TournamentRuleException($"The location cannot be longer than {MaxLocationLength} characters.");
        }

        if (startDate.Year < 1900 || startDate.Year > 2100)
        {
            throw new TournamentRuleException("Please enter a realistic start date.");
        }

        if (numberOfRounds < MinRounds || numberOfRounds > MaxRounds)
        {
            throw new TournamentRuleException($"The number of rounds must be between {MinRounds} and {MaxRounds}.");
        }

        Name = cleanName;
        Location = cleanLocation;
        StartDate = startDate.Date;
        NumberOfRounds = numberOfRounds;
    }

    /// <summary>
    /// Registers a new player and gives them the next free ID.
    /// Duplicate policy: two players cannot have the same full name (case-insensitive).
    /// </summary>
    public Player AddPlayer(string fullName, int rating, string? nationality = null, DateTime? dateOfBirth = null)
    {
        EnsureSetup("Player registration");

        int newId = _players.Count == 0 ? 1 : _players.Max(p => p.Id) + 1;
        var player = new Player(newId, fullName, rating, nationality, dateOfBirth);
        EnsureNameIsUnique(player.FullName, ignorePlayerId: null);

        _players.Add(player);
        return player;
    }

    public void UpdatePlayer(int playerId, string fullName, int rating, string? nationality, DateTime? dateOfBirth)
    {
        EnsureSetup("Player registration");

        Player player = GetPlayer(playerId);
        EnsureNameIsUnique((fullName ?? string.Empty).Trim(), ignorePlayerId: playerId);
        player.Update(fullName!, rating, nationality, dateOfBirth);
    }

    public void RemovePlayer(int playerId)
    {
        EnsureSetup("Player registration");

        Player player = GetPlayer(playerId);
        _players.Remove(player);
    }

    public Player GetPlayer(int playerId)
    {
        return _players.FirstOrDefault(p => p.Id == playerId)
            ?? throw new TournamentRuleException($"There is no player with ID {playerId} in this tournament.");
    }

    // ------------------------------------------------------------------
    // Starting the tournament
    // ------------------------------------------------------------------

    /// <summary>
    /// Returns the reasons why the tournament cannot start yet (empty list = ready).
    /// </summary>
    public IReadOnlyList<string> GetStartProblems()
    {
        var problems = new List<string>();

        if (Status != TournamentStatus.Setup)
        {
            problems.Add("The tournament has already been started.");
            return problems;
        }

        if (_players.Count < MinimumPlayers)
        {
            problems.Add($"At least {MinimumPlayers} players are needed for {NumberOfRounds} round(s); " +
                         $"{_players.Count} registered.");
        }

        return problems;
    }

    /// <summary>
    /// Locks registration and configuration. The UI must ask the user for
    /// confirmation before calling this method.
    /// </summary>
    public void Start()
    {
        IReadOnlyList<string> problems = GetStartProblems();
        if (problems.Count > 0)
        {
            throw new TournamentRuleException("The tournament cannot start: " + string.Join(" ", problems));
        }

        Status = TournamentStatus.InProgress;
    }

    // ------------------------------------------------------------------
    // Rounds
    // ------------------------------------------------------------------

    /// <summary>
    /// Returns why the next round cannot be generated, or null if it can.
    /// </summary>
    public string? GetNextRoundProblem()
    {
        return Status switch
        {
            TournamentStatus.Setup => "Start the tournament before generating rounds.",
            TournamentStatus.Completed => "The tournament is completed. No more rounds can be generated.",
            _ when _rounds.Count >= NumberOfRounds =>
                $"All {NumberOfRounds} rounds have already been generated.",
            _ when CurrentRound != null && !CurrentRound.IsComplete =>
                $"Round {CurrentRound.Number} is not complete yet: {CurrentRound.MissingResultCount} result(s) missing.",
            _ => null
        };
    }

    public bool CanGenerateNextRound => GetNextRoundProblem() == null;

    public int NextRoundNumber => _rounds.Count + 1;

    /// <summary>
    /// Adds a round produced by the pairing engine (or loaded from a file).
    /// This is the last safety net: whatever created the round, it is rejected if it
    /// breaks a rule (missing player, unknown player, rematch, second bye...).
    /// </summary>
    public void AddRound(Round round)
    {
        string? problem = GetNextRoundProblem();
        if (problem != null)
        {
            throw new TournamentRuleException(problem);
        }

        if (round.Number != NextRoundNumber)
        {
            throw new TournamentRuleException($"Expected round {NextRoundNumber} but received round {round.Number}.");
        }

        ValidateRoundAgainstHistory(round);
        _rounds.Add(round);
    }

    /// <summary>
    /// Enters or corrects a game result.
    ///
    /// Version 1 policy (the safe and simple choice): only the most recent round can be
    /// edited. Once a later round has been generated, earlier results are locked,
    /// because the later pairings were based on them. After the tournament is
    /// completed, no result can be changed.
    /// </summary>
    public void RecordResult(int roundNumber, int boardNumber, MatchResult result)
    {
        if (Status == TournamentStatus.Setup)
        {
            throw new TournamentRuleException("The tournament has not started yet.");
        }

        if (Status == TournamentStatus.Completed)
        {
            throw new TournamentRuleException("The tournament is completed and is now read-only.");
        }

        Round round = _rounds.FirstOrDefault(r => r.Number == roundNumber)
            ?? throw new TournamentRuleException($"Round {roundNumber} does not exist.");

        if (round != CurrentRound)
        {
            throw new TournamentRuleException(
                $"Results of round {roundNumber} are locked because round {CurrentRound!.Number} has already been " +
                "generated from them. Only the current round can be edited.");
        }

        round.GetMatch(boardNumber).SetResult(result);
    }

    // ------------------------------------------------------------------
    // Completing the tournament
    // ------------------------------------------------------------------

    public string? GetCompleteProblem()
    {
        if (Status != TournamentStatus.InProgress)
        {
            return Status == TournamentStatus.Setup
                ? "The tournament has not started yet."
                : "The tournament is already completed.";
        }

        if (_rounds.Count < NumberOfRounds)
        {
            return $"Only {_rounds.Count} of {NumberOfRounds} rounds have been played.";
        }

        if (!CurrentRound!.IsComplete)
        {
            return $"Round {CurrentRound.Number} still has {CurrentRound.MissingResultCount} missing result(s).";
        }

        return null;
    }

    public bool CanComplete => GetCompleteProblem() == null;

    /// <summary>
    /// Closes the tournament after the last round. From now on it is read-only.
    /// The UI must ask the user for confirmation before calling this method.
    /// </summary>
    public void Complete()
    {
        string? problem = GetCompleteProblem();
        if (problem != null)
        {
            throw new TournamentRuleException(problem);
        }

        Status = TournamentStatus.Completed;
    }

    // ------------------------------------------------------------------
    // Derived information
    // ------------------------------------------------------------------

    /// <summary>
    /// Builds the tournament history of every player (points, opponents, colours, bye)
    /// from the recorded matches. Nothing is cached: the result is always up to date.
    /// </summary>
    public IReadOnlyList<TournamentParticipant> GetParticipants()
    {
        var participants = _players.ToDictionary(p => p.Id, p => new TournamentParticipant(p));

        foreach (Match match in _rounds.SelectMany(r => r.Matches))
        {
            participants[match.WhitePlayerId].AddMatch(match);
            if (match.BlackPlayerId != null)
            {
                participants[match.BlackPlayerId.Value].AddMatch(match);
            }
        }

        return participants.Values.ToList();
    }

    // ------------------------------------------------------------------
    // Restoring a saved tournament
    // ------------------------------------------------------------------

    /// <summary>
    /// Rebuilds a tournament from saved data (used by the storage layer).
    ///
    /// The data is not trusted: the tournament is replayed through the normal methods
    /// (add players, start, add rounds, complete), so every rule is checked again and a
    /// corrupted or hand-edited file is rejected with a <see cref="TournamentRuleException"/>.
    /// </summary>
    public static Tournament Restore(
        Guid id,
        string name,
        string? location,
        DateTime startDate,
        int numberOfRounds,
        TournamentStatus status,
        IEnumerable<Player> players,
        IEnumerable<Round> rounds)
    {
        var tournament = new Tournament(id);
        tournament.UpdateDetails(name, location, startDate, numberOfRounds);

        foreach (Player player in players)
        {
            if (tournament._players.Any(p => p.Id == player.Id))
            {
                throw new TournamentRuleException($"Two players share the ID {player.Id}.");
            }

            tournament.EnsureNameIsUnique(player.FullName, ignorePlayerId: null);
            tournament._players.Add(player);
        }

        List<Round> roundList = rounds.OrderBy(r => r.Number).ToList();

        if (status == TournamentStatus.Setup)
        {
            if (roundList.Count > 0)
            {
                throw new TournamentRuleException("A tournament in the Setup state cannot contain rounds.");
            }

            return tournament;
        }

        tournament.Start();

        foreach (Round round in roundList)
        {
            tournament.AddRound(round);
        }

        if (status == TournamentStatus.Completed)
        {
            tournament.Complete();
        }

        return tournament;
    }

    // ------------------------------------------------------------------
    // Private helpers
    // ------------------------------------------------------------------

    private void EnsureSetup(string whatIsLocked)
    {
        if (Status != TournamentStatus.Setup)
        {
            throw new TournamentRuleException(
                $"{whatIsLocked} cannot be changed because the tournament has already started.");
        }
    }

    private void EnsureNameIsUnique(string fullName, int? ignorePlayerId)
    {
        bool duplicate = _players.Any(p =>
            p.Id != ignorePlayerId &&
            string.Equals(p.FullName, fullName, StringComparison.OrdinalIgnoreCase));

        if (duplicate)
        {
            throw new TournamentRuleException($"A player named \"{fullName}\" is already registered.");
        }
    }

    private void ValidateRoundAgainstHistory(Round round)
    {
        var registeredIds = _players.Select(p => p.Id).ToHashSet();
        var pairedIds = round.GetPlayerIds().ToHashSet();

        foreach (int id in pairedIds)
        {
            if (!registeredIds.Contains(id))
            {
                throw new TournamentRuleException($"Round {round.Number} contains an unknown player (ID {id}).");
            }
        }

        if (pairedIds.Count != registeredIds.Count)
        {
            throw new TournamentRuleException($"Round {round.Number} must pair every registered player exactly once.");
        }

        bool needsBye = _players.Count % 2 == 1;
        if (needsBye != (round.ByeMatch != null))
        {
            throw new TournamentRuleException(needsBye
                ? $"Round {round.Number} needs exactly one bye because the number of players is odd."
                : $"Round {round.Number} cannot have a bye because the number of players is even.");
        }

        var participants = GetParticipants().ToDictionary(p => p.PlayerId);

        foreach (Match match in round.Matches)
        {
            TournamentParticipant white = participants[match.WhitePlayerId];

            if (match.IsBye)
            {
                if (white.HasReceivedBye)
                {
                    throw new TournamentRuleException(
                        $"{white.Player.FullName} already received a bye; a player can receive only one bye.");
                }

                continue;
            }

            if (white.HasPlayed(match.BlackPlayerId!.Value))
            {
                TournamentParticipant black = participants[match.BlackPlayerId.Value];
                throw new TournamentRuleException(
                    $"{white.Player.FullName} and {black.Player.FullName} have already played each other.");
            }
        }
    }
}
