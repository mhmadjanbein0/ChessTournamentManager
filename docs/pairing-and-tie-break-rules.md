# Pairing, scoring, bye and Buchholz rules (version 1)

> This is a **documented, simplified Swiss system**. It follows the main ideas of
> Swiss pairing, but it is **not** a complete or certified implementation of the FIDE
> Dutch system, and it does not claim to be.

Source code: `Core/Pairing/SwissPairingStrategy.cs`, `Core/Pairing/ColorAllocator.cs`,
`Core/Pairing/PairingStrategy.cs`, `Core/Standings/StandingsCalculator.cs`.

## 1. What is the Swiss system?

In a Swiss tournament every player plays every round, but not every other player.
Each round pairs players who have the **same (or a similar) score**, and two players
never meet twice. After a few rounds the strongest players have met each other, so
there is a clear winner even with many players and few rounds.

## 2. Scoring

| Result | White | Black |
|---|---|---|
| White wins (1-0) | 1 | 0 |
| Draw (½-½) | 0.5 | 0.5 |
| Black wins (0-1) | 0 | 1 |
| **Bye** | 1 (the player with the bye) | none |

- Points are **always calculated** from the recorded results (`Match.GetPointsFor`,
  `TournamentParticipant`). They are never stored, so correcting a result updates
  everything immediately.
- A game without a result yet gives 0 points and keeps the round incomplete.
- Points are stored as `decimal`, so halves are exact (no floating-point rounding).

## 3. Pairing algorithm

### 3.1 Ranking for pairing

Before each round the players are ranked by:

1. **points** (highest first),
2. **rating** (highest first),
3. **name** (alphabetical), then **ID**. These last two exist only to make the order
   deterministic.

In round 1 everyone has 0 points, so this is simply rating order.

### 3.2 Bye (odd number of players)

- The bye goes to the **lowest-ranked player who has not had a bye yet**.
- If the other players then cannot all be paired (because every remaining option would
  be a rematch), the next-lowest eligible player is tried, and so on.
- A player **never** receives a second bye. If every player already had one, the round
  fails with a clear message. (With the start rule *players ≥ rounds + 1*, this cannot
  happen in practice, but it is still checked.)
- The bye is recorded explicitly as a board with no black player, result **BYE**, worth
  1 point. It is always the **last board**.

### 3.3 Pairing the players (backtracking search)

1. Take the **highest-ranked unpaired** player (call them *T*).
2. Build T's list of acceptable opponents, in order of preference:
   - **(a) T's own score group** (unpaired players with the same points). Inside a group of
     size *k* (T is at index 0), the "natural" opponent is the player at index *k/2*, so
     the top half meets the bottom half. Candidates are tried in the order *k/2, k/2+1, …,
     k−1*, then *k/2−1, …, 1*.
     **Example:** a group of 8 gives 1–5, 2–6, 3–7, 4–8.
   - **(b) Other score groups**, nearest score first (a "float"), then in ranking order.
   - Players whom T **has already met are removed**. The no-rematch rule is never relaxed.
   - Inside (a), and as a secondary key in (b), opponents whose **colour wishes clash less**
     with T's come first (see 3.4). The sort is stable, so equal clashes keep the order above.
3. Pair T with the first candidate and **recursively** pair the remaining players.
   If that fails, undo the choice and try T's next candidate (**backtracking**).
4. If no candidate of T works, report failure upwards (or to the user).

Two checks keep the search fast:

- **Pruning:** if some unpaired player has no possible opponent left, the branch is
  abandoned immediately.
- **Safety limit:** the search stops after 200,000 steps with a clear message, so the user
  interface can never freeze.

Because the top-ranked player is handled first, the best players are always paired as
closely to the ideal as the rules allow.

### 3.4 Colours

Each player's **colour preference** is calculated from their colour history (byes do not
count):

| Situation | Preference | Strength |
|---|---|---|
| No games yet | none | None |
| Two more Whites than Blacks (or more) | Black | Absolute |
| Two more Blacks than Whites (or more) | White | Absolute |
| Same colour in the last two games | the other colour | Absolute |
| One more White than Black | Black | Strong |
| One more Black than White | White | Strong |
| Balanced | the opposite of the last colour | Mild |

**Allocating colours to a pair** (`ColorAllocator.AssignColors`):

1. Nobody has a preference (for example round 1): colours **alternate by board**, so the
   higher-ranked player has White on boards 1, 3, 5, … and Black on 2, 4, 6, ….
2. Only one player has a preference: that player gets it.
3. The players want different colours: both are satisfied.
4. They want the same colour: the **stronger** preference wins. If both are equally
   strong, the **higher-ranked** player wins.

