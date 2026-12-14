# Report materials

This file collects material to reuse in the university report. It does **not** follow
the instructor's template, which has not been provided yet. When the template is
available, copy the relevant sections into it.

---

## 1. Project introduction

**Chess Tournament Manager** is a Windows desktop application, written in C# with WPF,
that helps a tournament director run a chess tournament from start to finish. The
director registers players, the program generates the pairings of each round using
the **Swiss system**, and the director enters the results. The program then keeps
live standings with the **Buchholz** tie-break and finally announces the winner(s).
The whole tournament is stored in a human-readable **JSON text file**.

The project is an Object-Oriented Programming exercise. It concentrates on a clean
layered architecture (MVVM), correct business rules and a meaningful use of OOP
concepts, rather than on a long list of features.

## 2. Objectives

1. Model a chess tournament with well-encapsulated classes (tournament, player, round,
   match, result).
2. Implement a documented Swiss pairing algorithm that never repeats a pairing, balances
   colours and handles byes.
3. Calculate scores and the Buchholz tie-break correctly, with shared ranks for real ties.
4. Build a usable WPF interface with the MVVM pattern, kept separate from the business logic.
5. Save and load the tournament safely as JSON text, behind a storage interface that could
   later be replaced by a database.
6. Show inheritance, polymorphism, encapsulation, abstraction and composition where they
   are genuinely useful.
7. Verify the important rules with automated unit tests.

## 3. Scope

**Included:** one tournament at a time; manual player registration; Swiss pairing;
pairings, results, standings and final-results screens; Buchholz; JSON save, load,
import and export; validation and protection of the tournament's states; unit tests;
documentation.

**Excluded (future versions):** SQL or any database, several tournaments, a global
player database, other pairing systems or tie-breaks, rating calculations, clocks,
online features.

## 4. Technologies

| Item | Choice |
|---|---|
| Language | C# 12 |
| Framework | .NET 8 (`net8.0-windows` for the app, `net8.0` for the libraries and tests) |
| User interface | WPF (XAML) with the MVVM pattern (hand-written `ViewModelBase` and `RelayCommand`, no MVVM library) |
| Persistence | `System.Text.Json`, writing JSON text files |
| Tests | xUnit 2.9 |
| IDE | Visual Studio 2022 (the solution also builds with the `dotnet` CLI) |

## 5. Functional requirements (summary)

See [requirements.md](requirements.md) for the full table (FR-01 … FR-23, NFR-01 … NFR-11).
In short, the director can:

- create or load the tournament, and edit its details and players during Setup;
- start it (registration is then locked);
- generate Swiss rounds one at a time, each only after the previous round is complete;
- enter and correct results of the current round;
- follow live standings (points, then Buchholz, with shared ranks);
- complete the tournament and view the final results;
- rely on automatic saving, and export or import the JSON file.

## 6. System architecture

Three layers in three projects, plus a test project (details in [architecture.md](architecture.md)):

- **Core:** domain models, rules, pairing, standings. It has no user interface and no file access.
- **Infrastructure:** JSON persistence behind `ITournamentRepository`.
- **WPF:** Views (XAML) and ViewModels (state and commands).

Dependencies point inwards: WPF → Infrastructure → Core. The business logic does not
depend on the user interface or on the storage, and the tests use Core and
Infrastructure without the user interface.

## 7. Class descriptions

### Core: domain

| Class | Role |
|---|---|
| `Tournament` | Root object. It owns the players and rounds, enforces the life-cycle Setup → InProgress → Completed, validates details and registration, adds rounds only when allowed, records results (current round only), and rebuilds participant histories. `Restore` rebuilds a saved tournament while re-checking every rule. |
| `Player` | A registered person (ID, name, rating, nationality, date of birth). It validates itself in `Update`. |
| `Round` | One round. It owns its matches, validates board numbering and "one appearance per player", and calculates its status from the results. |
| `Match` | One board, created with `CreateGame` or `CreateBye`. It validates results and gives each player's points. |
| `TournamentParticipant` | Tournament history of one player (points, opponents, colours, bye). It is calculated and never stored. |
| `TournamentStatus`, `RoundStatus`, `MatchResult`, `PieceColor` | Enumerations used instead of strings. |
| `TournamentRuleException`, `PairingFailedException`, `TournamentStorageException` | Exceptions with user-friendly messages. |

### Core: business logic

