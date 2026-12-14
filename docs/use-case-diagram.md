# Use-case diagram

Two editable sources of the same diagram are given below.

- **PlantUML** draws real UML use-case notation (stick-figure actor and ovals). You can
  paste it into <https://www.plantuml.com/plantuml> or use the PlantUML extension for
  VS Code to export a PNG or SVG for the report.
- **Mermaid** renders directly on GitHub and in VS Code's Markdown preview. It does not
  support UML use-case shapes, so it uses a flowchart that looks similar.

## PlantUML (recommended for the report)

```plantuml
@startuml
left to right direction
skinparam packageStyle rectangle
actor "Tournament Director" as TD
actor "File System" as FS <<secondary>>

rectangle "Chess Tournament Manager" {
  usecase "UC-01 Create tournament" as UC1
  usecase "UC-02 Load saved tournament" as UC2
  usecase "UC-03 Edit tournament details" as UC3
  usecase "UC-04 Manage players\n(add / edit / remove)" as UC4
  usecase "UC-05 Start tournament" as UC5
  usecase "UC-06 Generate next round\n(Swiss pairing)" as UC6
  usecase "UC-07 View pairings" as UC7
  usecase "UC-08 Enter / correct results" as UC8
  usecase "UC-09 View standings\n(points + Buchholz)" as UC9
  usecase "UC-10 Complete tournament" as UC10
  usecase "UC-11 View final results" as UC11
  usecase "UC-12 Save tournament" as UC12
  usecase "UC-13 Export / import JSON" as UC13
  usecase "Validate input" as VAL
}

TD --> UC1
TD --> UC2
TD --> UC3
TD --> UC4
TD --> UC5
TD --> UC6
TD --> UC7
TD --> UC8
TD --> UC9
TD --> UC10
TD --> UC11
TD --> UC12
TD --> UC13

UC3 ..> VAL : <<include>>
UC4 ..> VAL : <<include>>
UC5 ..> VAL : <<include>>
UC8 ..> VAL : <<include>>
UC1 ..> UC12 : <<include>>
UC4 ..> UC12 : <<include>>
UC6 ..> UC12 : <<include>>
UC8 ..> UC12 : <<include>>
UC5 <.. UC6 : <<extend>>\n(offer round 1)

UC2 --> FS
UC12 --> FS
UC13 --> FS
@enduml
```

## Mermaid (flowchart approximation)

```mermaid
flowchart LR
    TD(["👤 Tournament Director"])
    FS(["🗄️ File System"])

    subgraph SYS["Chess Tournament Manager"]
        UC1(["UC-01 Create tournament"])
        UC2(["UC-02 Load saved tournament"])
        UC3(["UC-03 Edit tournament details"])
        UC4(["UC-04 Manage players"])
        UC5(["UC-05 Start tournament"])
        UC6(["UC-06 Generate next round"])
        UC7(["UC-07 View pairings"])
        UC8(["UC-08 Enter / correct results"])
        UC9(["UC-09 View standings"])
        UC10(["UC-10 Complete tournament"])
        UC11(["UC-11 View final results"])
        UC12(["UC-12 Save tournament"])
        UC13(["UC-13 Export / import JSON"])
        VAL(["Validate input"])
    end

    TD --- UC1 & UC2 & UC3 & UC4 & UC5 & UC6 & UC7
    TD --- UC8 & UC9 & UC10 & UC11 & UC12 & UC13

    UC3 -. include .-> VAL
    UC4 -. include .-> VAL
    UC5 -. include .-> VAL
    UC8 -. include .-> VAL
    UC1 -. include .-> UC12
    UC4 -. include .-> UC12
    UC6 -. include .-> UC12
    UC8 -. include .-> UC12
    UC6 -. extend .-> UC5

    UC2 --- FS
    UC12 --- FS
    UC13 --- FS
```

The descriptions of each use case are in [use-cases.md](use-cases.md).
