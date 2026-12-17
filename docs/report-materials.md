# Report materials (SwissGrid version 2)

This file collects material to reuse in the university report. It does **not** follow
the instructor's template, which has not been provided yet. When the template is
available, copy the relevant sections into it.

---

## 1. Project introduction

**SwissGrid** is a Windows desktop application, written in C# with WPF, for running
**local chess tournaments with the Swiss system**: a club, school or university event
with about 20–30 players. The arbiter registers the players, SwissGrid pairs each round
with the Swiss system, the arbiter enters the results (including forfeits), and the
program keeps live standings with **five FIDE tie-breaks** until there is **one winner**.
The whole tournament is stored in a human-readable **JSON text file**.

SwissGrid was made by students of the **Faculty of Engineering, Lebanese University**, as
an Object-Oriented Programming project. It is version 2 of the project; version 1 was
called *Chess Tournament Manager*. Version 2 came from testing version 1 by hand: the
interface was plain, players had no FIDE ID, several players could finish as "winners",
the arbiter could not correct a mistake in an earlier round, and the program showed
little information about the tournament.

The project concentrates on a clean layered architecture (MVVM), correct business rules
and a meaningful use of OOP concepts, rather than on a long list of features. Its
interface follows the layout of Swiss-Manager, the program most arbiters know (dense
tables, one tab per round, fast keyboard entry), with a modern look.

## 2. Objectives

1. Model a chess tournament with well-encapsulated classes (tournament, player, round,
   match, result).
2. Implement a documented Swiss pairing algorithm that never repeats a pairing, balances
   colours and handles byes.
