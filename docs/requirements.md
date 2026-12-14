# Requirements: Chess Tournament Manager (version 1)

This file describes the requirements of the version that is actually implemented.

## 1. Scope

The application manages **one** chess tournament at a time. Players are entered manually
for that tournament. Pairings use the **Swiss system**. The only tie-break is **Buchholz**.
Data is stored in a **JSON text file**.

Out of scope for version 1: SQL or any database, several tournaments or an archive, a
global player database, accounts and networking, rating calculations, clocks, move entry
and engines, other tournament formats, other tie-breaks.

## 2. Functional requirements

| ID | Requirement | Where it is implemented |
|---|---|---|
| FR-01 | Create a new tournament (it replaces the current one, after a confirmation). | `HomeViewModel.CreateNewTournament` |
| FR-02 | Load the saved tournament. | `HomeViewModel.LoadSavedTournament`, `JsonTournamentRepository.Load` |
| FR-03 | Show the current tournament status on the Home screen and in the window header. | `HomeViewModel`, `MainViewModel.HeaderStatus` |
| FR-04 | Edit the name, location, start date and number of rounds, only in the Setup state. | `Tournament.UpdateDetails`, `TournamentDetailsViewModel` |
| FR-05 | Add, edit and remove players, only in the Setup state. | `Tournament.AddPlayer/UpdatePlayer/RemovePlayer`, `PlayersViewModel` |
| FR-06 | Validate players: name required (at most 100 characters), rating a whole number from 0 to 4000, unique names (case-insensitive), date of birth not in the future. | `Player`, `Tournament.EnsureNameIsUnique` |
| FR-07 | Show the registered players in a DataGrid, with the player count and the minimum needed. | `PlayersView`, `PlayersViewModel.PlayerCountText` |
| FR-08 | Start the tournament only if it has at least *rounds + 1* players (minimum 2), after a confirmation. Registration and settings are then locked. | `Tournament.GetStartProblems/Start`, `DashboardViewModel` |
| FR-09 | Generate the next round with the Swiss system, only when the previous round is complete and rounds remain. | `TournamentService.GenerateNextRound`, `SwissPairingStrategy` |
| FR-10 | Pairing rules: rating order in round 1, score groups later, no rematch, colour balancing, boards numbered from 1, one bye for an odd number of players, at most one bye per player, never a player twice in a round. | `SwissPairingStrategy`, `ColorAllocator`, `PairingStrategy`, `Tournament.AddRound`, `Round` |
| FR-11 | If no valid pairing exists, fail with a clear message and add no round. | `PairingResult.Failure`, `PairingFailedException` |
| FR-12 | Show the pairings of any round (round selector): board, White, Black, result, marked bye. | `PairingsView`, `PairingsViewModel` |
| FR-13 | Enter results (1-0, ½-½, 0-1) for the current round. A bye needs no result. Results cannot be removed, and invalid results are rejected. | `ResultsViewModel`, `Tournament.RecordResult`, `Match.SetResult` |
| FR-14 | Ask for confirmation when a saved result is changed, then recalculate the standings. | `ResultsViewModel.SaveResults` |
| FR-15 | Earlier rounds are locked once a later round exists (version 1 policy). | `Tournament.RecordResult` |
| FR-16 | Calculate points (win 1, draw ½, loss 0, bye 1) from the recorded results. | `Match.GetPointsFor`, `TournamentParticipant` |
| FR-17 | Calculate Buchholz as the sum of the current points of the opponents actually played. A bye is not an opponent. | `StandingsCalculator.CalculateBuchholz` |
| FR-18 | Standings sorted by points, then Buchholz. Equal players share a rank, which is displayed with "=" and highlighted. | `StandingsCalculator`, `StandingEntry`, `StandingsView` |
| FR-19 | Complete the tournament after the last round, with a confirmation. It is then read-only. | `Tournament.Complete`, `DashboardViewModel` |
| FR-20 | Final results: the winner or tied winners, final standings with Buchholz, and a summary. | `FinalResultsViewModel`, `FinalResultsView` |
| FR-21 | Save automatically after every change. An explicit Save button is also provided. | `PageViewModel.ApplyChange`, `MainViewModel.Save` |
| FR-22 | Export a copy to a chosen JSON file, and import a JSON file. | `HomeViewModel.ExportTournament/ImportTournament` |
| FR-23 | Show clear messages for missing, malformed, incompatible or invalid files and for save errors. | `JsonTournamentRepository`, `TournamentMapper`, `TournamentStorageException` |

## 3. Non-functional requirements

| ID | Requirement | How it is met |
|---|---|---|
| NFR-01 | Windows desktop application built with C#, WPF and MVVM. | WPF project targeting `net8.0-windows`, ViewModels with commands and bindings |
| NFR-02 | Separation of concerns: the domain does not depend on WPF or storage. | Core targets plain `net8.0` and has no file or UI code |
| NFR-03 | Storage can be replaced (for example by SQL later). | `ITournamentRepository` interface |
| NFR-04 | Human-readable, versioned data. | Indented JSON, enums as text, `SchemaVersion` field |
| NFR-05 | A failed save never destroys the last valid file. | Write to `.tmp`, then `File.Replace` with a `.bak` backup |
| NFR-06 | Loaded data is validated before it is used. | `Tournament.Restore` replays the data through every domain rule |
| NFR-07 | Derived values are not stored. | Points, Buchholz, standings and round status are always calculated |
| NFR-08 | Deterministic and testable logic. | Deterministic ordering; 75 automated xUnit tests |
| NFR-09 | Responsive user interface. | Pairing search capped at 200,000 steps; small data sets |
| NFR-10 | Understandable code for students. | Small classes, comments that explain the reasons, no third-party packages in the app |
| NFR-11 | Opens and builds in Visual Studio. | Standard SDK-style `.sln` and `.csproj` files |
