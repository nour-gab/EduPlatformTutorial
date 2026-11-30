# EduPlatform — A Deep-Dive C# / .NET Tutorial

> An architect-level, 26-chapter walkthrough that builds an educational
> platform (think: a mini Udemy / Coursera) on **.NET 8 + ASP.NET Core MVC +
> SQL Server + EF Core**, applying **Clean Architecture**, **CQRS with MediatR**,
> and the **Repository / Unit-of-Work / Specification** pattern family.
> The UI follows the mint-green, colorful-card reference image (see
> `diagrams/reference.png` if you re-add it).

## What you'll build

A full LMS with six modules:

| # | Module | Layer where it lives |
|---|--------|----------------------|
| 1 | **Course catalog** (browse, filter, detail) | Domain → App → MVC |
| 2 | **Auth & roles** (Student / Instructor / Admin) | Infrastructure (Identity) |
| 3 | **Enrollment** (state machine, transactions) | Domain + App |
| 4 | **Instructor portal** (CRUD, authorization) | App + MVC |
| 5 | **Reviews & ratings** (domain rule, denormalized avg) | Domain + App |
| 6 | **Admin dashboard** (KPIs, Chart.js) | App + MVC |

## Prereqs (you bring these)

- .NET 8 SDK (`dotnet --version` ≥ `8.0.x`)
- Visual Studio 2022 (17.8+) **or** VS Code + C# Dev Kit **or** Rider
- Docker Engine / Docker Desktop with port `1433` available (the starter defaults to SQL Server in Docker)
- Alternatively, a SQL Server instance reachable by overriding `ConnectionStrings__DefaultConnection`
- Git, internet access for NuGet restore
- Comfort with C# (LINQ, async/await, generics) & SQL basics

## How to read this tutorial

Open `chapters/01-overview.md` and read in order. Each chapter:

1. Starts with **Learning goals** + **Why this matters**.
2. Walks concrete code (drop into your solution).
3. Includes an **Architect's note** callout with trade-offs & alternatives.
4. Ends with **Hands-on exercise** + **Further reading**.

Chapters are sized to read in 15–30 minutes each.

## Folder layout

```
EduPlatformTutorial/
├── README.md                  ← you are here
├── chapters/                  ← 26 markdown chapters
│   ├── 01-overview.md
│   ├── ...
│   └── 26-appendix-glossary.md
├── diagrams/                  ← Mermaid sources + rendered PNGs
│   ├── architecture.mmd
│   ├── erd.mmd
│   └── cqrs-flow.mmd
└── starter-solution/         ← Ready-to-open .NET solution skeleton
    ├── EduPlatform.sln
    ├── src/
    │   ├── EduPlatform.Domain/
    │   ├── EduPlatform.Application/
    │   ├── EduPlatform.Infrastructure/
    │   ├── EduPlatform.Persistence/
    │   └── EduPlatform.Web/
    └── tests/
        ├── EduPlatform.UnitTests/
        └── EduPlatform.IntegrationTests/
```

## How to open the starter solution

From the repository root, start the SQL Server container and run the web app:

```bash
cd starter-solution
docker compose up -d sqlserver
dotnet restore
dotnet run --project src/EduPlatform.Web --urls http://localhost:5000
```

Open <http://localhost:5000>. In the Development environment, startup applies EF Core migrations and seeds categories, demo users, and courses automatically. The configured database is `EduPlatform_Dev` on `localhost,1433`.

To apply migrations manually instead of relying on Development startup, install a matching EF CLI version and run from `starter-solution`:

```bash
dotnet tool install --global dotnet-ef --version 8.0.2
dotnet ef database update --project src/EduPlatform.Persistence --startup-project src/EduPlatform.Web
```

If `dotnet-ef` is already installed at another version, update it to match EF Core 8 before running the command. The sample SQL Server password in the development settings and Compose file is for local tutorial use only; change it before exposing this setup beyond your machine.

Stop the SQL Server container when finished with `docker compose down` (the named volume keeps its database files). To remove the database volume as well, use `docker compose down -v`.

### Demo accounts (seeded in Development)

| Role       | Email                        | Password         | What to try                                   |
|------------|------------------------------|------------------|-----------------------------------------------|
| Instructor | `instructor@eduplatform.dev` | `Instructor123!` | `/Instructor` — create / edit / publish courses; `/AuthorPuzzles` — drills |
| Admin      | `admin@eduplatform.dev`      | `Admin123!`      | `/Admin` — KPIs, charts, approve pending courses; `/AuthorPuzzles` — global drills |
| Student    | `student1@eduplatform.dev` … `student8@eduplatform.dev` | `Student123!` | seeded with enrollments; or register your own at `/Account/Register` |

### Look & feel

The UI follows `diagrams/ref_ui/`:
- **Type and colour:** Poppins; lavender / lime / periwinkle pastels.
- **Cards and buttons:** white "sticker" cards with a hard navy shadow; pill buttons with an ink outline.
- **Layout:** a left icon rail, and a top bar with search, ⭐ points and 🔥 daily streak.
- **Where it lives:** tokens and Bootstrap overrides in `wwwroot/css/theme.css`; the shell and catalog in
  `site.css`; the Play area in `play.css`.

