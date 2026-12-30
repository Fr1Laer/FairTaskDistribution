<h1 align="center">FairTasks</h1>

<p align="center"><img width="688" height="436" alt="Знімок екрана 2026-12-30 134305" src="https://github.com/user-attachments/assets/f2f83e5a-7764-45d2-b3f0-74b7241b7462" /></p>

**FairTasks** is a Windows desktop application for fair, load-balanced distribution of
project tasks among team members. A group leader describes one main task; the app can
break it into subtasks with the help of Google Gemini AI, lets the user review and edit
the generated list, and then distributes all tasks across the group members as evenly
as possible using the **Longest Processing Time (LPT)** scheduling algorithm.

The AI is only an *assistant*: every generated task can be edited, deleted, confirmed,
or replaced, and tasks can also be added manually without AI. Fairness of the final
distribution never depends on the AI output.

---

## Table of contents

1. [Features](#features)
2. [Requirements](#requirements)
3. [How to run](#how-to-run)
   - [Option A: portable executable (recommended)](#option-a-portable-executable-recommended)
   - [Option B: from source code](#option-b-from-source-code)
   - [First launch: API key](#first-launch-api-key)
4. [Practical usage examples](#practical-usage-examples)
5. [Troubleshooting](#troubleshooting)
6. [Known limitations](#known-limitations)
7. [Technical specification](#technical-specification)
   - [Architecture overview](#architecture-overview)
   - [Project structure](#project-structure)
   - [Data model](#data-model)
   - [Persistence](#persistence)
   - [Fair distribution (LPT)](#fair-distribution-lpt)
   - [AI task generation](#ai-task-generation)
   - [User interface](#user-interface)

---

## Features

- **Project groups** with members and a task list, persisted in a local SQLite database.
- **Main (parent) task** per group: name + description that serves as the input for AI
  decomposition.
- **AI subtask generation** via Google Gemini: the main task is split into subtasks with
  name, description, difficulty, and estimated hours.
- **Review window** for generated subtasks: edit, delete, confirm (checkboxes), and
  regenerate with free-text feedback.
- **Manual task creation** — add tasks without AI; they go through the same distribution.
- **Fair distribution (LPT)**: tasks are scored by `hours × difficulty weight` and
  assigned to the least-loaded member; existing assignments are preserved when only new
  tasks appear (*selective distribution*). A **Jaga ümber** button re-runs the full
  redistribution at any time (after confirmation), fixing any drift left by
  step-by-step acceptance.
- **Draft lifecycle**: generated tasks stay as drafts (not distributed) until confirmed.
  On *Kinnita* you are asked what to do with unselected drafts (keep or delete); kept
  drafts appear in the task list with a *mustand* badge and can be confirmed or deleted
  later from the task details window.
- **Task editing & deletion** directly from the task details window (double-click a task).
- **Status tracking**: NotStarted → InProgress → Completed (click the status badge).
- **Per-member filter** of the task list and assignee display; each participant row
  shows the member's current workload — hours and weighted score of their unfinished
  tasks — so the balance is visible at a glance.
- **Settings**: Gemini API key (stored in the database, masked input, format warning),
  default theme selection, model shown read-only.
- **Light / dark theme** applied instantly and remembered between runs.
- **Localized UI** (Estonian via `.resx` resources).

## Requirements

| Scenario | Requirement |
|---|---|
| Run the portable exe | Windows 10/11 x64 — **nothing else** (.NET is bundled) |
| Build from source | .NET 10 SDK |
| AI generation | A Google AI Studio API key (free tier works) and internet access |

The app UI is in **Estonian**; this document is in English.

## How to run

### Option A: portable executable (recommended)

FairTasks ships as a **single self-contained executable** (~141 MB) — no installation
and no .NET runtime required.

1. Create a folder for the app **inside your user profile**, for example:
   `%LOCALAPPDATA%\FairTask`
   (The app writes its database next to the executable, so the folder must be writable.
   Avoid `Program Files` or other protected locations.)
2. Copy `FairTask.WpfApp.exe` into that folder.
3. Double-click `FairTask.WpfApp.exe` to start.

On first start the app creates `fairtask.db` (plus SQLite `-shm`/`-wal` files) next to
the exe. **Keep the whole folder together** — the database lives inside it, and it
contains your API key in plain text, so do not place the folder in shared locations.

To move to another computer, copy the exe (and optionally `fairtask.db` to keep your
groups) to a folder on the new machine and run it there.

### Option B: from source code

```powershell
git clone <repository-url>
cd FairTaskDistribution
dotnet run --project FairTask.WpfApp
```

To produce the same portable executable yourself:

```powershell
dotnet publish FairTask.WpfApp/FairTask.WpfApp.csproj `
  -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -o dist
```

The result is `dist/FairTask.WpfApp.exe` — a standalone file (the prompt template and
all settings UI are embedded; only `fairtask.db` is created at runtime).

### First launch: API key

AI generation is the only feature that needs configuration:

1. Create an API key at [Google AI Studio](https://aistudio.google.com/apikey)
   (keys start with `AIza` in the legacy format or `AQ.` in the new format).
2. In FairTasks, click the **gear icon** at the bottom-left of the groups panel.
3. Paste the key into the *Gemini API võti* field (input is masked; use *Näita/Peida*
   to toggle visibility) and press **Salvesta**.

The key is stored in the local database, never in source control. The settings window
also shows which model will be used (`gemini-3.5-flash-lite`, fixed in code) and lets
you pick the default theme (light/dark).

Without a key everything except AI generation works; generation shows a hint to open
the settings.

## Practical usage examples

### Example 1 — full AI workflow

1. **Create a group**: in the left panel type a group name and press *Lisa*.
2. **Add members**: in the *Osalejad* panel type member names and press *Lisa*
   (e.g. Alice, Bob, Carol).
3. **Define the main task**: press *＋ Loo rühmaülesanne*, enter e.g.
   "Organise a college open-day event" with a short description, press *Loo põhiülesanne*.
4. **Generate subtasks**: in the parent-task window press *Loo ülesanded*. After a few
   seconds the review window lists suggested subtasks (name, description, difficulty,
   hours).
5. **Review**: edit any field inline, delete unwanted rows (✕), or write feedback and
   press *Regenereeri* to get a different list (regeneration replaces the whole draft
   list — including drafts kept earlier).
6. **Confirm**: press *Kinnita*. If some rows are unchecked, a dialog asks whether to
   **keep** them in the list or **delete** them. Confirmed tasks become real tasks and
   are distributed automatically — but only the *new* ones; earlier assignments are
   untouched. Kept drafts stay in the task list marked with a *mustand* badge; double-
   click one and press **Kinnita** in the details window to confirm it later (edits are
   applied first), or delete it there.
7. **Result**: the task list shows each task with its assignee, status badge, difficulty
   and hours. Click a status badge to cycle NotStarted → InProgress → Completed. If a
   task has no assignee and leaves *Completed* (e.g. after its assignee was removed from
   the group), it is distributed again immediately.

### Example 2 — manual task, no AI

Press *＋ Lisa ülesanne* next to the group-task button, fill in title, description,
difficulty and hours, press **Salvesta**. The task joins the group and is distributed
to the least-loaded member by the same LPT logic.

### Example 3 — editing after distribution

Double-click any task in the list to open the details window. Change the title,
description, difficulty or hours and press **Salvesta**:

- if the task had **no assignee**, it is distributed immediately;
- if it **was already assigned**, the assignment is preserved (fairness of existing
  work is not disturbed);
- **Kustuta** removes the task after a confirmation prompt.

### Example 4 — filtering and themes

Click a member's name in the *Osalejad* panel to filter the task list to that member
only (click again to clear). The theme button in the title bar switches light/dark
instantly; the choice is saved and restored on the next start (the settings dialog also
offers a *default* theme for future runs).

## Troubleshooting

| Symptom | Cause / fix |
|---|---|
| "API võti on puudulik…" when generating | No key saved. Open settings (gear, bottom-left) and paste a Google AI Studio key. |
| Warning "see võti meenutab teise teenuse võtit" | The pasted value looks like an OpenAI/GitHub/Slack key (`sk-`, `ghp_`, `xox…`). Gemini keys start with `AIza` or `AQ.`. |
| Generation fails with an API error | Check the key is valid and not rate-limited; the message from Google is shown in the window. |
| App won't start from a folder | The folder is not writable or the exe is blocked; move it to `%LOCALAPPDATA%` and unblock if Windows asks. |
| Lost my groups | The database `fairtask.db` sits next to the exe. Restore it from a backup copy of the folder. |
| Tasks "not distributed" notice | The group has no members; add members and tasks are distributed automatically. |

## Known limitations

- The database is a single file next to the exe; there is no multi-user sync or cloud
  storage. Sharing a group means copying the database.
- Saving rewrites all group rows in one transaction (simple and safe for small data,
  not optimized for very large datasets).
- The self-contained exe extracts native libraries to `%TEMP%` on first run — normal
  behavior for single-file WPF apps; the first start may be a second slower.
- The Gemini model is fixed (`gemini-3.5-flash-lite`); changing it requires a rebuild.
- The UI is Estonian-only.

---

## Technical specification

### Architecture overview

The solution is split into two projects following a strict dependency direction:
**UI → Core**. `FairTask.Core` contains all domain logic (models, persistence,
distribution, AI client) and has no UI dependencies; `FairTask.WpfApp` is a WPF
application that consumes Core through ViewModels.

```mermaid
flowchart TB
    subgraph WPF["FairTask.WpfApp (UI)"]
        XAML["MainWindow.xaml<br/>overlays, styles, themes"]
        VM["MainViewModel<br/>GeneratedTaskRowViewModel"]
        RES["Strings.resx<br/>(localized UI text)"]
    end

    subgraph CORE["FairTask.Core (domain)"]
        MODELS["Domain models<br/>ProjectGroup, ProjectTask, …"]
        DIST["TaskDistributor + TaskScoring<br/>(LPT algorithm)"]
        GEN["TaskGenerationService<br/>(Gemini REST client)"]
        REPO["FairTaskRepository<br/>(EF Core + SQLite)"]
    end

    GEMINI["Google Gemini API<br/>v1beta generateContent"]
    DB[("fairtask.db<br/>SQLite")]

    XAML -->|"bindings / commands"| VM
    VM --> DIST
    VM --> GEN
    VM --> REPO
    GEN -->|"HTTPS + JSON"| GEMINI
    REPO --> DB
    DIST --> MODELS
    REPO --> MODELS
    GEN --> MODELS
```

Key design decisions:

- **MVVM-style**: `MainViewModel` owns all state and commands; XAML binds to it.
  Small code-behind handlers exist only for window-level concerns (theming, mouse
  gestures, password-box bridging).
- **Full-state persistence**: the repository rewrites the entire group state on every
  save (`SaveAll`), which keeps UI and database consistent without change tracking.
- **AI as assistant, not authority**: generated items enter the database as *drafts*
  (`IsDraft = true`) and are excluded from distribution until the user confirms them.

### Project structure

```
FairTaskDistribution/
├── FairTask.Core/                  # class library, no UI dependencies
│   ├── Models/                     # ProjectGroup, GroupMember, ParentTask,
│   │                               # ProjectTask, UserSettings, TaskDifficulty, TaskStatus
│   ├── Data/
│   │   ├── FairTaskDbContext.cs    # EF Core context (SQLite)
│   │   └── FairTaskRepository.cs   # load/save + lightweight schema migrations
│   └── Services/
│       ├── TaskScoring.cs          # difficulty weights, task score
│       ├── TaskDistributor.cs      # LPT distribution (full + selective)
│       └── TaskGenerationService.cs# Gemini API client + default model constant
├── FairTask.WpfApp/                # WPF application
│   ├── MainWindow.xaml(.cs)        # single window with overlay panels
│   ├── ViewModels/                 # MainViewModel, GeneratedTaskRowViewModel, base classes
│   ├── Properties/Strings.resx     # Estonian localized strings
│   ├── Prompts/task-generation.txt # prompt template (embedded resource)
│   └── Converters/                 # value → visibility/format converters
├── dist/                           # portable release output (git-ignored)
└── README.md
```

### Data model

```mermaid
erDiagram
    PROJECT_GROUP ||--o{ GROUP_MEMBER : "has"
    PROJECT_GROUP ||--o{ PROJECT_TASK : "contains"
    PROJECT_GROUP ||--o| PARENT_TASK : "may define"

    PROJECT_GROUP {
        Guid Id
        string Name
    }
    GROUP_MEMBER {
        Guid Id
        string Name
    }
    PARENT_TASK {
        Guid Id
        string Name
        string Description
    }
    PROJECT_TASK {
        Guid Id
        string Name
        string Description
        TaskDifficulty Difficulty "Easy=3 / Medium=6 / Hard=8 weight"
        int EstimatedHours
        TaskStatus Status "NotStarted / InProgress / Completed"
        Guid AssignedMemberId "null = unassigned"
        bool IsDraft "generated, not yet confirmed"
    }
    USER_SETTINGS {
        Guid Id
        string GeminiApiKey "single row, stored in DB"
        bool DefaultDarkTheme
    }
```

Relationships in words: a **group** has many **members** and many **tasks**, and may
have at most one **parent task**. A task references its assignee by member id
(`null` = unassigned). **UserSettings** is a standalone single-row table (API key,
default theme).

### Persistence

- **Engine**: SQLite via Entity Framework Core (`FairTaskDbContext`), file
  `fairtask.db` created next to the executable (`EnsureCreated`).
- **Schema migrations**: because `EnsureCreated` does not alter existing databases,
  `FairTaskRepository` applies idempotent hand-written migrations at startup:
  `ALTER TABLE Tasks ADD COLUMN AssignedMemberId`, `… ADD COLUMN IsDraft`, and
  `CREATE TABLE Settings` if missing (checked via `PRAGMA table_info` /
  `sqlite_master`).
- **Save strategy**: `SaveAll` clears the tracker, deletes all group/member/task/parent
  rows, and re-inserts the current in-memory state in one transaction — simple,
  atomic, adequate for the expected data size.
- **Secrets**: the Gemini API key lives only in the `Settings` table of the local
  database. Older versions that kept the key in `appsettings.json` are no longer
  supported; the file and its loader were removed.

### Fair distribution (LPT)

Fairness is computed by `TaskDistributor` using the **LPT (Longest Processing Time
first)** heuristic — tasks are processed in descending score order and each is given
to the member with the currently smallest load, which keeps loads as equal as possible.

**Scoring** (`TaskScoring`):

```
score(task) = EstimatedHours × difficultyWeight
difficultyWeight: Easy = 3, Medium = 6, Hard = 8
```

Two modes exist:

- `Distribute` — full redistribution: every unfinished, non-draft task is reassigned
  from zero loads (used when membership changes, and on demand via the **Jaga ümber**
  button after confirmation).
- `DistributeNew` — **selective distribution (variant A)**: only *unassigned* tasks are
  distributed; existing assignments are kept, and current loads are derived from them.
  Used after confirming generated tasks, saving a new manual task, or cycling an
  unassigned task back out of *Completed* (e.g. its assignee was removed from the
  group), so ongoing work is never shuffled and orphans get a new assignee at once.

Because selective distribution never revisits old decisions, an early assignment can
leave later members overloaded; the **Jaga ümber** button exists exactly for that
case — it recomputes everything from scratch. To make the balance inspectable, each
participant row shows the workload metric the algorithm actually optimizes: total
hours and weighted score of the member's unfinished tasks.

```mermaid
flowchart TD
    A["Distribution starts"] --> B{"Group has members?"}
    B -- no --> N["Show 'tasks not distributed' notice"]
    B -- yes --> C["Collect pending tasks:<br/>not drafts, not completed"]
    C --> D{"Mode"}
    D -- "Distribute (full)" --> E["Reset all member loads to 0"]
    D -- "DistributeNew (selective)" --> F["Load = sum of scores of<br/>already assigned tasks"]
    E --> G["Sort tasks by score, descending<br/>(stable sort)"]
    F --> G
    G --> H["Take the first task"]
    H --> I["Assign it to the member<br/>with the lowest load"]
    I --> J["Add the task score to that member's load"]
    J --> K{"More tasks?"}
    K -- yes --> H
    K -- no --> L["Done — loads are as equal as possible"]
```

Determinism: the sort is stable, and ties are broken by member insertion order
(`MinBy` returns the first minimum), so the same state always produces the same
distribution.

### AI task generation

`TaskGenerationService` is a thin REST client for the
**Gemini `v1beta generateContent`** endpoint:

- URL: `https://generativelanguage.googleapis.com/v1beta/models/{model}:generateContent`
  with the API key as a query parameter;
- model: `gemini-3.5-flash-lite` — a compile-time constant
  (`TaskGenerationService.DefaultModel`), displayed read-only in the settings window;
- `temperature = 0`, `responseMimeType = application/json`, and a **response schema**
  forcing an array of `{name, description, difficulty, estimatedHours}` objects, so the
  answer is parsed without heuristics;
- the prompt is built from the embedded template `Prompts/task-generation.txt`
  (placeholders `{name}`, `{description}`, `{feedback}`), loaded from assembly
  resources so the portable exe stays a single file;
- errors are wrapped in `GeminiApiException` with the server message for the UI.

**Draft lifecycle** — generated tasks never bypass the user:

```mermaid
sequenceDiagram
    actor U as User
    participant VM as MainViewModel
    participant API as Gemini API
    participant DB as SQLite

    U->>VM: define parent task, press "Loo ülesanded"
    VM->>API: generateContent (prompt + parent task)
    API-->>VM: JSON array of subtasks
    VM->>VM: replace old drafts, add new ones (IsDraft = true)
    VM->>DB: SaveAll (drafts persisted)
    Note over VM: review window: edit / delete / feedback
    U->>VM: "Regenereeri" (optional, with feedback)
    VM->>API: generateContent (adjusted prompt)
    U->>VM: "Kinnita" (confirm checked rows)
    alt unselected drafts exist
        VM-->>U: dialog — keep them or delete them?
        U->>VM: keep / delete choice
    end
    VM->>VM: IsDraft = false for confirmed tasks
    VM->>VM: DistributeNew — assign only unassigned tasks
    VM->>DB: SaveAll
    Note over VM,DB: kept drafts stay in the list (mustand badge) and can be<br/>confirmed or deleted later from the details window
```

### User interface

- **Single window, overlay panels**: settings, task composer, parent-task editor,
  generation review, task details/edit, delete confirmation, and distribution notice
  are all overlays inside `MainWindow.xaml`, styled consistently (rounded borders,
  `DynamicResource` brushes).
- **Theming**: light/dark themes swap resource dictionaries at runtime; the choice is
  persisted in the database (`DefaultDarkTheme`) and applied at startup; the settings
  dialog additionally sets the *default* for future runs.
- **Styled controls**: round checkboxes for draft selection, a themed ComboBox for
  difficulty (both re-used by the review window and the task details form), masked API
  key input with show/hide toggle.
- **Task details window** doubles as the manual-task creator: the same form renders in
  "new task" mode (empty fields, no status/assignee row) or edit mode. For an unconfirmed
  draft the *Salvesta* button becomes **Kinnita**: it applies the field edits, confirms
  the task (IsDraft = false) and distributes it.
- **Draft badge**: unconfirmed drafts are marked with a small *mustand* badge next to
  their title in the task list; their status and assignee stay hidden until the draft
  is confirmed (a draft is not work in progress yet).
- **Localization**: all user-facing text lives in `Properties/Strings.resx`
  (Estonian), accessed through the generated `Strings` designer class.
- **Task status** is cycled by clicking its badge:

```mermaid
stateDiagram-v2
    [*] --> NotStarted : task created (manual or confirmed)
    NotStarted --> InProgress : badge click
    InProgress --> Completed : badge click
    Completed --> NotStarted : badge click
```

Completed tasks are excluded from every distribution mode; unassigning happens only
when the assigned member is deleted (their completed tasks become unassigned). Cycling
such a task back out of *Completed* triggers selective distribution immediately, so it
gets a new assignee without waiting for a membership change.
