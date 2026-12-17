# Chess Tournament Manager --- Project Specification for Claude Code

> **Version 2 note:** this is the specification of version 1. Version 2 renamed the
> program **SwissGrid** and added FIDE IDs, forfeits, late entries, withdrawals,
> corrections of any round, a full tie-break chain with the arbiter's decision,
> dashboard statistics and printing. See `README.md` and `docs/requirements.md`.

> **Purpose:** This document is the source of truth for implementing the
> first version of the university OOP project. Follow it closely. Do not
> expand the scope without approval.

## 1. Project summary

Build a Windows desktop application named **Chess Tournament Manager**
using **C# and WPF**. The application manages **one tournament at a
time**. The user manually enters the players for that tournament. The
tournament uses the **Swiss System** for pairings and **Buchholz** as
its only tie-break criterion in this first version.

The first version stores its data in local, human-readable **JSON text
files**. JSON is a text-based file format; it is not a database. SQL
support, a reusable player database, and managing multiple tournaments
are explicitly postponed to future versions.

The application must be a real, usable WPF application---not a console
application with a graphical wrapper.

## 2. Fixed scope and exclusions

### Included in version 1

-   WPF desktop user interface from the beginning.
-   One active tournament at a time.
-   Create and configure one tournament.
-   Add, edit, and remove players before the tournament starts.
-   Player information is stored only as part of the current tournament.
    There is no global player directory or player database.
-   Swiss-style round generation.
-   Match/board list for each round.
-   Enter, edit, and validate match results.
-   Calculate player scores.
-   Calculate Buchholz tie-break scores.
-   Display live standings and final standings.
-   Save and load the tournament using JSON text files.
-   Input validation, useful error messages, and protection against
    invalid state transitions.
-   Unit tests for important business rules and algorithms.
-   Documentation and report materials, including use-case and class
    diagrams.

### Explicitly excluded from version 1

Do not implement these unless the user later requests them:

-   SQL, Entity Framework, SQLite, or any database.
-   Multiple tournaments or tournament archive/history.
-   A global player database or player reuse across tournaments.
-   Online accounts, authentication, networking, cloud sync, or
    multiplayer.
-   FIDE rating calculations or rating updates.
-   Clock/timer functionality.
-   Opening databases, chessboard move entry, or chess-engine
    integration.
-   Knockout, Round Robin, or any tournament format other than Swiss.
-   Additional tie-break methods beyond Buchholz.
-   Automatic report generation as a final university report before the
    user provides the official report template. Prepare report-ready
    documentation and diagrams instead.

Do not add features just because they seem useful. Keep version 1
focused and finishable.

## 3. Technology and architecture

-   Language: C#
-   UI: WPF
-   Target framework: `net8.0-windows` unless the installed Visual
    Studio/.NET environment makes this unavailable. If unavailable,
    inspect the installed SDKs and choose the closest supported modern
    .NET Windows target; document the choice.
-   UI architecture: **MVVM**.
-   Persistence: built-in `System.Text.Json`, writing JSON files to
    disk.
-   Tests: a separate unit-test project (prefer xUnit if compatible with
    the installed environment).
-   IDE compatibility: the solution must open and build in Visual
    Studio.

Keep the solution understandable for a university student learning OOP.
Prefer clear names, small methods, straightforward control flow, and
useful comments where the reasoning is not obvious. Avoid
overengineering, unnecessary design patterns, and unnecessary
third-party packages.

### Separation of concerns

Keep these responsibilities separate:

1.  **Models / Domain:** tournament, players, rounds, matches, results,
    and standings data.
2.  **Services / Business logic:** tournament workflow, pairing,
    scoring, standings, and validation.
3.  **Storage:** reading and writing JSON files.
4.  **ViewModels:** UI state and commands; coordinate services but do
    not contain pairing algorithms.
5.  **Views:** WPF XAML screens and visual layout.

