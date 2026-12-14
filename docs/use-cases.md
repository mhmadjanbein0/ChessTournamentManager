# Use cases

## Actor

| Actor | Description |
|---|---|
| **Tournament Director** (the user) | Organises the tournament: creates it, registers players, starts it, generates rounds, enters results and publishes the standings. This is the only human actor. |
| **File system** (secondary actor) | Stores the JSON file used for save, load, import and export. |

## Use-case list

| ID | Use case | Short description |
|---|---|---|
| UC-01 | Create tournament | Create a new tournament, which replaces the current one |
| UC-02 | Load saved tournament | Reopen the tournament from the data file |
| UC-03 | Edit tournament details | Name, location, start date, rounds (Setup only) |
| UC-04 | Manage players | Add, edit or remove players (Setup only) |
| UC-05 | Start tournament | Lock registration after validation and confirmation |
| UC-06 | Generate next round | Swiss pairing of the next round |
| UC-07 | View pairings | See the boards of any round |
| UC-08 | Enter / correct results | Results of the current round |
| UC-09 | View standings | Live standings with Buchholz |
| UC-10 | Complete tournament | Close the tournament after the last round |
| UC-11 | View final results | Winner(s), final standings and summary |
| UC-12 | Save tournament | Automatic save, plus an explicit Save |
| UC-13 | Export / import JSON | Copy to or open from a chosen file |

## Detailed descriptions

### UC-01 Create tournament
- **Precondition:** none.
- **Main flow:** 1. The director clicks *New tournament* on Home. 2. If a tournament exists or
  a file is saved, the system warns that it will be replaced and asks for confirmation.
  3. The system creates "New Tournament" (5 rounds, today's date, Setup), saves it and
  opens *Tournament Details*.
- **Alternative:** the director answers No, and nothing changes.

### UC-02 Load saved tournament
- **Precondition:** the data file exists.
- **Main flow:** 1. The director clicks *Load saved tournament*. 2. The system reads and
  validates the file. 3. The Dashboard opens.
- **Exceptions:** the file is missing, malformed, from a newer version or contains invalid
  data. An error message explains the problem, and the current state is kept.

### UC-03 Edit tournament details
- **Precondition:** the tournament is in Setup.
- **Main flow:** the director edits the fields and clicks *Save details*. The system
  validates them (name required, rounds 1–20, date) and saves.
- **Exception:** the input is invalid, so the message names the problem. If the tournament
  has started, the fields are read-only and a lock banner is shown.

### UC-04 Manage players
- **Precondition:** the tournament is in Setup.
- **Main flow (add):** the director types a name and rating (and optionally a nationality
  and a date of birth) and clicks *Add*. The system validates, assigns the next ID, saves
  and updates the list and the count.
- **Edit:** the director selects a row, changes the fields and clicks *Update*.
- **Remove:** the director selects a row, clicks *Remove* and confirms.
- **Exceptions:** an empty name, a rating that is not a whole number or is negative, a
  duplicate name, a date of birth in the future, or a tournament that has already started.

### UC-05 Start tournament
- **Precondition:** Setup, and at least *rounds + 1* players.
- **Main flow:** 1. The director clicks *Start tournament* on the Dashboard. 2. The system
  asks for confirmation and explains that registration will be locked. 3. The status
  becomes In progress. 4. The system offers to generate round 1 (UC-06).
- **Exception:** there are too few players, so the system says how many are needed.

### UC-06 Generate next round
- **Precondition:** In progress, the previous round is complete, and rounds remain.
- **Main flow:** 1. The director clicks *Generate next round*. 2. The Swiss strategy pairs
  the players. 3. The round is added and saved, and the *Pairings* screen shows it.
- **Exceptions:** the current round is incomplete (the message says how many results are
  missing), or no valid pairing exists without a rematch (a clear message, and no round is
  created).

### UC-07 View pairings
- The director picks a round. The system lists board, White, Black and result, and the
  bye row is highlighted and labelled.

### UC-08 Enter / correct results
- **Precondition:** In progress. Only the current round can be edited.
- **Main flow:** 1. The director chooses 1-0, ½-½ or 0-1 for each board. 2. The director
  clicks *Save results*. 3. The system saves and the standings update.
- **Alternative:** the director changes a result that was already saved. The system asks
  for confirmation, because the standings will be recalculated.
- **Exceptions:** removing a saved result is refused. The bye row has no result control.
  Earlier rounds and completed tournaments are read-only.

### UC-09 View standings
- The system shows rank, name, rating, points, Buchholz, games and bye. Tied players
  share a rank shown as "n=" and are highlighted.

### UC-10 Complete tournament
- **Precondition:** all rounds are generated and the last one is complete.
- **Main flow:** the director clicks *Complete tournament* and confirms. The status becomes
  Completed, the tournament becomes read-only and *Final Results* opens.

### UC-11 View final results
- The system shows the winner, or the tied winners together with their equal points and
  Buchholz, the final standings and a summary (players, rounds, games, draws, byes).

### UC-12 Save tournament
- This happens automatically after every change (UC-01 and UC-03 to UC-10). The *Save
  tournament* button saves on demand. If a save fails, an error message is shown and the
  previous file stays intact.

### UC-13 Export / import JSON
- **Export:** the director chooses a file name, and a copy is written there.
- **Import:** the director chooses a file. It is validated first, and then (after a
  confirmation) it replaces the current tournament and is saved as the main data file.
