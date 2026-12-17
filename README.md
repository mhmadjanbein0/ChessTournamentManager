<p align="center">
  <img src="src/ChessTournamentManager.WPF/Assets/swissgrid.png" alt="SwissGrid logo" width="140">
</p>

<h1 align="center">SwissGrid</h1>

<p align="center">
  <strong>Swiss-system manager for local chess tournaments</strong><br>
  A Windows desktop app for running club, school and university tournaments.
</p>

<p align="center">
  <a href="https://github.com/orgs/bran-org/repositories?tab=repositories&q=chess">
    <img src="https://img.shields.io/badge/platform-Windows-blue?logo=windows">
  </a>
  <a href="https://dotnet.microsoft.com/">
    <img src="https://img.shields.io/badge/.NET-8.0-blue?logo=dotnet">
  </a>
  <a href="https://opensource.org/licenses/MIT">
    <img src="https://img.shields.io/badge/license-MIT-green">
  </a>
  <a href="../../releases/latest">
    <img src="https://img.shields.io/github/v/release/bran-org/chess?label=latest&include_prereleases&sort=semver">
  </a>
</p>

<p align="center">
  <a href="../../releases/latest"><b>⬇ Download SwissGrid.exe (latest)</b></a>
</p>

---

## About

SwissGrid is made for club, school and university tournaments of about 20–30 players.
The arbiter registers the players, SwissGrid pairs each round, the arbiter enters the
results, and the standings update live until there is one winner.

**SwissGrid** is a Windows desktop application built with **C#**, **WPF** and **MVVM**.
Tournament rules (pairing, scoring, tie-breaks) are fully separated from the interface and
storage, so the same engine can later move from JSON to a database without changing any rule.

![SwissGrid dashboard](docs/images/dashboard.png)

## Features

- **Swiss pairings:** score groups, no rematches, balanced colours, boards numbered from 1,
  one bye per player, never a player twice in a round.
- **Fast result entry:** type `1`, `5` or `0` for 1-0, ½-½ and 0-1; `+`, `-` and `*`
  for forfeits.
- **Corrections:** fix a wrong result in any earlier round; the standings recalculate
  instantly. Later pairings are kept intact.
- **Players:** optional FIDE ID, late entries, withdrawals, and validation (unique names,
  rating range, date of birth).
- **Tie-breaks:** Buchholz Cut-1 → Buchholz → Sonneborn-Berger → Direct encounter → Wins.
  If first place is still shared, the arbiter records the play-off winner.
- **Dashboard:** players, average rating, games played and left, results split, byes,
  forfeits and late entries.
- **Printing:** pairings and standings, on paper or as PDF.
- **Saved automatically** to a readable JSON file (`%LOCALAPPDATA%\SwissGrid\tournament.json`),
  with explicit Save, Export and Import.

<table>
  <tr>
    <td><b>Results</b></td>
    <td><b>Standings</b></td>
  </tr>
  <tr>
    <td><img src="docs/images/results.png" alt="Results screen" width="300"></td>
    <td><img src="docs/images/standings.png" alt="Standings screen" width="300"></td>
  </tr>
</table>

## Download and run

1. Download `SwissGrid.exe` from the [latest release](../../releases/latest).
2. Double-click it. Nothing else needs to be installed (Windows 10 or 11, 64-bit).

Windows may show a SmartScreen warning because the file is not signed: click
**More info → Run anyway**.

The tournament is saved in `%LOCALAPPDATA%\SwissGrid\tournament.json`. To keep a copy or
move it to another PC, use **Export** and **Import** on the Home page.

## Build from source

**Requirements**

- Windows 10 or 11 (64-bit)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or newer[.NET 10]
- Optionally Visual Studio 2022 with the **.NET desktop development** workload

**Build**

```powershell
dotnet build ChessTournamentManager.sln
```

**Run**

```powershell
dotnet run --project src/ChessTournamentManager.WPF
```

**Test**

```powershell
dotnet test ChessTournamentManager.sln
```

**Publish a single-file executable**

```powershell
dotnet publish src/ChessTournamentManager.WPF -p:PublishProfile=SingleFileExe
```

Pushing a tag such as `v2.1.0` runs the tests on GitHub Actions and publishes a release
with the executable attached.

## Project structure

```
src/
  ChessTournamentManager.Core/            rules: tournament, Swiss pairing, tie-breaks
  ChessTournamentManager.Infrastructure/  JSON storage (System.Text.Json)
  ChessTournamentManager.WPF/             user interface (MVVM)
tests/
  ChessTournamentManager.Tests/           100 xUnit tests
docs/                                     requirements, architecture, UML, rules
Data/                                     sample tournament file
```

The rules don't depend on the interface or on the storage, so JSON can be replaced by a
database without changing them.

| Documentation | Description |
|---|---|
| [Architecture and design patterns](docs/architecture.md) | Layered design, MVVM, OOP concepts, design patterns |
| [Pairing and tie-break rules](docs/pairing-and-tie-break-rules.md) | Swiss pairing and tie-break algorithms |
| [Requirements](docs/requirements.md) | Functional and non-functional requirements |
| [Use cases](docs/use-cases.md) | Tournament use cases |
| [Use-case diagram](docs/use-case-diagram.md) | Use-case diagram |
| [Class diagram](docs/class-diagram.md) | Class diagram |

## Limitations

- The Swiss pairing is a documented, simplified algorithm, not a certified FIDE
  Dutch-system implementation.
- If no pairing is possible without a rematch, the round is not generated.
- Correcting an earlier result doesn't change the pairings of later rounds.
- One tournament at a time. The interface is in English.

## Roadmap

| Version | Planned work |
|---|---|
| **2.1** | Fixes for the window's maximize/resize button and small design details |
| **3.0** | A database backend for tournaments and players (behind `ITournamentRepository`) |

## Contributing

SwissGrid is developed by students of the **Faculty of Engineering, Lebanese University**.
Contributions are welcome — please open an issue or a pull request to discuss changes before
submitting code.

1. Fork the repository
2. Create a feature branch (`git checkout -b feature/your-feature`)
3. Commit your changes (`git commit -m "Add your feature"`)
4. Push to the branch (`git push origin feature/your-feature`)
5. Open a pull request

## License

Distributed under the [MIT License](LICENSE).

Copyright (c) 2026 The SwissGrid authors.

---

<p align="center">
  Made with ❤️ by students of the Faculty of Engineering, Lebanese University
</p>