3. Rank players with points and a fixed chain of five tie-breaks, so that first place has a
   single winner (with an arbiter's play-off decision as the last step).
4. Let the arbiter handle real situations: forfeits, withdrawals, late entries and
   corrections of earlier results.
5. Build a usable WPF interface with the MVVM pattern, kept separate from the business logic.
6. Save and load the tournament safely as JSON text, behind a storage interface that could
   later be replaced by a database, and keep version-1 files readable.
7. Show inheritance, polymorphism, encapsulation, abstraction and composition where they
   are genuinely useful.
8. Verify the important rules with automated unit tests.

## 3. Scope

**Included:** one tournament at a time; Swiss system only; manual player registration with
an optional FIDE ID; late entries and withdrawals; Swiss pairing; results with forfeits;
correction of any earlier result while the tournament runs; standings with Buchholz Cut-1,
Buchholz, Sonneborn-Berger, Direct encounter and Wins; arbiter decision for a shared first
place; dashboard statistics; printing of pairings and standings; JSON save, load, import
and export; unit tests; documentation.

**Excluded (future versions):** SQL or any database, several tournaments at once, a
global player database, other pairing systems (round robin, knockout, teams), rating
calculations, clocks, online features.

## 4. Technologies

| Item | Choice |
|---|---|
| Language | C# 12 |
| Framework | .NET 8 (`net8.0-windows` for the app, `net8.0` for the libraries and tests) |
| User interface | WPF (XAML) with the MVVM pattern (hand-written `ViewModelBase` and `RelayCommand`, no MVVM library); Segoe MDL2 icons |
| Printing | WPF `FlowDocument` and `PrintDialog` (works with "Microsoft Print to PDF") |
| Persistence | `System.Text.Json`, writing JSON text files (format 2) |
| Tests | xUnit 2.9 |
| Delivery | One self-contained file, `SwissGrid.exe`, built and published as a GitHub Release by GitHub Actions |
| IDE | Visual Studio 2022 (the solution also builds with the `dotnet` CLI) |

## 5. Functional requirements (summary)

See [requirements.md](requirements.md) for the full table. In short, the arbiter can:

- create or load the tournament, and edit its details and players during Setup;
- give players an optional FIDE ID (unique);
- start it, then still add late entries before the next round and withdraw players;
- generate Swiss rounds one at a time, each only after the previous round is complete;
- enter results with the mouse or the keyboard, including forfeits (+/-, -/+, -/-);
- correct a result of any earlier round, with a confirmation listing old → new;
- follow live standings (points, then five tie-breaks, with shared ranks);
- see tournament information on the dashboard (players, average rating, games played and
  left, rounds left, results split, byes and forfeits);
- complete the tournament, view the final results and, if needed, record a play-off winner;
- print pairings and standings;
- rely on automatic saving, and export or import the JSON file.

The use cases are described in [use-cases.md](use-cases.md) and drawn in
[use-case-diagram.md](use-case-diagram.md).

## 6. System architecture

Three layers in three projects, plus a test project (details in [architecture.md](architecture.md)):

- **Core:** domain models, rules, pairing, tie-breaks, statistics. It has no user interface
  and no file access.
- **Infrastructure:** JSON persistence behind `ITournamentRepository`.
- **WPF:** Views (XAML) and ViewModels (state and commands), printing, branding.

Dependencies point inwards: WPF → Infrastructure → Core. The business logic does not
depend on the user interface or on the storage, and the tests use Core and
Infrastructure without the user interface.

## 7. Class descriptions

The class diagrams are in [class-diagram.md](class-diagram.md).

### Core: domain

| Class | Role |
|---|---|
| `Tournament` | Root object. It owns the players and rounds, enforces the life-cycle Setup → InProgress → Completed, validates details and registration, handles late entries and withdrawals, adds rounds only when allowed, records and corrects results, stores the arbiter's play-off winner, and rebuilds participant histories. `Restore` rebuilds a saved tournament while re-checking every rule. |
| `Player` | A registered person (number, name, rating, federation, date of birth, optional FIDE ID), with the round they joined and the round after which they withdrew. It validates itself. |
| `Round` | One round. It owns its matches, validates board numbering and "one appearance per player", and calculates its status from the results. |
| `Match` | One board, created with `CreateGame` or `CreateBye`. It validates results (including forfeits), says whether the game was really played, and gives each player's points. |
| `TournamentParticipant` | Tournament history of one player (points, opponents, colours, played games, unplayed rounds, bye, forfeit wins). It is calculated and never stored. |
| `TournamentStatus`, `RoundStatus`, `MatchResult`, `PieceColor` | Enumerations used instead of strings. `MatchResult` has 8 values, including the three forfeits. |
| `TournamentRuleException`, `PairingFailedException`, `TournamentStorageException` | Exceptions with user-friendly messages. |

### Core: business logic

| Class | Role |
|---|---|
| `PairingStrategy` (abstract) | Base of all pairing systems. `GeneratePairings` checks the state, calls the abstract `CreatePairings` and verifies the result (template method). |
| `SwissPairingStrategy` | The only concrete strategy: ranking, bye choice (never to a player who already had a bye or won by forfeit), score-group backtracking search, colour allocation. |
| `ColorAllocator`, `ColorPreference`, `PreferenceStrength` | Colour preferences, the conflict level between two players, and choosing who plays White. |
| `BoardPairing`, `PairingResult` | The output of a strategy: the boards, or a failure message. |
| `TournamentService` | The workflow step "generate next round". It depends only on the abstract `PairingStrategy`. |
| `TieBreaks` | The tie-break formulas: Buchholz, Buchholz Cut-1, Sonneborn-Berger, Direct encounter. |
| `StandingsCalculator`, `StandingEntry` | Points and tie-breaks, sorting, shared ranks, the arbiter's decision, winners. |
| `TournamentStatistics` | The figures of the dashboard: players, ratings, games, rounds, results split, byes, forfeits. |
| `ITournamentRepository` | The storage contract (save, load, exists, location). |

### Infrastructure

| Class | Role |
|---|---|
| `JsonTournamentRepository` | JSON implementation: safe save (temp file, replace, backup), load with clear errors, format check (1 or 2), one-time copy of the version-1 file. |
| `TournamentMapper` | Converts the domain to DTOs and back (through `Tournament.Restore`). |
| `TournamentFileDto`, `TournamentDto`, `PlayerDto`, `RoundDto`, `MatchDto` | The exact shape of the JSON file. |

### WPF

| Class | Role |
|---|---|
| `App` | Composition root: creates the repository, strategy, services and main window; reads `--data`. |
| `ViewModelBase`, `RelayCommand` | MVVM building blocks (`INotifyPropertyChanged`, `ICommand`). |
| `TournamentSession` | Holds the single open tournament and the services, and notifies the pages of changes. |
| `IDialogService` / `DialogService` | Message boxes and file dialogs, kept out of the view models. |
| `PrintService` | Builds and prints the pairings and standings tables. |
| `AppBranding` | Name, version, logo, credit. |
| `MainViewModel` | Navigation, the Save command, the header and the status bar. |
| `PageViewModel` (abstract) and its 8 subclasses | One per screen: Home, Details, Players, Dashboard, Pairings, Results, Standings, Final Results. |
| `MatchRowViewModel`, `ResultEntryRowViewModel` | Rows of the pairings and results tables. |
| `RoundHelpers`, `RoundTab`, `ResultOption`, `MetaItem`, `StatTag` | Small helpers: points before a round, round tabs, result choices with their key, icon subtitles, tie-break pills. |
| `InverseBooleanConverter`, `BooleanToTextConverter`, `BothTrueToVisibilityConverter` | XAML helpers. |

## 8. OOP concepts in this project

| Concept | Example in the code |
|---|---|
| Encapsulation | `Tournament`'s private lists and setters; every change goes through a validating method (`AddPlayer`, `WithdrawPlayer`, `AddRound`, `RecordResult`, `SetPlayoffWinner`, …). `Player`'s withdrawal and joining round have `internal` setters, so only `Tournament` can change them. |
| Inheritance | `SwissPairingStrategy : PairingStrategy`; `PairingFailedException : TournamentRuleException`; each page `: PageViewModel : ViewModelBase`. |
| Polymorphism | `TournamentService` calls `PairingStrategy.GeneratePairings`, which runs the overridden `SwissPairingStrategy.CreatePairings`. `MainViewModel` refreshes pages through `PageViewModel.Refresh()` and draws their `Icon`. |
| Abstraction / interfaces | `ITournamentRepository` (JSON today, SQL possible later); `IDialogService`; the abstract `PairingStrategy`. |
| Composition | Tournament → Players and Rounds → Matches. |

**Design patterns** (9, more than the 3 required): Strategy, Template Method, Repository,
DTO + Mapper, Factory Method, MVVM, Command, Observer and Dependency Injection. Where each
one is in the code: [architecture.md, section 6](architecture.md#6-design-patterns).

## 9. Swiss system (short explanation for the report)

In a Swiss tournament everybody plays every round against an opponent with a similar
score, and nobody meets the same opponent twice. Round 1 pairs the top half of the
rating list against the bottom half (1–5, 2–6, 3–7, 4–8 for eight players). In later
rounds, players are grouped by points. Inside a group the top half again meets the
bottom half, and a player who cannot be paired in their group "floats" to the nearest
group. Colours are balanced so that players alternate White and Black when possible.
With an odd number of players, the lowest-ranked player who has not had a bye (and has not
won by forfeit) receives one, worth 1 point. Withdrawn players are no longer paired, and a
late entry joins the next round with 0 points. Our implementation uses a backtracking
search. If a choice makes the rest impossible to pair, the choice is undone and another
opponent is tried. If no valid pairing exists at all, the program refuses to create the
round instead of allowing a rematch. The full rules and limitations are in
[pairing-and-tie-break-rules.md](pairing-and-tie-break-rules.md).

## 10. Tie-breaks (short explanation for the report)

When players finish with the same number of points, SwissGrid compares them with a fixed
chain, in this order:

1. **Buchholz Cut-1:** the sum of the opponents' scores without the weakest opponent.
2. **Buchholz:** the sum of all the opponents' scores (it rewards stronger opposition).
3. **Sonneborn-Berger:** the score of each beaten opponent, plus half the score of each
   opponent drawn with (it rewards results against strong opponents).
4. **Direct encounter:** the points scored in the games between the tied players, used only
   if all of them played each other.
5. **Wins:** the number of games won over the board.

An unplayed round (bye, forfeit, absence) counts, for the tie-breaks, as a game against an
opponent with the player's own score, as in the FIDE tie-break regulations (2023). If two
players are still equal for first place at the end, the arbiter organises a play-off game
or a drawing of lots and records the winner in SwissGrid. Other ranks stay shared ("5=").

Example: P1 beat P3 (0 points) and drew with P2 (1 point). P1's Buchholz is 0 + 1 = 1, and
P1's Sonneborn-Berger is 0 × 1 + 1 × ½ = 0.5. Worked examples for every tie-break are in
[pairing-and-tie-break-rules.md](pairing-and-tie-break-rules.md).

## 11. Testing results

**Test project:** `tests/ChessTournamentManager.Tests` (xUnit, deterministic data, no UI).

**Run on 17 December 2026, Windows 11, .NET SDK 10.0.401, target net8.0:**

```
Passed!  - Failed: 0, Passed: 100, Skipped: 0, Total: 100
```

The same 100 tests run on GitHub before the v2.0.0 release was published; the release is
created only if they all pass.

| Test class | Tests | What is covered |
|---|---|---|
| `ScoringTests` | 10 | win, draw, loss and bye points; no points without a result; result for a bye rejected; invalid results rejected; participant totals |
| `BuchholzAndStandingsTests` | 7 | hand-calculated Buchholz; current (not historical) opponent points; a bye counted as a game against the player's own score; sorting; shared ranks ("1="); rating is not a tie-break; editing a result updates the standings |
| `SwissPairingTests` | 16 | first round 1–5/2–6/3–7/4–8 with alternating colours; deterministic order; bye on the last board; score groups; floats; no rematch over 7 rounds; colours alternate and stay within ±2; colour allocator; bye to the lowest-ranked player; no second bye; impossible pairing → clear failure; no new round before the current round is complete; random tournaments (4–15 players) always valid or failing safely |
| `TournamentWorkflowTests` | 28 | details and player validation; duplicate names; unique IDs; registration closed after completion; a paired player can only be withdrawn; too few players; start; rematch rejected; incomplete round rejected; invalid results; round status; correction of an earlier result keeps later pairings; completion rules; read-only completed tournament; full run from setup to completion |
| `JsonRepositoryTests` | 15 | exact save/load round trip; continuing after a load; readable JSON with SchemaVersion 2; backup file; missing file; malformed JSON (4 cases); missing or newer SchemaVersion; invalid data; a failed load does not modify the file |
| `SwissGridFeatureTests` | 24 | FIDE ID (optional, unique, parsing); forfeit points, no colour, no rematch; a forfeit winner does not get the bye; withdrawal and its cancellation; late entries (joining, deleting, not after the last round); Sonneborn-Berger and Buchholz Cut-1 by hand; direct encounter; arbiter decision (allowed only for a shared first place); statistics; new fields survive save/load; a version-1 file still loads; the version-1 file is copied on first start |

**Manual check of the running application (15–17 December 2026)**, on a test tournament of
25 players and 5 rounds with a withdrawal, a late entry and a corrected result, opened with
`SwissGrid.exe --data <file>` so that real data was not touched:

- Home, Dashboard (numbers checked by hand: 37 games played, 22 rated players), Players,
  Pairings, Results (round tabs, earlier-round banner), Standings (all tie-break columns)
  and Final Results with a shared first place and the box where the arbiter chooses the winner;
- the logo appears in the menu, the window and the exe icon; the pages fit both a wide and
  a narrow window.

**Not checked by hand yet:** printing on a real printer or to PDF, and the keyboard result
entry. Their logic is simple and the results entry rules are covered by the unit tests.
Check them while taking the screenshots below.

## 12. Screenshots checklist (for the report and the presentation)

Tip: **Home → Import… → `Data/tournament.json`** loads a completed sample tournament,
which is useful for screens 11–13. It is a version-1 file, so it also shows that old files
still open. Use a fresh tournament for screens 1–10.

- [ ] 1. Home screen with the SwissGrid logo and the Lebanese University credit
- [ ] 2. Tournament Details being edited (Setup state)
- [ ] 3. Players with FIDE IDs and the player form
- [ ] 4. A validation message (for example a duplicate FIDE ID or a negative rating)
- [ ] 5. Dashboard with the eight information cards
- [ ] 6. Pairings of round 1 (Bo · White · Rtg · Pts · Result · Pts · Black · Rtg, bye last)
- [ ] 7. Results being entered with the keyboard, including a forfeit (+/-)
- [ ] 8. Correcting an earlier round: the banner and the "old → new" confirmation
- [ ] 9. A withdrawal and a late entry on the Players page
- [ ] 10. Standings during the tournament with all tie-break columns and a shared rank ("2=")
- [ ] 11. Final Results with a single winner and the tie-break pills
- [ ] 12. Final Results with a shared first place and the arbiter's choice
- [ ] 13. A printed page (or PDF) of the pairings or standings
- [ ] 14. The JSON file opened in a text editor (SchemaVersion 2, FIDE IDs, results)
- [ ] 15. Visual Studio Test Explorer showing 100 passing tests
- [ ] 16. Solution Explorer showing the Core, Infrastructure, WPF and Tests projects
- [ ] 17. Rendered use-case diagram and class diagram (from the `docs/` sources)
- [ ] 18. The GitHub release page of v2.0.0 with `SwissGrid.exe`

## 13. Suggested structure for the 8-minute presentation

This is only a suggestion; adapt it to the instructor's instructions.

1. (0:45) Problem and objectives: local Swiss tournaments, one winner, easy corrections;
   what testing version 1 taught us.
2. (1:00) Architecture: the three layers, MVVM, the class diagram highlights
   (`PairingStrategy` → `SwissPairingStrategy`, `ITournamentRepository`, `TieBreaks`).
3. (3:00) Live demo: create → players with FIDE ID → start → round 1 → results with the
   keyboard and a forfeit → correct an earlier result → standings and tie-breaks → dashboard
   → (import the sample) → final results and print.
4. (0:45) Swiss and tie-break rules, and the tests (100 passing).
5. (0:30) Limitations and future work (SQL storage, a player database, rating calculation).
6. (2:00) Questions.

## 14. Submission checklist

- [ ] ZIP of the whole folder **without** `bin/`, `obj/`, `publish/` and `.vs/` (they are
      rebuilt automatically).
- [ ] `SwissGrid.exe` from the GitHub release, if the instructor wants the program itself.
- [ ] Saved data file: `Data/tournament.json` (or a file exported from the application).
- [ ] Use-case diagram: `docs/use-case-diagram.md` (exported to PNG for the report).
- [ ] Class diagram: `docs/class-diagram.md` (exported to PNG for the report).
- [ ] Report written in the instructor's template.