| Class | Role |
|---|---|
| `PairingStrategy` (abstract) | Base of all pairing systems. `GeneratePairings` checks the state, calls the abstract `CreatePairings` and verifies the result (template method). |
| `SwissPairingStrategy` | The only concrete strategy in version 1: ranking, bye choice, score-group backtracking search, colour allocation. |
| `ColorAllocator`, `ColorPreference`, `PreferenceStrength` | Colour preferences, the conflict level between two players, and choosing who plays White. |
| `BoardPairing`, `PairingResult` | The output of a strategy: the boards, or a failure message. |
| `TournamentService` | The workflow step "generate next round". It depends only on the abstract `PairingStrategy`. |
| `StandingsCalculator`, `StandingEntry` | Points, Buchholz, sorting, shared ranks and winners. |
| `ITournamentRepository` | The storage contract (save, load, exists, location). |

### Infrastructure

| Class | Role |
|---|---|
| `JsonTournamentRepository` | JSON implementation: safe save (temp file, replace, backup), load with clear errors, schema version check. |
| `TournamentMapper` | Converts the domain to DTOs and back (through `Tournament.Restore`). |
| `TournamentFileDto`, `TournamentDto`, `PlayerDto`, `RoundDto`, `MatchDto` | The exact shape of the JSON file. |

### WPF

| Class | Role |
|---|---|
| `App` | Composition root: creates the repository, strategy, services and main window. |
| `ViewModelBase`, `RelayCommand` | MVVM building blocks (`INotifyPropertyChanged`, `ICommand`). |
| `TournamentSession` | Holds the single open tournament and the services, and notifies the pages of changes. |
| `IDialogService` / `DialogService` | Message boxes and file dialogs, kept out of the view models. |
| `MainViewModel` | Navigation, the Save command, the header and the status bar. |
| `PageViewModel` (abstract) and its 8 subclasses | One per screen: Home, Details, Players, Dashboard, Pairings, Results, Standings, Final Results. |
| `MatchRowViewModel`, `ResultEntryRowViewModel` | Rows of the pairings and results tables. |
| `InverseBooleanConverter` | XAML helper (`IsEditable` → `IsReadOnly`). |

## 8. OOP concepts in this project

| Concept | Example in the code |
|---|---|
| Encapsulation | `Tournament`'s private lists and setters; every change goes through a validating method (`AddPlayer`, `Start`, `AddRound`, `RecordResult`, …). |
| Inheritance | `SwissPairingStrategy : PairingStrategy`; `PairingFailedException : TournamentRuleException`; each page `: PageViewModel : ViewModelBase`. |
| Polymorphism | `TournamentService` calls `PairingStrategy.GeneratePairings`, which runs the overridden `SwissPairingStrategy.CreatePairings`. `MainViewModel` refreshes pages through `PageViewModel.Refresh()`. |
| Abstraction / interfaces | `ITournamentRepository` (JSON today, SQL possible later); `IDialogService`; the abstract `PairingStrategy`. |
| Composition | Tournament → Players and Rounds → Matches. |

## 9. Swiss system (short explanation for the report)

In a Swiss tournament everybody plays every round against an opponent with a similar
score, and nobody meets the same opponent twice. Round 1 pairs the top half of the
rating list against the bottom half (1–5, 2–6, 3–7, 4–8 for eight players). In later
rounds, players are grouped by points. Inside a group the top half again meets the
bottom half, and a player who cannot be paired in their group "floats" to the nearest
group. Colours are balanced so that players alternate White and Black when possible.
With an odd number of players, the lowest-ranked player who has not had a bye receives
one, worth 1 point. Our implementation uses a backtracking search. If a choice makes the
rest impossible to pair, the choice is undone and another opponent is tried. If no valid
pairing exists at all, the program refuses to create the round instead of allowing a
rematch. The full rules and limitations are in
[pairing-and-tie-break-rules.md](pairing-and-tie-break-rules.md).

## 10. Buchholz (short explanation for the report)

When two players finish with the same number of points, Buchholz rewards the one who met
stronger opposition. It is the **sum of the current points of all opponents a player
actually played**. A bye is not an opponent and adds nothing. Standings are sorted by
points, then Buchholz. If two players are still equal, they share the rank (for example
"2="). Version 1 has no further tie-break.

Example: P1 beat P3 (0 points) and drew with P2 (1 point), so P1's Buchholz is 0 + 1 = 1.

## 11. Testing results

**Test project:** `tests/ChessTournamentManager.Tests` (xUnit, deterministic data, no UI).

**Run on 14 December 2026, Windows 11, .NET SDK 10.0.401, target net8.0:**

```
Passed!  - Failed: 0, Passed: 75, Skipped: 0, Total: 75
```

