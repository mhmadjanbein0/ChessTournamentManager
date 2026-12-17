<p align="center">
  <img src="src/ChessTournamentManager.WPF/Assets/swissgrid.png" alt="SwissGrid logo" width="140">
</p>

<h1 align="center">SwissGrid</h1>

<p align="center">
  A Windows app for running local chess tournaments with the Swiss system.<br>
  Made by students of the Faculty of Engineering, Lebanese University.
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇ Download SwissGrid.exe</b></a>
</p>

---

SwissGrid is made for club, school and university tournaments of about 20–30 players.
The arbiter registers the players, SwissGrid pairs each round, the arbiter enters the
results, and the standings update live until there is one winner.

![SwissGrid dashboard](docs/images/dashboard.png)

## Features

- **Swiss pairings:** score groups, no rematches, balanced colours, one bye per player.
- **Fast result entry:** type `1` `5` `0` for 1-0, ½-½, 0-1, and `+` `-` `*` for forfeits.
- **Corrections:** fix a wrong result in any earlier round; the standings update.
- **Players:** optional FIDE ID, late entries, and withdrawals.
- **Tie-breaks:** Buchholz Cut-1 → Buchholz → Sonneborn-Berger → Direct encounter → Wins.
  If first place is still shared, the arbiter records the play-off winner.
- **Dashboard:** players, average rating, games played and left, results split.
- **Printing:** pairings and standings, on paper or as PDF.
- **Saved automatically** to a readable JSON file, with import and export.

| Results | Standings |
|---|---|
| ![Results](docs/images/results.png) | ![Standings](docs/images/standings.png) |

## Download and run

1. Download `SwissGrid.exe` from the [latest release](../../releases/latest).
2. Double-click it. Nothing else needs to be installed (Windows 10 or 11, 64-bit).

Windows may show a SmartScreen warning because the file is not signed: click
**More info → Run anyway**.

The tournament is saved in `%LOCALAPPDATA%\SwissGrid\tournament.json`. To keep a copy
or move it to another PC, use **Export** and **Import** on the Home page.

## Build from source

Requirements: Windows, the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
or newer, and optionally Visual Studio 2022 with the *.NET desktop development* workload.

```powershell
dotnet build ChessTournamentManager.sln
```

```powershell
dotnet run --project src/ChessTournamentManager.WPF
```

```powershell
dotnet test ChessTournamentManager.sln
```

To build the single-file exe in `publish/SwissGrid.exe`:

```powershell
dotnet publish src/ChessTournamentManager.WPF -p:PublishProfile=SingleFileExe
```

Pushing a tag such as `v2.1.0` runs the tests on GitHub and publishes a release with
the exe attached.

## Project structure

```
src/
  ChessTournamentManager.Core/            rules: tournament, Swiss pairing, tie-breaks
  ChessTournamentManager.Infrastructure/  JSON storage
  ChessTournamentManager.WPF/             user interface (MVVM)
tests/
  ChessTournamentManager.Tests/           100 xUnit tests
docs/                                     requirements, architecture, UML, rules
Data/                                     sample tournament file
```

The rules don't depend on the interface or on the storage, so JSON can be replaced by a
database without changing them. More detail:

- [Architecture and design patterns](docs/architecture.md)
- [Pairing and tie-break rules](docs/pairing-and-tie-break-rules.md)
- [Requirements](docs/requirements.md), [use cases](docs/use-cases.md),
  [use-case diagram](docs/use-case-diagram.md), [class diagram](docs/class-diagram.md)

## Limitations

- The Swiss pairing is a documented, simplified algorithm, not a certified FIDE
  Dutch-system implementation.
- If no pairing is possible without a rematch, the round is not generated.
- Correcting an earlier result doesn't change the pairings of later rounds.
- One tournament at a time. The interface is in English.

## Roadmap

- **2.1:** fixes for the window's maximize/resize button and small design details.
- **3.0:** a database for tournaments and players.

## License

[MIT](LICENSE)
