# Class diagram

The diagrams below match the code in `src/`. Diagram 1 shows the domain and business
logic (Core), diagram 2 the storage layer, and diagram 3 the WPF view models.
Constants, some helper methods and the XAML views are left out to keep the diagrams
readable.

Notation: `+` public, `-` private, `#` protected, `~` internal, `$` static, `*` abstract.

## 1. Core: domain, pairing, standings, services

```mermaid
classDiagram
    direction TB

    class TournamentStatus {
        <<enumeration>>
        Setup
        InProgress
        Completed
    }
    class RoundStatus {
        <<enumeration>>
        Pending
        InProgress
        Completed
    }
    class MatchResult {
        <<enumeration>>
        None
        WhiteWin
        Draw
        BlackWin
        Bye
    }
    class PieceColor {
        <<enumeration>>
        White
        Black
    }

    class Tournament {
        -List~Player~ _players
        -List~Round~ _rounds
        +Guid Id
        +string Name
        +string? Location
        +DateTime StartDate
        +int NumberOfRounds
        +TournamentStatus Status
        +IReadOnlyList~Player~ Players
        +IReadOnlyList~Round~ Rounds
        +Round? CurrentRound
        +int MinimumPlayers
        +bool CanGenerateNextRound
        +bool CanComplete
        +int NextRoundNumber
        +Tournament(name, location, startDate, numberOfRounds)
        +UpdateDetails(name, location, startDate, numberOfRounds) void
        +AddPlayer(fullName, rating, nationality, dateOfBirth) Player
        +UpdatePlayer(playerId, fullName, rating, nationality, dateOfBirth) void
        +RemovePlayer(playerId) void
        +GetPlayer(playerId) Player
        +GetStartProblems() IReadOnlyList~string~
        +Start() void
        +GetNextRoundProblem() string?
        +AddRound(round) void
        +RecordResult(roundNumber, boardNumber, result) void
        +GetCompleteProblem() string?
        +Complete() void
        +GetParticipants() IReadOnlyList~TournamentParticipant~
        +Restore(...)$ Tournament
        -EnsureSetup(what) void
        -EnsureNameIsUnique(fullName, ignorePlayerId) void
        -ValidateRoundAgainstHistory(round) void
    }

    class Player {
        +int Id
        +string FullName
        +int Rating
        +string? Nationality
        +DateTime? DateOfBirth
        +Player(id, fullName, rating, nationality, dateOfBirth)
        +Update(fullName, rating, nationality, dateOfBirth) void
    }

    class Round {
        -List~Match~ _matches
        +int Number
        +DateTime CreatedAt
        +IReadOnlyList~Match~ Matches
        +RoundStatus Status
        +bool IsComplete
        +int MissingResultCount
        +Match? ByeMatch
        +Round(number, matches, createdAt)
        +GetMatch(boardNumber) Match
        +GetPlayerIds() IEnumerable~int~
    }

    class Match {
        +string Id
        +int RoundNumber
        +int BoardNumber
        +int WhitePlayerId
        +int? BlackPlayerId
        +MatchResult Result
        +bool IsBye
        +bool HasResult
        +string ResultText
        +CreateGame(round, board, whiteId, blackId)$ Match
        +CreateBye(round, board, playerId)$ Match
        +SetResult(result) void
        +Involves(playerId) bool
        +GetOpponentId(playerId) int?
        +GetPointsFor(playerId) decimal
    }

    class TournamentParticipant {
        -List~int~ _opponentIds
        -List~PieceColor~ _colorHistory
        +Player Player
        +int PlayerId
        +decimal Points
        +IReadOnlyList~int~ OpponentIds
        +IReadOnlyList~PieceColor~ ColorHistory
        +bool HasReceivedBye
        +int ColorBalance
        +HasPlayed(opponentId) bool
        ~AddMatch(match) void
    }

    class PairingStrategy {
        <<abstract>>
        +string Name*
        +GeneratePairings(tournament) PairingResult
        #CreatePairings(participants, roundNumber)* PairingResult
        -FindRuleViolation(pairings, participants)$ string?
    }

    class SwissPairingStrategy {
        +int MaxSearchSteps$
        +string Name
        #CreatePairings(participants, roundNumber) PairingResult
        +RankForPairing(participants)$ List~TournamentParticipant~
        -BuildBoards(pairs, byePlayer)$ List~BoardPairing~
    }

    class PairingSearch {
        <<private nested>>
        -int _steps
        +FindPairs(ranked) List?
        -TryPair(unpaired, result) bool
        -OrderCandidates(top, unpaired)$ IEnumerable
    }

    class ColorAllocator {
        <<static>>
        +GetPreference(participant)$ ColorPreference
        +GetConflictLevel(a, b)$ int
        +AssignColors(higher, lower, boardIndex)$ BoardPairing
    }

    class ColorPreference {
        <<record>>
        +PieceColor? Color
        +PreferenceStrength Strength
    }

    class PreferenceStrength {
        <<enumeration>>
        None
        Mild
        Strong
        Absolute
    }

    class BoardPairing {
        <<record>>
        +int WhitePlayerId
        +int? BlackPlayerId
        +bool IsBye
    }

    class PairingResult {
        +bool IsSuccess
        +IReadOnlyList~BoardPairing~ Pairings
        +string? ErrorMessage
        +Success(pairings)$ PairingResult
        +Failure(message)$ PairingResult
    }

    class TournamentService {
        +PairingStrategy PairingStrategy
        +TournamentService(pairingStrategy)
        +GenerateNextRound(tournament) Round
    }

    class StandingsCalculator {
        +Calculate(tournament) IReadOnlyList~StandingEntry~
        +CalculateBuchholz(participant, pointsById)$ decimal
        +GetWinners(tournament) IReadOnlyList~StandingEntry~
    }

    class StandingEntry {
        +int Rank
        +bool IsTied
        +string RankText
        +Player Player
        +decimal Points
        +decimal Buchholz
        +int GamesPlayed
        +bool HadBye
    }

    class ITournamentRepository {
        <<interface>>
        +string StorageLocation
        +HasSavedTournament() bool
        +Save(tournament) void
        +Load() Tournament
    }

    class TournamentRuleException
    class PairingFailedException
    class TournamentStorageException
    class Exception

    %% Composition: the tournament owns players and rounds, a round owns its matches
    Tournament "1" *-- "0..*" Player : players
    Tournament "1" *-- "0..*" Round : rounds
    Round "1" *-- "1..*" Match : matches
    Tournament --> TournamentStatus
    Round ..> RoundStatus
    Match --> MatchResult

    TournamentParticipant --> "1" Player
    TournamentParticipant --> PieceColor
    Tournament ..> TournamentParticipant : builds

    %% Inheritance + polymorphism
    PairingStrategy <|-- SwissPairingStrategy
    SwissPairingStrategy *-- PairingSearch
    SwissPairingStrategy ..> ColorAllocator
    ColorAllocator ..> ColorPreference
    ColorPreference --> PreferenceStrength
    PairingStrategy ..> PairingResult
    PairingResult o-- BoardPairing

    TournamentService --> "1" PairingStrategy : uses (abstract)
    TournamentService ..> Tournament
    StandingsCalculator ..> StandingEntry : creates
    StandingsCalculator ..> Tournament
    ITournamentRepository ..> Tournament

    Exception <|-- TournamentRuleException
    TournamentRuleException <|-- PairingFailedException
    Exception <|-- TournamentStorageException
```

