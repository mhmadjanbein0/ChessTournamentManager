# Class diagram (SwissGrid version 2)

The diagrams below match the code in `src/`. Diagram 1 shows the domain and business
logic (Core), diagram 2 the storage layer, and diagram 3 the WPF view models.
Members added in version 2 are listed in the table at the end.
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
        WhiteForfeitWin
        BlackForfeitWin
        DoubleForfeit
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
        +bool IsSetup
        +int? PlayoffWinnerId
        +bool CanAddLateEntry
        +bool CanAddPlayers
        +bool CanGenerateNextRound
        +bool CanComplete
        +int NextRoundNumber
        +Tournament(name, location, startDate, numberOfRounds)
        +UpdateDetails(name, location, startDate, numberOfRounds) void
        +AddPlayer(fullName, rating, nationality, dateOfBirth, fideId) Player
        +UpdatePlayer(playerId, fullName, rating, nationality, dateOfBirth, fideId) void
        +RemovePlayer(playerId) void
        +WithdrawPlayer(playerId) void
        +ReinstatePlayer(playerId) void
        +GetPlayer(playerId) Player
        +GetActivePlayers(roundNumber) IReadOnlyList~Player~
        +GetStartProblems() IReadOnlyList~string~
        +Start() void
        +GetNextRoundProblem() string?
        +AddRound(round) void
        +RecordResult(roundNumber, boardNumber, result) void
        +GetRound(roundNumber) Round
        +GetCompleteProblem() string?
        +Complete() void
        +SetPlayoffWinner(playerId) void
        +GetParticipants() IReadOnlyList~TournamentParticipant~
        +Restore(...)$ Tournament
        -EnsureSetup(what) void
        -EnsureNotCompleted(what) void
        -EnsureNameIsUnique(fullName, ignorePlayerId) void
        -EnsureFideIdIsUnique(fideId, ignorePlayerId) void
        -ValidateRoundAgainstHistory(round) void
    }

    class Player {
        +int Id
        +string FullName
        +int Rating
        +string? Nationality
        +DateTime? DateOfBirth
        +long? FideId
        +int JoinedRound
        +int? WithdrawnAfterRound
        +bool IsWithdrawn
        +Player(id, fullName, rating, nationality, dateOfBirth, fideId)
        +Update(fullName, rating, nationality, dateOfBirth, fideId) void
        +IsActiveIn(roundNumber) bool
        +TryParseFideId(text, out fideId)$ bool
        +Restore(...)$ Player
        ~SetJoinedRound(roundNumber) void
        ~SetWithdrawnAfterRound(roundNumber) void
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
        +bool IsPlayed
        +bool IsForfeit
        +string ResultText
        +IReadOnlyList~MatchResult~ GameResults$
        +CreateGame(round, board, whiteId, blackId)$ Match
        +CreateBye(round, board, playerId)$ Match
        +SetResult(result) void
        +Involves(playerId) bool
        +GetOpponentId(playerId) int?
        +GetPointsFor(playerId) decimal
        +IsForfeitWinFor(playerId) bool
        +IsPlayedWinFor(playerId) bool
        +ResultToText(result)$ string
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
        +bool HasForfeitWin
        +bool CanReceiveBye
        +IReadOnlyList~PlayedGame~ PlayedGames
        +int RoundsWithBoard
        +int PendingGames
        +decimal UnplayedPoints
        +int Wins
        +int ColorBalance
        +HasPlayed(opponentId) bool
        ~AddMatch(match) void
    }

    class PlayedGame {
        <<record>>
        +int RoundNumber
        +int OpponentId
        +decimal Points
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
        +GetWinners(tournament) IReadOnlyList~StandingEntry~
        +GetTiedForFirst(tournament) IReadOnlyList~int~
        -BuildRows(tournament)$ List~Row~
        -Compare(a, b)$ int
    }

    class TieBreaks {
        <<static>>
        +BuchholzContributions(participant, pointsById, roundsPlayed)$ IReadOnlyList~decimal~
        +Buchholz(participant, pointsById, roundsPlayed)$ decimal
        +BuchholzCut1(participant, pointsById, roundsPlayed)$ decimal
        +SonnebornBerger(participant, pointsById)$ decimal
        +DirectEncounter(group)$ IReadOnlyDictionary?
        +UnplayedRounds(participant, roundsPlayed)$ int
    }

    class StandingEntry {
        +int Rank
        +bool IsTied
        +string RankText
        +Player Player
        +decimal Points
        +decimal BuchholzCut1
        +decimal Buchholz
        +decimal SonnebornBerger
        +decimal? DirectEncounter
        +int Wins
        +int GamesPlayed
        +bool HadBye
        +bool IsWithdrawn
        +bool DecidedByArbiter
    }

    class TournamentStatistics {
        +int PlayerCount
        +int ActivePlayerCount
        +int WithdrawnCount
        +int LateEntryCount
        +int? AverageRating
        +int RoundsRemaining
        +int GamesFinished
        +int GamesWaiting
        +int GamesNotPairedYet
        +int WhiteWins
        +int Draws
        +int BlackWins
        +int Forfeits
        +int Byes
        +Calculate(tournament)$ TournamentStatistics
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
    TournamentParticipant *-- PlayedGame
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
    StandingsCalculator ..> TieBreaks : uses
    StandingsCalculator ..> Tournament
    TieBreaks ..> TournamentParticipant
    TournamentStatistics ..> Tournament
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
        +string ApplicationName$
        +string DefaultFileName$
        -JsonSerializerOptions JsonOptions$
        -string _filePath
        +string DefaultFilePath$
        +string LegacyFilePath$
        +JsonTournamentRepository(filePath)
        +TryImportLegacyFile(newPath, legacyPath)$ bool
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
        +int? PlayoffWinnerId
    }
    class PlayerDto {
        +int Id
        +string? FullName
        +int Rating
        +string? Nationality
        +DateTime? DateOfBirth
        +long? FideId
        +int? JoinedRound
        +int? WithdrawnAfterRound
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
        +string Icon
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
        +string HeaderLocation
        +string HeaderDate
        +string HeaderPlayers
        +string HeaderRounds
        +bool HasTournament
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
    class PlayersViewModel {
        +ObservableCollection~PlayerRow~ Players
        +string FideIdText
        +ICommand WithdrawCommand
        +ICommand ReinstateCommand
    }
    class DashboardViewModel {
        +TournamentStatistics? Stats
        +double ProgressPercent
    }
    class PairingsViewModel {
        +ObservableCollection~RoundTab~ Rounds
        +ICommand PrintCommand
    }
    class ResultsViewModel {
        +ObservableCollection~RoundTab~ Rounds
        +RoundTab? SelectedRound
        +bool IsOlderRound
    }
    class StandingsViewModel {
        +ICommand PrintCommand
    }
    class FinalResultsViewModel {
        +ObservableCollection~Player~ TiedForFirst
        +bool NeedsArbiterDecision
        +Player? SelectedPlayoffWinner
        +ICommand DecideWinnerCommand
        +ICommand CancelDecisionCommand
        +ICommand PrintCommand
    }
    class MatchRowViewModel
    class ResultEntryRowViewModel {
        +MatchResult SelectedResult
        +IReadOnlyList~ResultOption~ Options
        +bool IsModified
        +bool IsCorrection
        +TryApplyShortcut(key) bool
    }
    class RoundTab {
        <<record>>
        +int Number
        +string Text
        +bool IsComplete
    }
    class ResultOption {
        <<record>>
        +MatchResult Value
        +string Text
        +string Shortcut
    }
    class MetaItem {
        <<record>>
        +string Icon
        +string Text
    }
    class StatTag {
        <<record>>
        +string Label
        +string Value
    }
    class RoundHelpers {
        <<static>>
        +PointsBefore(tournament, roundNumber)$ Dictionary
        +FormatPoints(points)$ string
        +Count(count, word)$ string
    }
    class PrintService {
        <<static>>
        +PrintPairings(tournament, round)$ void
        +PrintStandings(tournament, standings, subtitle)$ void
    }
    class AppBranding {
        <<static>>
        +string Name$
        +string Version$
        +ImageSource? Logo$
        +ImageSource? WindowIcon$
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
    ResultEntryRowViewModel ..> ResultOption
    PairingsViewModel ..> RoundTab
    ResultsViewModel ..> RoundTab
    PageViewModel ..> MetaItem : subtitles
    FinalResultsViewModel ..> StatTag
    PairingsViewModel ..> PrintService
    StandingsViewModel ..> PrintService
    FinalResultsViewModel ..> PrintService
    MainViewModel ..> AppBranding
    TournamentSession --> ITournamentRepository
    TournamentSession --> TournamentService
    TournamentSession --> StandingsCalculator
```

Every view model is shown by a XAML `UserControl` of the same name without "Model"
(`HomeView`, `PlayersView`, …), which `MainWindow` hosts. The code-behind of each view
contains only `InitializeComponent()`, except `ResultsView`, which turns a key press (1, 5,
0, +, -, *) into a result and moves the focus to the next board, and `MainWindow`, which
sets the window icon and asks before closing with unsaved changes.

## 4. What changed in version 2

| Class | Added in version 2 | Why |
|---|---|---|
| `MatchResult` | `WhiteForfeitWin`, `BlackForfeitWin`, `DoubleForfeit` | Forfeits (+/-, -/+, -/-) |
| `Match` | `IsPlayed`, `IsForfeit`, `GameResults`, `IsForfeitWinFor`, `IsPlayedWinFor` | Forfeits score points but are not played games |
| `Player` | `FideId`, `JoinedRound`, `WithdrawnAfterRound`, `IsActiveIn`, `TryParseFideId` | FIDE ID, late entries, withdrawals |
| `Tournament` | `WithdrawPlayer`, `ReinstatePlayer`, `CanAddLateEntry`, `GetActivePlayers`, `GetRound`, `SetPlayoffWinner`, `PlayoffWinnerId`; `RecordResult` now accepts any round | Withdrawals, late entries, corrections, arbiter decision |
| `TournamentParticipant` | `PlayedGames`, `HasForfeitWin`, `CanReceiveBye`, `UnplayedPoints`, `Wins` | Tie-breaks and the bye rule |
| `TieBreaks` (new) | Buchholz Cut-1, Buchholz, Sonneborn-Berger, Direct encounter | Five tie-breaks so that first place has one winner |
| `StandingsCalculator`, `StandingEntry` | Tie-break chain and the new columns, arbiter decision | Same |
| `TournamentStatistics` (new) | Counts and averages for the dashboard | Tournament information |
| `JsonTournamentRepository` and DTOs | Format 2, new fields, legacy-file import | Save the new data; keep version-1 files readable |
| `PrintService`, `AppBranding`, `RoundHelpers`, `MetaItem`, `StatTag`, `RoundTab`, `ResultOption` (new, WPF) | Printing, logo and name, round tabs, icon subtitles | New interface |