The vendored libraries in `wwwroot/lib` (Bootstrap 5.3.3, jQuery 3.7.1, Chart.js 4.4.2) are the real files. Until
UI-1 they were placeholders, so Bootstrap layout, client validation and the admin charts never worked. They match
`libman.json` (Chart.js comes from jsDelivr, because cdnjs has no 4.4.2).

### Manual test checklist

1. `/` — home page lists courses; click a category chip (the popular grid refreshes via HTMX, URL updates).
   Type a word in the top-bar search pill: `/?q=word` lists matching courses.
2. `/course/{slug}` — course detail with lessons and reviews; `/course/does-not-exist` shows the 404 page.
3. Register a student (or log in as `student1@eduplatform.dev`) → **Enroll** on a course → it appears in
   `/MyCourses` and in the right-hand **sidebar** → open `/learn/{slug}` and click **Mark complete**: the sidebar's
   "x/y lessons" and *Activity this week* update immediately (keeping the lesson open also adds a minute per minute).
   **Edit** on the sidebar card opens `/Account/Profile`; saving a new name refreshes the sidebar (Ch.21 caching).
4. Log in as the instructor → `/Instructor` → **New course**: fill Basics, add 2–3 lessons, set a price, save.
   Then **Submit for review** from the list (status becomes *Pending review*). Open its Edit page in two tabs and
   save both: the second save shows "modified by someone else" (Ch.19 optimistic concurrency).
5. Log in as the admin → `/Admin`: 5 KPI cards, the 30-day enrollments chart, top categories by revenue
   (rollup refreshed at startup and every 15 min) and the audit log. **Review pending courses** → Approve or
   Reject; each action adds an `AdminActionLogs` row shown under *Recent admin actions*. The approved course is
   now public at `/course/{slug}`.
6. A student visiting `/Instructor` or `/Admin` is redirected to Access Denied. **Sign out** from the navbar.
7. **DecodeHall: Guess the Output** (`tasks/dh-01.tasks.md`, maps in `tasks/ui-01.tasks.md`). As `student1`,
   open **Play** in the left rail (`/play`). Drills are grouped into worlds by language: Python Jungle,
   JavaScript Island, SQL Castle and C# Space Station. Open a world to see its **adventure map**: a winding path of
   levels where the next one pulses and Bit the robot says "You are here". On a level, pick how sure you are
   (🤔 / 🙂 / 😎 = 1–3 chips; the answer box unlocks), type the output and **Lock it in!** The page reveals the real output and the points (+10/+25/+50
   when right, −2/−10/−30 when wrong). The ⭐ badge in the navbar updates; it never shows below 0, even though
   the ledger can. Each drill takes one try. A freshly registered student only sees the global drills.
   As the instructor, open **Puzzles** (`/AuthorPuzzles`) → **New drill** on one of your courses → **Preview** →
   **Publish**. After publishing, the code and answer are locked (the wording stays editable), and the list
   shows attempts and the success rate. The admin can also create drills in the global *Practice pool*.
8. `dotnet test` from `starter-solution/` runs the unit tests.

### Resetting the development database

The schema is the baseline migration (`Persistence/Migrations/*_InitialCreate`, built from the
`Persistence/Configurations/` classes described in Ch.05) plus `*_AdminDashboard` (Ch.20: `AdminActionLogs`, `CategoryStats`), `*_WeeklyActivity` (Ch.21 sidebar chart) and `*_PlayPuzzles` (DecodeHall DH-1: `Puzzles`, `PuzzleAttempts`).
`starter-solution/migrations/InitialCreate.sql` is an idempotent script of all migrations. If your local database was created from an older
migration history, drop it and let Development startup recreate and reseed it:

```bash
docker exec eduplatform-sqlserver /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa \
  -P 'EduPlatform_dev_2026!' -Q "DROP DATABASE EduPlatform_Dev"
```

After changing an entity configuration, add a new migration rather than editing the baseline:

```bash
dotnet ef migrations add <Name> --project src/EduPlatform.Persistence --startup-project src/EduPlatform.Web
```

## Chapter map → Architectural layers

| Layer                  | Chapter(s) introducing it                              |
|------------------------|--------------------------------------------------------|
| Domain                 | 03, 11, 16, 17                                         |
| Application (CQRS)     | 06, 07, 08, 12, 17                                     |
| Infrastructure         | 09, 10, 23, 25                                         |
| Persistence (EF Core)  | 05, 11                                                 |
| Web (MVC)              | 13, 14, 15, 18, 19, 20, 21                            |
| Cross-cutting          | 08, 23, 24                                              |
| Recap & ops            | 22, 23, 24, 25, 26                                      |

## Conventions used in code

- **C# 12**, file-scoped namespaces, nullable reference types **on**.
- `async/await` everywhere data touches I/O. Suffix async methods with `Async`.
- DTOs end in `Dto`; commands end in `Command`; queries end in `Query`.
- Interfaces prefixed with `I`.
- Project references go *inward*: `Web → Application → Domain`,
  `Persistence → Application → Domain`, `Infrastructure → Application → Domain`.
- **No `IQueryable` leaks past `Application`.** Domain & Web never see one.

## Errata / contributing

This is a teaching artifact. If a snippet doesn't compile against the latest
SDK, prefer the SDK's behavior over the snippet and adjust — that's part of
the learning.

---

*Time to build. Start at `chapters/01-overview.md`.*