| Test class | Tests | What is covered |
|---|---|---|
| `ScoringTests` | 10 | win, draw, loss and bye points; no points without a result; result for a bye rejected; invalid results rejected; participant totals |
| `BuchholzAndStandingsTests` | 7 | hand-calculated Buchholz; current (not historical) opponent points; bye not counted; sorting; shared ranks ("1="); rating is not a tie-break; editing a result updates the standings |
| `SwissPairingTests` | 16 | first round 1–5/2–6/3–7/4–8 with alternating colours; deterministic order with equal ratings; consecutive boards with the bye last; score groups in round 2; one float for an odd group; no rematch over 7 rounds; colours alternate and stay within ±2; colour allocator; bye to the lowest-ranked player; no second bye; bye impossible → failure; impossible pairing → clear failure, no round added; no new round before the current round is complete; no round beyond the limit; random tournaments (4–15 players) always valid or failing safely |
| `TournamentWorkflowTests` | 27 | empty name; invalid round count; details locked after the start; negative and zero rating; empty player name; duplicate names (case-insensitive); unique IDs; registration locked; too few players; start; no rounds before the start; player twice in a round; rematch rejected; incomplete round rejected; bye result rejected; invalid results; round status; correction of the current round; earlier rounds locked; completion rules; read-only completed tournament; full run from setup to completion |
| `JsonRepositoryTests` | 15 | exact save/load round trip including standings; continuing after a load; completed tournament round trip; readable JSON with SchemaVersion and no stored standings; backup file and no leftover temp file; missing file; malformed JSON (4 cases); missing SchemaVersion; newer SchemaVersion; invalid data (negative rating); unknown player in a match; a failed load does not modify the file |

**Manual check of the running WPF application (14 December 2026):** the application
started, and the following steps worked in the real window: Home screen, *New tournament*
→ Tournament Details, registering 7 players (auto-saved, status bar updated), the
duplicate name "alice haddad" rejected with the message *A player named "alice haddad" is
already registered*, *Start tournament* confirmation dialog, offer to generate round 1,
and the round 1 Pairings screen (Alice–Dani, Elie–Bilal, Carla–Farah, bye to Georges,
the lowest-rated player).

**Not yet checked by hand in the running application:** results entry through the
drop-down lists, the Standings and Final Results screens, and export/import. Their logic
is covered by the unit tests. Check them by following the screenshots checklist below.

## 12. Screenshots checklist (for the report and the presentation)

Tip: **Home → Import from JSON… → `Data/tournament.json`** loads a completed sample
tournament, which is useful for screens 10–12. Use a fresh tournament for screens 1–9.

- [ ] 1. Home screen with no tournament (welcome text, data-file path, rules banner)
- [ ] 2. Tournament Details being edited (Setup state)
- [ ] 3. Player Registration with several players in the DataGrid and the player count
- [ ] 4. A validation message (for example a duplicate name or a negative rating)
- [ ] 5. Dashboard in Setup ("Before starting: …" message) and the *Start tournament* confirmation
- [ ] 6. Pairings of round 1 (board numbers, colours, highlighted bye)
- [ ] 7. Enter Results with some results chosen (highlighted rows) and the correction confirmation
- [ ] 8. Dashboard message "Round N is not complete…" (a new round is blocked)
- [ ] 9. Standings during the tournament, showing a tie ("2=" highlighted)
- [ ] 10. Pairings of a later round (score groups, round selector)
- [ ] 11. *Complete tournament* confirmation and the Final Results screen (winner or shared winners)
- [ ] 12. Details or Players screen after the start, showing the lock banner
- [ ] 13. The JSON file opened in a text editor (SchemaVersion, players, rounds, results)
- [ ] 14. Visual Studio Test Explorer showing 75 passing tests
- [ ] 15. Solution Explorer showing the Core, Infrastructure, WPF and Tests projects
- [ ] 16. Rendered use-case diagram and class diagram (from the `docs/` sources)

## 13. Suggested structure for the 8-minute presentation

This is only a suggestion; adapt it to the instructor's instructions.

1. (0:45) Problem and objectives: one Swiss tournament, Buchholz, JSON.
2. (1:00) Architecture: the three layers, MVVM, the class diagram highlights
   (`PairingStrategy` → `SwissPairingStrategy`, `ITournamentRepository`).
3. (3:00) Live demo: create → players → start → round 1 → results → standings → round 2
   → (import the sample) → final results.
4. (0:45) Swiss and Buchholz rules, and the tests (75 passing).
5. (0:30) Limitations and future work (SQL storage, more tie-breaks, a player database).
6. (2:00) Questions.

## 14. Submission checklist

- [ ] ZIP of the whole folder **without** `bin/`, `obj/` and `.vs/` (they are rebuilt automatically).
- [ ] Saved data file: `Data/tournament.json` (or a file exported from the application).
- [ ] Use-case diagram: `docs/use-case-diagram.md` (exported to PNG for the report).
- [ ] Class diagram: `docs/class-diagram.md` (exported to PNG for the report).
- [ ] Report written in the instructor's template.