The domain/business logic must not depend on WPF controls or windows.
The storage layer must not be embedded in the domain models. Do not put
business logic in XAML code-behind.

Use interfaces where they create a real benefit, especially around
storage, so JSON storage can later be replaced by SQL storage without
rewriting the tournament rules. Do not create interfaces for every class
unnecessarily.

## 4. Suggested solution structure

Use a solution structure similar to this. Adjust names only when there
is a clear technical reason, and document any change.

``` text
ChessTournamentManager/
├── ChessTournamentManager.sln
├── src/
│   ├── ChessTournamentManager.WPF/
│   │   ├── App.xaml
│   │   ├── Views/
│   │   ├── ViewModels/
│   │   ├── Converters/
│   │   └── Resources/
│   ├── ChessTournamentManager.Core/
│   │   ├── Models/
│   │   ├── Enums/
│   │   ├── Services/
│   │   ├── Pairing/
│   │   ├── Standings/
│   │   └── Interfaces/
│   └── ChessTournamentManager.Infrastructure/
│       └── Persistence/
├── tests/
│   └── ChessTournamentManager.Tests/
├── Data/
│   └── tournament.json
├── docs/
│   ├── requirements.md
│   ├── architecture.md
│   ├── use-cases.md
│   ├── class-diagram.md
│   ├── use-case-diagram.md
│   ├── pairing-and-tie-break-rules.md
│   └── report-materials.md
├── README.md
└── .gitignore
```

The actual runtime data directory should be reliable and writable.
Prefer an application-data directory under the current Windows user
profile for normal operation, and provide a clear way to locate or
export the JSON file. Do not rely on writing inside `Program Files` or
the build output directory. The repository's `Data/` folder may contain
a clearly labelled sample file for development only.

## 5. Domain model

Design the model carefully. The following are conceptual requirements;
choose appropriate C# types and relationships.

### Tournament

Suggested properties:

-   `Id`
-   `Name`
-   `Location` (optional)
-   `StartDate`
-   `NumberOfRounds`
-   `Status` (`Setup`, `InProgress`, `Completed`)
-   `Players`
-   `Rounds`

Rules:

-   Only one tournament is loaded/managed by the application at a time.
-   The tournament cannot start until its basic details are valid, it
    has enough registered players for the selected number of rounds, and
    the user confirms the start.
-   Once started, player registration and tournament configuration must
    be locked to avoid corrupting completed rounds. Do not silently
    change the number of players or rounds mid-tournament.
-   A completed tournament is read-only except for viewing/exporting
    data. If correction of a result is allowed, it must be explicit and
    standings must be recalculated.

### Player

Suggested properties:

-   `Id`
-   `FullName`
-   `Rating` (non-negative integer; may be zero if unrated)
-   `Nationality` (optional)
-   `DateOfBirth` (optional)

A Player belongs to the current tournament only. Do not implement a
persistent master player list.

### TournamentParticipant

Use a separate participation model if needed to keep tournament-specific
values separate from a player's identity. It may hold:

-   Player reference or player ID
-   Current points
-   Previous opponents
-   Colour history (White/Black)
-   Whether the player has received a bye
-   Any pairing/standing data needed by the Swiss algorithm

Do not store derived values redundantly unless necessary. Prefer
calculating standings from match results when practical, or clearly
define when cached values are refreshed.

### Round

Suggested properties:

-   `Number`
-   `Status` (`Pending`, `InProgress`, `Completed`)
-   `Matches`
-   Creation timestamp (optional)

A round is complete only when every board has a valid result and any bye
has been recorded.

### Match

Suggested properties:

-   `Id`
-   `BoardNumber`
-   `WhitePlayerId`
-   `BlackPlayerId` (nullable only for a bye representation if that
    design is chosen)
-   `Result`
-   `RoundNumber`
-   `IsBye` or an equivalent explicit representation

Use enums for statuses and results rather than arbitrary strings.

