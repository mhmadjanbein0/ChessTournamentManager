# Use cases (SwissGrid version 2)

## Actors

| Actor | Description |
|---|---|
| **Arbiter / organiser** (the user) | Runs a local Swiss tournament of about 20–30 players: creates it, registers players, starts it, generates rounds, enters and corrects results, handles withdrawals and late entries, decides a tie for first place and publishes the standings. This is the only human actor. |
| **File system** (secondary actor) | Stores the JSON file used for save, load, import and export. |
| **Printer** (secondary actor) | Receives the printed pairings and standings (a real printer, or "Microsoft Print to PDF"). |

## Use-case list

| ID | Use case | Short description | New in v2 |
|---|---|---|---|
| UC-01 | Create tournament | Create a new tournament, which replaces the current one | |
| UC-02 | Load saved tournament | Reopen the tournament from the data file | |
| UC-03 | Edit tournament details | Name, location, start date, rounds (Setup only) | |
| UC-04 | Manage players | Add, edit or remove players, with an optional FIDE ID | FIDE ID |
| UC-05 | Start tournament | Close normal registration after validation and confirmation | |
| UC-06 | Generate next round | Swiss pairing of the next round | |
| UC-07 | View pairings | See the boards of any round | Round tabs, print |
| UC-08 | Enter results | Results of the current round, including forfeits | Forfeits, keyboard |
| UC-09 | Correct a result | Change a result of any earlier round while the tournament runs | ✓ |
| UC-10 | Withdraw / reinstate a player | Stop pairing a player who leaves; undo before the next round | ✓ |
| UC-11 | Add a late entry | Register a player after the start, who joins the next round | ✓ |
| UC-12 | View standings | Live standings with five tie-breaks | 5 tie-breaks |
| UC-13 | View dashboard statistics | Players, average rating, games played and left, rounds left | ✓ |
| UC-14 | Complete tournament | Close the tournament after the last round | |
| UC-15 | View final results | Winner, final standings and summary | |
| UC-16 | Decide a tie for first place | Record the winner of a play-off when first place is still shared | ✓ |
| UC-17 | Print pairings / standings | Print a round's pairings or the standings | ✓ |
| UC-18 | Save tournament | Automatic save, plus an explicit Save | |
| UC-19 | Export / import JSON | Copy to or open from a chosen file | |

## Detailed descriptions

