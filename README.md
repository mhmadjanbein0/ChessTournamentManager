<p align="center">
  <img src="src/ChessTournamentManager.WPF/Assets/swissgrid.png" alt="SwissGrid logo" width="160">
</p>

<h1 align="center">SwissGrid</h1>

<p align="center">
  <strong>Swiss-system tournament manager for local chess events</strong><br>
  A Windows desktop application for running club, school, and university tournaments.
</p>

<p align="center">
  <a href="https://dotnet.microsoft.com/"><img src="https://img.shields.io/badge/.NET-8.0-blue?logo=dotnet" alt=".NET 8.0"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-green" alt="License"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-lightgrey" alt="Windows 10/11">
</p>

<p align="center">
  <a href="../../releases/latest"><b>Download SwissGrid.exe (latest release)</b></a>
</p>

<p align="center">
  <img src="docs/images/results.png" alt="SwissGrid results screen" width="640">
</p>

## Contents

1. [About](#1-about)
2. [Tournament workflow](#2-tournament-workflow)
3. [Features](#3-features)
4. [Scoring and tie-breaks](#4-scoring-and-tie-breaks)
5. [Screenshots](#5-screenshots)
6. [Getting started](#6-getting-started)
7. [Architecture](#7-architecture)
8. [Limitations](#8-limitations)
9. [Roadmap](#9-roadmap)
10. [Contributing](#10-contributing)
11. [License](#11-license)

---

## 1. About

SwissGrid manages Swiss-system chess events of roughly **20–30 players**. The arbiter registers the players, SwissGrid pairs each round, results are entered as they come in, and standings update live until a winner emerges.

| | |
|---|---|
| **Language** | C# |
| **Interface** | WPF (MVVM) |
| **Runtime** | .NET 8 |
| **Storage** | JSON |
| **Tests** | xUnit |
| **Event size** | ~20–30 players |
| **Install** | Single `.exe`, no dependencies |

> [!TIP]
> The tournament engine (pairing, scoring, tie-breaks) is fully decoupled from the interface and storage layers. JSON storage can be replaced with a database backend without touching any rule logic — see [Architecture](#7-architecture).

---

## 2. Tournament workflow

```mermaid
flowchart LR
    A["Create tournament"] --> B["Register players"]
    B --> C["Pair round"]
    C --> D["Enter results"]
    D --> E["View standings"]
    E --> F{"More rounds?"}
    F -- Yes --> C
    F -- No --> G["Winner"]
```

Standings can be printed at any point, earlier results corrected without disturbing later pairings, and a play-off winner recorded if first place is shared.

---

## 3. Features

| Area | What you get |
|---|---|
| **Pairing** | Score-group Swiss pairing, balanced White/Black colours, boards numbered from 1 |
| **Rematches and byes** | No rematches by default (optional for very small events); automatic bye for odd player counts, one per player |
| **Results** | Fast keyboard entry; any earlier result can be corrected without disturbing later pairings |
| **Players** | Optional FIDE ID, rating, nationality, date of birth; supports late entries and withdrawals |
| **Validation** | Unique names, unique FIDE IDs, realistic rating range; details editable until the event is complete |
| **Dashboard** | Player count, average rating, games played/remaining, win/draw/loss/forfeit split, byes, late entries |
| **Reporting** | Print pairings and standings to paper or PDF |
| **Storage** | Auto-save to human-readable JSON, with explicit Save, Export, and Import |

### Result entry keys

| Key | Result |
|:---:|---|
| `1` | 1–0 |
| `5` | ½–½ |
| `0` | 0–1 |
| `+` `-` `*` | Forfeits |

---

## 4. Scoring and tie-breaks

Players level on points are separated in this order:

```mermaid
flowchart LR
    A["Buchholz Cut-1"] --> B["Buchholz"] --> C["Sonneborn-Berger"] --> D["Direct encounter"] --> E["Wins"] --> F["Play-off<br/>(1st place only)"]
```

For a player whose opponents finished with final scores **s₁, s₂, …, sₙ**:

| Tie-break | Definition |
|---|---|
| **Buchholz** | Sum of all opponents' final scores: `s₁ + s₂ + … + sₙ` |
| **Buchholz Cut-1** | Buchholz total with the lowest opponent score discarded: `(s₁ + s₂ + … + sₙ) − min(sᵢ)` |
| **Sonneborn-Berger** | Each opponent's score weighted by the result against them: `Σ (rᵢ × sᵢ)`, where `rᵢ = 1` for a win, `½` for a draw, `0` for a loss |

> [!NOTE]
> These are the standard definitions. For the exact rules, including how byes and forfeits are handled, see [Pairing and tie-break rules](docs/pairing-and-tie-break-rules.md).

---

## 5. Screenshots

| Results | Standings |
|:---:|:---:|
| <img src="docs/images/results.png" alt="Results screen" width="320"> | <img src="docs/images/standings.png" alt="Standings screen" width="320"> |

---

## 6. Getting started

### Option A — Pre-built executable

1. Download `SwissGrid.exe` from the [latest release](../../releases/latest).
2. Double-click it. No installation or additional software is required (Windows 10 or 11, 64-bit).

> [!WARNING]
> Windows SmartScreen may flag the file because it isn't code-signed. Select **More info → Run anyway** to proceed.

Tournament data is saved to `%LOCALAPPDATA%\SwissGrid\tournament.json`. Use **Export** and **Import** on the Home page to back up a tournament or move it to another machine.

### Option B — Build from source

**Requirements**

- Windows 10 or 11 (64-bit)
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later
- (Optional) Visual Studio 2022 with the **.NET desktop development** workload

| Task | Command |
|---|---|
| Build | `dotnet build ChessTournamentManager.sln` |
| Run | `dotnet run --project src/ChessTournamentManager.WPF` |
| Test | `dotnet test ChessTournamentManager.sln` |
| Publish (single-file) | `dotnet publish src/ChessTournamentManager.WPF -p:PublishProfile=SingleFileExe` |

### Release pipeline

```mermaid
flowchart LR
    A["Push tag<br/>e.g. v2.1.0"] --> B["GitHub Actions<br/>runs tests"] --> C["Publish release<br/>with executable"]
```

---

## 7. Architecture

```mermaid
flowchart TB
    UI["WPF<br/>MVVM views, printing, dialogs"]
    CORE["Core<br/>Models: Tournament, Player, Round, Match<br/>Swiss pairing, standings, tie-breaks, services<br/>ITournamentRepository"]
    INFRA["Infrastructure<br/>JSON persistence (System.Text.Json)"]
    FILE[("tournament.json")]

    UI -- uses --> CORE
    INFRA -- "implements ITournamentRepository" --> CORE
    INFRA -- "reads / writes" --> FILE
```

### Project structure

```text
src/
  ChessTournamentManager.Core/            Domain models, Swiss pairing, tie-breaks, standings
  ChessTournamentManager.Infrastructure/  JSON storage (System.Text.Json)
  ChessTournamentManager.WPF/             User interface (WPF, MVVM)
tests/
  ChessTournamentManager.Tests/           xUnit test suite
docs/                                     Requirements, architecture, pairing/tie-break rules
Data/                                     Sample tournament file
```

### Documentation

| Document | Description |
|---|---|
| [Architecture and design patterns](docs/architecture.md) | Layered design, MVVM, OOP concepts, design patterns |
| [Pairing and tie-break rules](docs/pairing-and-tie-break-rules.md) | Swiss pairing and tie-break algorithms |
| [Requirements](docs/requirements.md) | Functional and non-functional requirements |
| [Use cases](docs/use-cases.md) | Tournament use cases |
| [Use-case diagram](docs/use-case-diagram.md) | Use-case diagram |
| [Class diagram](docs/class-diagram.md) | Class diagram |

---

## 8. Limitations

> [!IMPORTANT]
> The Swiss pairing logic is a documented, simplified algorithm — it is **not** a certified FIDE Dutch-system implementation.

- If no pairing is possible without a rematch, the round is not generated.
- Correcting an earlier result does not affect the pairings of later rounds.
- Supports one tournament at a time; the interface is English-only.

---

## 9. Roadmap

| Version | Planned work |
|:---:|---|
| **2.1** | Fix for the window maximize/resize control, plus minor UI polish |
| **3.0** | Database backend for tournaments and players, behind `ITournamentRepository` |

---

## 10. Contributing

SwissGrid is developed by students at the **Faculty of Engineering, Lebanese University**. Contributions are welcome — please open an issue or a pull request to discuss changes before submitting code.

```mermaid
flowchart LR
    A["Fork"] --> B["Create branch"] --> C["Commit"] --> D["Push"] --> E["Pull request"]
```

```bash
git checkout -b feature/your-feature
git commit -m "Add your feature"
git push origin feature/your-feature
```

---

## 11. License

Distributed under the [MIT License](LICENSE).

Copyright © 2026 The SwissGrid authors.

---

<p align="center">
  Developed by students of the Faculty of Engineering, Lebanese University
</p>