## 2. Infrastructure: JSON persistence

```mermaid
classDiagram
    class ITournamentRepository {
        <<interface>>
        +string StorageLocation
        +HasSavedTournament() bool
        +Save(tournament) void
        +Load() Tournament
    }

    class JsonTournamentRepository {
        +int CurrentSchemaVersion$
        +string DefaultFileName$
        -JsonSerializerOptions JsonOptions$
        -string _filePath
        +string DefaultFilePath$
        +JsonTournamentRepository(filePath)
        +Save(tournament) void
        +Load() Tournament
    }

    class TournamentMapper {
        <<static>>
        +ToDto(tournament)$ TournamentDto
        +FromDto(dto)$ Tournament
    }

    class TournamentFileDto {
        +int SchemaVersion
        +string? Application
        +DateTime SavedAt
        +TournamentDto? Tournament
    }
    class TournamentDto {
        +Guid Id
        +string? Name
        +string? Location
        +DateTime StartDate
        +int NumberOfRounds
        +TournamentStatus Status
        +List~PlayerDto~? Players
        +List~RoundDto~? Rounds
    }
    class PlayerDto {
        +int Id
        +string? FullName
        +int Rating
        +string? Nationality
        +DateTime? DateOfBirth
    }
    class RoundDto {
        +int Number
        +DateTime CreatedAt
        +List~MatchDto~? Matches
    }
    class MatchDto {
        +int BoardNumber
        +int WhitePlayerId
        +int? BlackPlayerId
        +bool IsBye
        +MatchResult Result
    }

    ITournamentRepository <|.. JsonTournamentRepository : implements
    JsonTournamentRepository ..> TournamentMapper
    JsonTournamentRepository ..> TournamentFileDto
    TournamentFileDto *-- TournamentDto
    TournamentDto *-- PlayerDto
    TournamentDto *-- RoundDto
    RoundDto *-- MatchDto
    TournamentMapper ..> Tournament : Restore()
```

