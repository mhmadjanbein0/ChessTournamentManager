# Requirements: SwissGrid (version 2)

This file describes the requirements of the version that is actually implemented.

## 1. Scope

SwissGrid manages **local chess tournaments** (club, school or university events of about
20–30 players) with the **Swiss system only**. One tournament is open at a time. Players
are entered manually for that tournament. Standings use a FIDE-style tie-break chain and,
if needed, the arbiter's decision, so there is always one winner. Data is stored in a
**JSON text file**.

Out of scope: SQL or any database (planned), several tournaments open at once or an
archive, a global player database, accounts and networking, rating calculations, clocks,
move entry and engines, other tournament formats (round-robin, knockout, teams).

## 2. Functional requirements

| ID | Requirement | Where it is implemented |
|---|---|---|
| FR-01 | Create a new tournament (it replaces the current one, after a confirmation). | `HomeViewModel.CreateNewTournament` |
| FR-02 | Load the saved tournament. | `HomeViewModel.LoadSavedTournament`, `JsonTournamentRepository.Load` |
| FR-03 | Show the current tournament status on the Home screen and in the window header. | `HomeViewModel`, `MainViewModel.HeaderStatus` |
| FR-04 | Edit the name, location, start date and number of rounds, only in the Setup state. | `Tournament.UpdateDetails`, `TournamentDetailsViewModel` |
| FR-05 | Add, edit and remove players in the Setup state. After the start: correct a player's information, add a late entry, delete a late entry not yet paired. Nothing after completion. | `Tournament.AddPlayer/UpdatePlayer/RemovePlayer`, `PlayersViewModel` |
| FR-06 | Validate players: name required (at most 100 characters), rating a whole number from 0 to 4000, unique names (case-insensitive), optional FIDE ID (digits only, at most 10, unique), date of birth not in the future. | `Player`, `Tournament.EnsureNameIsUnique/EnsureFideIdIsUnique` |
| FR-05b | Late entry: a player added after the start joins the next round and scores 0 for the rounds missed. | `Player.JoinedRound`, `Tournament.AddPlayer` |
| FR-05c | Withdraw a player during the tournament (not paired anymore, games kept); cancel the withdrawal before the next round. | `Tournament.WithdrawPlayer/ReinstatePlayer` |
| FR-07 | Show the registered players in a DataGrid, with the player count and the minimum needed. | `PlayersView`, `PlayersViewModel.PlayerCountText` |
| FR-08 | Start the tournament only if it has at least *rounds + 1* players (minimum 2), after a confirmation. Registration and settings are then locked. | `Tournament.GetStartProblems/Start`, `DashboardViewModel` |
| FR-09 | Generate the next round with the Swiss system, only when the previous round is complete and rounds remain. | `TournamentService.GenerateNextRound`, `SwissPairingStrategy` |
| FR-10 | Pairing rules: rating order in round 1, score groups later, no rematch, colour balancing, boards numbered from 1, one bye for an odd number of players, at most one bye per player, never a player twice in a round. | `SwissPairingStrategy`, `ColorAllocator`, `PairingStrategy`, `Tournament.AddRound`, `Round` |
| FR-11 | If no valid pairing exists, fail with a clear message and add no round. | `PairingResult.Failure`, `PairingFailedException` |
| FR-12 | Show the pairings of any round (round selector): board, White, Black, result, marked bye. | `PairingsView`, `PairingsViewModel` |
| FR-13 | Enter results (1-0, ½-½, 0-1, +/-, -/+, -/-) for any round, with quick keyboard entry. A bye needs no result. Results cannot be removed, and invalid results are rejected. | `ResultsViewModel`, `Tournament.RecordResult`, `Match.SetResult` |
| FR-14 | Ask for confirmation when a saved result is changed (showing old → new), then recalculate the standings. | `ResultsViewModel.SaveResults` |
| FR-15 | Results of earlier rounds can be corrected while the tournament is in progress; later pairings are not changed. | `Tournament.RecordResult` |
| FR-16 | Calculate points (win 1, draw ½, loss 0, bye 1, forfeit win 1, forfeit loss 0) from the recorded results. | `Match.GetPointsFor`, `TournamentParticipant` |
| FR-17 | Tie-breaks: Buchholz Cut-1, Buchholz, Sonneborn-Berger, Direct encounter, Games won. Unplayed rounds count as a game against an opponent with the player's own score (FIDE C.07 2023, Art. 16.4). | `TieBreaks`, `StandingsCalculator` |
| FR-18 | Standings sorted by points, then the tie-breaks in order. Players equal on everything share a rank, displayed with "=" and highlighted. | `StandingsCalculator`, `StandingEntry`, `StandingsView` |
| FR-18b | If first place is still shared after the tournament is finished, the arbiter records the winner (play-off or drawing of lots). | `Tournament.SetPlayoffWinner`, `FinalResultsViewModel` |
| FR-18c | Dashboard statistics: players, average and range of ratings, games played/left, rounds left, result split, byes, forfeits, late entries. | `TournamentStatistics`, `DashboardViewModel` |
| FR-18d | Print the pairings of a round and the standings (or save them as PDF). | `PrintService` |
| FR-19 | Complete the tournament after the last round, with a confirmation. It is then read-only. | `Tournament.Complete`, `DashboardViewModel` |
| FR-20 | Final results: the winner, final standings with every tie-break, and a summary. | `FinalResultsViewModel`, `FinalResultsView` |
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
| NFR-08 | Deterministic and testable logic. | Deterministic ordering; 100 automated xUnit tests |
| NFR-09 | Responsive user interface. | Pairing search capped at 200,000 steps; small data sets |
| NFR-10 | Understandable code for students. | Small classes, comments that explain the reasons, no third-party packages in the app |
| NFR-11 | Opens and builds in Visual Studio. | Standard SDK-style `.sln` and `.csproj` files |
