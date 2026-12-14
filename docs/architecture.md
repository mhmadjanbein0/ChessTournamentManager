# Architecture

## 1. Projects and layers

```mermaid
flowchart LR
    WPF["ChessTournamentManager.WPF<br/>(net8.0-windows)<br/>Views + ViewModels"]
    INF["ChessTournamentManager.Infrastructure<br/>(net8.0)<br/>JSON persistence"]
    CORE["ChessTournamentManager.Core<br/>(net8.0)<br/>Models, rules, pairing, standings"]
    TST["ChessTournamentManager.Tests<br/>(net8.0, xUnit)"]
    WPF --> CORE
    WPF --> INF
    INF --> CORE
    TST --> CORE
    TST --> INF
```

| Layer | Project / folder | Responsibility | Must NOT |
|---|---|---|---|
| Models / Domain | `Core/Models`, `Core/Enums`, `Core/Exceptions` | Tournament, players, rounds, matches and results. Protects its own state and rules. | Know about WPF, files or JSON |
| Business logic | `Core/Pairing`, `Core/Standings`, `Core/Services` | Swiss pairing, colour allocation, scoring and Buchholz, round generation | Know about WPF or storage |
| Storage contract | `Core/Interfaces/ITournamentRepository` | A small save/load contract | Depend on any implementation |
| Storage | `Infrastructure/Persistence` | Mapping to DTOs, JSON with `System.Text.Json`, safe writes, validation on load | Contain tournament rules (it calls `Tournament.Restore`) |
| ViewModels | `WPF/ViewModels`, `WPF/Services` | Screen state, commands, navigation, confirmations, auto-save | Contain pairing or scoring algorithms |
| Views | `WPF/Views`, `WPF/Resources` | XAML layout and styles | Contain business logic (code-behind is only `InitializeComponent`, plus one window-closing hook) |

**Target framework.** The application targets `net8.0-windows`, as the specification
requires. The development machine had only the .NET 10 SDK, plus the .NET 8 runtime, and
that SDK builds .NET 8 projects. Core and Infrastructure target plain `net8.0`, so the
business logic and the tests do not depend on Windows.

**Packages.** The application uses no third-party packages. It uses `System.Text.Json`,
which is part of .NET. The test project uses xUnit, `xunit.runner.visualstudio` and
`Microsoft.NET.Test.Sdk`.

## 2. Composition root

`App.OnStartup` (`WPF/App.xaml.cs`) is the only place that chooses the concrete classes:

```csharp
ITournamentRepository repository = new JsonTournamentRepository(JsonTournamentRepository.DefaultFilePath);
PairingStrategy pairingStrategy = new SwissPairingStrategy();
var tournamentService = new TournamentService(pairingStrategy);
var session = new TournamentSession(repository, path => new JsonTournamentRepository(path),
                                    tournamentService, new StandingsCalculator());
var mainViewModel = new MainViewModel(session, new DialogService());
```

To replace JSON with SQL later, you would write `SqlTournamentRepository : ITournamentRepository`
and change one line here. The tournament rules would not change.

## 3. MVVM structure

- `MainWindow` shows a sidebar, a header, a status bar and a `ContentControl` bound to
  `MainViewModel.CurrentPage`. Implicit `DataTemplate`s map each page view model to its
  `UserControl`.
- Every page view model derives from `PageViewModel`, which derives from `ViewModelBase`
  (`INotifyPropertyChanged`). Each page states its `Title`, its `Kind` and whether it
  `IsAvailable` in the current state. For example, Final Results is available only when
  the tournament is completed.
- Buttons bind to `RelayCommand` (`ICommand`), and each command's `CanExecute` follows the
  tournament state. For example, *Generate next round* is enabled only when
  `Tournament.CanGenerateNextRound` is true.
- `TournamentSession` holds the single open tournament. Every page shares it, and it raises
  `TournamentChanged`, which makes all pages refresh.
- `IDialogService` and `DialogService` wrap `MessageBox` and the file dialogs, so the view
  models never create windows.

| Screen (spec §9) | View | ViewModel |
|---|---|---|
| Home / Tournament Setup | `HomeView` | `HomeViewModel` |
| Tournament Details | `TournamentDetailsView` | `TournamentDetailsViewModel` |
| Player Registration | `PlayersView` | `PlayersViewModel` |
| Tournament Dashboard | `DashboardView` | `DashboardViewModel` |
| Pairings | `PairingsView` | `PairingsViewModel` (+ `MatchRowViewModel`) |
| Enter Results | `ResultsView` | `ResultsViewModel` (+ `ResultEntryRowViewModel`) |
| Standings | `StandingsView` | `StandingsViewModel` |
| Final Results | `FinalResultsView` | `FinalResultsViewModel` |

## 4. Data flow examples

### Generating a round