### Result

Represent outcomes clearly:

-   White win: White receives 1 point, Black receives 0.
-   Draw: each receives 0.5 points.
-   Black win: White receives 0, Black receives 1.
-   Bye: define and apply the bye score consistently; for this version,
    a bye awards 1 point.

Do not allow a match to be treated as completed without a valid result,
except a bye which is automatically completed under the defined rule.

## 6. Swiss pairing rules --- version 1

Implement one documented Swiss-style pairing algorithm. Do not claim
full FIDE Dutch-system compliance unless every relevant official rule
has actually been implemented and tested.

The pairing engine must:

1.  Generate the first round using players sorted by rating (highest
    first), with a deterministic tie order.
2.  For later rounds, use current score groups and pair players with
    equal or nearby scores where possible.
3.  Avoid pairing the same two players more than once.
4.  Try to balance colours: avoid giving a player the same colour
    repeatedly where possible, and prefer the colour that improves that
    player's colour balance.
5.  Assign board numbers consecutively starting from 1.
6.  Handle an odd number of players by assigning one bye.
7.  A player must not receive more than one bye in the same tournament.
8.  Never generate a pairing for a player twice in the same round.
9.  Do not generate the next round until the current round is complete.
10. If the algorithm cannot satisfy all constraints, it must fail safely
    with a clear explanation rather than silently generating invalid
    pairings.

### Bye policy

-   A bye awards 1 point in this project's version 1.
-   Prefer assigning the bye to the lowest-ranked eligible player who
    has not previously received a bye.
-   Record the bye explicitly in the round/match history.
-   Do not count a bye as an opponent for Buchholz in version 1. State
    this convention clearly in the UI/help and documentation.

### Pairing transparency

The application should show the generated pairings before the user
proceeds. If the pairing engine reports that it cannot find a valid
pairing, show a useful message. Do not silently relax the no-rematch
rule.

Document the algorithm, its limitations, and the assumptions in
`docs/pairing-and-tie-break-rules.md`.

## 7. Scoring, standings, and Buchholz

### Points

-   Win = 1
-   Draw = 0.5
-   Loss = 0
-   Bye = 1

Calculate each player's tournament points from recorded results. Ensure
that editing a result updates standings and tie-break scores.

### Buchholz

For each player:

`Buchholz = sum of the final tournament points of all opponents that player actually played`

-   Do not include a bye as an opponent.
-   Do not add another tie-break criterion in version 1.
-   Sort standings by:
    1.  Total points, descending.
    2.  Buchholz, descending.
-   If players remain equal on both values, display them as tied. Do not
    quietly use rating, name, or another metric as an additional
    tie-break criterion. A stable display order may be used without
    changing their tied rank.

Be careful to calculate Buchholz from the final/current points of
opponents, not from their points at the time the match was played.

Add unit tests with small hand-calculated examples.

## 8. Application workflow

The expected user journey:

1.  Open the application.
2.  See a welcome/setup screen.
3.  Create a new tournament or load the saved current tournament.
4.  Enter tournament details and number of rounds.
5.  Add the players for this tournament.
6.  Review the player list and fix any invalid or duplicate entries.
7.  Start the tournament after confirmation.
8.  Generate Round 1 pairings.
9.  Review pairings and board numbers.
10. Enter each match result.
11. View updated standings.
12. Generate the next round only after the current round is complete.
13. Repeat until all configured rounds are completed.
14. Display final standings and winner(s), including Buchholz.
15. Save the completed tournament and allow the user to reopen/view it.

Do not allow users to skip required steps or generate multiple active
rounds accidentally.

## 9. WPF screens

Create a clean, modern, consistent WPF interface. Prioritize clarity and
usability over decorative effects.

Required screens/views:

1.  **Home / Tournament Setup**
    -   Create a new tournament.
    -   Load the saved tournament.
    -   Show current tournament status.
