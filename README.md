# SwissGrid

**SwissGrid** is a Windows desktop application (C#, WPF, MVVM) for running **local chess
tournaments with the Swiss system**: a club, school or university event with about
20–30 players, where an organiser or arbiter needs pairings, results and standings
without the complexity of international software. It uses **only the Swiss system**:
no round-robin, knockout or team formats.

Made by students of the **Faculty of Engineering, Lebanese University**, as an
Object-Oriented Programming project. This is version 2 (version 1 was called
*Chess Tournament Manager*).

## Features

- Create a tournament: name, location, start date, number of rounds (1–20).
- Register players: full name, rating, **FIDE ID** (optional, unique), federation and
  date of birth.
- **Late entries**: a player can join after the start; they play from the next round and
  score 0 for the rounds they missed.
- **Withdrawals**: a player who leaves is no longer paired; their games still count. The
  withdrawal can be cancelled before the next round.
- Swiss pairings for every round: rating order in round 1, then score groups, no rematches,
  colour balancing, at most one bye per player (a bye is worth 1 point; a player who won
  by forfeit does not get the bye when someone else can).
- Pairings laid out like Swiss-Manager (Bo. · White · Rtg · Pts · Result · Pts · Black · Rtg),
  one tab per round, and **printing** (or "Microsoft Print to PDF") to post on the wall.
- Results: 1-0, ½-½, 0-1 and **forfeits** (+/-, -/+, -/-), with **quick keyboard entry**
  (1, 5, 0, +, -, *). **Any round can be corrected** while the tournament is running
  (the arbiter typed a wrong result): standings are recalculated, later pairings stay.
- Standings with a full FIDE-style **tie-break chain**: Buchholz Cut-1, Buchholz,
  Sonneborn-Berger, Direct encounter, Games won. If first place is still shared, the
  **arbiter records the winner** of a play-off or drawing of lots, so there is one winner.
- Dashboard with **tournament information**: players, average rating, rating range,
  games played and left, rounds left, White/Draw/Black split, byes and forfeits.
- Saved automatically after every change to a human-readable **JSON** text file, with a
  safe write (temp file, then replace, then `.bak` backup). An explicit **Save** button and
  **Import/Export JSON** are also provided. Files of version 1 still open.

Not included (by design): databases/SQL (planned), several tournaments at once, a global
player database, other pairing systems, rating calculations, clocks, networking.

## Logo

Put the logo files in `src/ChessTournamentManager.WPF/Assets/`:

- `swissgrid.png`: 512×512 px with a transparent background (shown in the menu);
- `swissgrid.ico`: an icon with the sizes 16, 32, 48 and 256 px (exe, window and taskbar icon).

The build picks them up automatically. Without them the program shows a chess-knight sign.

## Prerequisites

- Windows 10 or 11.
- **.NET 8 SDK** (or a newer SDK, which can also build .NET 8 projects).
- To open the solution: **Visual Studio 2022** (17.8 or later) with the
  *.NET desktop development* workload. Visual Studio Code with the C# Dev Kit, or the
  `dotnet` command line, also works.

## Open, build and run in Visual Studio

1. Open `ChessTournamentManager.sln`.
2. In *Solution Explorer*, right-click **ChessTournamentManager.WPF** and choose
   **Set as Startup Project**.
3. Press **F5** (run with debugging) or **Ctrl+F5** (run without debugging).

## Build and run from the command line

```powershell
dotnet build ChessTournamentManager.sln
```

```powershell
dotnet run --project src/ChessTournamentManager.WPF
```

## Create a standalone .exe

One file, `publish/SwissGrid.exe` (about 68 MB), that opens the application
with a double-click on any 64-bit Windows 10/11 PC. **.NET does not need to be installed**
because it is included in the file.

- Visual Studio: right-click **ChessTournamentManager.WPF → Publish…**, choose the
  **SingleFileExe** profile, then click **Publish**.
- Command line:

```powershell
dotnet publish src/ChessTournamentManager.WPF -p:PublishProfile=SingleFileExe
```

The profile is in `src/ChessTournamentManager.WPF/Properties/PublishProfiles/SingleFileExe.pubxml`.
The exe saves its data in the same place as the normal app (see below).

## Run the tests

In Visual Studio: **Test → Run All Tests** (Test Explorer). From the command line:

```powershell
dotnet test ChessTournamentManager.sln
```

The tests (xUnit) cover Core and Infrastructure only. They never start the WPF user
interface, and they use fixed, deterministic data.

## Where the data is saved

```
%LOCALAPPDATA%\SwissGrid\tournament.json
```

For example `C:\Users\<you>\AppData\Local\SwissGrid\tournament.json`. On the first start,
a tournament saved by version 1 (`%LOCALAPPDATA%\ChessTournamentManager\tournament.json`) is
copied there; the old file is not changed. To use another file, start the program with
`SwissGrid.exe --data "C:\path\to\file.json"`.
The Home screen shows the full path and has an **Open data folder** button. Use
**Export to JSON…** to save a copy anywhere (for example for the project submission)
and **Import from JSON…** to open a file.

A sample completed tournament for development is in [`Data/tournament.json`](Data/tournament.json).

## Project structure

```
ChessTournamentManager.sln
src/
  ChessTournamentManager.Core/            domain + business rules (no WPF, no file access)
    Enums/  Exceptions/  Interfaces/  Models/  Pairing/  Services/  Standings/
  ChessTournamentManager.Infrastructure/  JSON storage
    Persistence/
  ChessTournamentManager.WPF/             user interface (MVVM)
    Views/  ViewModels/  Services/  Converters/  Resources/
tests/
  ChessTournamentManager.Tests/           xUnit unit tests
Data/                                     sample JSON file (development only)
docs/                                     requirements, architecture, UML diagrams, rules, report materials
```

## Working as a team (Git)

`main` always holds a version that builds and passes the tests. New work goes on a branch
and comes back through a pull request.

1. Get the latest code: `git checkout main` then `git pull`
2. Create a branch: `git checkout -b feature/sql-repository` (one branch per feature or fix)
3. Commit small steps: `git add -A` then `git commit -m "Add SqlTournamentRepository"`
4. Before pushing, check that it builds and the tests pass: `dotnet test`
5. Push the branch: `git push -u origin feature/sql-repository`
6. Open a pull request on GitHub; the other team member reviews it, then it is merged into `main`.

Tips:

- Pull `main` often and merge it into your branch to avoid big conflicts.
- Avoid both editing the same file at the same time; split work by layer or feature
  (for example one person on the SQL repository in Infrastructure, the other on the UI).
- A database version can be added as a new `ITournamentRepository` implementation, so the
  Core and WPF code stay the same.
- Never commit passwords or connection strings with real credentials.

## Publishing a new version (GitHub Release)

Releases are built automatically by GitHub Actions (`.github/workflows/release.yml`).
When `main` is ready, push a version tag:

```powershell
git checkout main
git pull
git tag v1.1.0
git push origin v1.1.0
```

GitHub then runs the tests, builds `SwissGrid.exe` and creates the release
**v1.1.0** with the exe attached. If a test fails, no release is created (see the
**Actions** tab). Each release is a fixed snapshot: a new version means a new tag.

Version numbers: `v1.0.1` for a fix, `v1.1.0` for a new feature, `v2.0.0` for a big
change such as moving from JSON to SQL.

## Documentation

| File | Content |
|---|---|
| [docs/requirements.md](docs/requirements.md) | Functional and non-functional requirements |
| [docs/architecture.md](docs/architecture.md) | Layers, responsibilities, data flow, OOP concepts |
| [docs/use-cases.md](docs/use-cases.md) | Actor and use-case descriptions |
| [docs/use-case-diagram.md](docs/use-case-diagram.md) | Use-case diagram (Mermaid + PlantUML) |
| [docs/class-diagram.md](docs/class-diagram.md) | Class diagram (Mermaid), matching the code |
| [docs/pairing-and-tie-break-rules.md](docs/pairing-and-tie-break-rules.md) | Swiss pairing, byes, scoring and Buchholz |
| [docs/report-materials.md](docs/report-materials.md) | Material for the university report and screenshots checklist |

## Current limitations

- The Swiss pairing is a **documented, simplified** algorithm. It is **not** a certified
  FIDE Dutch-system implementation.
- If no valid pairing exists without a rematch (possible near the end of a tournament with
  few players), the round is **not** generated and a message explains why. The no-rematch
  rule is never relaxed.
- Correcting an older round does not re-pair the later rounds (same as Swiss-Manager).
  A completed tournament is read-only, except the arbiter's play-off decision.
- Tie-breaks follow FIDE C.07 (2023) for unplayed rounds of the player (Art. 16.4); the
  opponents' scores are used as they are (a documented simplification of Art. 16.3).
- A forfeit counts as a meeting: the two players are not paired again.
- One tournament at a time. Creating or importing a tournament replaces the current one
  (export first to keep a copy).
- The user interface is in English only.