```mermaid
sequenceDiagram
    actor TD as Tournament director
    participant V as DashboardView
    participant VM as DashboardViewModel
    participant S as TournamentService
    participant P as PairingStrategy (Swiss)
    participant T as Tournament
    participant R as ITournamentRepository (JSON)
    TD->>V: click "Generate next round"
    V->>VM: GenerateNextRoundCommand
    VM->>S: GenerateNextRound(tournament)
    S->>T: GetNextRoundProblem()
    S->>P: GeneratePairings(tournament)
    P->>T: GetParticipants()
    P->>P: CreatePairings(...) (polymorphic) + rule check
    P-->>S: PairingResult
    S->>T: AddRound(round) (rules checked again)
    VM->>R: Save(tournament) (auto-save)
    VM-->>V: TournamentChanged → pages refresh, navigate to Pairings
```

### Entering results

`ResultsViewModel` keeps the user's choices in `ResultEntryRowViewModel.SelectedResult`.
When the user clicks *Save results*, it checks every change first. It rejects attempts to
remove a saved result and asks for confirmation before corrections. Then it calls
`Tournament.RecordResult` for each board and saves. The standings are recalculated from the
results every time, so they are always up to date.

### Saving and loading

- **Save:** `TournamentMapper.ToDto` builds DTOs, which are serialised with
  `System.Text.Json` (indented, enums as text, `SchemaVersion = 1`). The JSON is written
  to `tournament.json.tmp`, and then `File.Replace` swaps it in, keeping the previous file
  as `tournament.json.bak`.
- **Load:** the file is read and deserialised (`JsonException` becomes a friendly message),
  and its `SchemaVersion` is checked. `TournamentMapper.FromDto` then calls
  `Tournament.Restore`, which replays the data through the normal domain methods: adding
  players, starting, adding rounds and completing. This means a corrupted or hand-edited
  file is rejected with a clear `TournamentStorageException`.

## 5. Where the OOP concepts appear

| Concept | Where | Why it is useful here |
|---|---|---|
| **Encapsulation** | `Tournament` (private lists exposed as `IReadOnlyList`, private setters, state checks in every method), `Player.Update` (validation), `Match.SetResult`, `Round` (validated in its constructor) | Code outside these classes cannot put the tournament into an invalid state, for example by adding a player after the start, repeating a pairing or giving a bye a result. |
| **Inheritance** | `SwissPairingStrategy : PairingStrategy`; `PairingFailedException : TournamentRuleException : Exception`; `PageViewModel : ViewModelBase`, and each page `: PageViewModel` | Each is a real "is-a" relationship: Swiss *is a* pairing strategy, a pairing failure *is a* rule violation, and each screen *is a* page. Domain entities (Player, Match, …) have **no** artificial subclasses. |
| **Polymorphism** | `TournamentService` holds a `PairingStrategy` and calls `GeneratePairings`, which calls the **abstract** `CreatePairings` that Swiss overrides. The pages are also used through `PageViewModel` (`Refresh`, `IsAvailable`). | The workflow does not know which pairing system it uses, so another system could be added without changing `TournamentService`. Version 1 registers only `SwissPairingStrategy`. |
| **Abstraction / interfaces** | `ITournamentRepository` (implemented by `JsonTournamentRepository`), `IDialogService`, the abstract `PairingStrategy` | Storage can change (for example to SQL), and the view models do not depend on concrete windows. |
| **Composition** | `Tournament` owns `Player`s and `Round`s; `Round` owns `Match`es; `TournamentSession` holds the services | This mirrors the real world: a round cannot exist outside its tournament. |
| **Template method** (design pattern) | `PairingStrategy.GeneratePairings` checks the state, calls `CreatePairings` and verifies the answer | Every future strategy is automatically protected against invalid pairings. |

## 6. Version 1 design decisions

1. **Editing earlier results is prevented.** Only the current (latest) round can be
   edited. The other option, invalidating and regenerating later rounds, is riskier and
   was not chosen.
2. **Completing the tournament is an explicit action.** The user can still correct the last
   round before closing the tournament, after which everything is read-only.
3. **Round status is calculated** from the matches (Pending, InProgress or Completed), not stored.
4. **`TournamentParticipant` is rebuilt** from the matches whenever it is needed and is
   never saved, so it cannot disagree with the results.
5. **Duplicate policy.** Player IDs are generated (highest ID + 1) and are unique. Full names
   must be unique, ignoring case and surrounding spaces.
6. **Minimum players = rounds + 1** (at least 2). Without this, the rules (no rematch, one
   bye per player) could not hold for every round.
7. **Auto-save after each change**, plus an explicit Save button. If a save fails, the window
   asks for confirmation before closing.
8. **Data location:** `%LOCALAPPDATA%\ChessTournamentManager\tournament.json`, a folder of
   the current user that is always writable.