## 3. WPF: view models (MVVM)

```mermaid
classDiagram
    class INotifyPropertyChanged {
        <<interface>>
    }
    class ICommand {
        <<interface>>
    }
    class ViewModelBase {
        <<abstract>>
        +event PropertyChanged
        #OnPropertyChanged(name) void
        #SetProperty(field, value, name) bool
    }
    class RelayCommand {
        +RelayCommand(execute, canExecute)
        +CanExecute(parameter) bool
        +Execute(parameter) void
    }
    class PageKind {
        <<enumeration>>
        Home
        Details
        Players
        Dashboard
        Pairings
        Results
        Standings
        FinalResults
    }
    class PageViewModel {
        <<abstract>>
        +string Title*
        +PageKind Kind*
        +bool IsAvailable*
        +bool IsCurrent
        #TournamentSession Session
        #IDialogService Dialogs
        #Tournament? Tournament
        +Refresh()* void
        +RefreshAvailability() void
        #Navigate(page) void
        #ApplyChange(change, successMessage, errorTitle) bool
        #SaveAndReport(successMessage) void
    }
    class MainViewModel {
        +TournamentSession Session
        +IReadOnlyList~PageViewModel~ Pages
        +PageViewModel CurrentPage
        +ICommand NavigateCommand
        +ICommand SaveCommand
        +string HeaderTitle
        +string HeaderStatus
        +string StatusMessage
        +NavigateTo(kind) void
        +ConfirmClose() bool
    }
    class TournamentSession {
        +ITournamentRepository Repository
        +TournamentService Service
        +StandingsCalculator Standings
        +Tournament? Current
        +string StatusMessage
        +bool HasUnsavedChanges
        +event TournamentChanged
        +Open(tournament) void
        +Save() void
        +LoadSaved() Tournament
        +ImportFrom(path) Tournament
        +ExportTo(path) void
    }
    class IDialogService {
        <<interface>>
        +Confirm(message, title) bool
        +ShowError(message, title) void
        +ShowInfo(message, title) void
        +AskSaveJsonPath(name) string?
        +AskOpenJsonPath() string?
    }
    class DialogService

    class HomeViewModel
    class TournamentDetailsViewModel
    class PlayersViewModel
    class DashboardViewModel
    class PairingsViewModel
    class ResultsViewModel
    class StandingsViewModel
    class FinalResultsViewModel
    class MatchRowViewModel
    class ResultEntryRowViewModel {
        +MatchResult SelectedResult
        +bool IsModified
        +bool IsCorrection
    }

    INotifyPropertyChanged <|.. ViewModelBase
    ICommand <|.. RelayCommand
    ViewModelBase <|-- PageViewModel
    ViewModelBase <|-- MainViewModel
    ViewModelBase <|-- TournamentSession
    ViewModelBase <|-- ResultEntryRowViewModel
    PageViewModel <|-- HomeViewModel
    PageViewModel <|-- TournamentDetailsViewModel
    PageViewModel <|-- PlayersViewModel
    PageViewModel <|-- DashboardViewModel
    PageViewModel <|-- PairingsViewModel
    PageViewModel <|-- ResultsViewModel
    PageViewModel <|-- StandingsViewModel
    PageViewModel <|-- FinalResultsViewModel
    IDialogService <|.. DialogService

    MainViewModel *-- "8" PageViewModel : pages
    PageViewModel --> TournamentSession
    PageViewModel --> IDialogService
    PageViewModel ..> PageKind
    PairingsViewModel *-- MatchRowViewModel
    ResultsViewModel *-- ResultEntryRowViewModel
    TournamentSession --> ITournamentRepository
    TournamentSession --> TournamentService
    TournamentSession --> StandingsCalculator
```

Every view model is shown by a XAML `UserControl` of the same name without "Model"
(`HomeView`, `PlayersView`, …), which `MainWindow` hosts. The code-behind of each view
contains only `InitializeComponent()`.