### UC-01 Create tournament
- **Precondition:** none.
- **Main flow:** 1. The arbiter clicks *New tournament* on Home. 2. If a tournament exists or
  a file is saved, the system warns that it will be replaced and asks for confirmation.
  3. The system creates "New Tournament" (5 rounds, today's date, Setup), saves it and
  opens *Tournament Details*.
- **Alternative:** the arbiter answers No, and nothing changes.

### UC-02 Load saved tournament
- **Precondition:** the data file exists.
- **Main flow:** 1. The arbiter clicks *Load saved tournament*. 2. The system reads and
  validates the file. 3. The Dashboard opens.
- **Alternative:** the file was saved by version 1 (format 1). It loads normally; the new
  fields (FIDE ID, withdrawals, late entries, play-off winner) are simply empty. On the first
  start, a version-1 file from the old data folder is copied to the SwissGrid folder.
- **Exceptions:** the file is missing, malformed, from a newer version or contains invalid
  data. An error message explains the problem, and the current state is kept.

### UC-03 Edit tournament details
- **Precondition:** the tournament is in Setup.
- **Main flow:** the arbiter edits the fields and clicks *Save details*. The system
  validates them (name required, rounds 1–20, date) and saves.
- **Exception:** the input is invalid, so the message names the problem. After the start
  the fields are read-only.

### UC-04 Manage players
- **Precondition:** the tournament is not completed. Before the start every action is
  allowed; after the start see UC-10 and UC-11.
- **Main flow (add):** the arbiter types a name and rating, and optionally a FIDE ID, a
  federation and a date of birth, then clicks *Add*. The system validates, assigns the next
  number, saves and updates the list.
- **Edit:** the arbiter selects a row, changes the fields and clicks *Update*. Editing is
  allowed until the tournament is completed (for example to fix a misspelt name).
- **Remove:** the arbiter selects a row, clicks *Remove* and confirms. After the start, only
  a late entry who has not been paired yet can be removed; anyone else must be withdrawn
  (UC-10), so their games stay in the history.
- **Exceptions:** an empty name, a rating that is not a whole number or is negative, a
  duplicate name, a FIDE ID that is not 1–10 digits or is already used by another player,
  a date of birth in the future, or a completed tournament.

### UC-05 Start tournament
- **Precondition:** Setup, and at least *rounds + 1* players.
- **Main flow:** 1. The arbiter clicks *Start tournament* on the Dashboard. 2. The system
  asks for confirmation. 3. The status becomes In progress. 4. The system offers to generate
  round 1 (UC-06).
- **Exception:** there are too few players, so the system says how many are needed.

### UC-06 Generate next round
- **Precondition:** In progress, the previous round is complete, rounds remain and at least
  2 players are active.
- **Main flow:** 1. The arbiter clicks *Generate next round*. 2. The Swiss strategy pairs the
  active players (withdrawn players are left out, late entries joining this round are
  included). 3. The round is added and saved, and the *Pairings* screen shows it.
- **Rules:** no rematch (also after a forfeit); with an odd number of players one bye worth
  1 point, never to a player who already had a bye or won by forfeit.
- **Exceptions:** the current round is incomplete (the card shows how many results are
  missing), or no valid pairing exists without a rematch (a clear message, and no round is
  created).

### UC-07 View pairings
- The arbiter picks a round tab. The system lists board, White, rating, points before the
  round, result, points, Black and rating. The bye is on the last board. *Print* sends the
  round to UC-17.

### UC-08 Enter results
- **Precondition:** In progress.
- **Main flow:** 1. For each board the arbiter chooses a result from the list or types a key:
  `1` = 1-0, `5` or `=` = ½-½, `0` = 0-1, `+` = +/- (White wins by forfeit), `-` = -/+ (Black
  wins by forfeit), `*` = -/- (neither came). The focus moves to the next board. 2. The
  arbiter clicks *Save results*. 3. The system saves and the standings update.
- **Exceptions:** removing a saved result is refused. The bye row has no result control.
  A completed tournament is read-only.

### UC-09 Correct a result
- **Precondition:** In progress. Any generated round can be selected.
- **Main flow:** 1. The arbiter opens an earlier round tab; a banner says it is an earlier
  round. 2. The arbiter changes the wrong result and clicks *Save results*. 3. The system
  lists every change as "old → new" and asks for confirmation. 4. Points and tie-breaks are
  recalculated; the pairings of later rounds stay as they are.
- **Alternative:** the arbiter switches tab with unsaved changes; the system asks before
  discarding them.

### UC-10 Withdraw / reinstate a player
- **Precondition:** In progress.
- **Withdraw:** the arbiter selects the player, clicks *Withdraw* and confirms. The player
  is no longer paired from the next round; games already played still count for everyone.
- **Reinstate:** while no new round has been generated since the withdrawal, *Cancel
  withdrawal* puts the player back.

### UC-11 Add a late entry
- **Precondition:** In progress, and the next round has not been generated yet.
- **Main flow:** the arbiter fills the player form and clicks *Add*. The system explains
  that the player joins round *n* with 0 points and asks for confirmation. Missed rounds
  count as unplayed rounds for the tie-breaks.

### UC-12 View standings
- The system shows rank, name, FIDE ID, rating, points, Buchholz Cut-1, Buchholz,
  Sonneborn-Berger, direct encounter, wins, games and bye. Players are ordered by points,
  then by the tie-breaks in that order. Players still equal on everything share a rank shown
  as "n=" and are highlighted. During a round the standings are marked as live.

### UC-13 View dashboard statistics
- The Dashboard shows the current round with a progress bar and the next possible action,
  then eight cards: players (withdrawn, with FIDE ID), average rating (range, rated
  players), rounds (left), start date and place, games played, games left (in play, still to
  pair), results split (White / draw / Black) and special cases (byes, forfeits, late
  entries).

### UC-14 Complete tournament
- **Precondition:** all rounds are generated and the last one is complete.
- **Main flow:** the arbiter clicks *Finish tournament* and confirms. The status becomes
  Completed, the tournament becomes read-only and *Final Results* opens.

### UC-15 View final results
- The system shows the winner (or the players still sharing first place) with their points
  and tie-breaks, a summary (date, place, players, rounds, games, average rating) and the
  final standings.

### UC-16 Decide a tie for first place
- **Precondition:** Completed, and two or more players are equal on points and on every
  tie-break.
- **Main flow:** 1. The arbiter organises a play-off game or a drawing of lots outside the
  program. 2. On *Final Results* the arbiter chooses the winner, clicks *Record winner* and
  confirms.
  3. The winner is ranked 1st, the other tied players 2nd, and the decision is saved.
- **Alternative:** *Cancel arbiter decision* removes the choice.
- **Exception:** a player who is not tied for first cannot be chosen.

### UC-17 Print pairings / standings
- The arbiter clicks *Print* on Pairings, Standings or Final Results. The system builds a
  printable table with the tournament name and opens the Windows print dialog, where a
  printer or "Microsoft Print to PDF" can be chosen.

### UC-18 Save tournament
- This happens automatically after every change. The *Save* button saves on demand. If a
  save fails, an error message is shown and the previous file stays intact.

### UC-19 Export / import JSON
- **Export:** the arbiter chooses a file name, and a copy is written there.
- **Import:** the arbiter chooses a file. It is validated first, and then (after a
  confirmation) it replaces the current tournament and is saved as the main data file.