2.  **Tournament Details**
    -   Name, location, date, rounds.
    -   Edit details only while in Setup state.
3.  **Player Registration**
    -   Add/edit/remove player.
    -   DataGrid of registered players.
    -   Validate names and ratings.
    -   Show player count.
4.  **Tournament Dashboard**
    -   Tournament summary.
    -   Current round and status.
    -   Actions appropriate to the current state.
5.  **Pairings**
    -   Round selector or current-round display.
    -   Board number, White, Black, result.
    -   Clear bye display.
6.  **Enter Results**
    -   Simple result selection for each match.
    -   Prevent invalid or missing results.
    -   Confirm edits where they affect completed standings.
7.  **Standings**
    -   Rank, player name, rating, points, Buchholz.
    -   Visually distinguish tied ranks without inventing a further
        tie-break.
8.  **Final Results**
    -   Winner or tied winners.
    -   Final standings.
    -   Tournament summary.

Use MVVM commands and bindings. Keep code-behind limited to unavoidable
view-specific behavior. Ensure the UI remains responsive and provides
feedback for save/load failures and invalid operations.

## 10. Persistence: JSON text files

Version 1 must save and load tournament data using JSON files with
`System.Text.Json`.

Requirements:

-   Save all information needed to restore the tournament exactly,
    including players, rounds, pairings, results, status, and settings.
-   Use a version field in the saved file, such as `SchemaVersion`, to
    make future migrations possible.
-   Save safely: write to a temporary file first, then replace/move it
    into place where practical, so a failed save does not destroy the
    last valid file.
-   Handle missing, malformed, or incompatible files with clear
    user-facing messages.
-   Validate loaded data before using it.
-   Do not store only calculated standings if they can be recalculated
    from match results.
-   Save after important state changes and also provide an explicit Save
    action.
-   Provide a clear Load/Save or Open/Export workflow.
-   Do not introduce SQL or a database abstraction that requires a
    database package.

Define an interface such as `ITournamentRepository` if appropriate, with
a JSON implementation such as `JsonTournamentRepository`. Keep this
interface small and practical so a future SQL implementation can replace
it.

## 11. Validation and edge cases

Handle at least these cases:

-   Empty tournament name.
-   Invalid or negative rating.
-   Duplicate player names or duplicate player IDs (define a sensible
    policy; IDs must be unique).
-   Too few players for the configured tournament.
-   Attempt to edit registration after tournament start.
-   Attempt to generate a new round while the current round is
    incomplete.
-   Attempt to enter a result for a bye.
-   Attempt to enter an invalid result.
-   Attempt to pair a player twice in one round.
-   Attempt to repeat a previous opponent.
-   Odd number of players.
-   No eligible player for a bye because all players already received
    one.
-   Save/load errors.
-   Editing an earlier result after later rounds exist.

For editing an earlier result after later rounds have been generated, do
not leave the tournament in an inconsistent state. Either prevent the
edit with a clear explanation, or require an explicit operation that
invalidates and regenerates all affected later rounds. Choose the safer,
simpler version 1 behavior and document it.

## 12. OOP expectations

The project is for an Object-Oriented Programming university course.
Demonstrate OOP naturally and meaningfully:

-   Encapsulation: protect domain state and validate changes through
    methods/services.
-   Inheritance: use only where there is a genuine "is-a" relationship.
    Do not invent subclasses just to demonstrate inheritance.
-   Inheritance and polymorphism: implement a meaningful
    pairing-strategy extension point. Create an abstract
    `PairingStrategy` base class (or equivalent abstract contract) and a
    concrete `SwissPairingStrategy` that inherits from it. The
    tournament workflow should depend on the base abstraction and invoke
    the pairing operation polymorphically. Version 1 must register/use
    only `SwissPairingStrategy`; do not create unused Knockout or Round
    Robin implementations.
-   Abstraction and interfaces: use a small storage interface to
    separate persistence from business logic.