**Conflict level** (`ColorAllocator.GetConflictLevel`): 0 when two players' wishes are
compatible. Otherwise it is the strength of the wish that will be refused (1 = mild,
2 = strong, 3 = absolute). The pairing search tries low-conflict opponents first inside a
score group. In round 2, for example, it prefers 1–4 and 2–3 over 1–3 and 2–4 when that
gives everyone their preferred colour.

### 3.5 Board numbers

Boards are numbered **1, 2, 3, …** in pairing order, so the top players are on board 1.
The bye is the last board. `Round` rejects any gap or duplicate.

### 3.6 Safety net (rules checked twice)

Whatever a strategy produces, it is checked again before it is used:

- `PairingStrategy.GeneratePairings` (template method) verifies that every player appears
  exactly once, that there are no rematches, no second bye and the correct number of byes.
- `Tournament.AddRound` checks the same rules again, and also checks that the previous
  round is complete, that the round number is correct and that every player is registered.
- `Round`'s constructor rejects a player appearing twice and non-consecutive boards.

### 3.7 When a round can be generated

A round can be generated only when the tournament is **In progress**, the previous round
is **complete** (every game has a result; a bye is always complete), and fewer than
*NumberOfRounds* rounds exist. Otherwise a message explains why.

### 3.8 Example (from the sample file `Data/tournament.json`)

Seven players in rating order: Alice 2150, Bilal 2010, Carla 1890, Dani 1820, Elie 1700,
Farah 1650, Georges 0.

- **Round 1:** Georges (lowest) gets the bye. The other six form one group of 6:
  Alice–Dani, Elie–Bilal, Carla–Farah (1–4, 2–5, 3–6; colours alternate by board).
- **Round 2:** Alice, Farah and Georges have 1 point; Bilal and Elie have ½; Carla and
  Dani have 0. The bye goes to the lowest-ranked player without one, which is Dani.
  In the 1-point group, Alice meets Farah, and Georges *floats* down to the ½-point
  group, where he meets Bilal. Carla meets Elie.

## 4. Limitations (honest list)

- This is not the FIDE Dutch system. There are no formal "upfloater/downfloater" history
  rules, no exchange limits, and so on. Score groups, rematches, byes and colours are
  handled as described above.
- Colour rules are **preferences**. If keeping the score groups requires it, a player may
  receive the same colour three times. The tests check that, in normal tournaments, the
  colour difference stays within ±2.
- Near the end of a tournament with few players, there may be **no valid pairing** without
  a rematch. For example, after three rounds in which {P1,P2,P3} met only {P4,P5,P6}, the
  remaining games form two triangles and cannot be paired. The program then refuses to
  generate the round and says why. It never pairs a rematch.
- Ratings are used for seeding and ordering only. They are never recalculated.

## 5. Buchholz tie-break

**Definition:**

> Buchholz(player) = the sum of the **current (final) points** of **all opponents the
> player actually played**.

- A **bye is not an opponent**, so it adds nothing to Buchholz. The bye's 1 point does
  count in the player's own score. (The UI states this convention on the Pairings,
  Standings and Home screens.)
- The opponents' points are those they have **now** (at the end of the tournament for the
  final standings), **not** their points when the game was played.
- Buchholz is recalculated every time the standings are shown, so it is never stale.

### Worked example (unit test `Buchholz_IsTheSumOfTheOpponentsPoints`)

| Round | Board 1 | Board 2 |
|---|---|---|
| 1 | P1 – P3 **1-0** | P2 – P4 **½-½** |
| 2 | P1 – P2 **½-½** | P3 – P4 **0-1** |

| Player | Points | Opponents | Buchholz |
|---|---|---|---|
| P1 | 1 + ½ = **1.5** | P3 (0) + P2 (1) | **1** |
| P4 | ½ + 1 = **1.5** | P2 (1) + P3 (0) | **1** |
| P2 | ½ + ½ = **1** | P4 (1.5) + P1 (1.5) | **3** |
| P3 | 0 + 0 = **0** | P1 (1.5) + P4 (1.5) | **3** |

## 6. Standings and ties

1. Sort by **points** (descending).
2. Then by **Buchholz** (descending).
3. Players equal on **both** values **share the same rank**, using standard competition
   ranking: 1, 2=, 2=, 4. The rank is displayed as `2=` and the row is highlighted.
4. **No other tie-break** is used. Rating and name are used only as a *stable display
   order* among tied players and never change their rank.

In the example above, P1 and P4 are both shown as **1=**, P2 is 3rd and P3 is 4th. If the
tournament ended like this, the Final Results screen would announce a **shared first
place**.