-   Composition: Tournament contains players/participants and rounds;
    rounds contain matches.

Do not add artificial subclasses to Player, Match, or other domain
entities. Explain in the documentation exactly where inheritance,
polymorphism, encapsulation, abstraction, and composition appear and why
each is useful.

## 13. Testing

Create automated unit tests for the core logic. At minimum test:

-   Score calculation for win/draw/loss/bye.
-   Buchholz calculation.
-   Standings sorting and shared ranks.
-   First-round pairing.
-   Later-round score grouping.
-   No rematches.
-   Colour balance preference.
-   Odd-player bye allocation and no repeated bye.
-   Round cannot be generated before previous round is complete.
-   JSON save/load round trip.
-   Invalid or corrupted JSON handling.

Tests must not depend on the WPF UI. Use deterministic test data and
explain how to run the tests.

## 14. University deliverables and documentation

The assignment instructions require:

-   A report following the instructor's template.
-   A use-case diagram.
-   A class diagram.
-   A saved data file or SQL export.
-   A ZIP containing the complete Visual Studio project.
-   An approximately 8-minute presentation: 6 minutes to present/demo
    and 2 minutes for questions.

Create and maintain these report-ready materials:

-   `docs/requirements.md`: functional and non-functional requirements.
-   `docs/architecture.md`: architecture, layers, responsibilities, and
    data flow.
-   `docs/use-cases.md`: actors and use-case descriptions.
-   `docs/use-case-diagram.md`: Mermaid use-case diagram source or
    another editable diagram source.
-   `docs/class-diagram.md`: Mermaid class diagram source, kept
    synchronized with the actual implementation.
-   `docs/pairing-and-tie-break-rules.md`: pairing, scoring, bye, and
    Buchholz definitions and limitations.
-   `docs/report-materials.md`: concise project overview, objectives,
    scope, technologies, design decisions, implementation summary,
    testing summary, and screenshots checklist.

Do not fabricate the instructor's report template or claim the final
report follows it until the user provides that template. The
documentation must describe the actual implemented program, not planned
features that were never built.

Also create a README with: - Project purpose. - Features. -
Prerequisites. - How to open/build/run in Visual Studio. - How to run
tests. - Where data is saved. - Current limitations.

## 15. Implementation process

Work autonomously through the complete version 1 implementation. Do not
stop after creating a plan or a skeleton.

Before coding: 1. Inspect the current workspace and installed .NET SDKs.
2. If the workspace is empty, create the solution and projects. 3. If
files already exist, inspect them and preserve useful work. 4. Read this
specification completely.

Then implement in small, coherent steps. Build and run tests after
meaningful milestones. Fix errors rather than leaving TODOs for core
functionality.

Before finishing: - Build the full solution. - Run all tests. - Resolve
build errors and test failures. - Verify the WPF startup path and main
user workflow. - Verify JSON save/load. - Review the implementation
against every included requirement. - Update documentation and diagrams
to match the actual code. - Do not claim something was tested if it was
not.

If the environment cannot run WPF because it is not Windows, still
create the correct WPF solution and run all platform-independent Core
and test builds that the environment supports. Clearly report what could
not be executed and provide exact Windows/Visual Studio verification
steps.

Do not ask the user to make routine technical decisions. Make
conservative choices consistent with this specification and document
them. Ask only if a genuinely blocking ambiguity cannot be resolved
safely.

## 16. Final response expected from Claude Code

When implementation is complete, provide:

1.  A concise summary of what was implemented.
2.  The solution/project structure.
3.  The exact build and test results.
4.  How to run the WPF application in Visual Studio.
5.  The location and format of the saved JSON data.
6.  Any limitations or decisions that need the user's approval.
7.  The paths to the use-case diagram, class diagram, and report
    materials.
8.  A list of important classes and what each one does, to help the
    student study the code.

Do not merely say "complete" or "everything works." Report actual
verification results honestly.
